using System.Data;
using Microsoft.Data.SqlClient;
using RestaurantManagementSystem.Data;
using RestaurantManagementSystem.Models;

namespace RestaurantManagementSystem.Services;

public sealed class OrderService
{
    public async Task<int> CreateAsync(OrderDraft draft, CancellationToken cancellationToken = default)
    {
        ValidateDraft(draft);
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        if (draft.CustomerId.HasValue)
        {
            await EnsureCustomerExistsAsync(connection, transaction, draft.CustomerId.Value, cancellationToken);
        }

        if (draft.OrderType == "Dine-In")
        {
            await EnsureTableAvailableAsync(connection, transaction, draft.TableId!.Value, cancellationToken);
        }

        var itemPrices = new Dictionary<int, decimal>();
        foreach (var item in draft.Items)
        {
            await using var itemCommand = new SqlCommand(
                "SELECT Price, IsAvailable FROM dbo.MenuItems WITH (UPDLOCK, HOLDLOCK) WHERE ItemID=@id;",
                connection,
                transaction);
            itemCommand.Parameters.Add("@id", SqlDbType.Int).Value = item.ItemId;
            await using var reader = await itemCommand.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken) || !reader.GetBoolean(1))
            {
                throw new InvalidOperationException("One or more selected menu items are missing or unavailable.");
            }

            itemPrices.Add(item.ItemId, reader.GetDecimal(0));
        }

        var total = draft.Items.Sum(item => itemPrices[item.ItemId] * item.Quantity);
        if (total > 99_999_999.99m)
        {
            throw new InvalidOperationException("The order total exceeds the supported database range.");
        }

        int orderId;
        await using (var orderCommand = new SqlCommand(
            """
            INSERT INTO dbo.Orders (CustomerID, TableID, OrderType, Status, Total)
            OUTPUT INSERTED.OrderID
            VALUES (@customerId, @tableId, @orderType, N'Pending', 0);
            """,
            connection,
            transaction))
        {
            orderCommand.Parameters.Add("@customerId", SqlDbType.Int).Value =
                draft.CustomerId.HasValue ? draft.CustomerId.Value : DBNull.Value;
            orderCommand.Parameters.Add("@tableId", SqlDbType.Int).Value =
                draft.TableId.HasValue ? draft.TableId.Value : DBNull.Value;
            orderCommand.Parameters.Add("@orderType", SqlDbType.NVarChar, 20).Value = draft.OrderType;
            orderId = Convert.ToInt32(await orderCommand.ExecuteScalarAsync(cancellationToken));
        }

        foreach (var item in draft.Items)
        {
            await using var detailCommand = new SqlCommand(
                """
                INSERT INTO dbo.OrderDetails (OrderID, ItemID, Quantity, UnitPrice)
                VALUES (@orderId, @itemId, @quantity, @price);
                """,
                connection,
                transaction);
            detailCommand.Parameters.Add("@orderId", SqlDbType.Int).Value = orderId;
            detailCommand.Parameters.Add("@itemId", SqlDbType.Int).Value = item.ItemId;
            detailCommand.Parameters.Add("@quantity", SqlDbType.Int).Value = item.Quantity;
            var price = detailCommand.Parameters.Add("@price", SqlDbType.Decimal);
            price.Precision = 10;
            price.Scale = 2;
            price.Value = itemPrices[item.ItemId];
            await detailCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var totalCommand = new SqlCommand(
            "UPDATE dbo.Orders SET Total=@total WHERE OrderID=@orderId;",
            connection,
            transaction))
        {
            var totalParameter = totalCommand.Parameters.Add("@total", SqlDbType.Decimal);
            totalParameter.Precision = 10;
            totalParameter.Scale = 2;
            totalParameter.Value = total;
            totalCommand.Parameters.Add("@orderId", SqlDbType.Int).Value = orderId;
            await totalCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        if (draft.OrderType == "Dine-In")
        {
            await using var tableCommand = new SqlCommand(
                "UPDATE dbo.Tables SET Status=N'Occupied' WHERE TableID=@tableId AND Status=N'Available';",
                connection,
                transaction);
            tableCommand.Parameters.Add("@tableId", SqlDbType.Int).Value = draft.TableId!.Value;
            if (await tableCommand.ExecuteNonQueryAsync(cancellationToken) != 1)
            {
                throw new InvalidOperationException("The selected table is no longer available.");
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return orderId;
    }

    public async Task<IReadOnlyList<OrderListItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var orders = new List<OrderListItem>();
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            """
            SELECT o.OrderID, c.CustomerName, t.TableNumber, o.OrderType, o.OrderDate, o.Status, o.Total,
                   o.CustomerID, o.TableID
            FROM dbo.Orders o
            LEFT JOIN dbo.Customers c ON c.CustomerID=o.CustomerID
            LEFT JOIN dbo.Tables t ON t.TableID=o.TableID
            ORDER BY o.OrderDate DESC;
            """,
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            orders.Add(new OrderListItem(
                reader.GetInt32(0),
                reader.IsDBNull(1) ? null : reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetInt32(2),
                reader.GetString(3),
                reader.GetDateTime(4),
                reader.GetString(5),
                reader.GetDecimal(6),
                reader.IsDBNull(7) ? null : reader.GetInt32(7),
                reader.IsDBNull(8) ? null : reader.GetInt32(8)));
        }

        return orders;
    }

    public async Task<IReadOnlyList<ReceiptLine>> GetDetailsAsync(
        int orderId,
        CancellationToken cancellationToken = default)
    {
        var lines = new List<ReceiptLine>();
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            """
            SELECT d.ItemID, m.ItemName, d.Quantity, d.UnitPrice, d.LineTotal
            FROM dbo.OrderDetails d
            INNER JOIN dbo.MenuItems m ON m.ItemID=d.ItemID
            WHERE d.OrderID=@orderId ORDER BY d.OrderDetailID;
            """,
            connection);
        command.Parameters.Add("@orderId", SqlDbType.Int).Value = orderId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            lines.Add(new ReceiptLine(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetInt32(2),
                reader.GetDecimal(3),
                reader.GetDecimal(4)));
        }

        return lines;
    }

    public Task CompleteAsync(int orderId, CancellationToken cancellationToken = default) =>
        TransitionPendingOrderAsync(orderId, "Completed", cancellationToken);

    public Task CancelAsync(int orderId, CancellationToken cancellationToken = default) =>
        TransitionPendingOrderAsync(orderId, "Cancelled", cancellationToken);

    public async Task UpdatePendingAsync(
        int orderId,
        OrderDraft draft,
        CancellationToken cancellationToken = default)
    {
        ValidateDraft(draft);
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        int? oldTableId;
        await using (var orderLock = new SqlCommand(
            "SELECT TableID, Status FROM dbo.Orders WITH (UPDLOCK, HOLDLOCK) WHERE OrderID=@id;",
            connection,
            transaction))
        {
            orderLock.Parameters.Add("@id", SqlDbType.Int).Value = orderId;
            await using var reader = await orderLock.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new InvalidOperationException("The selected order no longer exists.");
            }

            oldTableId = reader.IsDBNull(0) ? null : reader.GetInt32(0);
            if (!reader.GetString(1).Equals("Pending", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Only a pending order can be updated.");
            }
        }

        if (draft.CustomerId.HasValue)
        {
            await EnsureCustomerExistsAsync(connection, transaction, draft.CustomerId.Value, cancellationToken);
        }

        if (draft.OrderType == "Dine-In")
        {
            var selectedTableId = draft.TableId!.Value;
            if (selectedTableId == oldTableId)
            {
                await using var currentTable = new SqlCommand(
                    "SELECT Status FROM dbo.Tables WITH (UPDLOCK, HOLDLOCK) WHERE TableID=@id;",
                    connection,
                    transaction);
                currentTable.Parameters.Add("@id", SqlDbType.Int).Value = selectedTableId;
                var status = await currentTable.ExecuteScalarAsync(cancellationToken) as string;
                if (!string.Equals(status, "Occupied", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("The table assigned to this order is no longer occupied.");
                }
            }
            else
            {
                await EnsureTableAvailableAsync(connection, transaction, selectedTableId, cancellationToken);
            }
        }

        var historicalPrices = new Dictionary<int, decimal>();
        await using (var previousLines = new SqlCommand(
            "SELECT ItemID, UnitPrice FROM dbo.OrderDetails WITH (UPDLOCK, HOLDLOCK) WHERE OrderID=@orderId;",
            connection,
            transaction))
        {
            previousLines.Parameters.Add("@orderId", SqlDbType.Int).Value = orderId;
            await using var reader = await previousLines.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                historicalPrices.Add(reader.GetInt32(0), reader.GetDecimal(1));
            }
        }

        var prices = new Dictionary<int, decimal>();
        foreach (var item in draft.Items)
        {
            await using var itemCommand = new SqlCommand(
                "SELECT Price, IsAvailable FROM dbo.MenuItems WITH (UPDLOCK, HOLDLOCK) WHERE ItemID=@id;",
                connection,
                transaction);
            itemCommand.Parameters.Add("@id", SqlDbType.Int).Value = item.ItemId;
            await using var reader = await itemCommand.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new InvalidOperationException("One or more selected menu items no longer exist.");
            }

            var available = reader.GetBoolean(1);
            if (!available && !historicalPrices.ContainsKey(item.ItemId))
            {
                throw new InvalidOperationException("One or more selected menu items are unavailable.");
            }

            prices.Add(item.ItemId, historicalPrices.TryGetValue(item.ItemId, out var savedPrice) ? savedPrice : reader.GetDecimal(0));
        }

        var total = draft.Items.Sum(item => prices[item.ItemId] * item.Quantity);
        if (total > 99_999_999.99m)
        {
            throw new InvalidOperationException("The order total exceeds the supported database range.");
        }

        await using (var deleteLines = new SqlCommand(
            "DELETE FROM dbo.OrderDetails WHERE OrderID=@orderId;",
            connection,
            transaction))
        {
            deleteLines.Parameters.Add("@orderId", SqlDbType.Int).Value = orderId;
            await deleteLines.ExecuteNonQueryAsync(cancellationToken);
        }

        foreach (var item in draft.Items)
        {
            await using var insertLine = new SqlCommand(
                """
                INSERT INTO dbo.OrderDetails (OrderID, ItemID, Quantity, UnitPrice)
                VALUES (@orderId, @itemId, @quantity, @price);
                """,
                connection,
                transaction);
            insertLine.Parameters.Add("@orderId", SqlDbType.Int).Value = orderId;
            insertLine.Parameters.Add("@itemId", SqlDbType.Int).Value = item.ItemId;
            insertLine.Parameters.Add("@quantity", SqlDbType.Int).Value = item.Quantity;
            var price = insertLine.Parameters.Add("@price", SqlDbType.Decimal);
            price.Precision = 10;
            price.Scale = 2;
            price.Value = prices[item.ItemId];
            await insertLine.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var updateOrder = new SqlCommand(
            """
            UPDATE dbo.Orders
            SET CustomerID=@customerId, TableID=@tableId, OrderType=@orderType, Total=@total
            WHERE OrderID=@orderId AND Status=N'Pending';
            """,
            connection,
            transaction))
        {
            updateOrder.Parameters.Add("@customerId", SqlDbType.Int).Value =
                draft.CustomerId.HasValue ? draft.CustomerId.Value : DBNull.Value;
            updateOrder.Parameters.Add("@tableId", SqlDbType.Int).Value =
                draft.TableId.HasValue ? draft.TableId.Value : DBNull.Value;
            updateOrder.Parameters.Add("@orderType", SqlDbType.NVarChar, 20).Value = draft.OrderType;
            var totalParameter = updateOrder.Parameters.Add("@total", SqlDbType.Decimal);
            totalParameter.Precision = 10;
            totalParameter.Scale = 2;
            totalParameter.Value = total;
            updateOrder.Parameters.Add("@orderId", SqlDbType.Int).Value = orderId;
            if (await updateOrder.ExecuteNonQueryAsync(cancellationToken) != 1)
            {
                throw new InvalidOperationException("The order status changed before the update completed.");
            }
        }

        if (draft.TableId.HasValue && draft.TableId != oldTableId)
        {
            await using var occupyTable = new SqlCommand(
                "UPDATE dbo.Tables SET Status=N'Occupied' WHERE TableID=@id AND Status=N'Available';",
                connection,
                transaction);
            occupyTable.Parameters.Add("@id", SqlDbType.Int).Value = draft.TableId.Value;
            if (await occupyTable.ExecuteNonQueryAsync(cancellationToken) != 1)
            {
                throw new InvalidOperationException("The selected table is no longer available.");
            }
        }

        if (oldTableId.HasValue && draft.TableId != oldTableId)
        {
            await using var releaseTable = new SqlCommand(
                """
                UPDATE dbo.Tables SET Status=N'Available'
                WHERE TableID=@id AND NOT EXISTS
                  (SELECT 1 FROM dbo.Orders WHERE TableID=@id AND Status NOT IN (N'Completed', N'Cancelled'));
                """,
                connection,
                transaction);
            releaseTable.Parameters.Add("@id", SqlDbType.Int).Value = oldTableId.Value;
            await releaseTable.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task TransitionPendingOrderAsync(
        int orderId,
        string targetStatus,
        CancellationToken cancellationToken)
    {
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        int? tableId;
        await using (var readCommand = new SqlCommand(
            "SELECT TableID, Status FROM dbo.Orders WITH (UPDLOCK, HOLDLOCK) WHERE OrderID=@id;",
            connection,
            transaction))
        {
            readCommand.Parameters.Add("@id", SqlDbType.Int).Value = orderId;
            await using var reader = await readCommand.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new InvalidOperationException("The selected order no longer exists.");
            }

            tableId = reader.IsDBNull(0) ? null : reader.GetInt32(0);
            if (!reader.GetString(1).Equals("Pending", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Only a pending order can be completed or cancelled.");
            }
        }

        await using (var updateCommand = new SqlCommand(
            "UPDATE dbo.Orders SET Status=@status WHERE OrderID=@id AND Status=N'Pending';",
            connection,
            transaction))
        {
            updateCommand.Parameters.Add("@status", SqlDbType.NVarChar, 20).Value = targetStatus;
            updateCommand.Parameters.Add("@id", SqlDbType.Int).Value = orderId;
            if (await updateCommand.ExecuteNonQueryAsync(cancellationToken) != 1)
            {
                throw new InvalidOperationException("The order status changed before the operation completed.");
            }
        }

        if (tableId.HasValue)
        {
            await using var releaseCommand = new SqlCommand(
                """
                UPDATE dbo.Tables SET Status=N'Available'
                WHERE TableID=@tableId AND NOT EXISTS
                  (SELECT 1 FROM dbo.Orders WHERE TableID=@tableId AND Status NOT IN (N'Completed', N'Cancelled'));
                """,
                connection,
                transaction);
            releaseCommand.Parameters.Add("@tableId", SqlDbType.Int).Value = tableId.Value;
            await releaseCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task EnsureCustomerExistsAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        int customerId,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(
            "SELECT COUNT(*) FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK) WHERE CustomerID=@id;",
            connection,
            transaction);
        command.Parameters.Add("@id", SqlDbType.Int).Value = customerId;
        if (Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) != 1)
        {
            throw new InvalidOperationException("The selected customer no longer exists.");
        }
    }

    private static async Task EnsureTableAvailableAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        int tableId,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(
            "SELECT Status FROM dbo.Tables WITH (UPDLOCK, HOLDLOCK) WHERE TableID=@id;",
            connection,
            transaction);
        command.Parameters.Add("@id", SqlDbType.Int).Value = tableId;
        var status = await command.ExecuteScalarAsync(cancellationToken) as string;
        if (!string.Equals(status, "Available", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The selected table is unavailable.");
        }
    }

    private static void ValidateDraft(OrderDraft draft)
    {
        if (draft.OrderType is not ("Dine-In" or "Takeaway"))
        {
            throw new ArgumentException("Order type must be Dine-In or Takeaway.");
        }

        if (draft.OrderType == "Dine-In" && !draft.TableId.HasValue)
        {
            throw new ArgumentException("A table is required for a Dine-In order.");
        }

        if (draft.OrderType == "Takeaway" && draft.TableId.HasValue)
        {
            throw new ArgumentException("Takeaway orders cannot be assigned a table.");
        }

        if (draft.Items.Count == 0 ||
            draft.Items.Any(item => item.ItemId <= 0 || item.Quantity <= 0) ||
            draft.Items.Select(item => item.ItemId).Distinct().Count() != draft.Items.Count)
        {
            throw new ArgumentException("An order needs unique menu items with positive quantities.");
        }
    }
}

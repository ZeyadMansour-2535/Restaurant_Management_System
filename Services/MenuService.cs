using Microsoft.Data.SqlClient;
using RestaurantManagementSystem.Data;
using RestaurantManagementSystem.Models;
using MenuItem = RestaurantManagementSystem.Models.MenuItem;

namespace RestaurantManagementSystem.Services;

public sealed class MenuService
{
    public async Task<IReadOnlyList<MenuItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = new List<MenuItem>();
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            "SELECT ItemID, ItemName, Category, Price, IsAvailable FROM dbo.MenuItems ORDER BY Category, ItemName;",
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(new MenuItem(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetDecimal(3),
                reader.GetBoolean(4)));
        }

        return items;
    }

    public async Task<IReadOnlyList<string>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var categories = new List<string>();
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            "SELECT DISTINCT Category FROM dbo.MenuItems ORDER BY Category;",
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            categories.Add(reader.GetString(0));
        }

        return categories;
    }

    public async Task<int> CreateAsync(
        string name,
        string category,
        decimal price,
        bool isAvailable,
        CancellationToken cancellationToken = default)
    {
        Validate(name, category, price);
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            """
            INSERT INTO dbo.MenuItems (ItemName, Category, Price, IsAvailable)
            OUTPUT INSERTED.ItemID
            VALUES (@name, @category, @price, @available);
            """,
            connection);
        AddFields(command, name, category, price, isAvailable);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task UpdateAsync(
        int itemId,
        string name,
        string category,
        decimal price,
        bool isAvailable,
        CancellationToken cancellationToken = default)
    {
        Validate(name, category, price);
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            "UPDATE dbo.MenuItems SET ItemName=@name, Category=@category, Price=@price, IsAvailable=@available WHERE ItemID=@id;",
            connection);
        AddFields(command, name, category, price, isAvailable);
        command.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = itemId;
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException("The selected menu item no longer exists.");
        }
    }

    public async Task<bool> DeleteAsync(int itemId, CancellationToken cancellationToken = default)
    {
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await using (var referenceCheck = new SqlCommand(
            "SELECT COUNT_BIG(*) FROM dbo.OrderDetails WHERE ItemID=@id;",
            connection,
            transaction))
        {
            referenceCheck.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = itemId;
            if (Convert.ToInt64(await referenceCheck.ExecuteScalarAsync(cancellationToken)) != 0)
            {
                await using var disable = new SqlCommand(
                    "UPDATE dbo.MenuItems SET IsAvailable=0 WHERE ItemID=@id;",
                    connection,
                    transaction);
                disable.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = itemId;
                if (await disable.ExecuteNonQueryAsync(cancellationToken) != 1)
                {
                    throw new InvalidOperationException("The selected menu item no longer exists.");
                }

                await transaction.CommitAsync(cancellationToken);
                return false;
            }
        }

        await using var command = new SqlCommand("DELETE FROM dbo.MenuItems WHERE ItemID=@id;", connection, transaction);
        command.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = itemId;
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException("The selected menu item no longer exists.");
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static void Validate(string name, string category, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
        {
            throw new ArgumentException("Item name is required and must be at most 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(category) || category.Trim().Length > 50)
        {
            throw new ArgumentException("Category is required and must be at most 50 characters.");
        }

        if (price <= 0 || price > 99_999_999.99m)
        {
            throw new ArgumentOutOfRangeException(nameof(price), "Price must be greater than zero and fit the database column.");
        }
    }

    private static void AddFields(SqlCommand command, string name, string category, decimal price, bool isAvailable)
    {
        command.Parameters.Add("@name", System.Data.SqlDbType.NVarChar, 100).Value = name.Trim();
        command.Parameters.Add("@category", System.Data.SqlDbType.NVarChar, 50).Value = category.Trim();
        command.Parameters.Add("@price", System.Data.SqlDbType.Decimal).Value = price;
        command.Parameters["@price"].Precision = 10;
        command.Parameters["@price"].Scale = 2;
        command.Parameters.Add("@available", System.Data.SqlDbType.Bit).Value = isAvailable;
    }
}

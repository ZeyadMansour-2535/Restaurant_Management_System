using Microsoft.Data.SqlClient;
using RestaurantManagementSystem.Data;
using RestaurantManagementSystem.Models;

namespace RestaurantManagementSystem.Services;

public sealed class DashboardService
{
    public async Task<DashboardStats> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            """
            SELECT
                (SELECT COUNT(*) FROM dbo.Orders
                 WHERE OrderDate >= CONVERT(date, GETDATE())
                   AND OrderDate < DATEADD(day, 1, CONVERT(date, GETDATE()))),
                (SELECT COALESCE(SUM(Total), 0) FROM dbo.Orders
                 WHERE OrderDate >= CONVERT(date, GETDATE())
                   AND OrderDate < DATEADD(day, 1, CONVERT(date, GETDATE()))
                   AND Status <> N'Cancelled'),
                (SELECT COUNT(*) FROM dbo.Orders WHERE Status=N'Pending'),
                (SELECT COUNT(*) FROM dbo.Orders
                 WHERE OrderDate >= CONVERT(date, GETDATE())
                   AND OrderDate < DATEADD(day, 1, CONVERT(date, GETDATE()))
                   AND Status=N'Completed'),
                (SELECT COUNT(*) FROM dbo.Tables WHERE Status=N'Available'),
                (SELECT COUNT(*) FROM dbo.Tables WHERE Status=N'Occupied');
            """,
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("Dashboard statistics could not be loaded.");
        }

        return new DashboardStats(
            reader.GetInt32(0),
            reader.GetDecimal(1),
            reader.GetInt32(2),
            reader.GetInt32(3),
            reader.GetInt32(4),
            reader.GetInt32(5));
    }

    public Task<IReadOnlyList<OrderListItem>> GetRecentOrdersAsync(
        CancellationToken cancellationToken = default)
    {
        return GetRecentOrdersCoreAsync(cancellationToken);
    }

    private static async Task<IReadOnlyList<OrderListItem>> GetRecentOrdersCoreAsync(
        CancellationToken cancellationToken)
    {
        var orders = new List<OrderListItem>();
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            """
            SELECT TOP (8) o.OrderID, c.CustomerName, t.TableNumber,
                   o.OrderType, o.OrderDate, o.Status, o.Total, o.CustomerID, o.TableID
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
}

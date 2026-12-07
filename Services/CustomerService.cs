using Microsoft.Data.SqlClient;
using RestaurantManagementSystem.Data;
using RestaurantManagementSystem.Helpers;
using RestaurantManagementSystem.Models;

namespace RestaurantManagementSystem.Services;

public sealed class CustomerService
{
    public async Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var customers = new List<Customer>();
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            "SELECT CustomerID, CustomerName, Phone FROM dbo.Customers ORDER BY CustomerName;",
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            customers.Add(new Customer(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2)));
        }

        return customers;
    }

    public async Task<int> CreateAsync(
        string name,
        string? phone,
        CancellationToken cancellationToken = default)
    {
        Validate(name, phone);
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            "INSERT INTO dbo.Customers (CustomerName, Phone) OUTPUT INSERTED.CustomerID VALUES (@name, @phone);",
            connection);
        AddFields(command, name, phone);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task UpdateAsync(
        int customerId,
        string name,
        string? phone,
        CancellationToken cancellationToken = default)
    {
        Validate(name, phone);
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            "UPDATE dbo.Customers SET CustomerName=@name, Phone=@phone WHERE CustomerID=@id;",
            connection);
        AddFields(command, name, phone);
        command.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = customerId;
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException("The selected customer no longer exists.");
        }
    }

    public async Task DeleteAsync(int customerId, CancellationToken cancellationToken = default)
    {
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            """
            DELETE FROM dbo.Customers
            WHERE CustomerID=@id AND NOT EXISTS
              (SELECT 1 FROM dbo.Orders WHERE CustomerID=@id);
            """,
            connection);
        command.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = customerId;
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException("A customer referenced by order history cannot be deleted.");
        }
    }

    public async Task<IReadOnlyList<OrderListItem>> GetOrderHistoryAsync(
        int customerId,
        CancellationToken cancellationToken = default)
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
            WHERE o.CustomerID=@id ORDER BY o.OrderDate DESC;
            """,
            connection);
        command.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = customerId;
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

    private static void Validate(string name, string? phone)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
        {
            throw new ArgumentException("Customer name is required and must be at most 100 characters.");
        }

        if (phone is { Length: > 20 } || !ValidationHelper.IsValidPhone(phone))
        {
            throw new ArgumentException("Enter a valid phone number (7-20 digits, with optional +, spaces, parentheses, or hyphens).");
        }
    }

    private static void AddFields(SqlCommand command, string name, string? phone)
    {
        command.Parameters.Add("@name", System.Data.SqlDbType.NVarChar, 100).Value = name.Trim();
        command.Parameters.Add("@phone", System.Data.SqlDbType.NVarChar, 20).Value =
            string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone.Trim();
    }
}

using Microsoft.Data.SqlClient;
using RestaurantManagementSystem.Data;
using RestaurantManagementSystem.Models;

namespace RestaurantManagementSystem.Services;

public sealed class TableService
{
    public async Task<IReadOnlyList<RestaurantTable>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var tables = new List<RestaurantTable>();
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            "SELECT TableID, TableNumber, Status FROM dbo.Tables ORDER BY TableNumber;",
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            tables.Add(new RestaurantTable(reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2)));
        }

        return tables;
    }

    public async Task<IReadOnlyList<RestaurantTable>> GetAvailableAsync(CancellationToken cancellationToken = default)
    {
        var tables = await GetAllAsync(cancellationToken);
        return tables.Where(table => table.Status.Equals("Available", StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    public async Task CreateAsync(int tableNumber, CancellationToken cancellationToken = default)
    {
        ValidateTableNumber(tableNumber);
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            "INSERT INTO dbo.Tables (TableNumber, Status) VALUES (@number, N'Available');",
            connection);
        command.Parameters.Add("@number", System.Data.SqlDbType.Int).Value = tableNumber;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpdateAsync(int tableId, int tableNumber, CancellationToken cancellationToken = default)
    {
        ValidateTableNumber(tableNumber);
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            "UPDATE dbo.Tables SET TableNumber=@number WHERE TableID=@id AND Status=N'Available';",
            connection);
        command.Parameters.Add("@number", System.Data.SqlDbType.Int).Value = tableNumber;
        command.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = tableId;
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException("Only an existing available table can be renumbered.");
        }
    }

    public async Task DeleteAsync(int tableId, CancellationToken cancellationToken = default)
    {
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            """
            DELETE FROM dbo.Tables
            WHERE TableID=@id AND Status=N'Available'
              AND NOT EXISTS (SELECT 1 FROM dbo.Orders WHERE TableID=@id);
            """,
            connection);
        command.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = tableId;
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException("A table with order history or an active order cannot be deleted.");
        }
    }

    private static void ValidateTableNumber(int number)
    {
        if (number <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(number), "Table number must be positive.");
        }
    }
}

using Microsoft.Data.SqlClient;

namespace RestaurantManagementSystem.Data;

public static class DbConnectionFactory
{
    private const string ConnectionString =
        @"Server=ZEYAD;Database=Restaurant_DB;Integrated Security=True;TrustServerCertificate=True;";

    public static SqlConnection CreateConnection() => new(ConnectionString);

    public static async Task TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
    }
}

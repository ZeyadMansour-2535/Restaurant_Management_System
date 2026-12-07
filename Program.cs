using System.Diagnostics;
using Microsoft.Data.SqlClient;
using RestaurantManagementSystem.Data;
using RestaurantManagementSystem.Helpers;

namespace RestaurantManagementSystem;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 1 && args[0].Equals("--verify-database", StringComparison.OrdinalIgnoreCase))
        {
            return VerifyDatabaseAsync().GetAwaiter().GetResult();
        }
        Application.Run(new Forms.LoginForm());
        return 0;
    }

    private static async Task<int> VerifyDatabaseAsync()
    {
        try
        {
            var sampleHash = PasswordHelper.HashPassword("restaurant-smoke-test-password");
            if (!PasswordHelper.VerifyPassword("restaurant-smoke-test-password", sampleHash) ||
                PasswordHelper.VerifyPassword("incorrect-password", sampleHash))
            {
                Console.Error.WriteLine("Password hashing verification failed.");
                return 2;
            }

            await DbConnectionFactory.TestConnectionAsync();
            await using var connection = DbConnectionFactory.CreateConnection();
            await connection.OpenAsync();
            await using var command = new SqlCommand(
                """
                SELECT
                    (SELECT COUNT_BIG(*) FROM dbo.MenuItems),
                    (SELECT COUNT_BIG(*) FROM dbo.Tables);
                """,
                connection);
            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                Console.Error.WriteLine("Database verification returned no results.");
                return 3;
            }

            Console.WriteLine($"Database connection verified. Menu items: {reader.GetInt64(0)}; tables: {reader.GetInt64(1)}.");
            return 0;
        }
        catch (Exception exception)
        {
            Trace.TraceError("Database verification failed: {0}", exception);
            Console.Error.WriteLine(exception);
            return 1;
        }
    }
}

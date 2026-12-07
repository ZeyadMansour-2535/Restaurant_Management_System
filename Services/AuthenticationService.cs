using Microsoft.Data.SqlClient;
using RestaurantManagementSystem.Data;
using RestaurantManagementSystem.Helpers;
using RestaurantManagementSystem.Models;

namespace RestaurantManagementSystem.Services;

public sealed class AuthenticationService
{
    public async Task<bool> RequiresInitialAdminSetupAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("SELECT COUNT_BIG(*) FROM dbo.Users;", connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken)) == 0;
    }

    public async Task CreateFirstAdminAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        username = username.Trim();
        if (username.Length is < 3 or > 50 || password.Length < 12)
        {
            throw new ArgumentException("Username must be 3-50 characters and the first-admin password at least 12 characters.");
        }

        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);
        await using (var check = new SqlCommand(
            "SELECT COUNT_BIG(*) FROM dbo.Users WITH (TABLOCKX, HOLDLOCK);",
            connection,
            transaction))
        {
            if (Convert.ToInt64(await check.ExecuteScalarAsync(cancellationToken)) != 0)
            {
                throw new InvalidOperationException("Initial administrator setup is only available when no users exist.");
            }
        }

        await using var insert = new SqlCommand(
            "INSERT INTO dbo.Users (Username, PasswordHash, Role) VALUES (@username, @hash, N'Admin');",
            connection,
            transaction);
        insert.Parameters.Add("@username", System.Data.SqlDbType.NVarChar, 50).Value = username;
        insert.Parameters.Add("@hash", System.Data.SqlDbType.NVarChar, 255).Value = PasswordHelper.HashPassword(password);
        await insert.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<User?> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            "SELECT UserID, Username, PasswordHash, Role FROM dbo.Users WHERE Username = @username;",
            connection);
        command.Parameters.Add("@username", System.Data.SqlDbType.NVarChar, 50).Value = username.Trim();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var storedHash = reader.GetString(2);
        var role = reader.GetString(3);
        if (!PasswordHelper.VerifyPassword(password, storedHash) ||
            !(role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
              role.Equals("Cashier", StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        return new User(reader.GetInt32(0), reader.GetString(1), role);
    }
}

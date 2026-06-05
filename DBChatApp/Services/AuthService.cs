using DBChatApp.Models;
using Microsoft.Data.SqlClient;

namespace DBChatApp.Services;

public sealed class AuthService
{
    private readonly SqlConnectionFactory _connectionFactory = new();

    public User? Login(string email, string password)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT TOP (1)
    Id,
    FullName,
    Email,
    PasswordHash,
    Role,
    Status,
    IsBlocked
FROM dbo.Users
WHERE Email = @Email;";
        command.Parameters.AddWithValue("@Email", email);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        var storedHash = reader.GetString(3);
        if (!PasswordHasher.Verify(password, storedHash))
        {
            return null;
        }

        if (!reader.IsDBNull(6) && reader.GetBoolean(6))
        {
            throw new InvalidOperationException("This account is blocked by admin.");
        }

        return new User
        {
            Id = reader.GetGuid(0).ToString(),
            Name = reader.GetString(1),
            Email = reader.GetString(2),
            Role = reader.GetString(4),
            Status = reader.GetString(5)
        };
    }

    public void SetPresence(string userId, bool isOnline)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE dbo.Users
SET Status = @Status
WHERE Id = @Id;";
        command.Parameters.AddWithValue("@Id", Guid.Parse(userId));
        command.Parameters.AddWithValue("@Status", isOnline ? "Online" : "Offline");
        command.ExecuteNonQuery();
    }
}

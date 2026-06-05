using DBChatApp.Models;
using Microsoft.Data.SqlClient;

namespace DBChatApp.Services;

public sealed class AdminService
{
    private readonly SqlConnectionFactory _connectionFactory = new();

    public IReadOnlyList<AdminUserItem> GetUsers(string? searchText)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT Id, FullName, Email, Role, IsBlocked
FROM dbo.Users
WHERE (@Search = '' OR FullName LIKE '%' + @Search + '%' OR Email LIKE '%' + @Search + '%')
ORDER BY FullName;";
        command.Parameters.AddWithValue("@Search", searchText?.Trim() ?? string.Empty);

        var users = new List<AdminUserItem>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            users.Add(new AdminUserItem
            {
                Id = reader.GetGuid(0).ToString(),
                Name = reader.GetString(1),
                Email = reader.GetString(2),
                Role = reader.GetString(3),
                IsBlocked = reader.GetBoolean(4)
            });
        }

        return users;
    }

    public (int Total, int Active, int Blocked) GetDashboardCounts()
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT
    COUNT(1) AS TotalUsers,
    SUM(CASE WHEN IsBlocked = 0 THEN 1 ELSE 0 END) AS ActiveUsers,
    SUM(CASE WHEN IsBlocked = 1 THEN 1 ELSE 0 END) AS BlockedUsers
FROM dbo.Users;";

        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return (0, 0, 0);
        }

        return (
            reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
            reader.IsDBNull(1) ? 0 : reader.GetInt32(1),
            reader.IsDBNull(2) ? 0 : reader.GetInt32(2));
    }

    public void CreateUser(string name, string email, string role, string password = "1234")
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO dbo.Users (Id, FullName, Email, PasswordHash, Role, Status, IsBlocked)
VALUES (@Id, @FullName, @Email, @PasswordHash, @Role, @Status, @IsBlocked);";
        command.Parameters.AddWithValue("@Id", Guid.NewGuid());
        command.Parameters.AddWithValue("@FullName", name);
        command.Parameters.AddWithValue("@Email", email);
        command.Parameters.AddWithValue("@PasswordHash", PasswordHasher.Hash(password));
        command.Parameters.AddWithValue("@Role", role);
        command.Parameters.AddWithValue("@Status", "Active");
        command.Parameters.AddWithValue("@IsBlocked", false);
        command.ExecuteNonQuery();
    }

    public void UpdateUser(string id, string name, string email, string role, string? newPassword)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE dbo.Users
SET FullName = @FullName,
    Email = @Email,
    Role = @Role,
    PasswordHash = CASE WHEN @PasswordHash = '' THEN PasswordHash ELSE @PasswordHash END
WHERE Id = @Id;";
        command.Parameters.AddWithValue("@Id", Guid.Parse(id));
        command.Parameters.AddWithValue("@FullName", name);
        command.Parameters.AddWithValue("@Email", email);
        command.Parameters.AddWithValue("@Role", role);
        command.Parameters.AddWithValue("@PasswordHash", string.IsNullOrWhiteSpace(newPassword) ? string.Empty : PasswordHasher.Hash(newPassword.Trim()));
        command.ExecuteNonQuery();
    }

    public void DeleteUser(string id)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM dbo.Users WHERE Id = @Id;";
        command.Parameters.AddWithValue("@Id", Guid.Parse(id));
        command.ExecuteNonQuery();
    }

    public void SetBlocked(string id, bool isBlocked)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE dbo.Users
SET IsBlocked = @IsBlocked,
    Status = CASE WHEN @IsBlocked = 1 THEN 'Blocked' ELSE 'Active' END
WHERE Id = @Id;";
        command.Parameters.AddWithValue("@Id", Guid.Parse(id));
        command.Parameters.AddWithValue("@IsBlocked", isBlocked);
        command.ExecuteNonQuery();
    }
}

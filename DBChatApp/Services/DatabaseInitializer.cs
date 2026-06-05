using Microsoft.Data.SqlClient;

namespace DBChatApp.Services;

public sealed class DatabaseInitializer
{
    private readonly SqlConnectionFactory _connectionFactory = new();

    public void EnsureCreated()
    {
        EnsureDatabaseExists();
        EnsureSchemaExists();
        SeedCoreUsers();
    }

    private void EnsureDatabaseExists()
    {
        using var connection = _connectionFactory.CreateMasterConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = $"IF DB_ID(N'{DatabaseSettings.DatabaseName}') IS NULL CREATE DATABASE [{DatabaseSettings.DatabaseName}]";
        command.ExecuteNonQuery();
    }

    private void EnsureSchemaExists()
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        var sql = @"
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        FullName NVARCHAR(120) NOT NULL,
        Email NVARCHAR(256) NOT NULL UNIQUE,
        PasswordHash NVARCHAR(128) NOT NULL,
        Role NVARCHAR(20) NOT NULL,
        Status NVARCHAR(50) NOT NULL,
        IsBlocked BIT NOT NULL CONSTRAINT DF_Users_IsBlocked DEFAULT(0)
    );
END;

IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL AND COL_LENGTH('dbo.Users', 'Role') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD Role NVARCHAR(20) NOT NULL CONSTRAINT DF_Users_Role DEFAULT('User');
END;

IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL AND COL_LENGTH('dbo.Users', 'IsBlocked') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD IsBlocked BIT NOT NULL CONSTRAINT DF_Users_IsBlocked DEFAULT(0);
END;

IF OBJECT_ID(N'dbo.ChatThreads', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChatThreads (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        UserId UNIQUEIDENTIFIER NOT NULL,
        DisplayName NVARCHAR(120) NOT NULL,
        Email NVARCHAR(256) NOT NULL,
        Status NVARCHAR(50) NOT NULL,
        LastMessage NVARCHAR(300) NOT NULL,
        CONSTRAINT FK_ChatThreads_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
    );
END;

IF OBJECT_ID(N'dbo.Contacts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Contacts (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        UserId UNIQUEIDENTIFIER NOT NULL,
        ContactUserId UNIQUEIDENTIFIER NULL,
        Name NVARCHAR(120) NOT NULL,
        Email NVARCHAR(256) NOT NULL,
        CONSTRAINT FK_Contacts_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE,
        CONSTRAINT FK_Contacts_ContactUser FOREIGN KEY (ContactUserId) REFERENCES dbo.Users(Id)
    );
END;

IF OBJECT_ID(N'dbo.Contacts', N'U') IS NOT NULL AND COL_LENGTH('dbo.Contacts', 'ContactUserId') IS NULL
BEGIN
    ALTER TABLE dbo.Contacts ADD ContactUserId UNIQUEIDENTIFIER NULL;
END;

IF OBJECT_ID(N'dbo.Contacts', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Contacts_ContactUser')
BEGIN
    ALTER TABLE dbo.Contacts
    ADD CONSTRAINT FK_Contacts_ContactUser FOREIGN KEY (ContactUserId) REFERENCES dbo.Users(Id);
END;

IF OBJECT_ID(N'dbo.Groups', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Groups (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        UserId UNIQUEIDENTIFIER NOT NULL,
        Name NVARCHAR(120) NOT NULL,
        MemberCount INT NOT NULL,
        LastMessage NVARCHAR(300) NOT NULL,
        CONSTRAINT FK_Groups_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
    );
END;

IF OBJECT_ID(N'dbo.GroupMembers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GroupMembers (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        GroupId UNIQUEIDENTIFIER NOT NULL,
        UserId UNIQUEIDENTIFIER NOT NULL,
        FullName NVARCHAR(120) NOT NULL,
        Email NVARCHAR(256) NOT NULL,
        JoinedAt DATETIME2 NOT NULL CONSTRAINT DF_GroupMembers_JoinedAt DEFAULT(SYSUTCDATETIME()),
        CONSTRAINT FK_GroupMembers_Groups FOREIGN KEY (GroupId) REFERENCES dbo.Groups(Id) ON DELETE CASCADE,
        CONSTRAINT FK_GroupMembers_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id),
        CONSTRAINT UQ_GroupMembers_GroupUser UNIQUE (GroupId, UserId)
    );
END;

IF OBJECT_ID(N'dbo.ChatMessages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChatMessages (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        ThreadId UNIQUEIDENTIFIER NOT NULL,
        SenderName NVARCHAR(120) NOT NULL,
        Content NVARCHAR(MAX) NOT NULL,
        IsOutgoing BIT NOT NULL,
        SentAt DATETIME2 NOT NULL,
        CONSTRAINT FK_ChatMessages_ChatThreads FOREIGN KEY (ThreadId) REFERENCES dbo.ChatThreads(Id) ON DELETE CASCADE
    );
END;

IF OBJECT_ID(N'dbo.GroupMessages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GroupMessages (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        GroupId UNIQUEIDENTIFIER NOT NULL,
        SenderUserId UNIQUEIDENTIFIER NULL,
        SenderName NVARCHAR(120) NOT NULL,
        Content NVARCHAR(MAX) NOT NULL,
        IsOutgoing BIT NOT NULL,
        SentAt DATETIME2 NOT NULL,
        CONSTRAINT FK_GroupMessages_Groups FOREIGN KEY (GroupId) REFERENCES dbo.Groups(Id) ON DELETE CASCADE
    );
END;

IF OBJECT_ID(N'dbo.GroupMessages', N'U') IS NOT NULL AND COL_LENGTH('dbo.GroupMessages', 'SenderUserId') IS NULL
BEGIN
    ALTER TABLE dbo.GroupMessages ADD SenderUserId UNIQUEIDENTIFIER NULL;
END;

-- Backfill membership for legacy groups: ensure the original creator is recorded as a member
IF OBJECT_ID(N'dbo.GroupMembers', N'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.GroupMembers (Id, GroupId, UserId, FullName, Email)
    SELECT NEWID(), g.Id, g.UserId, u.FullName, u.Email
    FROM dbo.Groups g
    INNER JOIN dbo.Users u ON u.Id = g.UserId
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.GroupMembers m WHERE m.GroupId = g.Id AND m.UserId = g.UserId
    );

    -- Recompute MemberCount to match the actual membership table
    UPDATE g
    SET MemberCount = mc.Cnt
    FROM dbo.Groups g
    INNER JOIN (
        SELECT GroupId, COUNT(1) AS Cnt
        FROM dbo.GroupMembers
        GROUP BY GroupId
    ) mc ON mc.GroupId = g.Id
    WHERE g.MemberCount <> mc.Cnt;
END;";

        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private void SeedCoreUsers()
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        UpsertUser(
            connection,
            transaction,
            Guid.Parse("A2E5F6A0-0E3C-4B7A-90D9-8F67E14C9A10"),
            "Admin User",
            "admin@chatapp.local",
            "admin123",
            "Admin",
            false);

        UpsertUser(
            connection,
            transaction,
            Guid.Parse("7D0A13E8-1DBD-4C5B-9A19-55B4B457B98E"),
            "Student User",
            "student@chatapp.local",
            "1234",
            "User",
            false);

        transaction.Commit();
    }

    private static void UpsertUser(SqlConnection connection, SqlTransaction transaction, Guid id, string fullName, string email, string plainPassword, string role, bool isBlocked)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.Users WHERE Email = @Email)
BEGIN
    UPDATE dbo.Users
    SET FullName = @FullName,
        PasswordHash = @PasswordHash,
        Role = @Role,
        Status = CASE WHEN @IsBlocked = 1 THEN 'Blocked' ELSE 'Active' END,
        IsBlocked = @IsBlocked
    WHERE Email = @Email;
END
ELSE
BEGIN
    INSERT INTO dbo.Users (Id, FullName, Email, PasswordHash, Role, Status, IsBlocked)
    VALUES (@Id, @FullName, @Email, @PasswordHash, @Role, CASE WHEN @IsBlocked = 1 THEN 'Blocked' ELSE 'Active' END, @IsBlocked);
END;";

        command.Parameters.AddWithValue("@Id", id);
        command.Parameters.AddWithValue("@FullName", fullName);
        command.Parameters.AddWithValue("@Email", email);
        command.Parameters.AddWithValue("@PasswordHash", PasswordHasher.Hash(plainPassword));
        command.Parameters.AddWithValue("@Role", role);
        command.Parameters.AddWithValue("@IsBlocked", isBlocked);
        command.ExecuteNonQuery();
    }

    private void CleanupLegacyDemoData()
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
DELETE m
FROM dbo.ChatMessages m
INNER JOIN dbo.ChatThreads t ON m.ThreadId = t.Id
WHERE t.DisplayName IN ('User 1', 'User 2', 'User 3', 'User 4')
  AND t.LastMessage = 'Last message...';

DELETE gm
FROM dbo.GroupMessages gm
INNER JOIN dbo.Groups g ON gm.GroupId = g.Id
WHERE g.Name IN ('Study Group', 'Office Team', 'Friends')
  AND g.LastMessage = 'Group message...';

DELETE FROM dbo.ChatThreads
WHERE DisplayName IN ('User 1', 'User 2', 'User 3', 'User 4')
  AND LastMessage = 'Last message...';

DELETE FROM dbo.Groups
WHERE Name IN ('Study Group', 'Office Team', 'Friends')
  AND LastMessage = 'Group message...';

DELETE FROM dbo.Contacts
WHERE Email IN ('ali@email.com', 'sara@email.com');";
        command.ExecuteNonQuery();
    }

    private static void ExecuteIfNotExists(SqlConnection connection, SqlTransaction transaction, string tableName, string columnName, object value, string insertSql, Dictionary<string, object> parameters)
    {
        using var existsCommand = connection.CreateCommand();
        existsCommand.Transaction = transaction;
        existsCommand.CommandText = $"SELECT COUNT(1) FROM dbo.{tableName} WHERE {columnName} = @Value";
        existsCommand.Parameters.AddWithValue("@Value", value);
        var exists = Convert.ToInt32(existsCommand.ExecuteScalar()) > 0;
        if (exists)
        {
            return;
        }

        using var insertCommand = connection.CreateCommand();
        insertCommand.Transaction = transaction;
        insertCommand.CommandText = insertSql;
        foreach (var parameter in parameters)
        {
            insertCommand.Parameters.AddWithValue(parameter.Key, parameter.Value);
        }

        insertCommand.ExecuteNonQuery();
    }
}

namespace DBChatApp.Services;

public static class DatabaseSettings
{
    public const string ServerName = @"JAWAD-HUSSAIN\SQLEXPRESS";
    public const string DatabaseName = "ChatAppDb";

    public static string MasterConnectionString => $"Server={ServerName};Database=master;Integrated Security=True;TrustServerCertificate=True;";

    public static string ConnectionString => $"Server={ServerName};Database={DatabaseName};Integrated Security=True;TrustServerCertificate=True;";
}

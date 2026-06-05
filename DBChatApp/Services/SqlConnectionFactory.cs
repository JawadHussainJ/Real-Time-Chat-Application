using Microsoft.Data.SqlClient;

namespace DBChatApp.Services;

public sealed class SqlConnectionFactory
{
    public SqlConnection CreateMasterConnection() => new(DatabaseSettings.MasterConnectionString);

    public SqlConnection CreateAppConnection() => new(DatabaseSettings.ConnectionString);
}

using System.Data.Common;
using Lumen.Authorization;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace Lumen.Mcp.Tests.Database;

public sealed class SqlServerPermissionEnforcementTests : DatabasePermissionEnforcementTests
{
    private readonly MsSqlContainer _database = new MsSqlBuilder().Build();

    protected override DatabaseProvider Provider => DatabaseProvider.SqlServer;

    protected override string ConnectionString => _database.GetConnectionString();

    protected override Task StartDatabaseAsync() => _database.StartAsync();

    protected override Task StopDatabaseAsync() => _database.DisposeAsync().AsTask();

    protected override DbConnection CreateConnection() => new SqlConnection(ConnectionString);
}

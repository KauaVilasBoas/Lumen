using System.Data.Common;
using Lumen.Authorization;
using Lumen.Authorization.Migrations.PostgreSQL;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Lumen.Mcp.Tests.Database;

public sealed class PostgresPermissionEnforcementTests : DatabasePermissionEnforcementTests
{
    private const string Image = "postgres:16-alpine";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder(Image).Build();

    protected override DatabaseProvider Provider => DatabaseProvider.PostgreSQL;

    protected override string ConnectionString => _database.GetConnectionString();

    protected override Task StartDatabaseAsync() => _database.StartAsync();

    protected override Task StopDatabaseAsync() => _database.DisposeAsync().AsTask();

    protected override DbConnection CreateConnection() => new NpgsqlConnection(ConnectionString);

    protected override void AddProviderMigrations(IServiceCollection services)
        => services.AddLumenAuthorizationPostgresMigrations();
}

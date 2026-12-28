using System.Data.Common;
using FluentAssertions;
using Lumen.Authorization;
using Lumen.Authorization.Application.Profiles.Create;
using Lumen.Authorization.Application.Profiles.SetPermissions;
using Lumen.Authorization.Application.UserProfiles.Assign;
using Lumen.Mcp.Tests.Support;
using Lumen.Modularity;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;
using AspNetCoreAuthorization = Lumen.Authorization.AspNetCore.LumenAuthorizationAspNetCoreServiceCollectionExtensions;

namespace Lumen.Mcp.Tests.Database;

[Trait(DatabaseTestCategory.TraitName, DatabaseTestCategory.TraitValue)]
public abstract class DatabasePermissionEnforcementTests : IAsyncLifetime
{
    private const string CountPermissionsSql = """SELECT COUNT(*) FROM "Lumen"."Permission" """;
    private const string ProfileName = "Stock viewer";
    private const string InsertPermissionSql =
        """
        INSERT INTO "Lumen"."Permission" ("Id", "Code", "DisplayName", "GroupPermissionId", "IsDeleted", "DeletedAt")
        VALUES (@id, @code, @code, NULL, @isDeleted, NULL)
        """;

    private McpTestHost _host = null!;

    protected abstract DatabaseProvider Provider { get; }

    protected abstract string ConnectionString { get; }

    protected abstract Task StartDatabaseAsync();

    protected abstract Task StopDatabaseAsync();

    protected abstract DbConnection CreateConnection();

    protected virtual void AddProviderMigrations(IServiceCollection services)
    {
    }

    public async Task InitializeAsync()
    {
        await StartDatabaseAsync();

        _host = await McpTestHost.StartAsync(
            mcp => mcp.AddLumenMcp().WithTools<InventoryTools>(),
            services =>
            {
                AspNetCoreAuthorization.AddLumenAuthorization(
                    services, ConnectionString, options => options.Provider = Provider);
                AddProviderMigrations(services);
                services.AddEventBus(typeof(LumenAuthorizationOptions).Assembly);
            },
            inMemoryAuthorization: false);
    }

    public async Task DisposeAsync()
    {
        await _host.DisposeAsync();
        await StopDatabaseAsync();
    }

    [Fact]
    public async Task UserSeesAndCallsOnlyThePermittedTools_AndRuntimeGrantTakesEffect()
    {
        (await CountPermissionsAsync()).Should().Be(0, "Lumen.Mcp must not seed permissions");

        var viewId = await SeedPermissionAsync(SamplePermissions.InventoryView);
        var manageId = await SeedPermissionAsync(SamplePermissions.InventoryManage);
        var userId = Guid.NewGuid();
        var profileId = await CreateProfileAsync(userId, viewId);
        await using var client = await _host.ConnectAsync(TestCaller.User(userId));

        var toolsBeforeGrant = await client.ListToolNamesAsync();
        var allowedResult = await client.CallToolTextAsync(SampleNames.ListStock);
        var refusedCall = () => client.CallToolTextAsync(
            SampleNames.DeleteStock,
            new Dictionary<string, object?> { [SampleNames.SkuArgument] = "A1" });

        toolsBeforeGrant.Should().Contain(SampleNames.ListStock);
        toolsBeforeGrant.Should().NotContain(SampleNames.DeleteStock);
        allowedResult.Should().Be(SampleNames.ListStock);
        await refusedCall.Should().ThrowAsync<McpException>();
        _host.Executions.Executed.Should().NotContain(SampleNames.DeleteStock);

        await SendAsync(new SetProfilePermissionsCommand(profileId, [viewId, manageId]));

        var toolsAfterGrant = await client.ListToolNamesAsync();
        var grantedResult = await client.CallToolTextAsync(
            SampleNames.DeleteStock,
            new Dictionary<string, object?> { [SampleNames.SkuArgument] = "A1" });

        toolsAfterGrant.Should().Contain(SampleNames.DeleteStock);
        grantedResult.Should().Be("A1");
    }

    private async Task<Guid> CreateProfileAsync(Guid userId, Guid permissionId)
    {
        var profile = await SendAsync(new CreateProfileCommand(ProfileName, ProfileName));
        await SendAsync(new SetProfilePermissionsCommand(profile.Id, [permissionId]));
        await SendAsync(new AssignUserProfileCommand(userId, profile.Id));

        return profile.Id;
    }

    private async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request)
    {
        await using var scope = _host.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    private async Task SendAsync(IRequest request)
    {
        await using var scope = _host.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    private async Task<Guid> SeedPermissionAsync(string code)
    {
        var id = Guid.NewGuid();

        await using var connection = CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = InsertPermissionSql;
        AddParameter(command, "@id", id);
        AddParameter(command, "@code", code);
        AddParameter(command, "@isDeleted", false);
        await command.ExecuteNonQueryAsync();

        return id;
    }

    private async Task<long> CountPermissionsAsync()
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = CountPermissionsSql;

        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}

internal static class DatabaseTestCategory
{
    public const string TraitName = "Category";
    public const string TraitValue = "Database";
}

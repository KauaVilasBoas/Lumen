using FluentAssertions;
using Lumen.Mcp.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;

namespace Lumen.Mcp.Tests;

public sealed class ScopeRequirementTests
{
    private const string CustomScopeClaimType = "permissions_scope";
    private const string ShortScopeClaimType = "scp";
    private const string MappedScopeClaimType = "http://schemas.microsoft.com/identity/claims/scope";

    private static Task<McpTestHost> StartHostAsync(Action<LumenMcpOptions>? configure = null)
        => McpTestHost.StartAsync(mcp => mcp.AddLumenMcp(configure).WithTools<ScopedTools>());

    private static Guid GrantManage(McpTestHost host)
    {
        var userId = Guid.NewGuid();
        host.Permissions.Grant(userId, SamplePermissions.InventoryManage);
        return userId;
    }

    [Fact]
    public async Task PermissionWithoutScope_IsHiddenAndRefused()
    {
        await using var host = await StartHostAsync();
        var userId = GrantManage(host);
        await using var client = await host.ConnectAsync(TestCaller.User(userId, SampleScopes.InventoryRead));

        var tools = await client.ListToolNamesAsync();
        var call = () => client.CallToolTextAsync(ScopedTools.ScopedDelete);

        tools.Should().NotContain(ScopedTools.ScopedDelete);
        await call.Should().ThrowAsync<McpException>();
        host.Executions.Executed.Should().BeEmpty();
    }

    [Fact]
    public async Task ScopeWithoutPermission_IsHiddenAndRefused()
    {
        await using var host = await StartHostAsync();
        await using var client = await host.ConnectAsync(
            TestCaller.User(Guid.NewGuid(), SampleScopes.InventoryWrite));

        var tools = await client.ListToolNamesAsync();
        var call = () => client.CallToolTextAsync(ScopedTools.ScopedDelete);

        tools.Should().NotContain(ScopedTools.ScopedDelete);
        await call.Should().ThrowAsync<McpException>();
        host.Executions.Executed.Should().BeEmpty();
    }

    [Fact]
    public async Task PermissionAndScope_AllowTheCall()
    {
        await using var host = await StartHostAsync();
        var userId = GrantManage(host);
        await using var client = await host.ConnectAsync(TestCaller.User(userId, SampleScopes.InventoryWrite));

        var result = await client.CallToolTextAsync(ScopedTools.ScopedDelete);

        result.Should().Be(ScopedTools.ScopedDelete);
    }

    [Fact]
    public async Task SpaceSeparatedScopes_SatisfyTheRequirement()
    {
        await using var host = await StartHostAsync();
        var userId = GrantManage(host);
        var scopes = $"{SampleScopes.InventoryRead} {SampleScopes.InventoryWrite}";
        await using var client = await host.ConnectAsync(TestCaller.User(userId, scopes));

        var tools = await client.ListToolNamesAsync();

        tools.Should().Contain([ScopedTools.ScopedDelete, ScopedTools.ScopeOnly]);
    }

    [Fact]
    public async Task ScopeThatOnlySharesAPrefix_DoesNotSatisfyTheRequirement()
    {
        await using var host = await StartHostAsync();
        var userId = GrantManage(host);
        await using var client = await host.ConnectAsync(
            TestCaller.User(userId, SampleScopes.InventoryWrite + "-all"));

        var tools = await client.ListToolNamesAsync();

        tools.Should().NotContain(ScopedTools.ScopedDelete);
    }

    [Fact]
    public async Task EveryDeclaredScope_IsRequired()
    {
        await using var host = await StartHostAsync();
        await using var partial = await host.ConnectAsync(
            TestCaller.User(Guid.NewGuid(), SampleScopes.InventoryRead));
        await using var complete = await host.ConnectAsync(
            TestCaller.User(Guid.NewGuid(), $"{SampleScopes.InventoryRead} {SampleScopes.InventoryAdmin}"));

        (await partial.ListToolNamesAsync()).Should().NotContain(ScopedTools.TwoScopes);
        (await complete.ListToolNamesAsync()).Should().Contain(ScopedTools.TwoScopes);
    }

    [Fact]
    public async Task ShortScopeClaim_IsReadByDefault()
    {
        await using var host = await StartHostAsync();
        var caller = TestCaller.User(Guid.NewGuid(), SampleScopes.InventoryRead) with
        {
            ScopeClaimType = ShortScopeClaimType
        };
        await using var client = await host.ConnectAsync(caller);

        var tools = await client.ListToolNamesAsync();

        tools.Should().Contain(ScopedTools.ScopeOnly);
    }

    [Fact]
    public async Task ScopeClaimType_IsConfigurable()
    {
        await using var host = await StartHostAsync(options =>
        {
            options.ScopeClaimTypes.Clear();
            options.ScopeClaimTypes.Add(CustomScopeClaimType);
        });
        var custom = TestCaller.User(Guid.NewGuid(), SampleScopes.InventoryRead) with
        {
            ScopeClaimType = CustomScopeClaimType
        };
        await using var customClient = await host.ConnectAsync(custom);
        await using var defaultClient = await host.ConnectAsync(
            TestCaller.User(Guid.NewGuid(), SampleScopes.InventoryRead));

        (await customClient.ListToolNamesAsync()).Should().Contain(ScopedTools.ScopeOnly);
        (await defaultClient.ListToolNamesAsync()).Should().NotContain(ScopedTools.ScopeOnly);
    }

    [Fact]
    public async Task AnonymousCaller_NeverSatisfiesAScope()
    {
        await using var host = await StartHostAsync();
        await using var client = await host.ConnectAsync(TestCaller.Anonymous);

        var tools = await client.ListToolNamesAsync();

        tools.Should().BeEmpty();
    }

    [Fact]
    public async Task ScopeClaimMappedByJwtBearer_IsReadByDefault()
    {
        await using var host = await StartHostAsync();
        var caller = TestCaller.User(Guid.NewGuid(), SampleScopes.InventoryRead) with
        {
            ScopeClaimType = MappedScopeClaimType
        };
        await using var client = await host.ConnectAsync(caller);

        var tools = await client.ListToolNamesAsync();

        tools.Should().Contain(ScopedTools.ScopeOnly);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("inventory:read inventory:write")]
    public void RequireScope_RejectsBlankOrSpaceSeparatedScope(string scope)
    {
        var create = () => new RequireScopeAttribute(scope);

        create.Should().Throw<ArgumentException>();
    }
}

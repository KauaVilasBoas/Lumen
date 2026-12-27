using FluentAssertions;
using Lumen.Mcp.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;

namespace Lumen.Mcp.Tests;

public sealed class PermissionEnforcementTests
{
    private static readonly string[] ProtectedTools =
    [
        SampleNames.ListStock,
        SampleNames.DeleteStock,
        SampleNames.FailingTool,
        SampleNames.InheritedTool,
        SampleNames.ClassProtectedTool
    ];

    private static Task<McpTestHost> StartHostAsync()
        => McpTestHost.StartAsync(mcp => mcp
            .AddLumenMcp()
            .WithTools<InventoryTools>()
            .WithTools<DerivedTools>()
            .WithTools<ClassProtectedTools>()
            .WithTools<AnonymousTools>()
            .WithPrompts<SamplePrompts>()
            .WithResources<SampleResources>());

    [Fact]
    public async Task ListTools_HidesToolWhenUserLacksPermission()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        host.Permissions.Grant(userId, SamplePermissions.InventoryView);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var tools = await client.ListToolNamesAsync();

        tools.Should().Contain(SampleNames.ListStock);
        tools.Should().NotContain(SampleNames.DeleteStock);
    }

    [Fact]
    public async Task CallTool_IsRefusedAndDoesNotExecuteWhenUserLacksPermission()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        host.Permissions.Grant(userId, SamplePermissions.InventoryView);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var call = () => client.CallToolTextAsync(
            SampleNames.DeleteStock,
            new Dictionary<string, object?> { [SampleNames.SkuArgument] = "A1" });

        await call.Should().ThrowAsync<McpException>();
        host.Executions.Executed.Should().NotContain(SampleNames.DeleteStock);
    }

    [Fact]
    public async Task ListAndCallTool_SucceedWhenUserHasPermission()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        host.Permissions.Grant(userId, SamplePermissions.InventoryView, SamplePermissions.InventoryManage);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var tools = await client.ListToolNamesAsync();
        var result = await client.CallToolTextAsync(
            SampleNames.DeleteStock,
            new Dictionary<string, object?> { [SampleNames.SkuArgument] = "A1" });

        tools.Should().Contain(SampleNames.DeleteStock);
        result.Should().Be("A1");
        host.Executions.Executed.Should().Contain(SampleNames.DeleteStock);
    }

    [Fact]
    public async Task UnmarkedTool_StaysAccessibleToAnonymousCaller()
    {
        await using var host = await StartHostAsync();
        await using var client = await host.ConnectAsync(TestCaller.Anonymous);

        var tools = await client.ListToolNamesAsync();
        var result = await client.CallToolTextAsync(SampleNames.Ping);

        tools.Should().Contain(SampleNames.Ping);
        result.Should().Be(SampleNames.Ping);
    }

    [Fact]
    public async Task AnonymousCaller_SeesNoProtectedTool()
    {
        await using var host = await StartHostAsync();
        await using var client = await host.ConnectAsync(TestCaller.Anonymous);

        var tools = await client.ListToolNamesAsync();

        tools.Should().NotContain(ProtectedTools);
        tools.Should().Contain(AnonymousTools.Name);
    }

    [Theory]
    [InlineData(SampleNames.ListStock)]
    [InlineData(SampleNames.DeleteStock)]
    [InlineData(SampleNames.FailingTool)]
    [InlineData(SampleNames.InheritedTool)]
    [InlineData(SampleNames.ClassProtectedTool)]
    public async Task EveryProtectedTool_IsHiddenAndRefusedWithoutItsPermission(string toolName)
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var tools = await client.ListToolNamesAsync();
        var call = () => client.CallToolTextAsync(toolName);

        tools.Should().NotContain(toolName);
        await call.Should().ThrowAsync<McpException>();
        host.Executions.Executed.Should().NotContain(toolName);
    }

    [Fact]
    public async Task ProtectedToolMatrix_CoversEveryToolThatCarriesAuthorizationMetadata()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        host.Permissions.Grant(
            userId,
            SamplePermissions.InventoryView,
            SamplePermissions.InventoryManage,
            SamplePermissions.InventoryAudit);
        await using var privileged = await host.ConnectAsync(TestCaller.User(userId));
        await using var anonymous = await host.ConnectAsync(TestCaller.Anonymous);

        var visibleToPrivileged = await privileged.ListToolNamesAsync();
        var visibleToAnonymous = await anonymous.ListToolNamesAsync();

        visibleToPrivileged.Except(visibleToAnonymous).Should().BeEquivalentTo(ProtectedTools);
    }

    [Fact]
    public async Task Prompt_IsHiddenAndRefusedWithoutPermission()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var prompts = await client.ListPromptNamesAsync();
        var get = () => client.GetPromptAsync(SampleNames.RestockPrompt).AsTask();

        prompts.Should().NotContain(SampleNames.RestockPrompt);
        await get.Should().ThrowAsync<McpException>();
    }

    [Fact]
    public async Task Prompt_IsListedAndReturnedWithPermission()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        host.Permissions.Grant(userId, SamplePermissions.InventoryManage);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var prompts = await client.ListPromptNamesAsync();
        var prompt = await client.GetPromptAsync(SampleNames.RestockPrompt);

        prompts.Should().Contain(SampleNames.RestockPrompt);
        prompt.Messages.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Resource_IsHiddenAndRefusedWithoutPermission()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var resources = await client.ListResourceNamesAsync();
        var read = () => client.ReadResourceAsync(SampleNames.StockSummaryUri).AsTask();

        resources.Should().NotContain(SampleNames.StockSummaryResource);
        await read.Should().ThrowAsync<McpException>();
    }

    [Fact]
    public async Task Resource_IsListedAndReadWithPermission()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        host.Permissions.Grant(userId, SamplePermissions.InventoryView);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var resources = await client.ListResourceNamesAsync();
        var resource = await client.ReadResourceAsync(SampleNames.StockSummaryUri);

        resources.Should().Contain(SampleNames.StockSummaryResource);
        resource.Contents.Should().NotBeEmpty();
    }

    [Fact]
    public async Task HostWithoutLumenMcp_ListsUnmarkedTool()
    {
        await using var host = await McpTestHost.StartAsync(mcp => mcp.WithTools<AnonymousTools>());
        await using var client = await host.ConnectAsync(TestCaller.Anonymous);

        var tools = await client.ListToolNamesAsync();

        tools.Should().Contain(AnonymousTools.Name);
    }
}

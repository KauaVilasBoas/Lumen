using FluentAssertions;
using Lumen.Mcp.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;

namespace Lumen.Mcp.Tests;

public sealed class ConventionPermissionTests
{
    private const string ConventionToolCode = "Mcp.Tools." + SampleNames.ConventionTool;
    private const string ConventionPromptCode = "Mcp.Prompts." + SampleNames.ConventionPrompt;
    private const string ConventionResourceCode = "Mcp.Resources." + SampleNames.ConventionResource;
    private const string CustomPrefix = "Agents";
    private const string CustomPrefixToolCode = CustomPrefix + ".Tools." + SampleNames.ConventionTool;

    private static Task<McpTestHost> StartHostAsync(Action<LumenMcpOptions>? configure = null)
        => McpTestHost.StartAsync(mcp => mcp
            .AddLumenMcp(configure)
            .WithTools<ConventionTools>()
            .WithTools<InventoryTools>()
            .WithPrompts<SamplePrompts>()
            .WithResources<SampleResources>());

    [Fact]
    public async Task ConventionTool_IsListedAndExecutesWithConventionCode()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        host.Permissions.Grant(userId, ConventionToolCode);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var tools = await client.ListToolNamesAsync();
        var result = await client.CallToolTextAsync(SampleNames.ConventionTool);

        tools.Should().Contain(SampleNames.ConventionTool);
        result.Should().Be(SampleNames.ConventionTool);
    }

    [Fact]
    public async Task ConventionTool_IsHiddenAndRefusedWithoutConventionCode()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        host.Permissions.Grant(userId, SamplePermissions.InventoryView);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var tools = await client.ListToolNamesAsync();
        var call = () => client.CallToolTextAsync(SampleNames.ConventionTool);

        tools.Should().NotContain(SampleNames.ConventionTool);
        await call.Should().ThrowAsync<McpException>();
        host.Executions.Executed.Should().NotContain(SampleNames.ConventionTool);
    }

    [Fact]
    public async Task ConventionPrompt_UsesPromptsSegment()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        host.Permissions.Grant(userId, ConventionPromptCode);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var prompts = await client.ListPromptNamesAsync();

        prompts.Should().Contain(SampleNames.ConventionPrompt);
    }

    [Fact]
    public async Task ConventionResource_UsesResourcesSegment()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        host.Permissions.Grant(userId, ConventionResourceCode);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var resources = await client.ListResourceNamesAsync();
        var resource = await client.ReadResourceAsync(SampleNames.ConventionResourceUri);

        resources.Should().Contain(SampleNames.ConventionResource);
        resource.Contents.Should().NotBeEmpty();
    }

    [Fact]
    public async Task ConventionCodeOfOneKind_DoesNotGrantAnotherKind()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        host.Permissions.Grant(userId, "Mcp.Tools." + SampleNames.ConventionPrompt);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var prompts = await client.ListPromptNamesAsync();

        prompts.Should().NotContain(SampleNames.ConventionPrompt);
    }

    [Fact]
    public async Task ConventionPrefix_IsConfigurable()
    {
        await using var host = await StartHostAsync(options => options.ConventionPrefix = CustomPrefix);
        var userId = Guid.NewGuid();
        host.Permissions.Grant(userId, CustomPrefixToolCode);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var tools = await client.ListToolNamesAsync();

        tools.Should().Contain(SampleNames.ConventionTool);
    }

    [Fact]
    public async Task ExplicitCode_IsNotRewrittenByConvention()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        host.Permissions.Grant(userId, "Mcp.Tools." + SampleNames.ListStock);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var tools = await client.ListToolNamesAsync();

        tools.Should().NotContain(SampleNames.ListStock);
    }
}

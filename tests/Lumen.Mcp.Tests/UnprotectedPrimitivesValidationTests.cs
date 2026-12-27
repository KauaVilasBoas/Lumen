using FluentAssertions;
using Lumen.Mcp.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Lumen.Mcp.Tests;

public sealed class UnprotectedPrimitivesValidationTests
{
    [Fact]
    public async Task FailClosed_RefusesToStartAndNamesEveryUnmarkedPrimitive()
    {
        var start = () => McpTestHost.StartAsync(mcp => mcp
            .AddLumenMcp(options => options.RequireAuthorizationOnAllPrimitives = true)
            .WithTools<InventoryTools>()
            .WithTools<UnmarkedTools>());

        var failure = await start.Should().ThrowAsync<InvalidOperationException>();
        failure.Which.Message.Should().Contain(SampleNames.Ping).And.Contain(UnmarkedTools.Name);
        failure.Which.Message.Should().NotContain(SampleNames.ListStock);
    }

    [Fact]
    public async Task FailClosed_NamesUnmarkedPromptsAndResources()
    {
        var start = () => McpTestHost.StartAsync(mcp => mcp
            .AddLumenMcp(options => options.RequireAuthorizationOnAllPrimitives = true)
            .WithPrompts<UnmarkedPrompts>()
            .WithResources<UnmarkedResources>());

        var failure = await start.Should().ThrowAsync<InvalidOperationException>();
        failure.Which.Message.Should().Contain(UnmarkedPrompts.Name).And.Contain(UnmarkedResources.Name);
    }

    [Fact]
    public async Task FailClosed_StartsWhenEveryPrimitiveIsMarked()
    {
        await using var host = await McpTestHost.StartAsync(mcp => mcp
            .AddLumenMcp(options => options.RequireAuthorizationOnAllPrimitives = true)
            .WithTools<ScopedTools>()
            .WithTools<ConventionTools>()
            .WithTools<ClassProtectedTools>()
            .WithTools<AnonymousTools>()
            .WithPrompts<SamplePrompts>()
            .WithResources<SampleResources>());
        await using var client = await host.ConnectAsync(TestCaller.Anonymous);

        var tools = await client.ListToolNamesAsync();

        tools.Should().Contain(AnonymousTools.Name);
    }

    [Fact]
    public async Task Default_StartsWithUnmarkedPrimitives()
    {
        await using var host = await McpTestHost.StartAsync(mcp => mcp
            .AddLumenMcp()
            .WithTools<UnmarkedTools>());
        await using var client = await host.ConnectAsync(TestCaller.Anonymous);

        var tools = await client.ListToolNamesAsync();

        tools.Should().Contain(UnmarkedTools.Name);
    }
}

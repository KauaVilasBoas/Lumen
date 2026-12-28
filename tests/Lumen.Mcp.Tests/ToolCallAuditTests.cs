using FluentAssertions;
using Lumen.Authorization.Contracts;
using Lumen.Mcp.Tests.Support;
using Lumen.Modularity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ModelContextProtocol;

namespace Lumen.Mcp.Tests;

public sealed class ToolCallAuditTests
{
    private const string Sku = "SKU-SECRET-42";
    private const string ClientId = "agent-client";
    private const int Sha256HexLength = 64;

    private static readonly Dictionary<string, object?> SkuArguments = new() { [SampleNames.SkuArgument] = Sku };

    private static Task<McpTestHost> StartHostAsync(
        Action<LumenMcpOptions>? configure = null,
        Action<IServiceCollection>? configureServices = null)
        => McpTestHost.StartAsync(
            mcp => mcp.AddLumenMcp(configure).WithTools<InventoryTools>(),
            configureServices);

    private static Guid GrantAll(McpTestHost host)
    {
        var userId = Guid.NewGuid();
        host.Permissions.Grant(userId, SamplePermissions.InventoryView, SamplePermissions.InventoryManage);
        return userId;
    }

    [Fact]
    public async Task AllowedCall_PublishesAllowedEventWithCallerAndTool()
    {
        await using var host = await StartHostAsync();
        var userId = GrantAll(host);
        await using var client = await host.ConnectAsync(TestCaller.User(userId, clientId: ClientId));

        await client.CallToolTextAsync(SampleNames.DeleteStock, SkuArguments);

        var audited = host.EventBus.Published<McpToolCallAuditedEvent>().Should().ContainSingle().Subject;
        audited.ToolName.Should().Be(SampleNames.DeleteStock);
        audited.Outcome.Should().Be(McpToolCallOutcome.Allowed);
        audited.Subject.Should().Be(userId.ToString());
        audited.ClientId.Should().Be(ClientId);
        audited.Duration.Should().BeGreaterThanOrEqualTo(TimeSpan.Zero);
    }

    [Fact]
    public async Task DeniedCall_PublishesDeniedEventAndToolDoesNotExecute()
    {
        await using var host = await StartHostAsync();
        var userId = Guid.NewGuid();
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var call = () => client.CallToolTextAsync(SampleNames.DeleteStock, SkuArguments);

        await call.Should().ThrowAsync<McpException>();
        var audited = host.EventBus.Published<McpToolCallAuditedEvent>().Should().ContainSingle().Subject;
        audited.ToolName.Should().Be(SampleNames.DeleteStock);
        audited.Outcome.Should().Be(McpToolCallOutcome.Denied);
        audited.Subject.Should().Be(userId.ToString());
        host.Executions.Executed.Should().BeEmpty();
    }

    [Fact]
    public async Task FailingTool_PublishesFailedEventAndClientStillReceivesTheError()
    {
        await using var host = await StartHostAsync();
        var userId = GrantAll(host);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var result = await client.CallToolAsync(SampleNames.FailingTool);

        result.IsError.Should().BeTrue();
        var audited = host.EventBus.Published<McpToolCallAuditedEvent>().Should().ContainSingle().Subject;
        audited.Outcome.Should().Be(McpToolCallOutcome.Failed);
    }

    [Fact]
    public async Task DefaultConfiguration_AuditsArgumentHashAndNeverTheArgumentValue()
    {
        await using var host = await StartHostAsync();
        var userId = GrantAll(host);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        await client.CallToolTextAsync(SampleNames.DeleteStock, SkuArguments);

        var audited = host.EventBus.Published<McpToolCallAuditedEvent>().Should().ContainSingle().Subject;
        audited.Arguments.Should().BeNull();
        audited.ArgumentsHash.Should().MatchRegex($"^[0-9a-f]{{{Sha256HexLength}}}$");
        audited.ToString().Should().NotContain(Sku);
    }

    [Fact]
    public async Task SameArguments_ProduceSameHashAndDifferentArgumentsDiffer()
    {
        await using var host = await StartHostAsync();
        var userId = GrantAll(host);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        await client.CallToolTextAsync(SampleNames.DeleteStock, SkuArguments);
        await client.CallToolTextAsync(SampleNames.DeleteStock, SkuArguments);
        await client.CallToolTextAsync(
            SampleNames.DeleteStock,
            new Dictionary<string, object?> { [SampleNames.SkuArgument] = "OTHER" });

        var hashes = host.EventBus.Published<McpToolCallAuditedEvent>().Select(audited => audited.ArgumentsHash).ToList();
        hashes.Should().HaveCount(3);
        hashes.Distinct().Should().HaveCount(2);
    }

    [Fact]
    public async Task CallWithoutArguments_HasNoArgumentHash()
    {
        await using var host = await StartHostAsync();
        var userId = GrantAll(host);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        await client.CallToolTextAsync(SampleNames.ListStock);

        host.EventBus.Published<McpToolCallAuditedEvent>().Should().ContainSingle()
            .Which.ArgumentsHash.Should().BeNull();
    }

    [Fact]
    public async Task ArgumentsOptIn_IncludesArgumentsInTheEvent()
    {
        await using var host = await StartHostAsync(options => options.IncludeArgumentsInAudit = true);
        var userId = GrantAll(host);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        await client.CallToolTextAsync(SampleNames.DeleteStock, SkuArguments);

        host.EventBus.Published<McpToolCallAuditedEvent>().Should().ContainSingle()
            .Which.Arguments.Should().Contain(Sku);
    }

    [Fact]
    public async Task AuditDisabled_PublishesNothing()
    {
        await using var host = await StartHostAsync(options => options.AuditToolCalls = false);
        var userId = GrantAll(host);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        await client.CallToolTextAsync(SampleNames.DeleteStock, SkuArguments);

        host.EventBus.Published<McpToolCallAuditedEvent>().Should().BeEmpty();
    }

    [Fact]
    public async Task FailingAuditHandler_DoesNotChangeTheToolResult()
    {
        await using var host = await StartHostAsync();
        host.EventBus.FailWith = new InvalidOperationException(SampleNames.FailureMessage);
        var userId = GrantAll(host);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var result = await client.CallToolTextAsync(SampleNames.DeleteStock, SkuArguments);

        result.Should().Be(Sku);
    }

    [Fact]
    public async Task FailingAuditHandler_DoesNotTurnADenialIntoSuccess()
    {
        await using var host = await StartHostAsync();
        host.EventBus.FailWith = new InvalidOperationException(SampleNames.FailureMessage);
        await using var client = await host.ConnectAsync(TestCaller.User(Guid.NewGuid()));

        var call = () => client.CallToolTextAsync(SampleNames.DeleteStock, SkuArguments);

        await call.Should().ThrowAsync<McpException>();
        host.Executions.Executed.Should().BeEmpty();
    }

    [Fact]
    public async Task MissingEventBus_DoesNotBreakToolCalls()
    {
        await using var host = await StartHostAsync(
            configureServices: services => services.RemoveAll<IEventBus>());
        var userId = GrantAll(host);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        var result = await client.CallToolTextAsync(SampleNames.DeleteStock, SkuArguments);

        result.Should().Be(Sku);
    }

    [Fact]
    public async Task AnonymousCallToUnmarkedTool_IsAuditedWithoutSubject()
    {
        await using var host = await StartHostAsync();
        await using var client = await host.ConnectAsync(TestCaller.Anonymous);

        await client.CallToolTextAsync(SampleNames.Ping);

        var audited = host.EventBus.Published<McpToolCallAuditedEvent>().Should().ContainSingle().Subject;
        audited.Outcome.Should().Be(McpToolCallOutcome.Allowed);
        audited.Subject.Should().BeNull();
        audited.ClientId.Should().BeNull();
    }

    [Fact]
    public async Task TenantScope_IsRecordedInTheEvent()
    {
        var scopeId = Guid.NewGuid();
        await using var host = await StartHostAsync(
            configureServices: services => services.AddSingleton<ITenantScopeAccessor>(
                new FixedTenantScopeAccessor { ScopeId = scopeId }));
        var userId = GrantAll(host);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        await client.CallToolTextAsync(SampleNames.ListStock);

        host.EventBus.Published<McpToolCallAuditedEvent>().Should().ContainSingle()
            .Which.ScopeId.Should().Be(scopeId);
    }

    [Fact]
    public async Task ThrowingTenantAccessor_DoesNotChangeTheToolResult()
    {
        await using var host = await StartHostAsync(
            configureServices: services => services.AddSingleton<ITenantScopeAccessor, ThrowingTenantScopeAccessor>());
        await using var client = await host.ConnectAsync(TestCaller.Anonymous);

        var result = await client.CallToolTextAsync(SampleNames.Ping);

        result.Should().Be(SampleNames.Ping);
        host.Executions.Executed.Should().ContainSingle();
    }

    [Fact]
    public async Task AuditEvent_IsPublishedWithATokenTheRequestCannotCancel()
    {
        await using var host = await StartHostAsync();
        var userId = GrantAll(host);
        await using var client = await host.ConnectAsync(TestCaller.User(userId));

        await client.CallToolTextAsync(SampleNames.ListStock);

        host.EventBus.Published<McpToolCallAuditedEvent>().Should().ContainSingle();
        host.EventBus.LastCancellationToken.CanBeCanceled.Should().BeFalse();
    }

    [Theory]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"arguments":{}}}""")]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":123}}""")]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":["list_stock"]}""")]
    public async Task MalformedCallFromAnAuthorizedUser_IsNeverAuditedAsDenied(string body)
    {
        await using var host = await StartHostAsync();
        var userId = GrantAll(host);
        using var http = host.CreateHttpClient(TestCaller.User(userId));
        using var request = new HttpRequestMessage(HttpMethod.Post, "/")
        {
            Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");

        using var response = await http.SendAsync(request);
        await response.Content.ReadAsStringAsync();

        host.EventBus.Published<McpToolCallAuditedEvent>()
            .Should().NotContain(audited => audited.Outcome == McpToolCallOutcome.Denied);
        host.Executions.Executed.Should().BeEmpty();
    }

    [Fact]
    public async Task EveryDeniedCall_IsAudited()
    {
        await using var host = await StartHostAsync();
        await using var client = await host.ConnectAsync(TestCaller.User(Guid.NewGuid()));
        string[] protectedTools = [SampleNames.ListStock, SampleNames.DeleteStock, SampleNames.FailingTool];

        foreach (var toolName in protectedTools)
        {
            var call = () => client.CallToolTextAsync(toolName);
            await call.Should().ThrowAsync<McpException>();
        }

        host.EventBus.Published<McpToolCallAuditedEvent>()
            .Where(audited => audited.Outcome == McpToolCallOutcome.Denied)
            .Select(audited => audited.ToolName)
            .Should().BeEquivalentTo(protectedTools);
    }
}

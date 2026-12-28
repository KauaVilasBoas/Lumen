using Lumen.Authorization;
using Lumen.Authorization.AspNetCore;
using Lumen.Authorization.Contracts;
using Lumen.Modularity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;

namespace Lumen.Mcp.Tests.Support;

internal sealed class McpTestHost : IAsyncDisposable
{
    private static readonly Uri Endpoint = new("http://localhost/");

    private readonly WebApplication _app;

    private McpTestHost(WebApplication app)
    {
        _app = app;
    }

    public InMemoryUserPermissionService Permissions
        => _app.Services.GetRequiredService<InMemoryUserPermissionService>();

    public RecordingEventBus EventBus
        => _app.Services.GetRequiredService<RecordingEventBus>();

    public IServiceProvider Services => _app.Services;

    public ToolExecutionLog Executions
        => _app.Services.GetRequiredService<ToolExecutionLog>();

    public static async Task<McpTestHost> StartAsync(
        Action<IMcpServerBuilder> configureMcp,
        Action<IServiceCollection>? configureServices = null,
        bool inMemoryAuthorization = true)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        builder.Services
            .AddAuthentication(TestAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                TestAuthenticationHandler.SchemeName, _ => { });
        builder.Services.AddAuthorization();

        if (inMemoryAuthorization)
            AddInMemoryAuthorization(builder.Services);

        builder.Services.AddSingleton<ToolExecutionLog>();

        configureServices?.Invoke(builder.Services);

        var mcp = builder.Services
            .AddMcpServer()
            .WithHttpTransport(options => options.Stateless = true);
        configureMcp(mcp);

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapMcp();

        await app.StartAsync();

        return new McpTestHost(app);
    }

    private static void AddInMemoryAuthorization(IServiceCollection services)
    {
        services.AddOptions<LumenAuthorizationOptions>();
        services.AddLumenAuthorizationEnforcement();
        services.AddSingleton<InMemoryUserPermissionService>();
        services.AddSingleton<IUserPermissionService>(
            provider => provider.GetRequiredService<InMemoryUserPermissionService>());
        services.TryAddSingleton<ITenantScopeAccessor, FixedTenantScopeAccessor>();

        services.AddSingleton<RecordingEventBus>();
        services.AddSingleton<IEventBus>(
            provider => provider.GetRequiredService<RecordingEventBus>());
    }

    public HttpClient CreateHttpClient(TestCaller caller)
    {
        var client = _app.GetTestClient();

        foreach (var header in caller.ToHeaders())
            client.DefaultRequestHeaders.Add(header.Key, header.Value);

        return client;
    }

    public Task<McpClient> ConnectAsync(TestCaller caller)
    {
        var options = new HttpClientTransportOptions
        {
            Endpoint = Endpoint,
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = caller.ToHeaders()
        };

        var transport = new HttpClientTransport(options, _app.GetTestClient(), loggerFactory: null, ownsHttpClient: true);

        return McpClient.CreateAsync(transport);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
    }
}

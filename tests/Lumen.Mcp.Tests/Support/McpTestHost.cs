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

    public ToolExecutionLog Executions
        => _app.Services.GetRequiredService<ToolExecutionLog>();

    public static async Task<McpTestHost> StartAsync(
        Action<IMcpServerBuilder> configureMcp,
        Action<IServiceCollection>? configureServices = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        builder.Services
            .AddAuthentication(TestAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                TestAuthenticationHandler.SchemeName, _ => { });
        builder.Services.AddAuthorization();

        builder.Services.AddOptions<LumenAuthorizationOptions>();
        builder.Services.AddLumenAuthorizationEnforcement();
        builder.Services.AddSingleton<InMemoryUserPermissionService>();
        builder.Services.AddSingleton<IUserPermissionService>(
            services => services.GetRequiredService<InMemoryUserPermissionService>());
        builder.Services.TryAddSingleton<ITenantScopeAccessor, FixedTenantScopeAccessor>();

        builder.Services.AddSingleton<RecordingEventBus>();
        builder.Services.AddSingleton<IEventBus>(
            services => services.GetRequiredService<RecordingEventBus>());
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

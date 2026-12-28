using Lumen.Mcp.Internal;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;

namespace Lumen.Mcp;

public static class LumenMcpBuilderExtensions
{
    public static IMcpServerBuilder AddLumenMcp(
        this IMcpServerBuilder builder,
        Action<LumenMcpOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = builder.Services.AddOptions<LumenMcpOptions>();

        if (configure is not null)
            options.Configure(configure);

        builder.Services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IAuthorizationHandler, ScopeAuthorizationHandler>());

        builder.Services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IPostConfigureOptions<McpServerOptions>, ConventionPermissionSetup>());

        builder.Services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IConfigureOptions<McpServerOptions>, ToolCallAuditSetup>());

        builder.Services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IHostedService, UnprotectedPrimitivesValidator>());

        builder.AddAuthorizationFilters();

        return builder;
    }
}

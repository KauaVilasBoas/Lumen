using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;

namespace Lumen.Mcp.Internal;

internal sealed class ToolCallAuditSetup(IOptions<LumenMcpOptions> lumenOptions)
    : IConfigureOptions<McpServerOptions>
{
    public void Configure(McpServerOptions options)
    {
        if (!lumenOptions.Value.AuditToolCalls)
            return;

        var includeArguments = lumenOptions.Value.IncludeArgumentsInAudit;

        options.Filters.Message.IncomingFilters.Add(next => (context, cancellationToken)
            => ToolCallAuditor.AuditDeniedCallAsync(context, next, includeArguments, cancellationToken));

        options.Filters.Request.CallToolFilters.Add(next => (context, cancellationToken)
            => ToolCallAuditor.AuditAuthorizedCallAsync(context, next, includeArguments, cancellationToken));
    }
}

using Lumen.Mcp.Internal;

namespace Lumen.Mcp;

public sealed class LumenMcpOptions
{
    public string ConventionPrefix { get; set; } = McpConstants.DefaultConventionPrefix;

    public bool AuditToolCalls { get; set; } = true;

    public bool IncludeArgumentsInAudit { get; set; }

    public IList<string> ScopeClaimTypes { get; } =
        [McpConstants.ScopeClaimType, McpConstants.ShortScopeClaimType, McpConstants.MappedScopeClaimType];

    public bool RequireAuthorizationOnAllPrimitives { get; set; }
}

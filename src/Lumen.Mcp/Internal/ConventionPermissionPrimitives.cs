using ModelContextProtocol.Server;

namespace Lumen.Mcp.Internal;

internal sealed class ConventionPermissionTool(McpServerTool inner, IReadOnlyList<object> metadata)
    : DelegatingMcpServerTool(inner)
{
    public override IReadOnlyList<object> Metadata => metadata;
}

internal sealed class ConventionPermissionPrompt(McpServerPrompt inner, IReadOnlyList<object> metadata)
    : DelegatingMcpServerPrompt(inner)
{
    public override IReadOnlyList<object> Metadata => metadata;
}

internal sealed class ConventionPermissionResource(McpServerResource inner, IReadOnlyList<object> metadata)
    : DelegatingMcpServerResource(inner)
{
    public override IReadOnlyList<object> Metadata => metadata;
}

using Lumen.Modularity;

namespace Lumen.Mcp;

public sealed record McpToolCallAuditedEvent(
    string ToolName,
    McpToolCallOutcome Outcome,
    string? Subject,
    string? ClientId,
    Guid? ScopeId,
    TimeSpan Duration,
    string? ArgumentsHash,
    string? Arguments) : IntegrationEvent;

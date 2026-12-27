namespace Lumen.Mcp.Internal;

internal static class McpConstants
{
    public const string DefaultConventionPrefix = "Mcp";
    public const string ToolsSegment = "Tools";
    public const string PromptsSegment = "Prompts";
    public const string ResourcesSegment = "Resources";
    public const char CodeSeparator = '.';

    public const string ScopeClaimType = "scope";
    public const string ShortScopeClaimType = "scp";
    public const string MappedScopeClaimType = "http://schemas.microsoft.com/identity/claims/scope";
    public const char ScopeSeparator = ' ';
    public const string ScopeMustBeSingleError =
        "A scope must be a single token without spaces. Declare one [RequireScope] per scope.";

    public const string ClientIdClaimType = "client_id";
    public const string AuthorizedPartyClaimType = "azp";

    public const string NameProperty = "name";
    public const string ArgumentsProperty = "arguments";
    public const string AuthorizedItemKey = "Lumen.Mcp.ToolCall.Authorized";
    public const string AuditPublishFailedLog = "Failed to publish the audit event for MCP tool {ToolName}";

    public const string ListSeparator = ", ";
    public const string UnmarkedPrimitivesError =
        "RequireAuthorizationOnAllPrimitives is enabled and these MCP primitives carry neither an authorization attribute nor [AllowAnonymous]: {0}";
}

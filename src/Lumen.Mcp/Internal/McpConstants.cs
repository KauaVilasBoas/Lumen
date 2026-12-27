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
    public const char ScopeSeparator = ' ';

    public const string ClientIdClaimType = "client_id";
    public const string AuthorizedPartyClaimType = "azp";
}

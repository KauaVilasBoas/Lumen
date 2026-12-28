using Lumen.Mcp.Internal;
using Microsoft.AspNetCore.Authorization;

namespace Lumen.Mcp;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
public sealed class RequireScopeAttribute : Attribute, IAuthorizationRequirementData
{
    public string Scope { get; }

    public RequireScopeAttribute(string scope)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);

        if (scope.Contains(McpConstants.ScopeSeparator))
            throw new ArgumentException(McpConstants.ScopeMustBeSingleError, nameof(scope));

        Scope = scope;
    }

    public IEnumerable<IAuthorizationRequirement> GetRequirements()
    {
        yield return new ScopeRequirement(Scope);
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Lumen.Mcp.Internal;

internal sealed record ScopeRequirement(string Scope) : IAuthorizationRequirement;

internal sealed class ScopeAuthorizationHandler(IOptions<LumenMcpOptions> options)
    : AuthorizationHandler<ScopeRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ScopeRequirement requirement)
    {
        var granted = options.Value.ScopeClaimTypes
            .SelectMany(claimType => context.User.FindAll(claimType))
            .SelectMany(claim => claim.Value.Split(
                McpConstants.ScopeSeparator, StringSplitOptions.RemoveEmptyEntries))
            .Contains(requirement.Scope, StringComparer.Ordinal);

        if (granted)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

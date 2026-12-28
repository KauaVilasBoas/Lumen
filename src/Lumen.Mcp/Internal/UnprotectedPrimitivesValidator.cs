using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;

namespace Lumen.Mcp.Internal;

internal sealed class UnprotectedPrimitivesValidator(
    IOptions<LumenMcpOptions> lumenOptions,
    IOptions<McpServerOptions> serverOptions) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!lumenOptions.Value.RequireAuthorizationOnAllPrimitives)
            return Task.CompletedTask;

        var options = serverOptions.Value;

        var unmarked = Unmarked(options.ToolCollection, McpConstants.ToolsSegment, tool => tool.ProtocolTool.Name)
            .Concat(Unmarked(options.PromptCollection, McpConstants.PromptsSegment, prompt => prompt.ProtocolPrompt.Name))
            .Concat(Unmarked(
                options.ResourceCollection,
                McpConstants.ResourcesSegment,
                resource => resource.ProtocolResource?.Name ?? resource.ProtocolResourceTemplate.Name))
            .ToList();

        if (unmarked.Count > 0)
        {
            throw new InvalidOperationException(string.Format(
                McpConstants.UnmarkedPrimitivesError,
                string.Join(McpConstants.ListSeparator, unmarked)));
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static IEnumerable<string> Unmarked<TPrimitive>(
        McpServerPrimitiveCollection<TPrimitive>? primitives,
        string segment,
        Func<TPrimitive, string> nameOf)
        where TPrimitive : class, IMcpServerPrimitive
        => (primitives ?? [])
            .Where(primitive => !primitive.Metadata.Any(IsAccessDecision))
            .Select(primitive => string.Join(McpConstants.CodeSeparator, segment, nameOf(primitive)));

    private static bool IsAccessDecision(object metadata)
        => metadata is IAuthorizeData or IAuthorizationRequirementData or AuthorizationPolicy or IAllowAnonymous;
}

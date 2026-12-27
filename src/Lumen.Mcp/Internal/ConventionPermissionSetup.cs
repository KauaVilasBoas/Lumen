using Lumen.Authorization.AspNetCore;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;

namespace Lumen.Mcp.Internal;

internal sealed class ConventionPermissionSetup(IOptions<LumenMcpOptions> lumenOptions)
    : IPostConfigureOptions<McpServerOptions>
{
    public void PostConfigure(string? name, McpServerOptions options)
    {
        Rewrite(
            options.ToolCollection,
            McpConstants.ToolsSegment,
            tool => tool.ProtocolTool.Name,
            (tool, metadata) => new ConventionPermissionTool(tool, metadata));

        Rewrite(
            options.PromptCollection,
            McpConstants.PromptsSegment,
            prompt => prompt.ProtocolPrompt.Name,
            (prompt, metadata) => new ConventionPermissionPrompt(prompt, metadata));

        Rewrite(
            options.ResourceCollection,
            McpConstants.ResourcesSegment,
            resource => resource.ProtocolResource?.Name ?? resource.ProtocolResourceTemplate.Name,
            (resource, metadata) => new ConventionPermissionResource(resource, metadata));
    }

    private void Rewrite<TPrimitive>(
        McpServerPrimitiveCollection<TPrimitive>? primitives,
        string segment,
        Func<TPrimitive, string> nameOf,
        Func<TPrimitive, IReadOnlyList<object>, TPrimitive> wrap)
        where TPrimitive : class, IMcpServerPrimitive
    {
        if (primitives is null)
            return;

        foreach (var primitive in primitives.ToArray())
        {
            if (!primitive.Metadata.Any(IsConventionalRequirement))
                continue;

            var code = BuildCode(segment, nameOf(primitive));
            var metadata = primitive.Metadata.Select(item => WithExplicitCode(item, code)).ToArray();

            primitives.Remove(primitive);
            primitives.Add(wrap(primitive, metadata));
        }
    }

    private string BuildCode(string segment, string primitiveName)
        => string.Join(McpConstants.CodeSeparator, lumenOptions.Value.ConventionPrefix, segment, primitiveName);

    private static bool IsConventionalRequirement(object metadata)
        => metadata is RequirePermissionAttribute { Code: null };

    private static object WithExplicitCode(object metadata, string code)
        => metadata is RequirePermissionAttribute { Code: null } conventional
            ? new RequirePermissionAttribute(code)
            {
                Policy = conventional.Policy,
                Roles = conventional.Roles,
                AuthenticationSchemes = conventional.AuthenticationSchemes
            }
            : metadata;
}

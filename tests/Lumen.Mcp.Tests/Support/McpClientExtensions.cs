using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Lumen.Mcp.Tests.Support;

internal static class McpClientExtensions
{
    public static async Task<IReadOnlyList<string>> ListToolNamesAsync(this McpClient client)
        => (await client.ListToolsAsync()).Select(tool => tool.Name).ToList();

    public static async Task<IReadOnlyList<string>> ListPromptNamesAsync(this McpClient client)
        => (await client.ListPromptsAsync()).Select(prompt => prompt.Name).ToList();

    public static async Task<IReadOnlyList<string>> ListResourceNamesAsync(this McpClient client)
        => (await client.ListResourcesAsync()).Select(resource => resource.Name).ToList();

    public static async Task<string> CallToolTextAsync(
        this McpClient client,
        string toolName,
        IReadOnlyDictionary<string, object?>? arguments = null)
    {
        var result = await client.CallToolAsync(toolName, arguments);

        return string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
    }
}

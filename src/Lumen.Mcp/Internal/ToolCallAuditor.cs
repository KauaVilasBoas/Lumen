using System.Diagnostics;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Lumen.Authorization;
using Lumen.Authorization.Contracts;
using Lumen.Modularity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Lumen.Mcp.Internal;

internal static class ToolCallAuditor
{
    public static async ValueTask<CallToolResult> AuditAuthorizedCallAsync(
        RequestContext<CallToolRequestParams> context,
        McpRequestHandler<CallToolRequestParams, CallToolResult> next,
        bool includeArguments,
        CancellationToken cancellationToken)
    {
        context.Items[McpConstants.AuthorizedItemKey] = true;

        var startedAt = Stopwatch.GetTimestamp();
        CallToolResult result;

        try
        {
            result = await next(context, cancellationToken);
        }
        catch
        {
            await PublishAsync(context, context.JsonRpcRequest, McpToolCallOutcome.Failed, startedAt, includeArguments);

            throw;
        }

        var outcome = result.IsError == true ? McpToolCallOutcome.Failed : McpToolCallOutcome.Allowed;

        await PublishAsync(context, context.JsonRpcRequest, outcome, startedAt, includeArguments);

        return result;
    }

    public static async Task AuditDeniedCallAsync(
        MessageContext context,
        McpMessageHandler next,
        bool includeArguments,
        CancellationToken cancellationToken)
    {
        if (context.JsonRpcMessage is not JsonRpcRequest { Method: RequestMethods.ToolsCall } request)
        {
            await next(context, cancellationToken);
            return;
        }

        var startedAt = Stopwatch.GetTimestamp();

        try
        {
            await next(context, cancellationToken);
        }
        catch (McpProtocolException exception) when (IsAccessDenial(context, exception))
        {
            await PublishAsync(context, request, McpToolCallOutcome.Denied, startedAt, includeArguments);

            throw;
        }
    }

    private static bool IsAccessDenial(MessageContext context, McpProtocolException exception)
        => exception.ErrorCode == McpErrorCode.InvalidRequest
            && !context.Items.ContainsKey(McpConstants.AuthorizedItemKey);

    private static async Task PublishAsync(
        MessageContext context,
        JsonRpcRequest request,
        McpToolCallOutcome outcome,
        long startedAt,
        bool includeArguments)
    {
        var services = context.Services;
        var parameters = request.Params as JsonObject;
        var toolName = ReadToolName(parameters);

        try
        {
            var eventBus = services?.GetService<IEventBus>();

            if (services is null || eventBus is null)
                return;

            var arguments = SerializeArguments(parameters?[McpConstants.ArgumentsProperty]);

            var audited = new McpToolCallAuditedEvent(
                ToolName: toolName,
                Outcome: outcome,
                Subject: FindSubject(context.User, services),
                ClientId: FindClientId(context.User),
                ScopeId: services.GetService<ITenantScopeAccessor>()?.GetCurrentScopeId(),
                Duration: Stopwatch.GetElapsedTime(startedAt),
                ArgumentsHash: arguments is null ? null : Hash(arguments),
                Arguments: includeArguments ? arguments : null);

            await eventBus.PublishAsync(audited, CancellationToken.None);
        }
        catch (Exception exception)
        {
            services?.GetService<ILoggerFactory>()
                ?.CreateLogger(typeof(ToolCallAuditor))
                .LogWarning(exception, McpConstants.AuditPublishFailedLog, toolName);
        }
    }

    private static string ReadToolName(JsonObject? parameters)
        => parameters?[McpConstants.NameProperty] is JsonValue value && value.TryGetValue<string>(out var name)
            ? name
            : string.Empty;

    private static string? FindSubject(ClaimsPrincipal? user, IServiceProvider services)
    {
        var claimType = services.GetService<IOptions<LumenAuthorizationOptions>>()?.Value.UserIdClaimType
            ?? ClaimTypes.NameIdentifier;

        return user?.FindFirstValue(claimType);
    }

    private static string? FindClientId(ClaimsPrincipal? user)
        => user?.FindFirstValue(McpConstants.ClientIdClaimType)
            ?? user?.FindFirstValue(McpConstants.AuthorizedPartyClaimType);

    private static string? SerializeArguments(JsonNode? arguments)
        => arguments is JsonObject { Count: > 0 } ? arguments.ToJsonString() : null;

    private static string Hash(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}

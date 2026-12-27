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

        try
        {
            var result = await next(context, cancellationToken);
            var outcome = result.IsError == true ? McpToolCallOutcome.Failed : McpToolCallOutcome.Allowed;

            await PublishAsync(context, context.JsonRpcRequest, outcome, startedAt, includeArguments, cancellationToken);

            return result;
        }
        catch
        {
            await PublishAsync(
                context, context.JsonRpcRequest, McpToolCallOutcome.Failed, startedAt, includeArguments, cancellationToken);

            throw;
        }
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
        finally
        {
            if (!context.Items.ContainsKey(McpConstants.AuthorizedItemKey))
            {
                await PublishAsync(
                    context, request, McpToolCallOutcome.Denied, startedAt, includeArguments, cancellationToken);
            }
        }
    }

    private static async Task PublishAsync(
        MessageContext context,
        JsonRpcRequest request,
        McpToolCallOutcome outcome,
        long startedAt,
        bool includeArguments,
        CancellationToken cancellationToken)
    {
        var services = context.Services;
        var eventBus = services?.GetService<IEventBus>();

        if (services is null || eventBus is null)
            return;

        var arguments = SerializeArguments(request.Params?[McpConstants.ArgumentsProperty]);

        var audited = new McpToolCallAuditedEvent(
            ToolName: request.Params?[McpConstants.NameProperty]?.GetValue<string>() ?? string.Empty,
            Outcome: outcome,
            Subject: FindSubject(context.User, services),
            ClientId: FindClientId(context.User),
            ScopeId: services.GetService<ITenantScopeAccessor>()?.GetCurrentScopeId(),
            Duration: Stopwatch.GetElapsedTime(startedAt),
            ArgumentsHash: arguments is null ? null : Hash(arguments),
            Arguments: includeArguments ? arguments : null);

        try
        {
            await eventBus.PublishAsync(audited, cancellationToken);
        }
        catch (Exception exception)
        {
            services.GetService<ILoggerFactory>()
                ?.CreateLogger(typeof(ToolCallAuditor))
                .LogWarning(exception, McpConstants.AuditPublishFailedLog, audited.ToolName);
        }
    }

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

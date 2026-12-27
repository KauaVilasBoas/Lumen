# Lumen.Mcp

Database-backed permissions for MCP servers in ASP.NET Core. Decide per user which tools an agent can see and call, change it at runtime without a redeploy, and get an audit event for every tool call, allowed or denied.

Built on [Lumen.Authorization](https://www.nuget.org/packages/Lumen.Authorization.AspNetCore) and the official [MCP C# SDK](https://www.nuget.org/packages/ModelContextProtocol.AspNetCore).

> **Preview.** `0.x` versions may change the public API between releases.

## Install

```bash
dotnet add package Lumen.Mcp --prerelease
```

Targets .NET 8 and .NET 10. Requires `Lumen.Authorization.AspNetCore` 3.0.0 or later.

| Target | MCP C# SDK | Tested with |
|--------|------------|-------------|
| `net8.0` | `ModelContextProtocol.AspNetCore` 2.4.1 | EF Core 8, SQL Server and PostgreSQL |
| `net10.0` | `ModelContextProtocol.AspNetCore` 2.5.0 | EF Core 10, SQL Server and PostgreSQL |

On .NET 10 with `TreatWarningsAsErrors`, NuGet audit reports `Microsoft.Bcl.Cryptography` 10.0.2, pulled in through `Lumen.Authorization` 3.0.0 and `Microsoft.Data.SqlClient`. Reference `Microsoft.Bcl.Cryptography` 10.0.16 or later in your application.

## Register

```csharp
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddAuthorization();
builder.Services.AddLumenAuthorization(connectionString);
builder.Services.AddEventBus(typeof(Program).Assembly);

builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .AddLumenMcp()
    .WithTools<InventoryTools>();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapMcp();
```

## Protect tools, prompts and resources

```csharp
[McpServerToolType]
public sealed class InventoryTools
{
    [McpServerTool(Name = "list_stock"), RequirePermission("Inventory.View")]
    public string ListStock() => "...";

    [McpServerTool(Name = "delete_stock")]
    [RequirePermission("Inventory.Manage"), RequireScope("inventory:write")]
    public string DeleteStock(string sku) => "...";

    [McpServerTool(Name = "ping"), RequirePermission]
    public string Ping() => "pong";
}
```

- A caller without the permission does not see the tool in `tools/list`, and `tools/call` is refused.
- `[RequirePermission]` without a code requires `Mcp.Tools.<name>`, `Mcp.Prompts.<name>` or `Mcp.Resources.<name>`. Change the prefix with `options.ConventionPrefix`.
- `[RequireScope]` requires an OAuth scope from the token (`scope` or `scp` claim). Together with `[RequirePermission]`, both are required: the scope says what the client may ask for, the permission says what the user may do.
- A primitive with no attribute stays open. Lumen.Mcp never enforces globally unless you opt in.

Permissions live in your database. Seed them from your own migration:

```csharp
migrationBuilder.SeedLumenPermission("Inventory.View", "View stock");
migrationBuilder.SeedLumenPermission("Inventory.Manage", "Manage stock");
migrationBuilder.SeedLumenPermission("Mcp.Tools.ping", "Ping tool");
```

## Audit every tool call

Each `tools/call` publishes a `McpToolCallAuditedEvent` on the Lumen event bus:

```csharp
public sealed class ToolCallAuditHandler : IIntegrationEventHandler<McpToolCallAuditedEvent>
{
    public Task HandleAsync(McpToolCallAuditedEvent audited, CancellationToken cancellationToken)
        => SaveAsync(audited, cancellationToken);
}
```

| Field | Content |
|-------|---------|
| `ToolName` | Tool name |
| `Outcome` | `Allowed`, `Denied` or `Failed` |
| `Subject` | Raw user id claim, or `null` when anonymous |
| `ClientId` | `client_id` or `azp` claim |
| `ScopeId` | Tenant scope from `ITenantScopeAccessor` |
| `Duration` | Time spent in the call |
| `ArgumentsHash` | SHA-256 of the arguments JSON |
| `Arguments` | Arguments JSON, only with `IncludeArgumentsInAudit = true` |

Arguments are never included by default. A failing audit handler never changes the access decision or the tool result.

## Fail closed

```csharp
.AddLumenMcp(options => options.RequireAuthorizationOnAllPrimitives = true)
```

The application refuses to start when a tool, prompt or resource has neither an authorization attribute nor `[AllowAnonymous]`, and names each one.

## Options

| Option | Default | Effect |
|--------|---------|--------|
| `ConventionPrefix` | `"Mcp"` | Prefix of convention permission codes |
| `AuditToolCalls` | `true` | Publish the audit event |
| `IncludeArgumentsInAudit` | `false` | Include the arguments JSON in the event |
| `ScopeClaimTypes` | `scope`, `scp` | Claims the scope is read from |
| `RequireAuthorizationOnAllPrimitives` | `false` | Fail-closed startup check |

## Limits of this preview

- The user id claim must be a `Guid`, as in Lumen.Authorization 3.x. Tokens whose subject is not a `Guid` are denied.
- A missing scope is reported as a refused call, not as an HTTP 403 `insufficient_scope` challenge.
- HTTP transport only. The MCP authorization specification does not apply to STDIO servers.
- Lumen.Mcp is a resource-server component. It does not issue tokens.

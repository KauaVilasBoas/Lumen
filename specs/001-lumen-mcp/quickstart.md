# Quickstart: Lumen.Mcp

Pré-requisito: um servidor MCP em ASP.NET Core 8 com autenticação configurada e `Lumen.Authorization` instalado.

## 1. Registrar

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

## 2. Marcar as tools

```csharp
[McpServerToolType]
public sealed class InventoryTools
{
    [McpServerTool(Name = "list_stock"), RequirePermission("Inventory.View")]
    public string ListStock() => "...";

    [McpServerTool(Name = "delete_stock"), RequirePermission("Inventory.Manage"), RequireScope("inventory:write")]
    public string DeleteStock(string sku) => "...";

    [McpServerTool(Name = "ping"), RequirePermission]
    public string Ping() => "pong";
}
```

`ping` exige o code por convenção `Mcp.Tools.ping`.

## 3. Semear as permissões (migration do consumidor)

```csharp
migrationBuilder.SeedLumenPermissionGroup("Inventory", "Inventory tools");
migrationBuilder.SeedLumenPermission("Inventory.View", "View stock", "Inventory");
migrationBuilder.SeedLumenPermission("Inventory.Manage", "Manage stock", "Inventory");
migrationBuilder.SeedLumenPermission("Mcp.Tools.ping", "Ping tool");
```

## 4. Consumir a auditoria (opcional)

```csharp
public sealed class ToolCallAuditHandler : IIntegrationEventHandler<McpToolCallAuditedEvent>
{
    public Task HandleAsync(McpToolCallAuditedEvent auditedEvent, CancellationToken cancellationToken)
        => SaveAsync(auditedEvent, cancellationToken);
}
```

## 5. Fail-closed (opcional)

```csharp
.AddLumenMcp(options => options.RequireAuthorizationOnAllPrimitives = true)
```

A aplicação não sobe se houver tool, prompt ou resource sem `[RequirePermission]`, `[Authorize]`, `[RequireScope]` ou `[AllowAnonymous]`.

## Validar

```bash
dotnet test tests/Lumen.Mcp.Tests
```

Resultado esperado para um usuário que só tem `Inventory.View`: `tools/list` devolve só `list_stock`; `tools/call delete_stock` é recusada; um `McpToolCallAuditedEvent` com `Outcome = Denied` é publicado.

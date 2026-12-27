# Lumen.Api

Host da API REST. Interno. É a raiz de composição: não contém regra de negócio.

## Composição (`Program.cs`)

```csharp
builder.Services.AddLumenAuthorization(...);
builder.Services.AddModules(..., IdentityModule.Assembly, AuditModule.Assembly);
builder.Services.AddEventBus(IdentityModule.Assembly, AuditModule.Assembly, typeof(Program).Assembly);
app.MapModules();
```

## Controllers

- Herdam de `ApiBaseController`.
- Só despacham: `_mediator.Send(command, ct)` e mapeiam o resultado. Sem regra de negócio, sem acesso a `DbContext`.
- Endpoints autenticados usam a `FallbackPolicy` (`RequireAuthenticatedUser`). Endpoint anônimo precisa de `[AllowAnonymous]` explícito.
- Permissão: `[RequirePermission("Code.Explícito")]` ou `[RequirePermission]` (convenção `Controller.Action`).
- O `userId` vem do claim `sub` (`Guid.TryParse`), nunca do corpo ou da rota.

## Configuração

- Segredos via User Secrets. `appsettings.example.json` documenta as chaves; não coloque valor real em `appsettings*.json`.
- Rate limiting usa o middleware nativo `Microsoft.AspNetCore.RateLimiting`.
- `Hubs/` contém o SignalR do grafo de autorização; handlers de integration event do host ficam junto.

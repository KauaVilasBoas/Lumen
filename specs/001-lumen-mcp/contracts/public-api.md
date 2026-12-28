# Public API: Lumen.Mcp 0.1.0-preview.1

Toda a superfície `public` do pacote. Qualquer tipo fora desta lista é `internal`.

```csharp
namespace Lumen.Mcp;

public static class LumenMcpBuilderExtensions
{
    public static IMcpServerBuilder AddLumenMcp(
        this IMcpServerBuilder builder,
        Action<LumenMcpOptions>? configure = null);
}

public sealed class LumenMcpOptions
{
    public string ConventionPrefix { get; set; }
    public bool AuditToolCalls { get; set; }
    public bool IncludeArgumentsInAudit { get; set; }
    public IList<string> ScopeClaimTypes { get; }
    public bool RequireAuthorizationOnAllPrimitives { get; set; }
}

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
public sealed class RequireScopeAttribute : Attribute, IAuthorizationRequirementData
{
    public RequireScopeAttribute(string scope);
    public string Scope { get; }
    public IEnumerable<IAuthorizationRequirement> GetRequirements();
}

public sealed record McpToolCallAuditedEvent(
    string ToolName,
    McpToolCallOutcome Outcome,
    string? Subject,
    string? ClientId,
    Guid? ScopeId,
    TimeSpan Duration,
    string? ArgumentsHash,
    string? Arguments) : IntegrationEvent;

public enum McpToolCallOutcome
{
    Allowed,
    Denied,
    Failed
}
```

## Contrato de comportamento

- `AddLumenMcp` chama `AddAuthorizationFilters()` do SDK; o consumidor não precisa chamar. Chamar as duas é inofensivo.
- `AddLumenMcp` exige que `AddLumenAuthorization(...)` e `AddAuthorization()` tenham sido registrados pelo consumidor.
- Primitiva sem atributo de autorização permanece acessível, salvo `RequireAuthorizationOnAllPrimitives`.
- `[RequirePermission]` (de `Lumen.Authorization.AspNetCore`) sem code resolve para o code por convenção de `data-model.md`.
- `McpToolCallAuditedEvent` é publicado no `IEventBus` se houver um registrado. Exceção de handler do evento é engolida e logada.

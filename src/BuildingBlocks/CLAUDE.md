# Building blocks (`Lumen.Modularity`)

**Publicado no NuGet** como `Lumen.Modularity`. A versão fica no próprio `.csproj` (`<Version>`). Publicação só por `workflow_dispatch` de `publish-nuget.yml`.

Lib que viabiliza o plug-and-play dos módulos nos hosts:

- **`[Module]` / `IModule`**: `[Module]` marca a classe principal do módulo. `IModule` exige `RegisterServices(IServiceCollection, IConfiguration)` e `MapEndpoints(IEndpointRouteBuilder)`.
- **`AddModules(assemblies...)`**: descobre todo `[Module]` nos assemblies e chama `RegisterServices`.
- **`MapModules()`**: resolve os módulos do container e chama `MapEndpoints`.
- **`IEventBus` / `InProcessEventBus`**: barramento in-process. `PublishAsync<TEvent>` cria um scope DI, resolve todos os `IIntegrationEventHandler<TEvent>` e os invoca em sequência.
- **`AddEventBus(assemblies...)`**: registra `InProcessEventBus` como singleton e os handlers como `Scoped`.
- **`IIntegrationEvent` / `IntegrationEvent`**: base dos eventos cross-módulo, com `EventId` (Guid) e `OccurredOn` (DateTimeOffset UTC).

## Regras

- Não depende de módulos de negócio nem de `Lumen.SharedKernel` (regra 02 dos testes de arquitetura).
- Superfície pública segue SemVer: mudança de assinatura exige bump de `<Version>`.

## Testes

```bash
dotnet test tests/Lumen.Modularity.UnitTests
```

# Módulos (`src/Modules`)

Cada módulo é uma vertical autocontida, interna (`IsPackable=false`) e livre para refatorar.

## Estrutura de um módulo

```
src/Modules/<X>/
  Lumen.Modules.<X>.Contracts/   PÚBLICO: integration events + interfaces expostas a outros módulos/hosts
  Lumen.Modules.<X>/
    Domain/                      entidades, interfaces de repositório, domain services (internal)
    Application/                 Command/QueryHandlers, Behaviors, EventHandlers (internal)
    Infrastructure/              integrações externas (internal)
    Persistence/                 DbContext, Repositories, Configurations (internal)
    <X>Module.cs                 [Module] IModule: entry point de DI e endpoints
  Lumen.Modules.<X>.Migrations/  EF migrations + <X>MigrationsHostedService
```

## Fronteira de módulo (OBRIGATÓRIA)

- Um módulo **nunca** importa namespace interno de outro módulo.
- Comunicação cross-módulo usa apenas `Lumen.Modules.<X>.Contracts` + `IEventBus.PublishAsync`.
- Assemblies `*.Contracts` só dependem de `Lumen.Modularity`.
- Os Contratos de um módulo não importam Contratos de outro módulo.
- `tests/Lumen.ArchitectureTests` verifica essas regras. Violação: corrija a dependência, não o teste.

## Schema e DbContext

- Cada módulo é dono do seu schema SQL e do seu `DbContext`.
- Sem FKs cross-schema. Referência cruzada é por ID (`Guid`), sem `FOREIGN KEY` declarado.
- Migrations ficam em `Lumen.Modules.<X>.Migrations` e são aplicadas por um `HostedService` na inicialização.

## CQRS: Command (escrita)

- Command e CommandHandler vivem no **mesmo arquivo `.cs`**. Padrão: `public sealed record Command(...) : IRequest<Unit>` aninhado na classe do Handler.
- O Controller dispara via `_mediator.Send(command, ct)` e não contém regra de negócio.
- Um CommandHandler usa **só repositórios** (escrita via EF Core). Nunca chama um QueryHandler.
- Handler que publica evento de integração usa `IEventBus` diretamente.
- Validação via `AbstractValidator<Command>` no mesmo arquivo, aplicada pelo `ValidationBehavior`.

## CQRS: Query (leitura)

- Query e QueryHandler vivem no **mesmo arquivo `.cs`**.
- Leitura com EF Core e `AsNoTracking`. Corrija N+1 com projeção, join ou `Include`.
- Leitura pura: sem `Insert/Update`, sem domain events.

## Testes

Toda feature nova tem teste de handler e de validator em `tests/Lumen.Modules.<X>.Tests`.

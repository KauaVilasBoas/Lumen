# Módulo Audit

Módulo interno de auditoria. Schema `audit.*`, `AuditDbContext`, entidade `AuditEntry`.

- Consome integration events do Identity **apenas** via `Lumen.Modules.Identity.Contracts`, com `IIntegrationEventHandler<TEvent>`. Nunca importe `Lumen.Modules.Identity` interno.
- `Lumen.Modules.Audit.Contracts` expõe `CleanupJobExecutedEvent`.
- Referência a usuário é por `Guid`, sem FK para `identity.*`.
- Textos de entrada de auditoria vêm de `SharedKernel/Constants` (`AuditMessageTemplates`).

## Migration

```bash
dotnet ef migrations add <Nome> \
  -p src/Modules/Audit/Lumen.Modules.Audit.Migrations \
  -s src/Modules/Audit/Lumen.Modules.Audit.Migrations
```

## Testes

```bash
dotnet test tests/Lumen.Modules.Audit.Tests
```

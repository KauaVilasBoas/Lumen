# Lumen.Infrastructure

Mínimo cross-cutting de infraestrutura compartilhado pelos hosts: `SqlServerOptions` e `InfrastructureOptionsExtensions`. Interno.

- Mantenha mínimo. Infraestrutura de um módulo fica dentro do módulo (`Infrastructure/` ou `Persistence/`), não aqui.
- Não confundir com `src/Infrastructure/` (legado, fora da solution).

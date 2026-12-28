# Lumen.ArchitectureTests

Fronteiras de dependência verificadas com NetArchTest.Rules. Cada regra tem um teste em `ArchitectureTests.cs`. Não exige Docker.

| # | Regra | Falha quando |
|---|-------|-------------|
| 01 | SharedKernel não depende de módulos ou Modularity | Tipo em `Lumen.SharedKernel` importa `Lumen.Modules.Identity`, `Lumen.Modules.Audit` ou `Lumen.Modularity` |
| 02 | Modularity não depende de módulos de negócio | Tipo em `Lumen.Modularity` importa `Lumen.Modules.Identity`, `Lumen.Modules.Audit` ou `Lumen.SharedKernel` |
| 03 | Identity não referencia internals do Audit | Tipo em `Lumen.Modules.Identity` importa `Lumen.Modules.Audit` |
| 04 | Audit.Contracts não referencia internals do Identity | Tipo em `Lumen.Modules.Audit.Contracts` importa `Lumen.Modules.Identity` |
| 05 | Identity.Contracts não referencia internals do Audit | Tipo em `Lumen.Modules.Identity.Contracts` importa `Lumen.Modules.Audit` |
| 06 | Identity.Contracts não referencia Audit.Contracts | Tipo em `Lumen.Modules.Identity.Contracts` importa `Lumen.Modules.Audit.Contracts` |
| 07 | Audit.Contracts não referencia Identity.Contracts | Tipo em `Lumen.Modules.Audit.Contracts` importa `Lumen.Modules.Identity.Contracts` |
| 08 | Authorization.Contracts não depende de módulos de negócio | Tipo em `Lumen.Authorization.Contracts` importa `Lumen.Modules.*` ou `Lumen.SharedKernel` |
| 09 | Authorization não depende de módulos de negócio | Tipo em `Lumen.Authorization` importa `Lumen.Modules.*` ou `Lumen.SharedKernel` |
| 10 | Authorization não depende de ASP.NET Core | Tipo em `Lumen.Authorization` importa `Microsoft.AspNetCore.*` ou `Lumen.Authorization.AspNetCore` |
| 11 | Authorization.AspNetCore não depende de módulos de negócio | Tipo em `Lumen.Authorization.AspNetCore` importa `Lumen.Modules.*` ou `Lumen.SharedKernel` |
| 12 | Authorization.Backoffice não depende de módulos de negócio | Tipo em `Lumen.Authorization.Backoffice` importa `Lumen.Modules.*` ou `Lumen.SharedKernel` |
| 13 | Mcp não depende de módulos de negócio | Tipo em `Lumen.Mcp` importa `Lumen.Modules.*` ou `Lumen.SharedKernel` |

- **Violação: corrija a dependência, não o teste.**
- Regra nova de fronteira: adicione o teste aqui e a linha nesta tabela no mesmo commit.

```bash
dotnet test tests/Lumen.ArchitectureTests
```

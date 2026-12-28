# Testes

Stack: xUnit, NSubstitute, FluentAssertions. Sem Docker, exceto `Lumen.IntegrationTests` e os testes `Category=Database` de `Lumen.Mcp.Tests`.

| Projeto | Cobre |
|---------|-------|
| `Lumen.Modules.Identity.Tests` | Handlers e validators do módulo Identity |
| `Lumen.Modules.Audit.Tests` | Domínio do módulo Audit |
| `Lumen.Modularity.UnitTests` | Building block `Lumen.Modularity` |
| `Lumen.Authorization.Tests` | Núcleo da lib de autorização |
| `Lumen.Authorization.AspNetCore.Tests` | Enforcement (`[RequirePermission]`, policy provider) |
| `Lumen.Authorization.Backoffice.Tests` | Controllers da RCL |
| `Lumen.Authorization.Migrations.Tests` | Helpers `SeedLumen*` |
| `Lumen.Mcp.Tests` | `Lumen.Mcp` contra um servidor MCP em memória, nos alvos `net8.0` e `net10.0` (este com EF Core 10); `Category=Database` usa Testcontainers (exige Docker) |
| `Lumen.ArchitectureTests` | Fronteiras de módulo (NetArchTest) |
| `Lumen.UnitTests` | Legado não migrado: ViewComponents, helpers, queries de auditoria |
| `Lumen.IntegrationTests` | Fora da solution; ver o `CLAUDE.md` da pasta |

## Regras

- Toda feature nova tem teste de **handler** e de **validator**.
- Um comportamento por teste. Nome do teste descreve cenário e resultado esperado.
- Dependência externa vira substituto do NSubstitute; asserção com FluentAssertions.
- Teste que chama serviço externo real leva `[Trait("Category", "ExternalApi")]`; o CI o exclui.
- Teste falhando: corrija o código ou o teste errado. Não apague, não pule, não afrouxe a asserção para passar.
- Código de teste segue as mesmas convenções: sem comentários, sem literal mágico repetido.

## Comandos

```bash
dotnet test Lumen.sln --filter "Category!=ExternalApi"   # tudo, como no CI
dotnet test tests/<Projeto>                              # uma suíte
dotnet test tests/<Projeto> --filter "FullyQualifiedName~<Classe>"
```

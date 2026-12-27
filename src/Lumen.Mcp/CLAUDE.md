# Lumen.Mcp

Autorização por permissão para servidores MCP em ASP.NET Core. **Publicado** (pré-release `0.x`), linha de versão própria: `LumenMcpVersion`, tag `mcp-v*`, workflow `publish-mcp.yml`. Spec em `specs/001-lumen-mcp/`.

## O que o pacote faz

- `AddLumenMcp()` liga os filtros de autorização do SDK, a convenção de codes, a auditoria, o handler de escopo e a validação fail-closed.
- `[RequirePermission]` sem code vira `<Prefixo>.Tools|Prompts|Resources.<nome>`.
- `[RequireScope]` exige escopo OAuth; junto de `[RequirePermission]`, exige os dois.
- Cada `tools/call` publica `McpToolCallAuditedEvent` no `IEventBus`.

## Como funciona por dentro (leia antes de mexer)

- **O handler de autorização não sabe qual item avalia numa listagem**: o SDK passa o mesmo contexto para todos. Por isso a convenção é resolvida na configuração (`ConventionPermissionSetup` troca a primitiva por um wrapper com o code já explícito), não no handler.
- **A negação de `tools/call` acontece antes dos `CallToolFilters`**: o SDK a faz num pipeline anterior. Por isso a auditoria tem duas metades: `AuditAuthorizedCallAsync` (filtro de tool, só roda se autorizado) e `AuditDeniedCallAsync` (filtro de mensagem de entrada, que reporta `Denied` quando a outra metade não rodou). As duas conversam por `context.Items`.
- **Sem API experimental do SDK** (`MCPEXP*`). Se um recurso exigir, registre a justificativa em `research.md` antes.

## Regras

- Princípios da lib de autorização valem aqui: não semeia permissão, primitiva sem atributo segue aberta, fail-closed é opt-in.
- Não depende de `Lumen.Modules.*` nem de `Lumen.SharedKernel` (teste de arquitetura 13). Literais ficam em `Internal/McpConstants.cs`.
- Superfície pública é só o que está em `specs/001-lumen-mcp/contracts/public-api.md`. Tipo novo nasce `internal`.
- O evento de auditoria nunca carrega argumento bruto sem `IncludeArgumentsInAudit`.
- Falha ao montar ou publicar auditoria é logada e engolida: não pode mudar a decisão de acesso nem o resultado da tool. Tudo que roda código do consumidor ou lê dado do cliente (`ITenantScopeAccessor`, `params`) fica dentro do `try` de `PublishAsync`.
- O evento é publicado com `CancellationToken.None`: cancelamento da requisição não pode apagar o registro de uma tool que já executou.
- `Denied` só é reportado para a recusa de autorização do SDK (`McpProtocolException` com `InvalidRequest`, sem a marca de autorizada). Outras falhas anteriores ao pipeline de tool nunca são reportadas como `Denied`.
- Convenção e fail-closed valem para as primitivas presentes quando as opções do servidor são montadas. Primitiva adicionada depois não é validada, e `[RequirePermission]` sem code nela nega sempre.
- **Dois alvos**: `net8.0` com `ModelContextProtocol.AspNetCore` 2.4.1 (última com `net8.0`) e `net10.0` com 2.5.0. As versões ficam em `Directory.Packages.props`, condicionadas a `$(TargetFramework)`. Código que só compila em um alvo é bug.
- Subir o SDK MCP exige rodar a suíte inteira nos dois alvos: o comportamento depende da ordem interna de filtros do SDK.
- O alvo `net10.0` dos testes usa EF Core 10 de propósito: prova que os assemblies `net8.0` de `Lumen.Authorization` rodam num host .NET 10, que é o caso do primeiro consumidor (Normetry).

## Testes

```bash
dotnet test tests/Lumen.Mcp.Tests                                 # tudo, nos dois alvos (Database exige Docker)
dotnet test tests/Lumen.Mcp.Tests -f net10.0                      # um alvo
dotnet test tests/Lumen.Mcp.Tests --filter "Category!=Database"   # sem Docker
```

Os testes sobem um servidor MCP real em memória (`Support/McpTestHost`) e falam com ele pelo cliente do SDK. Não teste filtro isolado com mock: o que importa é a ordem real do pipeline.

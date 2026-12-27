# Implementation Plan: Lumen.Mcp

**Branch**: `feat/lumen-mcp` | **Date**: 2026-12-27 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-lumen-mcp/spec.md`

## Summary

Pacote novo `Lumen.Mcp`: um ponto de registro (`AddLumenMcp`) sobre o `IMcpServerBuilder` do SDK oficial que liga a autorização por permissão do Lumen nas primitivas MCP, materializa o code por convenção na configuração, emite um integration event por chamada de tool e adiciona requisito de escopo OAuth e validação fail-closed opcional. Nenhum pacote já publicado muda.

## Technical Context

**Language/Version**: C# (`LangVersion=latest`), .NET 8 (`net8.0`)

**Primary Dependencies**: `ModelContextProtocol.AspNetCore` 2.4.1; `Lumen.Authorization.AspNetCore`, `Lumen.Authorization.Contracts`, `Lumen.Modularity` (referências de projeto)

**Storage**: N/A no pacote. Lê permissões pelo `IUserPermissionService` do núcleo (SQL Server ou PostgreSQL)

**Testing**: xUnit, NSubstitute, FluentAssertions; servidor em memória com `Microsoft.AspNetCore.TestHost` e cliente MCP do SDK; Testcontainers (SQL Server, PostgreSQL) na US5

**Target Platform**: servidores ASP.NET Core 8 com transporte HTTP do MCP

**Project Type**: library (pacote NuGet)

**Performance Goals**: uma checagem de permissão por primitiva avaliada, usando o cache já existente do núcleo; auditoria sem I/O próprio

**Constraints**: sem dependência de `Lumen.Modules.*` nem `Lumen.SharedKernel`; superfície pública mínima; sem API experimental do SDK salvo necessidade comprovada por teste

**Scale/Scope**: 1 projeto de produção, 1 projeto de testes, 5 user stories

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Princípio | Verificação | Status |
|-----------|-------------|--------|
| I. Publicado é contrato | Pacote novo; nenhum tipo `public` de pacote existente muda. Superfície pública do `Lumen.Mcp` listada em `contracts/public-api.md`; o resto é `internal`. Sem bump, tag ou publicação nesta feature | PASS |
| II. Fronteiras verificadas | Regra 13 nova em `Lumen.ArchitectureTests`: `Lumen.Mcp` não depende de `Lumen.Modules.*` nem `Lumen.SharedKernel` | PASS |
| III. Test-First | `tasks.md` coloca os testes antes da implementação em cada story; cada teste é executado e visto falhar | PASS |
| IV. Lib genérica | Não semeia permissão; primitiva sem atributo segue aberta; fail-closed é opt-in; sujeito lido de claim | PASS |
| V. Self-documenting, nada hardcoded | Literais em `Internal/McpConstants.cs` do próprio projeto; sem comentários | PASS |

Re-check pós-design: sem violações. "Complexity Tracking" vazio.

## Project Structure

### Documentation (this feature)

```text
specs/001-lumen-mcp/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── public-api.md
└── tasks.md
```

### Source Code (repository root)

```text
src/Lumen.Mcp/
├── Lumen.Mcp.csproj
├── CLAUDE.md
├── LumenMcpBuilderExtensions.cs          AddLumenMcp
├── LumenMcpOptions.cs
├── RequireScopeAttribute.cs
├── McpToolCallAuditedEvent.cs
├── McpToolCallOutcome.cs
└── Internal/
    ├── McpConstants.cs
    ├── ConventionPermissionSetup.cs      IPostConfigureOptions<McpServerOptions>
    ├── ConventionPermissionTool.cs       wrappers Delegating*
    ├── ConventionPermissionPrompt.cs
    ├── ConventionPermissionResource.cs
    ├── ToolCallAuditSetup.cs             IConfigureOptions<McpServerOptions>
    ├── ToolCallAuditor.cs
    ├── ScopeRequirement.cs
    ├── ScopeAuthorizationHandler.cs
    └── UnprotectedPrimitivesValidator.cs IHostedService

tests/Lumen.Mcp.Tests/
├── Lumen.Mcp.Tests.csproj
├── Support/                              host em memória, autenticação de teste, tools de exemplo
├── PermissionEnforcementTests.cs         US1
├── ConventionPermissionTests.cs          US1
├── ToolCallAuditTests.cs                 US2
├── ScopeRequirementTests.cs              US3
├── UnprotectedPrimitivesValidationTests.cs US4
└── Database/                             US5 (Testcontainers)

tests/Lumen.ArchitectureTests/ArchitectureTests.cs   regra 13
.github/workflows/publish-mcp.yml
```

**Structure Decision**: um projeto de produção em `src/Lumen.Mcp`, no mesmo nível das famílias publicadas, e um projeto de testes em `tests/Lumen.Mcp.Tests`. Os testes de aceitação rodam o servidor MCP real em memória; não há teste só de unidade onde o comportamento depende da ordem interna de filtros do SDK.

## Complexity Tracking

Sem violações.

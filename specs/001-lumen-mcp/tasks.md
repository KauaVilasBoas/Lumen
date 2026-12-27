# Tasks: Lumen.Mcp

**Input**: Design documents from `/specs/001-lumen-mcp/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/public-api.md

**Tests**: obrigatórios (constituição, princípio III). Em cada story os testes são escritos e vistos falhar antes da implementação.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [x] T001 Adicionar `ModelContextProtocol.AspNetCore` 2.4.1, `Microsoft.AspNetCore.TestHost` e `Testcontainers.PostgreSql` em `Directory.Packages.props`; `LumenMcpVersion` em `Directory.Build.props`
- [x] T002 Criar `src/Lumen.Mcp/Lumen.Mcp.csproj` (packable, `PackageId=Lumen.Mcp`) e adicionar à `Lumen.sln`
- [x] T003 Criar `tests/Lumen.Mcp.Tests/Lumen.Mcp.Tests.csproj` e adicionar à `Lumen.sln`

## Phase 2: Foundational

- [x] T004 Host de teste em memória em `tests/Lumen.Mcp.Tests/Support/`: `McpTestHost` (TestServer + cliente MCP), `TestAuthenticationHandler` (identidade por cabeçalho), `InMemoryUserPermissionService`, `RecordingEventBus`, tools/prompts/resources de exemplo
- [x] T005 Teste de fumaça: o host sobe, o cliente conecta e lista uma tool sem atributo

**Checkpoint**: servidor MCP de teste funcional sem `Lumen.Mcp`.

## Phase 3: User Story 1 - Proteger primitivas por permissão (P1) 🎯 MVP

**Independent Test**: `dotnet test tests/Lumen.Mcp.Tests --filter "FullyQualifiedName~PermissionEnforcementTests|FullyQualifiedName~ConventionPermissionTests"`

### Tests (escrever primeiro, ver falhar)

- [x] T006 [US1] `PermissionEnforcementTests`: cenários 1, 2, 3, 6, 7 e o cenário 5 (prompt e resource); matriz que enumera todas as tools protegidas (SC-001); método herdado de classe base continua protegido
- [x] T007 [US1] `ConventionPermissionTests`: cenário 4 para tool, prompt e resource; prefixo configurável; code explícito não é reescrito

### Implementation

- [x] T008 [US1] `LumenMcpOptions` e `Internal/McpConstants.cs`
- [x] T009 [US1] `LumenMcpBuilderExtensions.AddLumenMcp` chamando `AddAuthorizationFilters()`
- [x] T010 [US1] `Internal/ConventionPermissionSetup.cs` e os três wrappers `ConventionPermission*`

**Checkpoint**: US1 verde.

## Phase 4: User Story 2 - Auditoria (P1)

**Independent Test**: `dotnet test tests/Lumen.Mcp.Tests --filter "FullyQualifiedName~ToolCallAuditTests"`

### Tests

- [x] T011 [US2] `ToolCallAuditTests`: cenários 1 a 6; handler de evento que lança não muda o resultado; sem `IEventBus` registrado a chamada funciona

### Implementation

- [x] T012 [US2] `McpToolCallAuditedEvent` e `McpToolCallOutcome`
- [x] T013 [US2] `Internal/ToolCallAuditor.cs` e `Internal/ToolCallAuditSetup.cs`, no ponto de extensão que enxerga a negação (research R4); registrar o resultado em `research.md`

**Checkpoint**: US1 e US2 verdes.

## Phase 5: User Story 3 - Escopo OAuth (P2)

### Tests

- [x] T014 [US3] `ScopeRequirementTests`: cenários 1 a 4; claim `scp`; claim configurado pelo consumidor

### Implementation

- [x] T015 [US3] `RequireScopeAttribute`, `Internal/ScopeRequirement.cs`, `Internal/ScopeAuthorizationHandler.cs` e registro em `AddLumenMcp`

## Phase 6: User Story 4 - Fail-closed (P2)

### Tests

- [x] T016 [US4] `UnprotectedPrimitivesValidationTests`: cenários 1 a 3; a mensagem nomeia cada primitiva

### Implementation

- [x] T017 [US4] `Internal/UnprotectedPrimitivesValidator.cs` e registro em `AddLumenMcp`

## Phase 7: User Story 5 - Banco real (P3)

- [x] T018 [US5] `Database/SqlServerPermissionEnforcementTests.cs`: Testcontainers, migrations da lib, perfil e permissão concedidos, cenários 1 a 3 da US1
- [x] T019 [US5] `Database/PostgresPermissionEnforcementTests.cs`: o mesmo em PostgreSQL

## Phase 8: Polish

- [x] T020 [P] Regra 13 em `tests/Lumen.ArchitectureTests/ArchitectureTests.cs` e na tabela de `tests/Lumen.ArchitectureTests/CLAUDE.md`
- [x] T021 [P] `src/Lumen.Mcp/CLAUDE.md`; `Lumen.Mcp` em `.claude/rules/published-packages.md`, no mapa do `CLAUDE.md` raiz, em `tests/CLAUDE.md` e em `.github/CLAUDE.md`
- [x] T022 [P] `docs/mcp-nuget-readme.md` (README do pacote) e `.github/workflows/publish-mcp.yml`
- [x] T023 `CHANGELOG.md` em `[Unreleased]`
- [x] T024 `dotnet build Lumen.sln`, `dotnet test Lumen.sln --filter "Category!=ExternalApi"` e `dotnet pack src/Lumen.Mcp`; registrar o resultado em `research.md`

## Dependencies

- Setup → Foundational → US1 → US2, US3, US4 (independentes entre si) → US5 → Polish.
- US5 depende só da US1.

## Implementation Strategy

MVP = Phases 1 a 4 (US1 + US2). Cada story fecha com a suíte dela verde antes da seguinte.

## Phase 9: Compatibilidade com o consumidor .NET 10

- [x] T025 Multi-target `net8.0;net10.0` em `src/Lumen.Mcp` e `tests/Lumen.Mcp.Tests`; versões por alvo em `Directory.Packages.props`
- [x] T026 Alvo `net10.0` dos testes com providers EF Core 10 (SQL Server e PostgreSQL)
- [x] T027 Corrigir dependências transitivas vulneráveis apontadas pela auditoria (`System.Text.Json`, Testcontainers)
- [x] T028 SDK .NET 10 em `ci.yml` e `publish-mcp.yml`
- [x] T029 Build de um consumidor `net10.0` contra o `.nupkg`; registrar em `research.md` (R9)

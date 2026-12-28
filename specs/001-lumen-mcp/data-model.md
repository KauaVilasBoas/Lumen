# Data Model: Lumen.Mcp

O pacote não persiste nada. As estruturas abaixo vivem em memória.

## LumenMcpOptions

| Campo | Tipo | Padrão | Regra |
|-------|------|--------|-------|
| `ConventionPrefix` | `string` | `"Mcp"` | Não vazio. Prefixo dos codes por convenção |
| `AuditToolCalls` | `bool` | `true` | Desliga a emissão do evento |
| `IncludeArgumentsInAudit` | `bool` | `false` | Opt-in: inclui o JSON dos argumentos no evento |
| `ScopeClaimTypes` | `IList<string>` | `["scope", "scp", "http://schemas.microsoft.com/identity/claims/scope"]` | Claims de onde o escopo é lido. O terceiro é o nome para o qual o JwtBearer mapeia `scp` por padrão |
| `RequireAuthorizationOnAllPrimitives` | `bool` | `false` | Liga a validação fail-closed na inicialização |

## Code por convenção

| Primitiva | Code |
|-----------|------|
| Tool | `<ConventionPrefix>.Tools.<nome da tool no protocolo>` |
| Prompt | `<ConventionPrefix>.Prompts.<nome do prompt no protocolo>` |
| Resource | `<ConventionPrefix>.Resources.<nome do resource ou do template no protocolo>` |

Aplica-se só a primitivas cujo metadado tem `RequirePermissionAttribute` com `Code` nulo. Code explícito nunca é reescrito.

## McpToolCallAuditedEvent

Integration event (`Lumen.Modularity.IntegrationEvent`): herda `EventId` e `OccurredOn`.

| Campo | Tipo | Conteúdo |
|-------|------|----------|
| `ToolName` | `string` | Nome da tool no protocolo |
| `Outcome` | `McpToolCallOutcome` | `Allowed`, `Denied`, `Failed` |
| `Subject` | `string?` | Valor bruto do claim de id do usuário (`LumenAuthorizationOptions.UserIdClaimType`); nulo se anônimo |
| `ClientId` | `string?` | Claim `client_id`, ou `azp` na ausência |
| `ScopeId` | `Guid?` | `ITenantScopeAccessor.GetCurrentScopeId()` |
| `Duration` | `TimeSpan` | Tempo entre a entrada e a saída do filtro |
| `ArgumentsHash` | `string?` | SHA-256 em hexadecimal do JSON dos argumentos; nulo sem argumentos. Identificador de correlação, sem salt: não é controle de privacidade |
| `Arguments` | `string?` | JSON dos argumentos, só com `IncludeArgumentsInAudit` |

### Transições de `Outcome`

- `Allowed`: a tool executou e retornou.
- `Denied`: a autorização recusou antes de a tool executar. Requisição malformada, rejeitada pelo SDK antes da autorização, nunca é reportada como `Denied`.
- `Failed`: a tool (ou filtro interno) lançou exceção que não é recusa de autorização.

## ScopeRequirement

| Campo | Tipo | Regra |
|-------|------|-------|
| `Scope` | `string` | Não vazio e sem espaço (um escopo por atributo). Atendido quando algum claim de `ScopeClaimTypes` contém o valor, comparado de forma ordinal após separar por espaço |

# Lumen.Mcp — brief vivo

> **Status:** `0.1.0-preview.1` publicada no nuget.org em 2026-12-27 · **Última revisão:** 2026-12-27 · **Próximo passo:** integração no Normetry e itens da seção 5
>
> Documento vivo. Regras de atualização na seção 12. Tudo que está marcado **[não verificado]** veio da ideia original ou de fonte secundária e precisa de conferência antes de virar texto público.

## 1. A ideia em uma tela

| | |
|---|---|
| **O que é** | Pacote novo da família Lumen: autorização por permissão para servidores MCP em ASP.NET Core |
| **Para quem** | Time .NET que expõe tools MCP e precisa responder "quem pode chamar o quê, e quem chamou" |
| **Entrega** | `[RequirePermission]` em tools, resources e prompts; ponte permissão ↔ escopo OAuth 2.1; trilha de auditoria por chamada |
| **Primeiro consumidor** | Servidor MCP do Normetry, construído junto, semanas 3 a 5 |
| **Por que agora** | MCP em 15 de 37 vagas, segurança/guardrails em 20, uma vaga inteira sobre acesso de agentes a MCP **[não verificado: dado do autor]** |
| **Base** | Família Lumen: 11 pacotes (6 Authorization + 4 Identity + Modularity, conferido no repositório); mais de 9 mil downloads **[não verificado nesta revisão]** |
| **Métrica** | Testes de acesso negado por tool; downloads no NuGet |

**Pitch (EN), original:**
> Permission-based authorization for MCP servers in ASP.NET Core: per-tool permissions, OAuth 2.1 scopes and an audit trail, built on Lumen.

**Pitch (EN), proposto:** o original descreve recursos; este descreve o que o concorrente não faz.
> Database-backed permissions for MCP servers in ASP.NET Core. Decide per user which tools an agent can see and call, change it at runtime without a redeploy, and get an audit trail of every call, allowed or denied.

## 2. O achado que muda o escopo

**`[RequirePermission]` em tool MCP já funciona hoje, sem pacote novo.** O SDK oficial (`ModelContextProtocol.AspNetCore`) lê `IAuthorizeData` e `IAuthorizationRequirementData` quando se chama `AddAuthorizationFilters()`, e `RequirePermissionAttribute` implementa as duas. Isso foi executado e está registrado em `docs/ideias-evolucao.md` (seção F), com o SDK 2.2.0 e um serviço de permissões fake:

- `tools/list` esconde a tool de quem não tem a permissão.
- `tools/call` em tool proibida retorna `Access forbidden`.

Consequência: **"`[RequirePermission]` em tools" não pode ser o diferencial do pacote**, porque é uma linha de configuração do SDK. O `Lumen.Mcp` precisa entregar o que falta em volta disso. O que falta, medido:

| Lacuna | Evidência |
|---|---|
| Forma por convenção (`[RequirePermission]` sem code) nega sempre fora de controller MVC | `ideias-evolucao.md`, F |
| É preciso chamar `AddEventBus` à mão | `ideias-evolucao.md`, A1 |
| Caminho de banco nunca foi exercitado com MCP | teste usou fake em memória |
| `userId` precisa ser `Guid`; `sub` de token `client_credentials` costuma ser string | `ideias-evolucao.md`, B5 |
| Chamada negada não deixa rastro | filtro de autorização do SDK só lança `McpException` |
| 403 não informa qual escopo falta | o SDK emite o desafio, mas não conhece a permissão do Lumen |

## 3. Pesquisa por ponto

### 3.1 Permissão por tool, resource e prompt

- O SDK cobre os três com `[Authorize]`, `[Authorize(Policy=...)]`, `[Authorize(Roles=...)]` e `[AllowAnonymous]`, em método e em classe.
- Itens não autorizados somem das listagens; a chamada direta lança `McpException` "Access forbidden".
- Hooks disponíveis em `WithRequestFilters(...)`: `AddListToolsFilter`, `AddCallToolFilter`, `AddListPromptsFilter`, `AddGetPromptFilter`, `AddListResourcesFilter`, `AddReadResourceFilter`, `AddListResourceTemplatesFilter`, entre outros.
- **Ordem importa:** filtro registrado antes de `AddAuthorizationFilters()` enxerga a chamada negada; depois, só a autorizada.
- A especificação MCP **não define** autorização por tool. A granularidade fica com o servidor. É exatamente o espaço do pacote.
- **Risco de versão:** o SDK chegou à 1.0 em março de 2026 e já está na linha 2.x. Há diagnóstico de API obsoleta (`MCP9006`) na referência v2. O pacote vai conviver com quebras do SDK.

### 3.2 Escopos OAuth 2.1

Fatos da especificação MCP (revisão `2026-07-28`, inferida pelos links da página "latest"):

- O servidor MCP é um **resource server**. Ele **MUST** implementar Protected Resource Metadata (RFC 9728) e **MUST** validar que o token foi emitido para ele (audiência, RFC 8707).
- Ele **MUST NOT** aceitar nem repassar token de outro recurso.
- Token inválido: 401. Escopo insuficiente: **SHOULD** 403 com `WWW-Authenticate: Bearer error="insufficient_scope", scope="..."`.
- O servidor **SHOULD** mandar todos os escopos da operação em um único desafio. O cliente faz *step-up*: reautoriza com a união dos escopos e tenta de novo.
- Os escopos exigidos "may be determined dynamically based on the specific request arguments and context".
- Registro de cliente: Client ID Metadata Documents é o preferido; DCR está **deprecated**.
- Autorização é **OPTIONAL** e não se aplica a servidores STDIO.

O que o SDK já faz: hospeda o documento PRM, emite os desafios 401/403 e o cliente trata o step-up sozinho.

Implicações para o pacote:

1. **Não virar authorization server.** O Lumen 3.0 tem "zero acoplamento de identidade". O pacote fica do lado resource server.
2. **A ponte é o valor:** dado um code de permissão, saber qual escopo ele exige e devolver o 403 `insufficient_scope` correto.
3. **Decisão efetiva = escopo do token ∩ permissão do usuário.** O escopo diz o que o cliente (agente) foi autorizado a pedir; a permissão diz o que o usuário pode fazer. Hoje só a segunda metade existe.
4. **Conferir antes de codar:** o post de lançamento do SDK 1.0 chama o parâmetro de `scopes`; a especificação usa `scope`. Verificar o que o SDK emite.

### 3.3 Auditoria de chamadas de tool

- "Lack of Audit and Telemetry" é o item **MCP08** do OWASP MCP Top 10 (projeto em beta).
- A especificação de gateway da Microsoft registra por chamada: id do agente, nome da tool, parâmetros e resultado.
- Whitepaper da Cloud Security Alliance recomenda log *append-only* e política aplicada na fronteira da invocação.
- Nenhuma lib .NET in-process encontrada entrega isso junto com permissão em banco.

Desenho que cabe no Lumen:

- Filtro `AddCallToolFilter` registrado **antes** do de autorização, para capturar negadas.
- Publica um integration event (`McpToolCallAuditedEvent`) no `IEventBus`. O consumidor decide onde gravar. A lib não cria tabela de auditoria por padrão, coerente com "zero código específico de consumidor".
- Campos: principal, agente (`act`), cliente OAuth, tenant, tool, decisão, motivo da negação, duração, **hash** dos argumentos. Argumento bruto só com opt-in, por risco de PII e segredo em log.
- Emitir também `Activity` e métricas via `System.Diagnostics` para OpenTelemetry, sem dependência nova.

### 3.4 Mapa de concorrência

| Solução | Modelo | Tamanho | O que não faz |
|---|---|---|---|
| SDK oficial + `[Authorize]` | Policy em código | embutido | Sem banco, sem mudança em runtime, sem auditoria, sem ponte de escopo |
| `Microsoft.AgentGovernance.Extensions.ModelContextProtocol` 5.0.0 | Política em YAML, scan de definição de tool, sanitização de resposta | 24,1 mil downloads, "Public Preview" | Política é arquivo, não por usuário em banco; sem backoffice |
| `Zero.Mcp.Extensions` 3.0.1 | Controllers viram tools; reaproveita `[Authorize]` | 1,2 mil downloads | Só o que o SDK já faz. A 3.0.1 corrigiu *bypass* de autorização em método herdado |
| `McpAuthZ.AspNetCore` 1.0.0 | Resource server OAuth: PRM, audiência, `ToolScopes` | 261 downloads | Só escopo, sem permissão por usuário; parado desde fev/2026 |
| Kong, Cerbos, gateway da Microsoft | Gateway ou serviço externo | produto | Fora do processo; infra a mais |

**Posicionamento:** in-process, permissão em banco por usuário/perfil/tenant, editável em runtime pelo backoffice, com auditoria. Nenhum dos quatro pacotes .NET cobre isso.

**Calibragem da métrica:** o maior concorrente direto em NuGet tem 24,1 mil downloads com a marca Microsoft; os independentes têm de 261 a 1,2 mil. Meta de downloads deve ser lida contra esses números.

**Lição do concorrente:** o *bypass* por método herdado do `Zero.Mcp.Extensions` vira caso de teste obrigatório aqui.

## 4. Proposta de escopo

```mermaid
flowchart LR
    A[Agente / cliente MCP] -->|Bearer token| B[JWT Bearer + PRM<br/>SDK oficial]
    B --> C[Filtro de auditoria<br/>Lumen.Mcp]
    C --> D[Filtro de autorização<br/>SDK + RequirePermission]
    D -->|escopo ∩ permissão| E[Tool]
    D -.->|negado| F[403 insufficient_scope<br/>ou Access forbidden]
    C -.->|McpToolCallAuditedEvent| G[IEventBus → consumidor]
```

### v0.1 (MVP, semanas 3 a 5)

| # | Item | Por que entra |
|---|---|---|
| M1 | `AddLumenMcp()`: uma chamada que registra filtros na ordem certa | Ordem errada = auditoria cega ou tool desprotegida |
| M2 | Convenção de code para MCP: `[RequirePermission]` sem argumento resolve para `Mcp.<nome_da_tool>` | Hoje nega sempre |
| M3 | Cobertura de tools, resources e prompts | O SDK já filtra os três |
| M4 | Auditoria de `tools/call`, permitidas e negadas, via integration event | Métrica do projeto; OWASP MCP08 |
| M5 | Ponte permissão → escopo e 403 `insufficient_scope` | Único ponto de OAuth que o SDK não resolve sozinho |
| M6 | Teste de matriz: para **cada** tool registrada, sem permissão ela some da lista e a chamada é negada | É a métrica "acesso negado por tool", automática |
| M7 | Caminho de banco exercitado (SQL Server e PostgreSQL) | Nunca foi testado com MCP |
| M8 | Exemplo executável + README do pacote | Sem isso não há download |

### Fora do MVP (explicitamente)

- Authorization server próprio.
- Scan de *tool poisoning* e *rug pull* (terreno do pacote da Microsoft).
- Gateway ou proxy.
- Servidores STDIO (a especificação de autorização não se aplica).

## 5. Ideias adicionais

Nota de 1 a 10 pelo ganho frente ao esforço (P, M, G), mesma escala de `ideias-evolucao.md`.

| # | Ideia | Nota | Esforço | Observação |
|---|---|---|---|---|
| X1 | **Modo sombra**: audita a decisão sem bloquear | 9 | P | Adoção em servidor que já está em produção; mostra o que seria negado |
| X2 | **`Lumen.Mcp.Testing`**: helper que roda a matriz de M6 no projeto do consumidor | 9 | P | Transforma a métrica em recurso do produto |
| X3 | **Startup fail-closed opt-in**: falha ao subir se houver tool sem `[RequirePermission]` nem `[AllowAnonymous]` | 9 | P | Opt-in para não violar "zero enforcement global" |
| X4 | **Agente como principal + delegação**: permissão efetiva = usuário ∩ agente, lendo o claim `act` (RFC 8693) | 8 | M | Já mapeado como F2; ataca *confused deputy* e MCP02 |
| X5 | **Helper de seed para tools**: `SeedLumenMcpToolPermission(...)` + comando que lista tools sem permissão semeada | 8 | P | Mantém "zero auto-população": diagnostica, não semeia sozinho |
| X6 | **Aba "MCP" no backoffice `/lumen`**: tools descobertas, permissão exigida, quem tem | 8 | M | Diferencial visual; nenhum concorrente tem |
| X7 | **Aprovação humana** em tool destrutiva via *elicitation* do MCP (`[RequireApproval]`) | 7 | M | Guardrail que aparece em vaga; depende do cliente suportar elicitation |
| X8 | **Permissão por argumento**: requisito dinâmico (ex.: tenant ou id no argumento) | 7 | M | A especificação prevê escopo dinâmico por argumento |
| X9 | **Escopo por tenant** nas tools, reaproveitando `ITenantScopeAccessor` (ADR-0006) | 7 | P | Já existe no núcleo |
| X10 | **Tabela "OWASP MCP Top 10 × Lumen.Mcp"** no README | 7 | P | Cobre MCP02, MCP07 e MCP08; honesto sobre o que não cobre |
| X11 | **Analyzer Roslyn**: aviso em `[McpServerTool]` sem atributo de autorização | 6 | M | Versão em tempo de build do X3 |
| X12 | **Rate limit por tool e principal** com o middleware nativo | 6 | P | Guardrail barato |
| X13 | **Diagnóstico de negação**: "falta a permissão X, perfis que a concedem: A, B" | 6 | P | Mesmo desenho de B6 |
| X14 | **Servidor MCP do próprio Lumen** ("quem pode X?") | 5 | M | Já mapeado como F5; depois do MVP |

Recomendação para a v0.1 além do MVP: **X1, X2 e X3**. São pequenos e são o que diferencia de "uma linha de configuração do SDK".

## 6. Métricas

| Métrica | Definição | Meta inicial |
|---|---|---|
| Cobertura de negação | Tools com teste "sem permissão: some da lista e chamada negada" ÷ tools registradas | 100% no Normetry, por teste de matriz |
| Auditoria de negadas | Chamadas negadas com evento emitido ÷ chamadas negadas | 100% |
| Tempo até a primeira tool protegida | Do `dotnet add package` ao primeiro 403, seguindo o README | Abaixo de 10 minutos |
| Downloads NuGet | Total do pacote novo | Referência: independentes entre 261 e 1,2 mil |
| Cobertura OWASP | Itens do MCP Top 10 endereçados com teste | MCP02, MCP07, MCP08 |
| Adoção real | Tools do Normetry em produção atrás do pacote | Todas |

## 7. Encaixe na família Lumen

- **Princípios 3.0 valem:** sem auto-população, sem enforcement global, sem acoplamento de identidade, sem código de consumidor.
- **Dependências:** `Lumen.Authorization.AspNetCore` + `ModelContextProtocol.AspNetCore`. Sem `Lumen.Modules.*`, sem `Lumen.SharedKernel`. Exige regra nova nos testes de arquitetura (seria a 13).
- **Pré-requisitos no núcleo:** A1 (`AddLumenAuthorization` registrar o event bus) e B5 (userId não `Guid`). Sem B5, token `client_credentials` de agente não funciona.
- **Mudança de convenção de code** em `Lumen.Authorization.AspNetCore` é MAJOR para quem já semeou. Por isso M2 mora no pacote novo, não no existente.
- **Versão:** começar em `0.x` (pré-release). O SDK MCP ainda quebra; `0.x` deixa quebrar junto sem gastar MAJOR.

## 8. Roteiro

| Semana | Entrega | Critério de pronto |
|---|---|---|
| 3 | Spike com banco real; M1, M2, M3; A1 e decisão sobre B5 | Tabela do teste F reproduzida com SQL Server e PostgreSQL |
| 4 | M4 (auditoria), M5 (escopo), X1 (modo sombra) | Normetry audita todas as chamadas; 403 com `scope` correto |
| 5 | M6, X2, X3, M8; `0.1.0-preview` publicado | Matriz verde no Normetry; README seguido do zero em menos de 10 minutos |

## 9. Decisões em aberto

| # | Decisão | Opções | Recomendação |
|---|---|---|---|
| D1 | Nome do pacote | `Lumen.Mcp` · `Lumen.Authorization.Mcp` | `Lumen.Mcp` para busca e pitch; o segundo é mais honesto quanto ao escopo |
| D2 | Linha de versão | Família Authorization (`authorization-v*`, nasce em 3.x) · linha própria (`mcp-v*`, nasce em 0.x) | Linha própria: desacopla das quebras do SDK MCP |
| D3 | Auditoria | Só evento · evento + sink EF opcional | Só evento no MVP |
| D4 | B5 (userId não `Guid`) | Resolver antes · MVP só com usuário humano | Resolver antes; sem isso o caso "agente" fica de fora |
| D5 | Semântica escopo × permissão | Interseção · só permissão | Interseção, com escopo opcional por tool |
| D6 | TFM | `net8.0` · `net8.0` + `net10.0` | Conferir os TFMs do SDK 2.x antes |

## 10. Riscos

| Risco | Mitigação |
|---|---|
| SDK absorve mais recursos e esvazia o pacote | Diferencial em banco, backoffice e auditoria, não no atributo |
| Pacote da Microsoft sai de preview com política por usuário | Posicionar como complementar: ele faz scan e política estática, o Lumen faz permissão dinâmica |
| Especificação muda (revisão a cada poucos meses; DCR já deprecated) | Ficar no lado resource server; delegar protocolo ao SDK |
| *Bypass* por herança ou por tool registrada dinamicamente | Herança: caso de teste explícito. Tool registrada depois da subida: o fail-closed (X3) **não** cobre; convenção sem code nela nega sempre; usar code explícito |
| Auditoria vazar PII | Hash por padrão; argumento bruto só com opt-in |
| Três semanas apertadas com o Normetry em paralelo | MVP é M1 a M8; X1 a X3 são os primeiros cortes |

## 11. A verificar antes de publicar qualquer número

- [ ] 15/37 e 20/37 vagas: origem e data do levantamento.
- [ ] Total de downloads da família no nuget.org, com data.
- [ ] Versão corrente do SDK MCP e TFMs suportados.
- [ ] Nome do parâmetro de escopo que o SDK emite (`scope` vs `scopes`).
- [ ] Recursos reais de `Microsoft.AgentGovernance.Extensions.ModelContextProtocol` (página não confirma allow/deny por tool nem auditoria).
- [ ] Revisão da especificação MCP vigente e sub-páginas não lidas (Client Registration, Security Considerations).

## 12. Como manter este documento

- Decisão tomada: mova a linha da seção 9 para o registro abaixo, com data.
- Ideia nova: entra na seção 5 com nota e esforço. Ideia aceita sobe para a seção 4.
- Fato novo: atualize a seção 3 e cite a fonte na seção 13. Fato sem fonte leva **[não verificado]**.
- Atualize "Última revisão" no topo a cada mudança.

### Registro de decisões

| Data | Decisão | Motivo |
|---|---|---|
| 2026-12-27 | Documento criado a partir do brainstorm | |
| 2026-12-27 | D1: pacote se chama `Lumen.Mcp` | Busca e pitch |
| 2026-12-27 | D2: linha de versão própria, `mcp-v*`, iniciando em `0.1.0-preview.1` | Desacopla das quebras do SDK MCP |
| 2026-12-27 | D3: auditoria só por integration event | Zero código específico de consumidor |
| 2026-12-27 | D4: MVP só com sujeito `Guid`; B5 fica para depois | Mudar o tipo do id é MAJOR na família Authorization |
| 2026-12-27 | D5: escopo ∩ permissão, via `[RequireScope]` | O SDK combina os requisitos em uma política |
| 2026-12-27 | D6: `net8.0` com SDK MCP 2.4.1 | A 2.5.0 só tem `net10.0`/`net11.0` |
| 2026-12-27 | Convenção é `Mcp.Tools.<nome>`, não `Mcp.<nome>` | Tool, prompt e resource homônimos não colidem |
| 2026-12-27 | `0.1.0-preview.1` publicada (PR #63, tag `mcp-v0.1.0-preview.1`), alvos `net8.0` e `net10.0` | Primeiro consumidor, Normetry, é `net10.0` |
| 2026-12-27 | v0.1 implementada: M1 a M4, M6, M7, X3; spec em `specs/001-lumen-mcp/` | M5 entrou como `[RequireScope]`, sem o desafio HTTP 403; X1 e X2 ficaram fora |

## 13. Fontes

- [MCP: Authorization (latest)](https://modelcontextprotocol.io/specification/latest/basic/authorization)
- [MCP C# SDK: Filters](https://csharp.sdk.modelcontextprotocol.io/v1/concepts/filters.html)
- [MCP C# SDK: Identity](https://csharp.sdk.modelcontextprotocol.io/concepts/identity/identity.html)
- [.NET Blog: Release v1.0 of the official MCP C# SDK](https://devblogs.microsoft.com/dotnet/release-v10-of-the-official-mcp-csharp-sdk/)
- [RFC 9728: OAuth 2.0 Protected Resource Metadata](https://www.rfc-editor.org/info/rfc9728)
- [OWASP MCP Top 10](https://owasp.org/www-project-mcp-top-10/)
- [OWASP MCP Security Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/MCP_Security_Cheat_Sheet)
- [Microsoft: MCP Security Gateway 1.0](https://microsoft.github.io/agent-governance-toolkit/specs/MCP-SECURITY-GATEWAY-1.0/)
- [NuGet: Microsoft.AgentGovernance.Extensions.ModelContextProtocol](https://www.nuget.org/packages/Microsoft.AgentGovernance.Extensions.ModelContextProtocol)
- [NuGet: McpAuthZ.AspNetCore](https://www.nuget.org/packages/McpAuthZ.AspNetCore)
- [NuGet: Zero.Mcp.Extensions](https://www.nuget.org/packages/Zero.Mcp.Extensions/)
- [WorkOS: What is MCP authorization](https://workos.com/blog/what-is-mcp-authorization)
- Interno: `docs/ideias-evolucao.md` (seção F), `docs/adr/0006-authz-tenant-scoped-permissions.md`, `docs/adr/0007-authz-3.0-generic-library.md`

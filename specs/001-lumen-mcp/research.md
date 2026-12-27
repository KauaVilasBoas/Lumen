# Research: Lumen.Mcp

Fontes: código-fonte do SDK `modelcontextprotocol/csharp-sdk` na tag `v2.4.1`, nuspecs no nuget.org e o código deste repositório. Lido em 2026-12-27.

## R1. Versão e TFM do SDK MCP

- **Decision**: `ModelContextProtocol.AspNetCore` **2.4.1**, projeto em `net8.0`.
- **Rationale**: a 2.5.0 (mais recente) só tem `net10.0` e `net11.0`. A 2.4.1 é a última com `net8.0`, que é o TFM de toda a solution (`Directory.Build.props`). Consumidor em .NET 10 pode subir o SDK por conta própria.
- **Alternatives considered**: multi-target `net8.0;net10.0` com duas versões do SDK (dobra a matriz de teste e o CI só instala o SDK 8); só `net10.0` (exclui a base instalada da família, toda em .NET 8).

## R2. Como o SDK autoriza

- `AddAuthorizationFilters()` registra `AuthorizationFilterSetup`. Para cada primitiva com `IAuthorizeData`, `AuthorizationPolicy` ou `IAuthorizationRequirementData` no `Metadata`, ele combina as políticas e chama `IAuthorizationService.AuthorizeAsync(user, context, policy)`.
- O **resource** passado ao handler é o `RequestContext` do MCP, não um `HttpContext`. Nas listagens é o contexto da listagem, igual para todos os itens: **um handler não sabe qual item está avaliando**.
- `IAllowAnonymous` em qualquer nível anula a checagem.
- Itens negados são removidos das listagens; chamada negada lança `McpProtocolException("Access forbidden...")`.
- Se há metadado de autorização e os filtros não foram ligados, o SDK lança `InvalidOperationException` em tempo de requisição.

## R3. Convenção de code

- **Decision**: resolver a convenção **na configuração**, não no handler. Um `IPostConfigureOptions<McpServerOptions>` troca cada primitiva que tem `RequirePermissionAttribute` sem code por um wrapper (`DelegatingMcpServerTool` / `Prompt` / `Resource`) cujo `Metadata` traz um `RequirePermissionAttribute` com o code derivado.
- **Rationale**: por R2 o handler não tem como saber o item na listagem. Com o code já materializado, o `PermissionAuthorizationHandler` existente decide sem mudança: nenhum pacote publicado é tocado.
- **Alternatives considered**: segundo `IAuthorizationHandler` que resolve pelo `MatchedPrimitive` (funciona em `tools/call`, falha em `tools/list`); mudar `PermissionAuthorizationHandler` (altera pacote publicado e continua sem resolver a listagem).

## R4. Onde a auditoria enxerga a chamada negada

- O SDK registra a checagem de `tools/call` em dois lugares: em `CallToolFilters` (pipeline comum) e, quando `AddAuthorizationFilters()` foi chamado, na posição 0 de `CallToolWithAlternateFilters` (API experimental `MCPEXP002`), que envolve o pipeline comum.
- **Decision**: determinar empiricamente, por teste, qual ponto de extensão público vê a negação, na ordem: filtro em `CallToolFilters` registrado antes dos filtros de autorização; se a negação ocorrer antes dele, filtro de mensagem de entrada. API experimental só em último caso.
- **Rationale**: o comportamento depende da ordem interna do SDK; o teste de aceitação da US2 é quem arbitra.
- **Resultado**: registrado em "Resultado da implementação" abaixo.

## R5. Entrega do registro de auditoria

- **Decision**: integration event `McpToolCallAuditedEvent` publicado em `IEventBus` (`Lumen.Modularity`).
- **Rationale**: é o mecanismo que a família já usa (`UserPermissionsChangedEvent`); mantém "zero código específico de consumidor" e não cria tabela.
- **Alternatives considered**: interface de sink própria (segundo mecanismo para o mesmo fim); tabela de auditoria no schema da lib (migration nova em pacote publicado).
- **Nota**: o consumidor precisa ter o event bus registrado (`AddEventBus`). `AddLumenMcp` não o registra para não duplicar o registro do consumidor; sem `IEventBus` no container a auditoria é ignorada.

## R6. Escopo OAuth

- **Decision**: atributo `[RequireScope]` que implementa `IAuthorizationRequirementData`, com `ScopeAuthorizationHandler` lendo os claims configurados (`scope`, `scp`), valores separados por espaço.
- **Rationale**: o SDK combina requisitos de vários atributos em uma política; "permissão E escopo" sai de graça.
- **Fora desta feature**: a resposta HTTP 403 `insufficient_scope` com `WWW-Authenticate`. A decisão acontece dentro do pipeline JSON-RPC, depois de o SDK ter começado a resposta; emitir o desafio exige middleware que leia o corpo JSON-RPC antes do SDK. Fica registrado como próxima iteração.

## R7. Fail-closed

- **Decision**: `IHostedService` que, com a opção ligada, lê `McpServerOptions` e lança `InvalidOperationException` listando as primitivas sem `IAuthorizeData`, `IAuthorizationRequirementData`, `AuthorizationPolicy` nem `IAllowAnonymous`.
- **Rationale**: hosted service roda na inicialização; validação em `PostConfigure` só dispararia na primeira requisição.

## R8. Versão e publicação

- **Decision**: `LumenMcpVersion` em `Directory.Build.props`, valor inicial `0.1.0-preview.1`; workflow `publish-mcp.yml` com tag `mcp-v*`.
- **Rationale**: o SDK MCP teve duas majors em 2026; linha própria em `0.x` permite acompanhar quebras sem gastar MAJOR da família Authorization.
- **Pendência operacional**: criar a política de Trusted Publishing para `publish-mcp.yml` no nuget.org antes da primeira tag.

## Resultado da implementação

Preenchido ao final da implementação.

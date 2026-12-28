# Research: Lumen.Mcp

Fontes: código-fonte do SDK `modelcontextprotocol/csharp-sdk` na tag `v2.4.1`, nuspecs no nuget.org e o código deste repositório. Lido em 2026-12-27.

## R1. Versão e TFM do SDK MCP

- **Decision (revista, ver R9)**: multi-target `net8.0;net10.0`. `net8.0` usa `ModelContextProtocol.AspNetCore` **2.4.1**; `net10.0` usa **2.5.0**.
- **Rationale**: a 2.5.0 só tem `net10.0` e `net11.0`; a 2.4.1 é a última com `net8.0`. O primeiro consumidor (Normetry) é `net10.0`, e a família Lumen instalada é `net8.0`.
- **Decisão original, descartada**: só `net8.0` com 2.4.1. Entregava um pacote nunca compilado nem testado contra o SDK que o Normetry vai usar.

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
- **Publicação**: política de Trusted Publishing criada para `publish-mcp.yml`, restrita ao pacote `Lumen.Mcp`; `0.1.0-preview.1` publicada em 2026-12-27 pela tag `mcp-v0.1.0-preview.1`.

## R9. Compatibilidade com o consumidor .NET 10 (Normetry)

Levantado em `C:/Projetos/Normetry`: `net10.0`, EF Core 10.0.15, `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.4, JWT Bearer com Keycloak (o `sub` é UUID, portanto `Guid`).

- **Decision**: `Lumen.Mcp` e `Lumen.Mcp.Tests` em `net8.0;net10.0`. Versões por alvo em `Directory.Packages.props`, condicionadas a `$(TargetFramework)`. No alvo `net10.0` o projeto de testes referencia os providers EF Core 10, para rodar os assemblies `net8.0` de `Lumen.Authorization` sobre EF Core 10, como acontecerá no Normetry.
- **Resultado**: 54/54 testes em cada alvo, incluindo SQL Server e PostgreSQL reais com EF Core 10. Versões carregadas conferidas nos binários: `net8.0` = EF Core 8.0.15 + SDK MCP 2.4.1; `net10.0` = EF Core 10.0.15 + SDK MCP 2.5.0.
- **Consumidor de pacote**: projeto `net10.0` descartável referenciando `Lumen.Mcp` 0.1.0-preview.1 de um feed local e o resto do nuget.org (`Lumen.Authorization*` 3.0.0, `Lumen.Modularity` 1.0.0) compila com 0 avisos. Só build; a execução é coberta pelos testes acima.
- **Auditoria NuGet**: projetos `net10.0` auditam dependências transitivas. Isso expôs `System.Text.Json` 10.0.13 (trazido pelo SDK MCP 2.4.1 em `net8.0`), corrigido com referência direta à 10.0.16, e `SSH.NET` via Testcontainers 4.4.0, corrigido subindo para 4.17.0.
- **Aviso para o consumidor**: `Lumen.Authorization` 3.0.0 traz `Microsoft.Data.SqlClient` 5.1.6, que puxa `Microsoft.Bcl.Cryptography` 10.0.2 (advisory GHSA-jhxf-6qff-p2jg). Com `TreatWarningsAsErrors` o consumidor precisa referenciar `Microsoft.Bcl.Cryptography` 10.0.16. Corrigir na origem exige release da família Authorization.
- **CI**: `ci.yml` e `publish-mcp.yml` passam a instalar os SDKs 8 e 10.

## R10. Correções do code review e do security review (2026-12-27)

Security review: nenhum achado com confiança alta. Code review: 9 achados; tratamento:

| Achado | Tratamento |
|--------|------------|
| Montagem do evento fora do `try` podia trocar o resultado da tool por exceção | Corrigido: montagem dentro do `try`, leitura defensiva de `params`, sem publicação dupla |
| Chamada cancelada ficava sem registro | Corrigido: publicação com `CancellationToken.None` |
| Falha não relacionada a autorização auditada como `Denied` | Corrigido: `Denied` só para a recusa do SDK |
| `[RequireScope("a b")]` aceito e nunca atendido | Corrigido: o construtor rejeita escopo com espaço |
| `scp` remapeado pelo JwtBearer não era lido | Corrigido: claim mapeado incluído nos padrões |
| Entrada do workflow interpolada no shell | Corrigido em `publish-mcp.yml`: valores por `env` e validação SemVer |
| Fail-closed não cobre primitiva adicionada depois da subida | Documentado como limite (README e `CLAUDE.md`). Rejeitar em tempo de execução exigiria interceptar as coleções do SDK |
| Convenção não cobre primitiva adicionada depois | Documentado. Falha fechada: nega sempre |
| `ArgumentsHash` sem salt | Documentado como identificador de correlação. HMAC com chave configurável fica para depois, por adicionar API pública |

## Resultado da implementação

- **R4 (auditoria da negação)**: um filtro em `CallToolFilters` **não** vê a chamada negada; o teste `DeniedCall_PublishesDeniedEventAndToolDoesNotExecute` falhou com essa abordagem. O SDK nega em `CallToolWithAlternateFilters`, que envolve o pipeline comum. Solução adotada, só com API estável: o filtro de tool marca `context.Items` e audita as chamadas autorizadas; um filtro de mensagem de entrada (`Filters.Message.IncomingFilters`) envolve tudo e publica `Denied` quando a marca não existe. `MessageContext.Items` e `RequestContext.Items` são o mesmo dicionário. Nenhuma API `MCPEXP*` é usada.
- **Limite de R4, corrigido após o code review**: o filtro de mensagem reportava `Denied` para qualquer `tools/call` que não chegasse ao filtro de tool. Agora só reporta quando a exceção é a recusa de autorização do SDK (`McpProtocolException` com `McpErrorCode.InvalidRequest`); requisição malformada nunca é reportada como `Denied` (coberto por teste com três corpos malformados).
- **R3 (convenção)**: confirmado. `ToolCollection`, `PromptCollection` e `ResourceCollection` já estão preenchidas no `PostConfigure`.
- **Herança e classe**: método herdado de classe base e atributo na classe da tool continuam protegidos no SDK 2.4.1 (casos `inherited_tool` e `class_protected_tool` da matriz).
- **US5**: SQL Server e PostgreSQL passam com o serviço real de permissões, incluindo concessão em runtime (`SetProfilePermissionsCommand`) refletida na listagem seguinte, e a tabela de permissões vazia após a subida do host.
- **Compatibilidade**: `Lumen.Authorization*` publicado na 3.0.0 tem a mesma API usada aqui; não há diferença de código entre a tag `authorization-v3.0.0` e a `main` nesses projetos.
- **Verificação final (2026-12-27)**: `dotnet build Lumen.sln` com 0 avisos e 0 erros; `dotnet test Lumen.sln --filter "Category!=ExternalApi"` com 503 testes aprovados, sendo 61 de `Lumen.Mcp.Tests` em cada alvo (`net8.0` e `net10.0`); `dotnet pack src/Lumen.Mcp` gera `Lumen.Mcp.0.1.0-preview.1.nupkg`.
- **Incidente de ferramenta**: o script `update-agent-context` do Spec Kit substituiu o `CLAUDE.md` da raiz inteiro pelo bloco gerenciado. O arquivo foi restaurado e os hooks `after_specify`/`after_plan` desligados em `.specify/extensions.yml`.

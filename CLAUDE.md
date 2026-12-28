# Lumen

Plataforma de identidade e autorização (.NET 8) construída como **monolito modular** com DDD e CQRS. O repositório entrega três coisas:

- **Bibliotecas publicadas no NuGet**: famílias `Lumen.Authorization*`, `Lumen.Identity*`, `Lumen.Mcp` e `Lumen.Modularity`.
- **API REST** (`Lumen.Api`) para autenticação/identidade.
- **Backoffice MVC** (`Lumen.Backoffice`) para administração.

## Como este contexto está organizado

Este arquivo carrega em toda sessão e contém só o que vale para o repositório inteiro. O detalhe de cada área fica no `CLAUDE.md` da própria pasta, carregado sob demanda quando um arquivo daquela pasta é lido ou editado.

| Onde | O que contém |
|------|--------------|
| `CLAUDE.md` (este) | Princípios, stack, mapa da solução, convenções globais, comandos |
| `<pasta>/CLAUDE.md` | Regras específicas daquela pasta |
| `.claude/rules/*.md` | Regras compartilhadas por pastas irmãs, escopadas por `paths:` |
| `.claude/settings.json` | Permissões e hooks do time (versionado) |
| `.claude/hooks/` | Scripts dos hooks; regra rígida vira hook, não parágrafo |

Ao adicionar uma regra: se vale para o repositório todo, entra aqui; se vale para uma pasta, entra no `CLAUDE.md` dela. Mantenha cada arquivo abaixo de 200 linhas.

## Princípios

1. **Publicado é contrato.** Projeto com `<IsPackable>true</IsPackable>` tem superfície pública regida por SemVer e clientes externos em produção. Confira o `.csproj` antes de mudar qualquer arquivo.
2. **Fronteira de módulo é inviolável.** Módulos conversam só por `*.Contracts` + `IEventBus`. Zero dependência de internals entre módulos.
3. **CQRS com MediatR.** Controller despacha, handler decide. Command e Query nunca se misturam.
4. **Código self-documenting, sem comentários.** Nomes comunicam a intenção. Comentários existentes são legado; não os replique.
5. **Nada hardcoded.** Todo literal (mensagens, limites, chaves, templates) vem de `SharedKernel/Constants`. Se não existir, crie a constante lá.
6. **Permissões só no banco.** Semeadas via migration EF, nunca códigos inline.
7. **Segredos fora do repositório.** User Secrets ou variáveis de ambiente.
8. **Warning quebra o build.** `Nullable` e `TreatWarningsAsErrors` estão ligados. Trate o warning, não o suprima.

## Stack

| Área | Tecnologia |
|------|-----------|
| Runtime | .NET 8 (`net8.0`, `LangVersion=latest`, `Nullable=enable`, `ImplicitUsings=enable`, `TreatWarningsAsErrors=true`) |
| Web | ASP.NET Core 8 (API REST + MVC) |
| CQRS / validação | MediatR, FluentValidation |
| Persistência | EF Core 8, SQL Server e PostgreSQL; leitura com `AsNoTracking` |
| AuthN | JWT Bearer na API, Cookie Auth no Backoffice |
| Senhas / cache / e-mail | BCrypt.Net-Next, Memory + Redis, MailKit |
| Jobs / logs / docs | Hangfire, Serilog, Swashbuckle |
| Testes | xUnit, NSubstitute, FluentAssertions, NetArchTest, Testcontainers |

Versões ficam em `Directory.Packages.props` (Central Package Management). **Nunca** fixe versão de dependência em `.csproj`.

## Mapa da solução (`Lumen.sln`)

```
src/
  BuildingBlocks/Lumen.Modularity/     PUBLICADO  IModule, [Module], AddModules/MapModules, IEventBus
  SharedKernel/Lumen.SharedKernel/     interno    Constants, Exceptions, Persistence, Util
  Modules/Identity/                    interno    módulo vertical, schema identity.*
  Modules/Audit/                       interno    módulo vertical, schema audit.*
  Lumen.Authorization*/  (6 projetos)  PUBLICADO  lib genérica de autorização
  Lumen.Identity*/       (4 projetos)  PUBLICADO  lib genérica de identidade
  Lumen.Mcp/                           PUBLICADO  autorização por permissão para servidores MCP (pré-release)
  Lumen.Infrastructure/                interno    opções cross-cutting mínimas
  Lumen.Api/                           interno    host da API REST
  Presentation/Lumen.Backoffice/       interno    host do Backoffice MVC
  Jobs/Lumen.Jobs/                     interno    Hangfire
tests/                                 suítes por projeto; ver tests/CLAUDE.md
docs/                                  ADRs, specs, notas de release
specs/                                 Spec Kit: spec, plan e tasks por feature
.github/workflows/                     CI e publicação NuGet
```

Fora da solution (legado, não evoluir): `src/Infrastructure/`, `src/Migrations/`, `src/Application/`, `src/Domain/` e `tests/Lumen.IntegrationTests/`.

## Publicado vs interno

- **Publicado** (`IsPackable=true` + `PackageId`): mude só o interno (corpo de método, membro `private`/`internal`, constante). Assinatura pública, membro `public` ou schema de banco só mudam com bump de versão conforme SemVer.
- **Interno** (todo o resto): livre para refatorar.
- **Duplicação conhecida:** `src/Lumen.Identity` (lib publicada) e `src/Modules/Identity/Lumen.Modules.Identity` (módulo interno) são cópias independentes do mesmo domínio. Os hosts deste repositório rodam o **módulo**; clientes externos consomem a **lib**. Uma correção de domínio pode precisar ser feita nos dois lados.

## Versionamento (SemVer)

- Cada família tem linha de versão e tag próprias: `authorization-v<x.y.z>`, `identity-v<x.y.z>` e `mcp-v<x.y.z>`. As versões-fonte ficam em `Directory.Build.props` (`LumenAuthorizationVersion`, `LumenIdentityVersion`, `LumenMcpVersion`).
- MAJOR para quebra de API pública ou de schema; MINOR para adição compatível; PATCH para correção sem mudança de API.
- Mudança que não toca pacote publicado (docs, CI, hosts, módulos internos) **não** gera versão nem tag.
- O processo de release está em `.github/CLAUDE.md`.

## Segurança

- Tokens de reset/confirmação são guardados e consultados por **hash SHA-256**; o token bruto nunca é persistido.
- Troca ou reset de senha **revoga todos os refresh tokens ativos**.
- O `userId` vem do claim `sub` do JWT, nunca de input do cliente.
- Fluxos de e-mail (forgot/resend) respondem de forma uniforme para evitar enumeração de conta.

## Git e processo

- **Nunca commitar direto na `main`.** Crie uma branch a partir da `main`. Um hook bloqueia o commit na `main`.
- **Commits atômicos** em **Conventional Commits**. Separe `feat` / `test` / `docs` / `refactor`.
- **Nunca** adicionar trailer `Co-Authored-By` de IA. Um hook bloqueia.
- **Nenhuma atribuição a IA, em lugar nenhum.** Nada de "Generated with ...", link de ferramenta de IA ou menção ao assistente em commit, título ou corpo de PR, comentário, issue, release notes ou tag. Vale também quando o corpo vai por arquivo (`--body-file`). O hook barra o caso inline; o resto é disciplina.
- **Atualize o `CHANGELOG.md`** em `[Unreleased]`, seguindo os commits `docs(changelog)` existentes.
- **Título e descrição de PR em inglês**, como as mensagens de commit. A documentação interna (`CLAUDE.md`, specs, CHANGELOG) segue em português.
- Não faça push nem abra PR sem ser solicitado. `api.github.com` está bloqueada no ambiente: abra PR pelo navegador via link `pull/new`, com o corpo pronto.

## Fluxo de trabalho

Explorar, planejar, codar, verificar, commitar. Feature nova segue o Spec Kit (`/speckit-specify`, `/speckit-plan`, `/speckit-tasks`, `/speckit-implement`) com TDD; a constituição está em `.specify/memory/constitution.md`. Não rode o script `update-agent-context`: ele já apagou este arquivo uma vez. Antes de declarar uma tarefa concluída, rode o build e as suítes afetadas e reporte o resultado real. Testes de integração exigem Docker; quando não rodarem localmente, declare isso.

## Comandos

```bash
dotnet build Lumen.sln                                  # build (warnings = erro)
dotnet test Lumen.sln --filter "Category!=ExternalApi"  # todas as suítes da solution, como no CI
dotnet test tests/<Projeto>                             # uma suíte
```

Comandos de migration ficam no `CLAUDE.md` de cada pasta de migrations.

> Decisões arquiteturais não cobertas aqui são definidas durante o desenvolvimento. Ao encontrar um caso novo, proponha uma abordagem com o trade-off, confirme, e então atualize o `CLAUDE.md` da pasta correspondente.

<!-- SPECKIT START -->
For additional context about technologies to be used, project structure,
shell commands, and other important information, read the current plan
at specs/001-lumen-mcp/plan.md
<!-- SPECKIT END -->

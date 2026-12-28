# CI e release (`.github/workflows`)

| Workflow | Gatilho | Faz |
|----------|---------|-----|
| `ci.yml` | push e PR para `main` | SDKs .NET 8 e 10; restore, build Release, `dotnet test Lumen.sln` sem `Category=ExternalApi` |
| `publish-authorization.yml` | tag `authorization-v*`, dispatch | publica os 6 pacotes `Lumen.Authorization*` |
| `publish-identity.yml` | tag `identity-v*`, dispatch | publica os 4 pacotes `Lumen.Identity*` |
| `publish-mcp.yml` | tag `mcp-v*`, dispatch | publica `Lumen.Mcp` |
| `publish-migrations.yml` | dispatch | patch isolado de pacote de migrations |
| `publish-nuget.yml` | dispatch | publica `Lumen.Modularity` |

- O workflow de família deriva a versão do nome da tag e a passa via `-p:Lumen<Família>Version=`.
- Publicação usa **Trusted Publishing (OIDC)**, sem secret: `permissions: id-token: write` + `NuGet/login@v1`. Cada arquivo de workflow precisa de uma política própria no nuget.org **antes** do primeiro push de tag. Não adicione API key.

## Release de uma família (só quando solicitado)

1. Confira o que mudou em pacote publicado: `git diff --name-only <última-tag-da-família>..origin/main -- src/Lumen.Identity* src/Lumen.Authorization* src/SharedKernel`.
2. Feche `[Unreleased]` em seção versionada no `CHANGELOG.md` (uma por família).
3. Bump em `Directory.Build.props`.
4. `dotnet pack` local com a versão nova para validar.
5. Commit, push, PR, merge na `main`.
6. Tag anotada na `main` mergeada (`authorization-v<x.y.z>` / `identity-v<x.y.z>` / `mcp-v<x.y.z>`) e push. `Lumen.Identity` depende de `Lumen.Authorization`: quando as duas saem juntas, a tag de authorization vai primeiro.
7. Crie a GitHub Release a partir da tag (tag não cria Release).

## Armadilhas

- **`Lumen.Mcp` depende de `Lumen.Authorization.AspNetCore`** na versão de `LumenAuthorizationVersion`. Essa versão precisa estar no nuget.org antes da tag `mcp-v*`.
- **A política de Trusted Publishing de `publish-mcp.yml` é restrita ao pacote `Lumen.Mcp`.** Um pacote novo publicado por esse workflow precisa entrar no padrão da política antes da tag.
- **`<Version>` literal em `.csproj` de família:** o `-p:` do workflow não sobrescreve, o pacote sai com a versão antiga e o `--skip-duplicate` descarta em silêncio. Use `$(Lumen<Família>Version)`.
- **Patch de um único pacote:** não use tag de família (republica a família toda). Use `publish-migrations.yml`.
- `api.github.com` está bloqueada no ambiente local: PR e Release pelo navegador.

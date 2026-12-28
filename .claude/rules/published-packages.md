---
paths:
  - "src/Lumen.Authorization*/**"
  - "src/Lumen.Identity*/**"
  - "src/BuildingBlocks/Lumen.Modularity/**"
  - "src/Lumen.Mcp/**"
---

# Pacotes publicados no NuGet

Você está em um projeto `IsPackable=true`. Há clientes externos em produção.

- **Superfície pública é contrato (SemVer).** Não mude assinatura, não remova nem renomeie tipo ou membro `public`, não mude comportamento observável sem bump de versão.
- **Livre para mudar:** corpo de método, membro `private`/`internal`, constante interna.
- **Tipo novo nasce `internal`.** Só torne `public` o que o consumidor precisa chamar.
- **Schema de banco é contrato.** Nunca edite migration já publicada; crie uma nova. Mudança de schema incompatível é MAJOR.
- **Que bump:** quebra de API ou schema = MAJOR; adição compatível = MINOR; correção sem mudança de API = PATCH.
- **Versão da família** fica em `Directory.Build.props` (`LumenAuthorizationVersion`, `LumenIdentityVersion`, `LumenMcpVersion`). Não fixe `<Version>` literal em `.csproj` de família: o workflow não sobrescreve versão fixa e o `--skip-duplicate` descarta o pacote em silêncio.
- **Sem dependência de código interno** que não vá no pacote. `ProjectReference` para projeto não publicado precisa de `PrivateAssets="all"` e do DLL embutido, senão o restore do consumidor falha com `NU1101`.
- Toda mudança visível ao consumidor entra no `CHANGELOG.md` em `[Unreleased]`. Quebra vai em `### Breaking Changes` com o caminho de migração.
- Não faça bump, tag nem publicação sem ser solicitado. Processo em `.github/CLAUDE.md`.

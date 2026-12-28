# Docs

| Pasta / arquivo | Conteúdo |
|-----------------|----------|
| `adr/NNNN-titulo-em-kebab.md` | Architecture Decision Records, numeração sequencial de 4 dígitos |
| `spec/NNNN-titulo.md` | Especificações de contrato (ex.: SPEC-0001, Authorization 3.0) |
| `releases/release-<família>-<versão>.md` | Notas de release por família |
| `lumen-mcp.md` | Brief vivo do `Lumen.Mcp`: decisões, roadmap, riscos |
| `nuget-readme.md`, `identity-nuget-readme.md`, `mcp-nuget-readme.md` | READMEs embutidos nos pacotes NuGet; o consumidor lê no nuget.org |
| `authz.md`, `authz-library.md`, `configuration.md`, `security.md` | Guias |

## Regras

- **ADR aceito é imutável.** Decisão que muda vira ADR novo que referencia e substitui o anterior.
- ADR novo: próximo número livre; contexto, decisão, trade-offs (ganhos e perdas), consequências.
- README de pacote NuGet descreve só a API pública da versão corrente. Mudou a API, atualize o README no mesmo PR.
- Exemplo de código em doc precisa compilar contra a API atual.
- `CHANGELOG.md` (raiz) segue Keep a Changelog: entradas em `[Unreleased]`; ao fechar release, uma seção por família (`[Authorization x.y.z]`, `[Identity x.y.z]`).

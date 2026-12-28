# Lumen Constitution

Fonte normativa: `CLAUDE.md` da raiz e o `CLAUDE.md` de cada pasta. Este arquivo destila o que vira gate no fluxo do Spec Kit. Em conflito, o `CLAUDE.md` prevalece e este arquivo é corrigido.

## Core Principles

### I. Publicado é contrato

Projeto com `<IsPackable>true</IsPackable>` tem superfície pública regida por SemVer e clientes externos em produção. Tipo novo nasce `internal`; só é `public` o que o consumidor precisa chamar. Assinatura pública, comportamento observável e schema de banco só mudam com bump de versão. Nenhum bump, tag ou publicação sem solicitação explícita.

### II. Fronteiras de dependência verificadas por teste

Módulos conversam só por `*.Contracts` + `IEventBus`. As famílias publicadas não dependem de `Lumen.Modules.*` nem de `Lumen.SharedKernel`. Toda fronteira nova ganha uma regra em `tests/Lumen.ArchitectureTests`. Violação se corrige na dependência, nunca no teste.

### III. Test-First (NÃO NEGOCIÁVEL)

TDD: o teste é escrito antes, executado e visto falhar pelo motivo certo; só então vem a implementação. Toda feature tem teste do comportamento público e dos caminhos de negação. Teste falhando não é apagado, pulado nem afrouxado.

### IV. Biblioteca de autorização genérica

Para a família de autorização valem os quatro zeros: zero auto-população (a lib não semeia permissões), zero enforcement global (só barra onde há atributo), zero acoplamento de identidade (lê o id de um claim), zero código específico de consumidor. Comportamento que restringe por padrão só entra como opt-in.

### V. Código self-documenting, nada hardcoded, simplicidade

Sem comentários em código novo; nomes comunicam a intenção. Todo literal vira constante nomeada (em `SharedKernel/Constants` nos projetos internos; em constantes do próprio projeto nas famílias publicadas, que não podem depender do SharedKernel). `Nullable` e `TreatWarningsAsErrors` ligados: warning se trata, não se suprime. A menor solução que atende ao requisito vence; abstração sem segundo uso não entra.

## Restrições adicionais

- Stack: .NET 8, ASP.NET Core 8, EF Core 8; versões de dependência só em `Directory.Packages.props`.
- Segredos fora do repositório. Dados de auditoria não carregam argumento bruto nem token por padrão.
- Permissões existem só no banco, semeadas por migration do consumidor.

## Fluxo de desenvolvimento

- Nunca commitar na `main`. Commits atômicos em Conventional Commits, separando `feat` / `test` / `docs` / `refactor`. Sem trailer `Co-Authored-By`.
- `CHANGELOG.md` atualizado em `[Unreleased]`.
- Antes de declarar concluído: `dotnet build Lumen.sln` e as suítes afetadas, com o resultado real reportado. Teste que exige Docker e não rodou é declarado.
- Pasta nova ganha `CLAUDE.md` próprio; regra nova entra no `CLAUDE.md` da pasta a que pertence.

## Governance

Esta constituição é verificada no "Constitution Check" de cada `plan.md`. Desvio precisa de justificativa registrada em "Complexity Tracking". Emenda: alterar primeiro o `CLAUDE.md` correspondente, depois este arquivo, com bump de versão (MAJOR para remoção ou redefinição de princípio, MINOR para princípio novo, PATCH para esclarecimento).

**Version**: 1.0.0 | **Ratified**: 2026-12-27 | **Last Amended**: 2026-12-27

# Lumen.IntegrationTests (FORA DA SOLUTION)

Testes de endpoint via `WebApplicationFactory` + Testcontainers (SQL Server + Redis). **Exigem Docker.**

- Removido temporariamente de `Lumen.sln`: precisa ser reescrito para os `DbContext` por módulo (`IdentityDbContext`, `AuditDbContext`) em vez do legado `LumenDbContext`. O CI não o executa.
- A branch `feat/integration-tests-modular` contém uma reescrita ainda não mergeada. Confira o estado dela antes de começar do zero.
- Não declare um endpoint "coberto por integração" com base nesta pasta enquanto ela estiver fora da solution.

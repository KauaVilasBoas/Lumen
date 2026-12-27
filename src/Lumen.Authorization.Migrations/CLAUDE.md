# Lumen.Authorization.Migrations (SQL Server)

Migrations do schema da lib para SQL Server, aplicadas por `LumenAuthorizationMigrationsHostedService`. Também expõe os helpers `SeedLumenPermissionGroup` / `SeedLumenPermission` (`MigrationBuilderExtensions`) usados pelas migrations do consumidor.

- **Nunca edite migration já publicada.** Crie uma nova.
- A lib não semeia permissão alguma nas próprias migrations.
- Mudança de modelo exige migration equivalente em `Lumen.Authorization.Migrations.PostgreSQL`.
- Os helpers `SeedLumen*` são API pública: assinatura segue SemVer.

```bash
dotnet ef migrations add <Nome> \
  -p src/Lumen.Authorization.Migrations \
  -s src/Lumen.Authorization.Migrations

dotnet test tests/Lumen.Authorization.Migrations.Tests
```

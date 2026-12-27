# Lumen.Identity.Migrations (SQL Server)

Migrations do schema `identity.*` da lib publicada, para SQL Server, aplicadas por `LumenIdentityMigrationsHostedService`. Migrations em `EfMigrations/`.

- **Nunca edite migration já publicada.** Crie uma nova.
- Mudança de modelo exige migration equivalente em `Lumen.Identity.Migrations.PostgreSQL`.
- Não confundir com `src/Modules/Identity/Lumen.Modules.Identity.Migrations` (módulo interno).

```bash
dotnet ef migrations add <Nome> \
  -p src/Lumen.Identity.Migrations \
  -s src/Lumen.Identity.Migrations
```

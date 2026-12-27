# Lumen.Identity.Migrations.PostgreSQL

Migrations do schema `identity.*` da lib publicada, para PostgreSQL (snake_case). Migrations em `EfMigrations/`.

- **Nunca edite migration já publicada.** Crie uma nova.
- Mantenha paridade com `Lumen.Identity.Migrations` (SQL Server).
- `<Version>` deve continuar `$(LumenIdentityVersion)`. Versão literal aqui já causou pacote publicado com dependência não restaurável (ver `[Identity 1.0.2]` no CHANGELOG).

```bash
dotnet ef migrations add <Nome> \
  -p src/Lumen.Identity.Migrations.PostgreSQL \
  -s src/Lumen.Identity.Migrations.PostgreSQL
```

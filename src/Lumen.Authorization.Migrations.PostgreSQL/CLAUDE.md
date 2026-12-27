# Lumen.Authorization.Migrations.PostgreSQL

Migrations do schema da lib para PostgreSQL.

- **Nunca edite migration já publicada.** Crie uma nova.
- Mantenha paridade com `Lumen.Authorization.Migrations` (SQL Server): toda mudança de modelo gera migration nos dois.
- Em filtro de índice e SQL cru, coloque identificadores entre aspas duplas (ex.: `"IsDeleted"`); o PostgreSQL converte para minúsculas o que não está entre aspas.
- **Atenção:** o `.csproj` tem `<Version>` literal, herdado de um patch isolado. No próximo release da família, volte para `$(LumenAuthorizationVersion)`.

```bash
dotnet ef migrations add <Nome> \
  -p src/Lumen.Authorization.Migrations.PostgreSQL \
  -s src/Lumen.Authorization.Migrations.PostgreSQL
```

# Lumen.Authorization (núcleo)

Núcleo da lib: domínio (`Profile`, `Permission`, `PermissionProfile`, `UserProfile`, `GroupPermission`), handlers, `LumenAuthorizationDbContext` e o umbrella `AddLumenAuthorization`.

- **Sem ASP.NET Core.** Nada de `Microsoft.AspNetCore.*` aqui; o que precisa de HTTP vai em `Lumen.Authorization.AspNetCore`.
- Suporta SQL Server e PostgreSQL (`DatabaseProvider`). Mudança de modelo exige migration nos **dois** projetos de migrations.
- Sem tabela de usuários: o usuário é só um ID lido via `IUserIdAccessor`.
- Opções em `LumenAuthorizationOptions` (ex.: `UserIdClaimType`).

```bash
dotnet test tests/Lumen.Authorization.Tests
```

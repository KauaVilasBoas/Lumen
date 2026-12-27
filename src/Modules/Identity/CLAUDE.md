# Módulo Identity

Módulo interno de identidade que os hosts deste repositório rodam. Schema `identity.*`, `IdentityDbContext`.

- **Não é o pacote `Lumen.Identity`.** `src/Lumen.Identity` é a lib publicada, com cópia própria do domínio. Refatoração aqui não chega ao NuGet. Correção de domínio: avalie replicar em `src/Lumen.Identity`.
- Tabelas: Users, RefreshTokens, Tokens, Profiles, Permissions, UserProfiles, GroupPermissions, PermissionProfiles.
- `Lumen.Modules.Identity.Contracts` expõe os integration events e `IUserPermissionService`. Mudar um event quebra quem consome (hoje, o módulo Audit).
- Domain, Application, Infrastructure e Persistence são `internal`. Os testes enxergam via `InternalsVisibleTo`.
- `IdentityModule.cs` é o único ponto de registro de DI do módulo.

## Segurança

- Token de reset/confirmação: gere com `RandomNumberGenerator` + base64url, persista só o hash SHA-256.
- Senha via BCrypt. Troca ou reset revoga todos os refresh tokens ativos.
- Forgot/resend respondem igual para conta existente e inexistente.

## Migration

```bash
dotnet ef migrations add <Nome> \
  -p src/Modules/Identity/Lumen.Modules.Identity.Migrations \
  -s src/Modules/Identity/Lumen.Modules.Identity.Migrations
```

## Testes

```bash
dotnet test tests/Lumen.Modules.Identity.Tests
```

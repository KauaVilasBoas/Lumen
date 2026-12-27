# Lumen.Authorization.AspNetCore

Enforcement no pipeline do ASP.NET Core: `RequirePermissionAttribute` (`IAuthorizationRequirementData`), `PermissionPolicyProvider`, `PermissionAuthorizationHandler`, `ClaimsUserIdAccessor`.

- Enforcement só onde há `[RequirePermission]`. Não registre filtro, convenção ou policy global.
- `[RequirePermission]` sem argumento resolve para `Controller.Action` via `ControllerNameNormalizer`. Mudar essa convenção muda os codes que os consumidores já semearam: é MAJOR.
- O userId vem do claim configurado em `LumenAuthorizationOptions.UserIdClaimType`.

```bash
dotnet test tests/Lumen.Authorization.AspNetCore.Tests
```

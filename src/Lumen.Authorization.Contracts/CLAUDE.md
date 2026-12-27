# Lumen.Authorization.Contracts

Contratos públicos da lib: interfaces (`IUserPermissionService`, `IUserIdAccessor`, `IUserDirectory`, `IAuthorizationUserSource`, `ITenantScopeAccessor`) e integration events.

- Depende **só** de `Lumen.Modularity`.
- É a superfície mais sensível da família: todo tipo aqui é `public` e implementado ou consumido por código de terceiros.
- Adicionar membro a uma interface existente quebra quem a implementa: é MAJOR. Prefira uma interface nova.

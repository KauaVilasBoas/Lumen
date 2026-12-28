# Lumen.Authorization — guia do consumidor

Como integrar a biblioteca de autorização do Lumen (3.x) em uma aplicação ASP.NET Core. O contrato completo está em [SPEC-0001](spec/0001-lumen-authorization-3.0-generic.md).

## Princípios da 3.0

1. **Zero auto-população.** A lib cria o schema e mais nada. Permissões, grupos e perfis são seus.
2. **Zero enforcement global.** Só barra onde há `[RequirePermission]`.
3. **Zero acoplamento de identidade.** Não há tabela de usuários; o id é um `Guid` lido de um claim.
4. **Zero código específico de consumidor.**

A máquina de discovery e sincronização das versões 1.x e 2.x foi removida na 3.0. `AddLumenAuthorizationDiscovery()`, `PermissionCatalogMode` e `SystemProfiles` não existem mais.

## Banco de dados

SQL Server (padrão) e PostgreSQL. Uma connection string nula, vazia ou que não seja do provider configurado causa `ArgumentException` no startup, de propósito, para falhar cedo.

A lib é dona do schema `Lumen`. As migrations são aplicadas na inicialização por um hosted service, salvo `ApplyMigrationsOnStartup = false`.

## Pacotes

| Pacote | Papel |
|---|---|
| `Lumen.Authorization.AspNetCore` | `[RequirePermission]`, policy provider e o umbrella `AddLumenAuthorization()` (núcleo + enforcement + migrations de SQL Server) |
| `Lumen.Authorization` | Núcleo: domínio, Commands/Queries, persistência EF Core, cache de permissões |
| `Lumen.Authorization.Contracts` | Interfaces públicas (`IUserPermissionService`, `IUserIdAccessor`, `ITenantScopeAccessor`, `IUserDirectory`, `IAuthorizationUserSource`) e eventos |
| `Lumen.Authorization.Migrations` | Migrations de SQL Server e helpers `SeedLumenPermission*` |
| `Lumen.Authorization.Migrations.PostgreSQL` | Migrations de PostgreSQL e os mesmos helpers |
| `Lumen.Authorization.Backoffice` | Razor Class Library com as telas de perfis, permissões e atribuições |
| `Lumen.Mcp` | Opcional. As mesmas permissões em servidores MCP; ver [README do pacote](mcp-nuget-readme.md) |

## Wiring em `Program.cs`

```csharp
using Lumen.Authorization.AspNetCore;
using Lumen.Modularity;

builder.Services.AddLumenAuthorization(connectionString, options =>
{
    options.ApplyMigrationsOnStartup = true;      // padrão
    options.RedisConnectionString = "...";        // opcional; sem ele, cache em memória
    options.UserIdClaimType = "sub";              // padrão: ClaimTypes.NameIdentifier
});

builder.Services.AddEventBus(
    typeof(Lumen.Authorization.LumenAuthorizationOptions).Assembly,
    typeof(Program).Assembly);

builder.Services.AddLumenBackoffice();            // opcional

app.UseStaticFiles();                             // serve _content/Lumen.Authorization.Backoffice/
app.UseAuthentication();
app.UseAuthorization();
app.MapLumenBackoffice("/lumen");                 // opcional
```

Dois pontos que quebram a primeira integração:

- **`AddEventBus` é obrigatório.** `AddLumenAuthorization` não registra o `IEventBus`. Passe o assembly da lib: é ele que registra o handler que apaga o cache de permissões quando um perfil ou atribuição muda.
- **Importe `Lumen.Authorization.AspNetCore`, não `Lumen.Authorization`.** Os dois namespaces declaram `AddLumenAuthorization` com a mesma assinatura; com os dois importados o compilador acusa `CS0121`. Use o nome completo para tipos do núcleo, como no exemplo de PostgreSQL.

### PostgreSQL

```csharp
using Lumen.Authorization.AspNetCore;
using Lumen.Authorization.Migrations.PostgreSQL;

builder.Services.AddLumenAuthorization(connectionString, options =>
{
    options.Provider = Lumen.Authorization.DatabaseProvider.PostgreSQL;
});
builder.Services.AddLumenAuthorizationPostgresMigrations();
```

Exige o pacote `Lumen.Authorization.Migrations.PostgreSQL`.

Pela sobrecarga com `IConfiguration`, o provider vem de `Database:Provider`, a connection string de `ConnectionStrings:DefaultConnection` e o Redis de `ConnectionStrings:Redis`.

## `LumenAuthorizationOptions`

| Propriedade | Padrão | Descrição |
|---|---|---|
| `Provider` | `SqlServer` | `SqlServer` ou `PostgreSQL` |
| `ApplyMigrationsOnStartup` | `true` | Aplica as migrations do schema `Lumen` ao iniciar |
| `RedisConnectionString` | `null` | Cache de permissões em Redis; sem ele, em memória |
| `UserIdClaimType` | `ClaimTypes.NameIdentifier` | Claim de onde o id do usuário (`Guid`) é lido |

## Proteger um endpoint

```csharp
// Convenção: code = "Controller.Action", sem o sufixo Controller
[RequirePermission]
public IActionResult Index() { ... }

// Code explícito
[RequirePermission("Profiles.Delete")]
public IActionResult Delete(Guid id) { ... }

// Policy nomeada
[Authorize(Policy = "Lumen:Profiles.Delete")]
public IActionResult Delete(Guid id) { ... }
```

A decisão usa cache (5 minutos por usuário) e, na falta, o banco. Editar um perfil ou uma atribuição apaga o cache dos usuários afetados.

## Catálogo de permissões

Semeie pela sua própria migration:

```csharp
migrationBuilder.SeedLumenPermissionGroup("Inventory", "Gestão de estoque");
migrationBuilder.SeedLumenPermission("Inventory.View", "Ver estoque", "Inventory");
migrationBuilder.SeedLumenPermission("Inventory.Manage", "Gerenciar estoque", "Inventory");
```

Os helpers existem nos dois pacotes de migrations, com o SQL de cada provider. Para remover: `DeleteLumenPermission` e `DeleteLumenPermissionGroup`.

## Backoffice `/lumen`

Telas de perfis (criar, editar, apagar, marcar permissões), usuários (atribuir e remover perfis) e consulta de permissões. Cada tela é protegida por um code de `LumenBackofficePermissions`:

`Lumen.Profiles.View`, `Lumen.Profiles.Manage`, `Lumen.Permissions.View`, `Lumen.Permissions.Manage`, `Lumen.Groups.Manage`, `Lumen.UserProfiles.Manage`.

A aplicação semeia esses codes e os atribui ao perfil administrador. Sem isso ninguém entra no backoffice.

## Usuários, perfis e tenants

`UserProfile.UserId` é um `Guid` opaco.

- `IAuthorizationUserSource`: implemente para o backoffice listar usuários.
- `IUserDirectory`: implemente para resolver o nome de exibição.
- `ITenantScopeAccessor`: implemente em aplicações multi-tenant. Uma atribuição com `ScopeId` vale só naquele tenant; com `ScopeId` nulo, vale globalmente ([ADR-0006](adr/0006-authz-tenant-scoped-permissions.md)).
- Primeiro administrador: crie o perfil e a atribuição pelos comandos `CreateProfileCommand`, `SetProfilePermissionsCommand` e `AssignUserProfileCommand`, a partir de um seed da própria aplicação.

## Referências

- [SPEC-0001](spec/0001-lumen-authorization-3.0-generic.md): contrato da 3.0.
- [ADR-0004](adr/0004-authorization-as-library.md): autorização como biblioteca plugável.
- [ADR-0005](adr/0005-multi-provider-database-support.md): suporte a múltiplos providers.
- [ADR-0006](adr/0006-authz-tenant-scoped-permissions.md): permissões por tenant.
- [ADR-0007](adr/0007-authz-3.0-generic-library.md): biblioteca genérica 3.0.

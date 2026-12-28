# Lumen.Authorization

Pluggable permission-based authorization for ASP.NET Core (.NET 8). It manages permissions,
profiles and user↔profile assignments in your database (SQL Server or PostgreSQL), enforces
them with `[RequirePermission]`, and ships a mountable backoffice UI.

The library is generic by contract: it never seeds permissions, only blocks where you place
an attribute, has no users table (the user id is a `Guid` read from a claim) and contains no
consumer-specific code.

## Packages

| Package | Purpose |
|---|---|
| `Lumen.Authorization.AspNetCore` | `[RequirePermission]`, policy provider and the umbrella `AddLumenAuthorization()` (core + enforcement + SQL Server migrations) |
| `Lumen.Authorization` | Core: domain, CQRS handlers, EF Core persistence, permission cache |
| `Lumen.Authorization.Contracts` | Public interfaces (`IUserPermissionService`, `IUserIdAccessor`, `ITenantScopeAccessor`) and events |
| `Lumen.Authorization.Migrations` | SQL Server migrations of the `Lumen` schema and the `SeedLumenPermission*` helpers |
| `Lumen.Authorization.Migrations.PostgreSQL` | PostgreSQL migrations and the same seed helpers |
| `Lumen.Authorization.Backoffice` | Razor Class Library with the profiles, permissions and user assignment UI |

## Minimum wiring in `Program.cs`

```csharp
using Lumen.Authorization.AspNetCore;
using Lumen.Modularity;

builder.Services.AddLumenAuthorization(connectionString);

builder.Services.AddEventBus(
    typeof(Lumen.Authorization.LumenAuthorizationOptions).Assembly,
    typeof(Program).Assembly);

builder.Services.AddLumenBackoffice();      // optional

app.UseStaticFiles();                       // serves _content/Lumen.Authorization.Backoffice/
app.UseAuthentication();
app.UseAuthorization();
app.MapLumenBackoffice("/lumen");           // optional
```

- **`AddEventBus` is required.** The library publishes events when profiles or assignments
  change; passing its assembly registers the handler that invalidates the permission cache.
- **Import `Lumen.Authorization.AspNetCore`, not `Lumen.Authorization`.** Both namespaces
  declare `AddLumenAuthorization` with the same signature, and importing both fails with
  `CS0121`. Refer to core types by full name, as in the PostgreSQL example below.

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

Add the `Lumen.Authorization.Migrations.PostgreSQL` package. SQL Server is the default
provider and needs no extra package.

### Options

| Option | Default | Effect |
|---|---|---|
| `Provider` | `SqlServer` | `SqlServer` or `PostgreSQL` |
| `ApplyMigrationsOnStartup` | `true` | Creates and updates the `Lumen` schema on boot |
| `RedisConnectionString` | `null` | Permission cache in Redis; in-memory cache when absent |
| `UserIdClaimType` | `ClaimTypes.NameIdentifier` | Claim the user id (`Guid`) is read from |

## Protecting an endpoint

```csharp
// Convention: permission code = "Controller.Action"
[RequirePermission]
public IActionResult Index() { ... }

// Explicit code
[RequirePermission("Profiles.Delete")]
public IActionResult Delete(Guid id) { ... }
```

Nothing is blocked unless it carries the attribute.

## Seeding your permissions

Permissions are yours. Create them from your own EF Core migration:

```csharp
migrationBuilder.SeedLumenPermissionGroup("Inventory", "Stock management");
migrationBuilder.SeedLumenPermission("Inventory.View", "View inventory", "Inventory");
migrationBuilder.SeedLumenPermission(
    LumenBackofficePermissions.ProfilesManage, "Manage profiles", "Lumen Backoffice");
```

The backoffice is gated by the `LumenBackofficePermissions.*` codes: seed them and grant them
to your administrator profile.

## Protecting MCP tools

Building an MCP server for AI agents? [`Lumen.Mcp`](https://www.nuget.org/packages/Lumen.Mcp)
applies the same `[RequirePermission]` to MCP tools, prompts and resources, hides what the
caller may not use, and publishes an audit event for every tool call.

## Repository & documentation

- Source: <https://github.com/KauaVilasBoas/Lumen>
- Consumer guide: [docs/authz-library.md](https://github.com/KauaVilasBoas/Lumen/blob/main/docs/authz-library.md)
- Contract: [SPEC-0001](https://github.com/KauaVilasBoas/Lumen/blob/main/docs/spec/0001-lumen-authorization-3.0-generic.md)
- Decisions: [ADR-0004](https://github.com/KauaVilasBoas/Lumen/blob/main/docs/adr/0004-authorization-as-library.md), [ADR-0007](https://github.com/KauaVilasBoas/Lumen/blob/main/docs/adr/0007-authz-3.0-generic-library.md)

---
paths:
  - "src/Lumen.Authorization*/**"
  - "tests/Lumen.Authorization*/**"
---

# Família `Lumen.Authorization*`

Biblioteca genérica de autorização para qualquer app ASP.NET Core. Contexto: ADR-0004, ADR-0007 e `docs/spec/0001-lumen-authorization-3.0-generic.md` (contrato completo).

## Princípios invioláveis (3.0)

1. **Zero auto-população.** A lib não semeia permissões.
2. **Zero enforcement global.** Só barra onde há `[RequirePermission]`.
3. **Zero acoplamento de identidade.** Sem tabela Users; lê o userId de claim.
4. **Zero código específico de consumidor.**

## Contrato com o consumidor

```csharp
builder.Services.AddLumenAuthorization(connectionString); // núcleo + enforcement + migrations
app.MapLumenBackoffice("/lumen");                          // backoffice opcional
```

- **Catálogo de permissões** é responsabilidade do consumidor, via migration própria com `SeedLumenPermissionGroup(name, description)` e `SeedLumenPermission(code, displayName, groupName?)`.
- **Enforcement:** `[RequirePermission("Code.Explícito")]` ou `[RequirePermission]` (convenção `Controller.Action` em PascalCase, sem o sufixo `Controller`).
- **Backoffice `/lumen`** é gateado por `LumenBackofficePermissions.*`. A app semeia esses codes e os atribui ao perfil administrador.

## Dependências proibidas (testes de arquitetura 08 a 12)

- Nenhum projeto da família depende de `Lumen.Modules.*` ou de `Lumen.SharedKernel`.
- `Lumen.Authorization` (núcleo) não depende de `Microsoft.AspNetCore.*` nem de `Lumen.Authorization.AspNetCore`.

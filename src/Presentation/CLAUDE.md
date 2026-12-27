# Presentation (`Lumen.Backoffice`)

Backoffice MVC de administração. Interno. Autenticação por Cookie.

## Composição (`Program.cs`)

```csharp
builder.Services.AddLumenAuthorization(...);
builder.Services.AddModules(..., typeof(IdentityModule).Assembly);
```

## Telas (OBRIGATÓRIO)

- **Fluxo de tela usa sempre ViewComponent + ViewModel.** Nada de montagem de tela ou regra na View ou no Controller.
- **Tela "burra" (sem lógica) usa PartialView.**
- **Cada componente de tela é um ViewComponent separado.** Não concentre responsabilidades visuais em um só.
- Controller só orquestra: chama o serviço, escolhe a View.

## Convenções

- Textos de interface e mensagens vêm de `SharedKernel/Constants`.
- As telas de perfis e permissões vêm da RCL `Lumen.Authorization.Backoffice` (Area `Lumen`, rota `/lumen`), não deste projeto.
- Testes de ViewComponents e helpers ficam em `tests/Lumen.UnitTests`.

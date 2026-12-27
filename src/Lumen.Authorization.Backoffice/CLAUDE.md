# Lumen.Authorization.Backoffice (RCL)

Razor Class Library montável: Area `Lumen`, controllers in-process, ViewComponents e CSS próprio. Entrada: `AddLumenBackoffice()` + `MapLumenBackoffice("/lumen")`.

- Toda action é gateada por uma constante de `LumenBackofficePermissions`. Action nova exige constante nova, e o consumidor precisa semeá-la: registre no CHANGELOG.
- Telas seguem ViewComponent + ViewModel; um ViewComponent por componente de tela.
- CSS e assets ficam em `wwwroot/` da RCL. Não dependa de layout, CSS ou script do app hospedeiro.
- Sem dependência de `Lumen.Modules.*` nem de `Lumen.SharedKernel`: textos de UI ficam neste projeto.

```bash
dotnet test tests/Lumen.Authorization.Backoffice.Tests
```

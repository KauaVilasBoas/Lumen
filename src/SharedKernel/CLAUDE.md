# SharedKernel

Código cross-cutting interno: `Constants`, `Exceptions`, `Persistence`, `Util`.

- **Sem dependência** de módulos, de `Lumen.Modularity` ou de infraestrutura (regra 01 dos testes de arquitetura).
- **Casa de todo literal.** Mensagens, assuntos de e-mail, limites, chaves e templates ficam em `Constants/` (ex.: `AuthErrorMessages`, `EmailSubjects`, `ValidationLimits`, `EmailTemplateNames`, `TokenSizes`). Procure uma constante existente antes de criar outra.
- `IsPackable=false`, mas o `Lumen.SharedKernel.dll` vai **embutido no pacote `Lumen.Identity`**. Por isso:
  - Adicionar constante ou tipo é seguro.
  - Remover ou renomear tipo `public` usado pela superfície do `Lumen.Identity` (ex.: `NotFoundException`, `BusinessException`, bases de `Persistence`) é quebra de API do pacote.
- A família `Lumen.Authorization*` **não** pode depender deste projeto.

# src/Infrastructure (LEGADO)

`Lumen.DataAccess` e `Lumen.Integration` são da arquitetura em camadas anterior ao monolito modular. **Estão fora de `Lumen.sln`** e não são compilados pelo CI.

- Não evolua nem referencie estes projetos.
- O equivalente atual fica dentro de cada módulo (`src/Modules/<X>/.../Persistence` e `Infrastructure`).
- Remover estas pastas é uma tarefa própria; não faça de carona em outra mudança.

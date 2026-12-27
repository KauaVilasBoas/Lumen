# Lumen.Identity (lib publicada)

Lib genérica de identidade: domínio User/tokens, JWT, BCrypt, e-mail. Entrada: `AddLumenIdentityCore()`.

- **Não é o módulo interno.** `src/Modules/Identity/Lumen.Modules.Identity` é uma cópia independente do mesmo domínio e não referencia esta lib. Correção de domínio: avalie replicar lá.
- Depende de `Lumen.Authorization` e de `Lumen.SharedKernel`. O `Lumen.SharedKernel.dll` vai **embutido** no pacote (`PrivateAssets="all"`); tipos dele como `NotFoundException` e `BusinessException` fazem parte da superfície pública.
- Suporta SQL Server e PostgreSQL. Mudança de modelo exige migration nos dois projetos `Lumen.Identity.Migrations*`.
- Opções em `LumenIdentityOptions`.

## Segurança

- Token de reset/confirmação: `RandomNumberGenerator` + base64url; persista só o hash SHA-256.
- Senha via BCrypt. Troca ou reset revoga todos os refresh tokens ativos.
- Forgot/resend respondem igual para conta existente e inexistente.

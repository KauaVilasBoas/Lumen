# Lumen.Identity.AspNetCore

Endpoints minimal-API da lib e o umbrella `AddLumenIdentity()` (núcleo + JWT Bearer). Mapeamento em `LumenIdentityEndpointRouteBuilderExtensions`.

- Rota, verbo, formato de request/response e status code são contrato público: mudar é MAJOR.
- Endpoint só despacha para o handler em `Lumen.Identity`; sem regra de negócio aqui.
- O `userId` de endpoint autenticado vem do claim, nunca do corpo ou da rota.

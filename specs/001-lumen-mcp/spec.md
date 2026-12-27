# Feature Specification: Lumen.Mcp

**Feature Branch**: `feat/lumen-mcp`

**Created**: 2026-12-27

**Status**: Draft

**Input**: User description: "Lumen.Mcp: autorização por permissão para servidores MCP em ASP.NET Core. Pacote novo na família Lumen, com [RequirePermission] em tools e resources MCP, escopos OAuth 2.1 e auditoria de chamadas de tool." Brief completo em `docs/lumen-mcp.md`.

## Contexto

Quem expõe tools MCP para agentes precisa responder duas perguntas: quem pode chamar o quê, e quem chamou. Hoje o atributo de permissão do Lumen já é respeitado pelo SDK oficial de MCP quando o consumidor liga os filtros de autorização, mas isso não é um recurso suportado: a forma por convenção nega sempre, chamada negada não deixa rastro, e nada disso é testado nem documentado.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Proteger tools, prompts e resources por permissão (Priority: P1)

Como desenvolvedor de um servidor MCP, quero ligar a autorização do Lumen com uma chamada e marcar cada tool, prompt e resource com a permissão exigida, para que cada usuário só veja e só execute o que o perfil dele permite.

**Why this priority**: é o núcleo do pacote. Sem isso não há produto.

**Independent Test**: subir um servidor com duas tools de permissões diferentes, conectar como um usuário que tem só uma delas e verificar listagem e chamada.

**Acceptance Scenarios**:

1. **Given** uma tool que exige a permissão `Inventory.Manage` e um usuário sem ela, **When** o usuário lista as tools, **Then** a tool não aparece.
2. **Given** a mesma tool e o mesmo usuário, **When** o usuário chama a tool pelo nome, **Then** a chamada é recusada e a tool não executa.
3. **Given** um usuário com a permissão, **When** ele lista e chama a tool, **Then** a tool aparece e executa.
4. **Given** uma tool marcada com permissão por convenção (sem code), **When** um usuário com a permissão `Mcp.Tools.<nome_da_tool>` a chama, **Then** a tool executa; sem essa permissão, é ocultada e recusada.
5. **Given** um prompt e um resource marcados com permissão, **When** um usuário sem a permissão lista ou acessa, **Then** eles são ocultados e o acesso é recusado.
6. **Given** uma tool sem nenhuma marcação de autorização, **When** qualquer cliente a chama, **Then** ela executa (sem enforcement global).
7. **Given** um cliente não autenticado, **When** ele lista as tools, **Then** nenhuma tool protegida aparece.

---

### User Story 2 - Trilha de auditoria das chamadas de tool (Priority: P1)

Como responsável pela segurança do servidor, quero um registro de cada chamada de tool, permitida ou negada, com quem chamou e o resultado, para investigar incidentes e provar controle de acesso.

**Why this priority**: é o segundo pilar do pitch e a base da métrica "acesso negado por tool". Negação sem rastro não é verificável.

**Independent Test**: registrar um consumidor do evento de auditoria, fazer uma chamada permitida e uma negada e verificar os dois registros.

**Acceptance Scenarios**:

1. **Given** uma chamada permitida que conclui, **When** ela termina, **Then** é emitido um registro com tool, sujeito, resultado "permitida" e duração.
2. **Given** uma chamada negada por falta de permissão, **When** ela é recusada, **Then** é emitido um registro com resultado "negada" e a tool não executa.
3. **Given** uma tool que lança erro, **When** a chamada falha, **Then** é emitido um registro com resultado "falhou" e o erro original chega ao cliente inalterado.
4. **Given** a configuração padrão, **When** um registro é emitido, **Then** ele carrega um hash dos argumentos e não o conteúdo deles.
5. **Given** o opt-in de argumentos ligado, **When** um registro é emitido, **Then** ele carrega também os argumentos.
6. **Given** a auditoria desligada por configuração, **When** uma tool é chamada, **Then** nenhum registro é emitido.

---

### User Story 3 - Exigir escopo OAuth por tool (Priority: P2)

Como desenvolvedor, quero declarar o escopo OAuth que uma tool exige, para que o acesso dependa ao mesmo tempo do que o cliente (agente) foi autorizado a pedir e do que o usuário pode fazer.

**Why this priority**: separa a autorização do agente da autorização do usuário, que é o risco de "agente herda a credencial inteira do humano". Depende da US1.

**Independent Test**: tool com permissão e escopo; variar o token entre com e sem o escopo, com o usuário sempre tendo a permissão.

**Acceptance Scenarios**:

1. **Given** uma tool que exige o escopo `inventory:write` e a permissão `Inventory.Manage`, **When** o token tem a permissão mas não o escopo, **Then** a tool é ocultada e recusada.
2. **Given** a mesma tool, **When** o token tem o escopo mas o usuário não tem a permissão, **Then** a tool é ocultada e recusada.
3. **Given** a mesma tool, **When** token e usuário têm ambos, **Then** a tool executa.
4. **Given** um token cujo claim de escopo traz vários escopos separados por espaço, **When** um deles é o exigido, **Then** o requisito é atendido.

---

### User Story 4 - Falhar ao subir se houver primitiva sem decisão de acesso (Priority: P2)

Como desenvolvedor, quero optar por um modo em que o servidor se recusa a iniciar se alguma tool, prompt ou resource não tiver marcação explícita de autorização ou de acesso anônimo, para que uma tool nova nunca vá para produção aberta por esquecimento.

**Why this priority**: fecha a principal causa de bypass (primitiva esquecida). É opt-in para preservar o princípio de zero enforcement global.

**Independent Test**: ligar o modo, registrar uma tool sem marcação e verificar que a inicialização falha nomeando a tool.

**Acceptance Scenarios**:

1. **Given** o modo ligado e uma tool sem marcação, **When** a aplicação inicia, **Then** a inicialização falha com mensagem que nomeia a tool.
2. **Given** o modo ligado e todas as primitivas marcadas com permissão ou com acesso anônimo, **When** a aplicação inicia, **Then** ela sobe normalmente.
3. **Given** o modo desligado (padrão), **When** há tool sem marcação, **Then** a aplicação sobe normalmente.

---

### User Story 5 - Funcionar com o banco real de permissões (Priority: P3)

Como mantenedor do Lumen, quero a prova de que o fluxo completo funciona com o serviço real de permissões em SQL Server e em PostgreSQL, porque até hoje ele só foi exercitado com um substituto em memória.

**Why this priority**: reduz risco de regressão e sustenta a afirmação pública de que funciona; não adiciona capacidade nova.

**Independent Test**: suíte que sobe cada banco em contêiner, aplica as migrations, concede uma permissão a um usuário e executa os cenários 1 a 3 da US1.

**Acceptance Scenarios**:

1. **Given** um banco SQL Server com as migrations da lib e uma permissão concedida a um usuário, **When** ele lista e chama as tools, **Then** vê e executa só a tool permitida.
2. **Given** o mesmo cenário em PostgreSQL, **Then** o resultado é o mesmo.

### Edge Cases

- Tool marcada com permissão e também com acesso anônimo: o acesso anônimo vence (comportamento do SDK).
- Marcação de permissão herdada da classe da tool: vale para todos os métodos; método herdado de classe base continua protegido.
- Duas primitivas de tipos diferentes com o mesmo nome (uma tool e um prompt): os codes por convenção não colidem.
- Sujeito cujo identificador não é `Guid`: a permissão é negada (limite do núcleo atual), e o registro de auditoria ainda carrega o identificador bruto.
- Nenhum consumidor registrado para o evento de auditoria: a chamada segue normalmente.
- Consumidor do evento de auditoria lança erro: a decisão de acesso e o resultado da tool não mudam.
- Servidor em transporte STDIO: fora de escopo; a especificação de autorização do MCP não se aplica.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: O pacote MUST oferecer um único ponto de registro que liga a autorização por permissão, a convenção de codes e a auditoria no servidor MCP.
- **FR-002**: Primitivas marcadas com permissão explícita MUST ser ocultadas das listagens e recusadas na chamada para quem não tem a permissão.
- **FR-003**: Primitivas marcadas com permissão sem code MUST exigir o code `<Prefixo>.Tools.<nome>`, `<Prefixo>.Prompts.<nome>` ou `<Prefixo>.Resources.<nome>`, com prefixo padrão `Mcp` e configurável.
- **FR-004**: Primitivas sem marcação MUST continuar acessíveis por padrão.
- **FR-005**: O pacote MUST NOT criar, semear ou alterar permissões no banco.
- **FR-006**: Cada chamada de tool MUST gerar um registro de auditoria com: nome da tool, resultado (permitida, negada, falhou), identificador bruto do sujeito, cliente OAuth quando presente, escopo de tenant quando presente, duração e hash dos argumentos.
- **FR-007**: O registro MUST NOT conter os argumentos da chamada, salvo opt-in explícito.
- **FR-008**: A auditoria MUST poder ser desligada por configuração.
- **FR-009**: Falha na entrega do registro de auditoria MUST NOT alterar a decisão de acesso nem o resultado devolvido ao cliente.
- **FR-010**: O pacote MUST permitir declarar um ou mais escopos OAuth exigidos por primitiva; todos os declarados MUST estar no token.
- **FR-011**: Quando permissão e escopo são declarados juntos, o acesso MUST exigir ambos.
- **FR-012**: Os nomes dos claims de onde o escopo é lido MUST ser configuráveis, com padrão `scope` e `scp`.
- **FR-013**: Com o modo fail-closed ligado, a inicialização MUST falhar quando existir primitiva sem marcação de autorização nem de acesso anônimo, nomeando cada uma.
- **FR-014**: O pacote MUST NOT depender de módulos de negócio nem do SharedKernel, e essa fronteira MUST ser verificada por teste de arquitetura.
- **FR-015**: O pacote MUST ter linha de versão própria, iniciada em pré-release, independente das famílias existentes.

### Key Entities

- **Primitiva MCP**: tool, prompt ou resource exposto pelo servidor; tem nome e marcações de acesso.
- **Requisito de permissão**: code que o usuário precisa ter; explícito ou derivado do tipo e do nome da primitiva.
- **Requisito de escopo**: escopo OAuth que o token precisa carregar.
- **Registro de auditoria de chamada**: fato imutável sobre uma chamada de tool (quem, o quê, resultado, duração, hash dos argumentos).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Para 100% das tools protegidas do servidor de teste, um usuário sem a permissão não vê a tool na listagem e tem a chamada recusada, verificado por teste automatizado que enumera as tools.
- **SC-002**: 100% das chamadas negadas geram registro de auditoria.
- **SC-003**: Um desenvolvedor protege a primeira tool seguindo o guia rápido com no máximo três alterações de código: um registro, uma marcação e uma permissão semeada.
- **SC-004**: Nenhum registro de auditoria da configuração padrão contém o valor de um argumento.
- **SC-005**: O fluxo da US1 passa com o serviço real de permissões nos dois bancos suportados.
- **SC-006**: A suíte existente da solution continua verde e nenhum pacote já publicado muda de API.

## Assumptions

- O servidor usa o transporte HTTP do SDK oficial de MCP em ASP.NET Core e a autenticação é configurada pelo consumidor.
- O pacote atende hosts .NET 8 e .NET 10. O primeiro consumidor (Normetry) é .NET 10 com EF Core 10.
- O servidor é apenas resource server OAuth; emitir tokens e hospedar authorization server estão fora de escopo.
- O sujeito é um usuário com identificador `Guid`, limite atual do núcleo. Suporte a identificador não-`Guid` (agentes com `client_credentials`) é item B5 de `docs/ideias-evolucao.md` e fica fora desta feature.
- O registro de auditoria é entregue como integration event; persistir é decisão do consumidor.
- Fora de escopo, registrados para iterações futuras: resposta HTTP 403 `insufficient_scope` com desafio `WWW-Authenticate`, modo sombra, pacote de helpers de teste, delegação agente ∩ usuário, aba MCP no backoffice, scan de tool poisoning.
- O codinome por convenção usa `Mcp.Tools.<nome>` em vez de `Mcp.<nome>` do brief, para que tool, prompt e resource homônimos não colidam.

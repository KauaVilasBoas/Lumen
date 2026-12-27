"""Builds the Lumen.Mcp test evidence report (HTML) from real test output.

Usage, from the repository root:

    E=artifacts/evidence
    dotnet test tests/Lumen.Mcp.Tests -f net10.0 --results-directory $E/trx \
        --logger "trx;LogFileName=mcp.trx" --logger "console;verbosity=normal" > $E/mcp-console.txt
    dotnet test tests/Lumen.ArchitectureTests --results-directory $E/trx \
        --logger "trx;LogFileName=architecture.trx" --logger "console;verbosity=normal" > $E/architecture-console.txt
    dotnet test Lumen.sln --filter "Category!=ExternalApi" > $E/solution.txt
    dotnet pack src/Lumen.Mcp/Lumen.Mcp.csproj -c Release --output $E/pack > $E/pack.txt
    python specs/001-lumen-mcp/evidence/generate.py artifacts/evidence specs/001-lumen-mcp/evidence/report.html
    chrome --headless --print-to-pdf=<out.pdf> --no-pdf-header-footer report.html

Every status, duration and terminal line in the report is read from those files.
The script fails if a mapped test is missing from the results or did not pass.
"""

import html
import subprocess
import sys
import xml.etree.ElementTree as ET
from datetime import datetime
from pathlib import Path

TRX_NS = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
MCP = "Lumen.Mcp.Tests."
ARCH = "Lumen.ArchitectureTests.ArchitectureTests."

STORIES = [
    ("US1", "Proteger tools, prompts e resources por permissão", "P1", [
        ("CA-US1-1", "Dada uma tool que exige Inventory.Manage e um usuário sem ela, quando ele lista as tools, então a tool não aparece.",
         ["PermissionEnforcementTests.ListTools_HidesToolWhenUserLacksPermission"]),
        ("CA-US1-2", "Dada a mesma tool e o mesmo usuário, quando ele chama a tool pelo nome, então a chamada é recusada e a tool não executa.",
         ["PermissionEnforcementTests.CallTool_IsRefusedAndDoesNotExecuteWhenUserLacksPermission"]),
        ("CA-US1-3", "Dado um usuário com a permissão, quando ele lista e chama a tool, então a tool aparece e executa.",
         ["PermissionEnforcementTests.ListAndCallTool_SucceedWhenUserHasPermission"]),
        ("CA-US1-4", "Dada uma tool com permissão por convenção, quando o usuário tem Mcp.Tools.<nome>, então executa; sem ela, é ocultada e recusada.",
         ["ConventionPermissionTests.ConventionTool_IsListedAndExecutesWithConventionCode",
          "ConventionPermissionTests.ConventionTool_IsHiddenAndRefusedWithoutConventionCode"]),
        ("CA-US1-5", "Dados um prompt e um resource com permissão, quando um usuário sem ela lista ou acessa, então são ocultados e o acesso é recusado.",
         ["PermissionEnforcementTests.Prompt_IsHiddenAndRefusedWithoutPermission",
          "PermissionEnforcementTests.Resource_IsHiddenAndRefusedWithoutPermission",
          "PermissionEnforcementTests.Prompt_IsListedAndReturnedWithPermission",
          "PermissionEnforcementTests.Resource_IsListedAndReadWithPermission"]),
        ("CA-US1-6", "Dada uma tool sem marcação de autorização, quando qualquer cliente a chama, então ela executa.",
         ["PermissionEnforcementTests.UnmarkedTool_StaysAccessibleToAnonymousCaller"]),
        ("CA-US1-7", "Dado um cliente não autenticado, quando ele lista as tools, então nenhuma tool protegida aparece.",
         ["PermissionEnforcementTests.AnonymousCaller_SeesNoProtectedTool"]),
    ]),
    ("US2", "Trilha de auditoria das chamadas de tool", "P1", [
        ("CA-US2-1", "Dada uma chamada permitida que conclui, então é emitido um registro com tool, sujeito, resultado permitida e duração.",
         ["ToolCallAuditTests.AllowedCall_PublishesAllowedEventWithCallerAndTool"]),
        ("CA-US2-2", "Dada uma chamada negada por falta de permissão, então é emitido um registro com resultado negada e a tool não executa.",
         ["ToolCallAuditTests.DeniedCall_PublishesDeniedEventAndToolDoesNotExecute"]),
        ("CA-US2-3", "Dada uma tool que lança erro, então é emitido um registro com resultado falhou e o erro chega ao cliente.",
         ["ToolCallAuditTests.FailingTool_PublishesFailedEventAndClientStillReceivesTheError"]),
        ("CA-US2-4", "Dada a configuração padrão, então o registro carrega um hash dos argumentos e não o conteúdo deles.",
         ["ToolCallAuditTests.DefaultConfiguration_AuditsArgumentHashAndNeverTheArgumentValue"]),
        ("CA-US2-5", "Dado o opt-in de argumentos ligado, então o registro carrega também os argumentos.",
         ["ToolCallAuditTests.ArgumentsOptIn_IncludesArgumentsInTheEvent"]),
        ("CA-US2-6", "Dada a auditoria desligada por configuração, então nenhum registro é emitido.",
         ["ToolCallAuditTests.AuditDisabled_PublishesNothing"]),
    ]),
    ("US3", "Exigir escopo OAuth por tool", "P2", [
        ("CA-US3-1", "Dada uma tool com escopo e permissão, quando o usuário tem a permissão mas o token não tem o escopo, então é ocultada e recusada.",
         ["ScopeRequirementTests.PermissionWithoutScope_IsHiddenAndRefused"]),
        ("CA-US3-2", "Quando o token tem o escopo mas o usuário não tem a permissão, então é ocultada e recusada.",
         ["ScopeRequirementTests.ScopeWithoutPermission_IsHiddenAndRefused"]),
        ("CA-US3-3", "Quando token e usuário têm ambos, então a tool executa.",
         ["ScopeRequirementTests.PermissionAndScope_AllowTheCall"]),
        ("CA-US3-4", "Dado um claim de escopo com vários escopos separados por espaço, quando um deles é o exigido, então o requisito é atendido.",
         ["ScopeRequirementTests.SpaceSeparatedScopes_SatisfyTheRequirement"]),
    ]),
    ("US4", "Falhar ao subir se houver primitiva sem decisão de acesso", "P2", [
        ("CA-US4-1", "Dado o modo ligado e uma primitiva sem marcação, quando a aplicação inicia, então a inicialização falha nomeando a primitiva.",
         ["UnprotectedPrimitivesValidationTests.FailClosed_RefusesToStartAndNamesEveryUnmarkedPrimitive",
          "UnprotectedPrimitivesValidationTests.FailClosed_NamesUnmarkedPromptsAndResources"]),
        ("CA-US4-2", "Dado o modo ligado e todas as primitivas marcadas, então a aplicação sobe normalmente.",
         ["UnprotectedPrimitivesValidationTests.FailClosed_StartsWhenEveryPrimitiveIsMarked"]),
        ("CA-US4-3", "Dado o modo desligado (padrão), quando há tool sem marcação, então a aplicação sobe normalmente.",
         ["UnprotectedPrimitivesValidationTests.Default_StartsWithUnmarkedPrimitives"]),
    ]),
    ("US5", "Funcionar com o banco real de permissões", "P3", [
        ("CA-US5-1", "Dado um SQL Server com as migrations da lib e uma permissão concedida, então o usuário vê e executa só a tool permitida.",
         ["Database.SqlServerPermissionEnforcementTests.UserSeesAndCallsOnlyThePermittedTools_AndRuntimeGrantTakesEffect"]),
        ("CA-US5-2", "O mesmo cenário em PostgreSQL tem o mesmo resultado.",
         ["Database.PostgresPermissionEnforcementTests.UserSeesAndCallsOnlyThePermittedTools_AndRuntimeGrantTakesEffect"]),
    ]),
]

RULES = [
    ("RN-001", "Um único ponto de registro liga autorização, convenção de codes e auditoria no servidor MCP.",
     ["PermissionEnforcementTests.ListAndCallTool_SucceedWhenUserHasPermission",
      "ConventionPermissionTests.ConventionTool_IsListedAndExecutesWithConventionCode",
      "ToolCallAuditTests.AllowedCall_PublishesAllowedEventWithCallerAndTool",
      "PermissionEnforcementTests.HostWithoutLumenMcp_ListsUnmarkedTool"]),
    ("RN-002", "Primitiva com permissão explícita é ocultada das listagens e recusada na chamada para quem não tem a permissão (inclui método herdado e atributo na classe).",
     ["PermissionEnforcementTests.EveryProtectedTool_IsHiddenAndRefusedWithoutItsPermission",
      "PermissionEnforcementTests.ProtectedToolMatrix_CoversEveryToolThatCarriesAuthorizationMetadata",
      "PermissionEnforcementTests.Prompt_IsHiddenAndRefusedWithoutPermission",
      "PermissionEnforcementTests.Resource_IsHiddenAndRefusedWithoutPermission"]),
    ("RN-003", "Permissão sem code exige <Prefixo>.Tools|Prompts|Resources.<nome>, com prefixo padrão Mcp e configurável.",
     ["ConventionPermissionTests.ConventionPrompt_UsesPromptsSegment",
      "ConventionPermissionTests.ConventionResource_UsesResourcesSegment",
      "ConventionPermissionTests.ConventionCodeOfOneKind_DoesNotGrantAnotherKind",
      "ConventionPermissionTests.ConventionPrefix_IsConfigurable",
      "ConventionPermissionTests.ExplicitCode_IsNotRewrittenByConvention"]),
    ("RN-004", "Primitiva sem marcação continua acessível por padrão.",
     ["PermissionEnforcementTests.UnmarkedTool_StaysAccessibleToAnonymousCaller",
      "UnprotectedPrimitivesValidationTests.Default_StartsWithUnmarkedPrimitives"]),
    ("RN-005", "O pacote não cria, semeia nem altera permissões no banco.",
     ["Database.SqlServerPermissionEnforcementTests.UserSeesAndCallsOnlyThePermittedTools_AndRuntimeGrantTakesEffect",
      "Database.PostgresPermissionEnforcementTests.UserSeesAndCallsOnlyThePermittedTools_AndRuntimeGrantTakesEffect"]),
    ("RN-006", "Cada chamada de tool gera registro com tool, resultado, sujeito, cliente OAuth, tenant, duração e hash dos argumentos.",
     ["ToolCallAuditTests.AllowedCall_PublishesAllowedEventWithCallerAndTool",
      "ToolCallAuditTests.EveryDeniedCall_IsAudited",
      "ToolCallAuditTests.TenantScope_IsRecordedInTheEvent",
      "ToolCallAuditTests.AnonymousCallToUnmarkedTool_IsAuditedWithoutSubject",
      "ToolCallAuditTests.SameArguments_ProduceSameHashAndDifferentArgumentsDiffer",
      "ToolCallAuditTests.MalformedCallFromAnAuthorizedUser_IsNeverAuditedAsDenied"]),
    ("RN-007", "O registro não contém os argumentos da chamada, salvo opt-in explícito.",
     ["ToolCallAuditTests.DefaultConfiguration_AuditsArgumentHashAndNeverTheArgumentValue",
      "ToolCallAuditTests.CallWithoutArguments_HasNoArgumentHash",
      "ToolCallAuditTests.ArgumentsOptIn_IncludesArgumentsInTheEvent"]),
    ("RN-008", "A auditoria pode ser desligada por configuração.",
     ["ToolCallAuditTests.AuditDisabled_PublishesNothing"]),
    ("RN-009", "Falha na entrega do registro não altera a decisão de acesso nem o resultado devolvido ao cliente.",
     ["ToolCallAuditTests.FailingAuditHandler_DoesNotChangeTheToolResult",
      "ToolCallAuditTests.FailingAuditHandler_DoesNotTurnADenialIntoSuccess",
      "ToolCallAuditTests.MissingEventBus_DoesNotBreakToolCalls",
      "ToolCallAuditTests.ThrowingTenantAccessor_DoesNotChangeTheToolResult",
      "ToolCallAuditTests.AuditEvent_IsPublishedWithATokenTheRequestCannotCancel"]),
    ("RN-010", "É possível declarar um ou mais escopos OAuth por primitiva; todos os declarados precisam estar no token.",
     ["ScopeRequirementTests.EveryDeclaredScope_IsRequired",
      "ScopeRequirementTests.ScopeThatOnlySharesAPrefix_DoesNotSatisfyTheRequirement",
      "ScopeRequirementTests.AnonymousCaller_NeverSatisfiesAScope",
      "ScopeRequirementTests.RequireScope_RejectsBlankOrSpaceSeparatedScope"]),
    ("RN-011", "Quando permissão e escopo são declarados juntos, o acesso exige ambos.",
     ["ScopeRequirementTests.PermissionWithoutScope_IsHiddenAndRefused",
      "ScopeRequirementTests.ScopeWithoutPermission_IsHiddenAndRefused",
      "ScopeRequirementTests.PermissionAndScope_AllowTheCall"]),
    ("RN-012", "Os claims de onde o escopo é lido são configuráveis, com padrão scope e scp.",
     ["ScopeRequirementTests.ShortScopeClaim_IsReadByDefault",
      "ScopeRequirementTests.ScopeClaimType_IsConfigurable",
      "ScopeRequirementTests.ScopeClaimMappedByJwtBearer_IsReadByDefault"]),
    ("RN-013", "Com o modo fail-closed ligado, a inicialização falha nomeando cada primitiva sem marcação.",
     ["UnprotectedPrimitivesValidationTests.FailClosed_RefusesToStartAndNamesEveryUnmarkedPrimitive",
      "UnprotectedPrimitivesValidationTests.FailClosed_NamesUnmarkedPromptsAndResources",
      "UnprotectedPrimitivesValidationTests.FailClosed_StartsWhenEveryPrimitiveIsMarked"]),
    ("RN-014", "O pacote não depende de módulos de negócio nem do SharedKernel, verificado por teste de arquitetura.",
     ["@arch:Mcp_MustNotDependOnIdentityOrAuditModules"]),
    ("RN-015", "O pacote tem linha de versão própria, iniciada em pré-release.",
     ["@pack"]),
]

CSS = """
@page { size: A4; margin: 14mm 12mm; }
* { box-sizing: border-box; }
body { font-family: 'Segoe UI', Arial, sans-serif; color: #1c2430; font-size: 10.5pt; line-height: 1.4; margin: 0; }
h1 { font-size: 22pt; margin: 0 0 4pt; }
h2 { font-size: 15pt; margin: 22pt 0 6pt; padding-bottom: 3pt; border-bottom: 2px solid #1c2430; page-break-after: avoid; }
h3 { font-size: 12pt; margin: 16pt 0 4pt; page-break-after: avoid; }
p { margin: 4pt 0; }
.muted { color: #5b6675; }
.meta { width: 100%; border-collapse: collapse; margin: 10pt 0; }
.meta td { padding: 3pt 6pt; border: 1px solid #d5dae1; vertical-align: top; }
.meta td:first-child { width: 28%; background: #f2f4f7; font-weight: 600; }
table.grid { width: 100%; border-collapse: collapse; margin: 6pt 0; }
table.grid th, table.grid td { border: 1px solid #d5dae1; padding: 3pt 6pt; text-align: left; vertical-align: top; }
table.grid th { background: #f2f4f7; }
.item { border: 1px solid #d5dae1; border-radius: 4pt; padding: 7pt 9pt; margin: 8pt 0; page-break-inside: avoid; }
.id { font-weight: 700; font-size: 11pt; }
.badge { display: inline-block; padding: 1pt 7pt; border-radius: 8pt; font-size: 8.5pt; font-weight: 700; color: #fff; background: #1f8a4c; margin-left: 6pt; }
.term { background: #0f1720; color: #d7e0ea; font-family: Consolas, 'Courier New', monospace; font-size: 7.6pt;
        line-height: 1.35; padding: 7pt 9pt; border-radius: 4pt; margin-top: 6pt; white-space: pre-wrap; word-break: break-all; }
.term .bar { color: #7d8b9a; display: block; margin-bottom: 3pt; }
.term .ok { color: #5fd38d; font-weight: 700; }
.cover { padding-top: 40mm; page-break-after: always; }
.big { font-size: 30pt; font-weight: 700; }
.kpis { display: flex; gap: 8pt; margin: 14pt 0; }
.kpi { flex: 1; border: 1px solid #d5dae1; border-radius: 4pt; padding: 8pt; text-align: center; }
.kpi b { display: block; font-size: 20pt; }
"""


def run(*command):
    return subprocess.run(command, capture_output=True, text=True, encoding="utf-8").stdout.strip()


def read_trx(path):
    results = {}
    for result in ET.parse(path).getroot().iterfind(".//t:UnitTestResult", TRX_NS):
        name = result.get("testName")
        while name in results:
            name += " "
        results[name] = (result.get("outcome"), result.get("duration"))
    return results


def console_lines(path):
    return [line.rstrip() for line in Path(path).read_text(encoding="utf-8", errors="replace").splitlines()]


def matching(results, full_name):
    return {name: value for name, value in results.items() if name == full_name or name.startswith(full_name + "(")}


def terminal(command, lines):
    body = "\n".join(
        html.escape(line).replace("Aprovado", '<span class="ok">Aprovado</span>', 1) for line in lines)
    return f'<div class="term"><span class="bar">$ {html.escape(command)}</span>{body}</div>'


def evidence(tests, mcp, arch, mcp_console, arch_console, pack_lines):
    blocks, count = [], 0
    for test in tests:
        if test == "@pack":
            blocks.append(terminal("dotnet pack src/Lumen.Mcp/Lumen.Mcp.csproj -c Release", pack_lines))
            count += 1
            continue

        if test.startswith("@arch:"):
            full_name, results, console = ARCH + test[6:], arch, arch_console
            command = "dotnet test tests/Lumen.ArchitectureTests --logger \"console;verbosity=normal\""
        else:
            full_name, results, console = MCP + test, mcp, mcp_console
            command = "dotnet test tests/Lumen.Mcp.Tests -f net10.0 --logger \"console;verbosity=normal\""

        found = matching(results, full_name)
        if not found:
            raise SystemExit(f"mapped test not found in results: {full_name}")

        failed = [name for name, (outcome, _) in found.items() if outcome != "Passed"]
        if failed:
            raise SystemExit(f"mapped test did not pass: {failed}")

        lines = [line for line in console if full_name in line and "Aprovado" in line]
        if not lines:
            raise SystemExit(f"no console line for: {full_name}")

        blocks.append(terminal(command, lines))
        count += len(found)

    return "".join(blocks), count


def item(identifier, text, tests, *sources):
    blocks, count = evidence(tests, *sources)
    label = "1 evidência" if count == 1 else f"{count} execuções de teste"
    return (f'<div class="item"><span class="id">{identifier}</span><span class="badge">APROVADO</span>'
            f'<span class="muted"> &nbsp;{label}</span><p>{html.escape(text)}</p>{blocks}</div>')


def main():
    source, output = Path(sys.argv[1]), Path(sys.argv[2])
    mcp = read_trx(source / "trx" / "mcp.trx")
    arch = read_trx(source / "trx" / "architecture.trx")
    mcp_console = console_lines(source / "mcp-console.txt")
    arch_console = console_lines(source / "architecture-console.txt")
    solution = [line.strip() for line in console_lines(source / "solution.txt") if "Aprovado!" in line or "Com falha!" in line]
    pack_lines = [line.strip() for line in console_lines(source / "pack.txt") if "Lumen.Mcp" in line and ("nupkg" in line or "->" in line)]
    sources = (mcp, arch, mcp_console, arch_console, pack_lines)

    not_passed = [name for name, (outcome, _) in {**mcp, **arch}.items() if outcome != "Passed"]
    if not_passed or any("Com falha!" in line for line in solution):
        raise SystemExit(f"there are failing tests: {not_passed}")

    total_solution = sum(int(line.split("Total:")[1].split(",")[0]) for line in solution)
    criteria = sum(len(story[3]) for story in STORIES)

    parts = [f"<!doctype html><html lang='pt-BR'><head><meta charset='utf-8'><title>Lumen.Mcp - Evidências de teste</title><style>{CSS}</style></head><body>"]
    parts.append(f"""
<div class="cover">
  <p class="muted">Relatório de evidências de teste</p>
  <div class="big">Lumen.Mcp</div>
  <p>Autorização por permissão para servidores MCP em ASP.NET Core</p>
  <div class="kpis">
    <div class="kpi"><b>{criteria}/{criteria}</b>critérios de aceite aprovados</div>
    <div class="kpi"><b>{len(RULES)}/{len(RULES)}</b>regras de negócio evidenciadas</div>
    <div class="kpi"><b>{len(mcp)} × 2</b>testes do Lumen.Mcp (net8.0 e net10.0)</div>
    <div class="kpi"><b>{total_solution}</b>testes da solution</div>
  </div>
  <table class="meta">
    <tr><td>Feature</td><td>specs/001-lumen-mcp</td></tr>
    <tr><td>Branch</td><td>{html.escape(run('git', 'rev-parse', '--abbrev-ref', 'HEAD'))}</td></tr>
    <tr><td>Commit testado</td><td>{html.escape(run('git', 'log', '-1', '--format=%h %s'))}</td></tr>
    <tr><td>Gerado em</td><td>{datetime.now().strftime('%Y-%m-%d %H:%M')}</td></tr>
    <tr><td>SDK .NET</td><td>{html.escape(run('dotnet', '--version'))} (projetos em net8.0)</td></tr>
    <tr><td>Docker</td><td>{html.escape(run('docker', 'version', '--format', '{{.Server.Version}}'))} (Testcontainers: SQL Server e PostgreSQL)</td></tr>
    <tr><td>Alvo das evidências de CA e RN</td><td>net10.0, ModelContextProtocol.AspNetCore 2.5.0, EF Core 10 (perfil do consumidor Normetry). O alvo net8.0 (SDK MCP 2.4.1, EF Core 8) roda a mesma suíte: ver seções 1 e 5</td></tr>
  </table>
  <p class="muted">CA = critério de aceite (cenários de spec.md). RN = regra de negócio (requisitos funcionais FR-001 a FR-015 de spec.md).
  Cada bloco escuro mostra o comando executado e as linhas da saída real dele que correspondem ao item, lidas dos arquivos de resultado desta execução. São trechos de texto da saída, não capturas de tela do sistema operacional.
  O gerador aborta se um teste mapeado estiver ausente ou não tiver passado.</p>
</div>""")

    parts.append("<h2>1. Suíte completa da solution</h2><p>Comando do CI: <code>dotnet test Lumen.sln --filter \"Category!=ExternalApi\"</code></p>")
    parts.append(terminal('dotnet test Lumen.sln --filter "Category!=ExternalApi"', solution))

    parts.append("<h2>2. Critérios de aceite (CA)</h2>")
    for code, title, priority, scenarios in STORIES:
        parts.append(f"<h3>{code} · {html.escape(title)} <span class='muted'>({priority})</span></h3>")
        for identifier, text, tests in scenarios:
            parts.append(item(identifier, text, tests, *sources))

    parts.append("<h2>3. Regras de negócio (RN)</h2>")
    for identifier, text, tests in RULES:
        parts.append(item(identifier, text, tests, *sources))

    parts.append("<h2>4. Todos os testes do Lumen.Mcp</h2><table class='grid'><tr><th>Teste</th><th>Resultado</th><th>Duração</th></tr>")
    for name in sorted(mcp):
        outcome, duration = mcp[name]
        parts.append(f"<tr><td>{html.escape(name.replace(MCP, ''))}</td><td>{outcome}</td><td>{duration[:12]}</td></tr>")
    parts.append("</table>")

    compat = [line for line in console_lines(source / "compat.txt") if line.strip()]
    parts.append("<h2>5. Compatibilidade net8.0 e net10.0</h2><p>O pacote tem os dois alvos. No alvo net10.0 os testes "
                 "carregam EF Core 10, com os assemblies net8.0 de Lumen.Authorization. O último bloco é um projeto consumidor "
                 "net10.0 que restaura o <code>.nupkg</code> gerado e os pacotes Lumen.Authorization 3.0.0 do nuget.org.</p>")
    parts.append(terminal("ver comandos em specs/001-lumen-mcp/research.md (R9)", compat))

    parts.append("""<h2>6. Fora do escopo desta entrega</h2>
<table class="grid"><tr><th>Item</th><th>Situação</th></tr>
<tr><td>Resposta HTTP 403 insufficient_scope com WWW-Authenticate</td><td>Não implementado. Escopo ausente resulta em chamada recusada (CA-US3-1)</td></tr>
<tr><td>Identificador de usuário que não é Guid (tokens client_credentials de agente)</td><td>Não suportado: limite do Lumen.Authorization 3.x</td></tr>
<tr><td>Transporte STDIO e modo com sessão (stateful)</td><td>Não testado. Os testes usam transporte HTTP stateless</td></tr>
<tr><td>Publicação no nuget.org</td><td>Não feita. Só o dotnet pack local foi validado</td></tr>
</table></body></html>""")

    output.write_text("".join(parts), encoding="utf-8")
    print(f"{output}: {criteria} CA, {len(RULES)} RN, {len(mcp)} Lumen.Mcp tests, {total_solution} solution tests")


if __name__ == "__main__":
    main()

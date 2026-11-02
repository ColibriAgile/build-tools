# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-instalar-mcp/codereview_1/codereview.md`
2. Este arquivo

Use a versão do relatório já carregada; recupere contratos e código pertinentes depois. Esta ordem não garante cache hit do host.

---

# T04 — `mcp-remover` distingue registro ausente de falha

## Resultado

`mcp-remover` informa `[INFO]` só quando o cliente diz que o servidor não está registrado. Tempo limite e erro da CLI viram `Falha`, com `[ERROR]` e código de saída 1. O Codex sem registro não aparece mais como `Removido`.

## Dependências e limites

- Depende de: —
- Desbloqueia: —
- Dentro do escopo: critério de situação em `InstaladorMcpService.RemoverAsync` e testes do serviço.
- Fora do escopo: `InstalarAsync` (o resultado do `remove` continua ignorado, RF-05); M-01..M-05 do relatório.

## Rastreabilidade

| Origem | Seção | Achado coberto |
| --- | --- | --- |
| codereview_1/CR-01 | `codereview.md#achados` | `RemoverAsync` trata todo código diferente de 0 como `NaoRegistrado`, inclusive o tempo limite (`-1`) |
| RF-08, RF-11 | `prd.md#requisitos-funcionais` | Registro ausente é `[INFO]`; falha é erro com código 1 (`docs/HELP_CLI.md` seção 10) |
| TechSpec | `techspec.md#erros-segurança-e-recuperação` | "tempo limite → `Falha`"; "`remove` ausente na remoção → `NaoRegistrado`" |
| AUTO-06 | `decisoes-autonomas.md` | Critério do registro ausente pela mensagem das CLIs |

## Requisitos

- Comportamento conferido nas CLIs instaladas (2026-10-23, `claude` 2.1.309, `codex-cli` 0.164.0), com um nome inexistente:
  - `claude mcp remove <nome> -s user` → código 1, stderr `No MCP server named "<nome>" in user scope`.
  - `codex mcp remove <nome>` → código 0, stdout `No MCP server named '<nome>' found.`
- Situação por cliente (AUTO-06):
  1. A saída padrão ou a saída de erro contém `No MCP server named` (sem diferença de maiúsculas): `NaoRegistrado`, qualquer código de saída.
  2. Senão, código 0: `Removido`.
  3. Senão (inclusive `-1` do tempo limite): `Falha`, com o detalhe de `Detalhar`.

## Contexto a recuperar sob demanda

- TechSpec: `#erros-segurança-e-recuperação`, DEC-05.
- Rules/skills: `csharp-tests`, `dotnet-efficient-validation`.
- Código: `BuildTools/Services/InstaladorMcpService.cs:RemoverAsync` — critério atual; `BuildTools.Testes/Services/InstaladorMcpServiceTestes.cs:ResponderCom` e `RemoverAsync_ConformeCodigoDeSaida…` — teste a substituir.

## Trabalho

- [x] T04.1 Aplicar o critério dos Requisitos em `RemoverAsync`.
- [x] T04.2 Testes: Claude ausente (código 1 + stderr), Codex ausente (código 0 + stdout), remoção com código 0 sem a mensagem, erro da CLI (código 1 sem a mensagem) e tempo limite (`-1`).

## Critérios de aceite

- Os 5 cenários de T04.2 produzem `NaoRegistrado`, `NaoRegistrado`, `Removido`, `Falha`, `Falha`.
- Suíte completa verde; build Release sem avisos.

## Verificação

- Unitário: `InstaladorMcpServiceTestes` com o executor substituído.
- Integração: não se aplica.
- E2E: omitido por política desktop .NET.
- Manual: não exigido.
- Dependência de ambiente: nenhuma.
- Comandos: `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll`
- Evidência esperada: testes aprovados; 0 avisos.

## Arquivos afetados

- Modificar: `BuildTools/Services/InstaladorMcpService.cs`, `BuildTools.Testes/Services/InstaladorMcpServiceTestes.cs`.

## Observabilidade e recuperação

- Sinal operacional: `[INFO]`/`[ERROR]` do `mcp-remover`.
- Recuperação: reverter o diff.

## Handoff

> Atualizado por `sdd-executar-correcoes` durante a implementação.

- Resultado produzido: `InstaladorMcpService.RemoverAsync` classifica cada cliente por `SituacaoRemocao`: a mensagem `No MCP server named` (constante `MENSAGEM_NAO_REGISTRADO`, sem diferença de maiúsculas) no stdout ou no stderr → `NaoRegistrado`; senão código 0 → `Removido`; senão (inclusive `-1` do tempo limite) → `Falha` com o detalhe da CLI. `SaidaClienteMcp.Exibir` já escrevia `[ERROR]` e devolvia 1 para `Falha`; nenhuma mudança no Comando. `InstalarAsync` sem mudança (RF-05).
- Arquivos alterados: `BuildTools/Services/InstaladorMcpService.cs`, `BuildTools.Testes/Services/InstaladorMcpServiceTestes.cs` (teste `RemoverAsync_ConformeCodigoDeSaida…` substituído por `RemoverAsync_ConformeSaidaDaCli…` com 5 casos e `RemoverAsync_ComFalha_DeveDevolverODetalheDaCli`).
- Verificações: saídas reais conferidas com nome inexistente (`claude` 2.1.309: código 1, stderr; `codex-cli` 0.164.0: código 0, stdout), registradas em AUTO-06. `dotnet build BuildTools.sln -c Release --no-restore` → 0 erros, 0 avisos; runner nativo `-class …InstaladorMcpServiceTestes` → 9 testes, 0 falhas; suíte completa → 459 testes, 0 falhas.
- Perfil de qualidade: QA-01..QA-04 e QA-07 sem hits. Ressalva QA-08 nova: `BuildTools.Testes/Services/InstaladorMcpServiceTestes.cs:104` (método de teste `[Theory]` com 4 parâmetros). Demais hits QA-08 são preexistentes ou falsos positivos (literais).
- Estado validado: worktree após T04, Release, net10.0.
- Pendências: nenhuma.

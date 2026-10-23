# Snapshot de contexto — instalar-mcp

> Pistas para a próxima sessão, não autoridade: artefatos, manifestos, handoffs, relatórios e código vencem em conflito. Protocolo: skill `sdd-snapshot`.

## Cabeçalho

- status: encerrado
- gerado: 2026-10-23
- etapa: aceite
- fonte_etapa: codereview_3/codereview.md
- cobre_ate: codereview_3 (aceite automático AUTO-09)
- autoria_codigo: sim
- git_head: c5f5ea8
- worktree: 15 alterados (não commitados): BuildTools/Models, BuildTools/Services, BuildTools.Testes/Services, tasks/prd-instalar-mcp, tasks/triagem-log.jsonl; `.claude/settings.local.json` é preexistente e pessoal
- proximo_passo: — (feature concluída; commit só se o usuário pedir, pela skill `commit`)
- outros_elegiveis: —
- substituido_por: —

## Mapa de carga

| Camada | Carregar quando |
| --- | --- |
| `agora` | Início da sessão: cabeçalho, resumo do próximo passo, pendências aguardando o usuário |
| `ao-selecionar` | A unidade escolhida casa com um gatilho: ID de task ou achado, arquivo afetado ou ID de rastreabilidade |
| `ao-editar` | Prestes a editar ou criar um caminho que casa com um gatilho |
| `ao-executar` | Prestes a rodar um comando que casa, ou ele acabou de falhar |
| `sob-demanda` | O resumo não basta: siga o ponteiro `fonte:`, só aquela seção |

Sessões de revisão carregam só cabeçalho, resumo do próximo passo, `Pendências abertas` e entradas `ao-executar`.

Formato de entrada: `- [ID] (quando: camada: gatilho; gatilho) resumo — fonte: caminho#seção; até: condição`

## Resumo do próximo passo

- Por que é o próximo: T01 concluída (serviços + testes); T02 depende só de T01. Modo auto (DEC-H04); HIL 2 aprovado (DEC-A04).
- Ler primeiro: `task_02.md`, depois `done/task_01.md#Handoff`, TechSpec DEC-06 e `#contratos-e-dados`.
- Pontos de mudança conhecidos: `BuildTools/Startup.cs:ConfigureServices` (registrar `IExecutorProcessos`, `ILocalizadorExecutavel`, `IProcessoAtual`, `IInstaladorMcpService`, os 2 Comandos) e `ConfigureCommands` (adicionar ao root); `BuildTools.Testes/StartupTestes.cs` (asserção `c is McpCommand` existe; acrescentar os novos); `docs/HELP_CLI.md` (tabela de comandos linha 40 e seção `8) mcp`).
- Entradas aplicáveis: D-01, A-01, A-02, M-01.
- Atenção: o Comando imprime as mensagens (o serviço não escreve no console).

## Decisões

- [D-01] (quando: ao-selecionar: T02; DEC-05; DEC-06) O `InstaladorMcpService` só devolve `ResultadoClienteMcp`; o Comando imprime `[SUCCESS]` (com "reinicie o <cliente>"), `[WARN]` para `ClienteAusente`, `[ERROR]` para `Falha`, `[INFO]` para `NaoRegistrado`, respeitando `--silencioso` (erros sempre) e `--sem-cor`; código de saída 1 só com `Falha` — fonte: done/task_01.md#Handoff; até: T02 concluída

## Aprendizados

- [A-01] (quando: ao-executar: dotnet test; ao-executar: BuildTools.Testes.dll) Validação pelo runner nativo xUnit: `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll` (filtros `-class`/`-method`); suíte atual 442 testes verdes — fonte: tasks/prd-servidor-mcp/workflow.md#Eventos; até: próxima sessão
- [A-02] (quando: ao-executar: bash heredoc longo) Heredocs longos com Python no Bash quebram (`unexpected EOF`); gravar o script num arquivo do scratchpad e executar com `PYTHONUTF8=1 python <arquivo>` (argumentos com acento corrompem sem `PYTHONUTF8=1`) — fonte: —; até: próxima sessão

## Mapa de código

- [M-01] (quando: ao-editar: BuildTools/Commands/Mcp*Command.cs) Padrão de Comando: `BuildTools/Commands/EmpacotarCommand.cs` (opções globais por `[FromKeyedServices("silencioso"|"semCor")]`, `SetAction`, `Handle`); `McpCommand.cs` usa `-pp` para `--permitir-producao`; opção `--cliente` com validação de `todos|claude|codex` como `AmbienteValidator.CriarOpcaoAmbiente` — fonte: —; até: T02 concluída

## Pendências abertas

- [P-01] (quando: ao-selecionar: T03) ISCC (Inno Setup) pode não estar instalado; TC-08 aceita revisão do `.iss` + limitação registrada — fonte: techspec.md#abordagem-de-testes; até: T03 concluída

# Relatório de code review — instalar-mcp

## Resumo

- Status: APROVADO COM RESSALVAS
- Execução: revisor delegado
- Escopo Git: `c5f5ea8e6ccf60ac4bcfa0600206458e7316218c..worktree atual` (HEAD = base; mudanças não commitadas e arquivos novos)
- Revisão anterior: `tasks/prd-instalar-mcp/codereview_2/codereview.md`

## Fontes e escopo

| Fonte | Caminho ou referência | Estado |
| --- | --- | --- |
| PRD | `tasks/prd-instalar-mcp/prd.md` | lido; sha256 `2eeb0a43…` igual ao aprovado (DEC-A03) |
| TechSpec | `tasks/prd-instalar-mcp/techspec.md` | lido; sha256 `e315b905…` igual ao aprovado (DEC-A04) |
| Manifesto | `tasks/prd-instalar-mcp/tasks.md` | lido; sha256 `612765ff…`, igual ao de `codereview_2` e diferente do aprovado `e19104ae…` (ver limitações) |
| Decisões | `workflow.md`, `decisoes-autonomas.md` | lidos (DEC-H01..H05, DEC-A01..A08, AUTO-01..AUTO-08) |
| Handoffs | `done/task_01.md`, `done/task_02.md`, `done/task_03.md` | presentes; conteúdo já verificado em `codereview_2`, sem mudança depois dela (mtime) |
| Correções desta rodada | `codereview_2/done/task_06.md`, `codereview_2/done/task_07.md` | lidas; T06.1, T06.2 e T07.1 marcadas, com handoff |
| Correções anteriores | `codereview_1/done/task_04.md`, `codereview_1/done/task_05.md` | presentes; sem mudança depois de `codereview_2` |
| Snapshot | `snapshot-contexto.md` | carregado pelo filtro de etapa independente; atrasado (ver limitações) |
| Checkpoint | `checkpoint.json` | lido: `phase: revisao`, `active_work` com `scope: codereview_3`, `correction_round: 2` |
| Implementação | diff contra a base: `BuildTools/Startup.cs`, `BuildTools.Testes/StartupTestes.cs`, `_build/build-tools.iss`, `docs/HELP_CLI.md`; 13 arquivos novos de produção e 6 de teste | delimitado |

Conjunto das correções: depois de `codereview_2/codereview.md`, só estes arquivos do projeto têm data de modificação mais nova: `BuildTools/Services/InstaladorMcpService.cs`, `BuildTools.Testes/Services/InstaladorMcpServiceTestes.cs`, `BuildTools.Testes/Commands/McpInstalarCommandTestes.cs`, `codereview_2/done/task_06.md`, `codereview_2/done/task_07.md`, `decisoes-autonomas.md`, `workflow.md`, `checkpoint.json` e `checkpoint.previous.json`. Os 3 arquivos de código são exatamente os arquivos declarados nos handoffs de T06 e T07. A contagem da suíte passou de 459 (`codereview_2`) para 462: 2 testes de T06.2 e 1 teste de T07.1.

Fora da implementação: `tasks/triagem-log.jsonl` (artefato de triagem), `.claude/settings.local.json` (pessoal, preexistente segundo `workflow.md#estado-inicial`) e `.context-brake/runtime/` (dados de sessão).

## Matriz de cobertura

| Origem | Obrigação | Implementação | Teste | Estado | Evidência |
| --- | --- | --- | --- | --- | --- |
| RF-01 | Registro no Claude (`-s user`) e no Codex com os argumentos exatos | `BuildTools/Services/InstaladorMcpService.cs:28-32,52-55,131-132` | `InstaladorMcpServiceTestes.InstalarAsync_ComOsDoisClientes_DeveRemoverEAdicionarComOsArgumentosExatos` | conforme | O teste compara as 4 linhas exatas de `remove` e `add` (`:56-64`). |
| RF-02 | Registro do executável em execução; modo `dotnet <dll> mcp` | `ComandoServidorMcp.cs` (`Montar`), `ProcessoAtual.cs` | `ComandoServidorMcpTestes` | conforme | Sem mudança desde `codereview_2`; testes passam. |
| RF-03 | `--cliente todos/claude/codex`; valor inválido é erro da CLI | `SaidaClienteMcp.cs`, `InstaladorMcpService.cs:128-129` | `McpInstalarCommandTestes` (`:36`, `:47`), `McpRemoverCommandTestes`, `InstalarAsync_SoCodex…` (`:80`) | conforme | `mcp-instalar --help` do exe publicado nesta revisão mostra `-c, --cliente <claude\|codex\|todos>` com `[default: todos]`. |
| RF-04 | `--permitir-producao` no fim dos argumentos | `ComandoServidorMcp.cs`, `McpInstalarCommand.cs` | `ComandoServidorMcpTestes`, `InstalarAsync_SoCodexComProducao…` (`:79`) | conforme | Argumentos terminam em `mcp --permitir-producao`; `--help` mostra `-pp, --permitir-producao`. |
| RF-05 | `remove` antes de `add`; falha do `remove` ignorada | `InstaladorMcpService.cs:51-52` | `InstalarAsync_SoCodexComProducaoERegistroAnteriorAusente_DeveIgnorarAFalhaDoRemove` | conforme | O resultado do `remove` continua descartado. Uma exceção de início no `remove` também é descartada (`:116-126`). |
| RF-06 | Cliente ausente: `[WARN]` e continua; nenhum cliente: saída 0 | `InstaladorMcpService.cs:44-49,77-82`, `SaidaClienteMcp.cs:85` | `InstalarAsync_ComClienteAusenteEFalhaNoOutro…`, `McpInstalarCommandTestes.InvokeAsync_ComRegistroEClienteAusente…` (`:58`), `InvokeAsync_SemNenhumClienteNoPath_DeveRetornarZeroEExibirUmAvisoPorCliente` (`:77-94`) | conforme | O teste novo de T07 prova saída 0, 2 `[WARN]` e nenhum `[ERROR]` com os 2 clientes ausentes. |
| RF-07 | Falha do `add`: `[ERROR]` com cliente e stderr, saída 1; sucesso: `[SUCCESS]` | `InstaladorMcpService.cs:57-62,134-139`, `SaidaClienteMcp.cs:58-60,73` | `InstalarAsync_ComClienteAusenteEFalhaNoOutro…`, `InstalarAsync_QuandoACliDeUmClienteNaoInicia…` (`:132-143`), `McpInstalarCommandTestes.InvokeAsync_ComFalhaDeUmClienteEmModoSilencioso…` (`:97`) | conforme | Uma CLI que não inicia agora também vira `Falha` do cliente e o outro cliente continua (TechSpec `#erros-segurança-e-recuperação`). |
| RF-08 | `mcp-remover`: argumentos exatos; registro ausente é `[INFO]`, não erro | `InstaladorMcpService.cs:69-92,100-107` | `RemoverAsync_ConformeSaidaDaCli…` (5 casos, `:100-105`), `RemoverAsync_ComFalha…` (`:119`), `RemoverAsync_QuandoACliDeUmClienteNaoInicia…` (`:146-157`), `McpRemoverCommandTestes` | conforme | Critério `SituacaoRemocao` sem mudança; exceção de início na remoção dá `Falha` e o Codex é processado. |
| RF-09 | Nenhum `-e`/`--env` | `InstaladorMcpService.cs:54,131-132` | `InstalarAsync_ComOsDoisClientes…:65` | conforme | Os argumentos vêm só de constantes e do processo atual. |
| RF-10 | Instalador executa `mcp-instalar` (usuário original, sem janela); desinstalador executa `mcp-remover` | `_build/build-tools.iss:57,61,150-151` | Compilação ISCC (TC-08), reaproveitada | conforme | Seções literais da DEC-07; `DeleteFile` em `usPostUninstall` (DEC-A05). O `.iss` não mudou depois de `codereview_2`. A execução real do instalador não foi feita (ver limitações). |
| RF-11 | `docs/HELP_CLI.md` documenta os 2 comandos e cita a instalação automática | `docs/HELP_CLI.md:41-42,311,407-476` | revisão | conforme | Sem mudança desde `codereview_2`. |
| RNF-01 | Processos e PATH injetáveis; testes não chamam CLIs reais | `IExecutorProcessos`, `ILocalizadorExecutavel`, `IProcessoAtual`; `Startup.cs` | `InstaladorMcpServiceTestes` com substitutos | conforme | Os 2 testes novos de T06 usam o `IExecutorProcessos` substituído. |
| RNF-02 | Cliente `.exe` ou `.cmd`; caminho com espaço | `ExecutorProcessos.cs:45-79`, `LocalizadorExecutavel.cs` | `ExecutorProcessosTestes`, `LocalizadorExecutavelTestes` | conforme | Sem mudança desde `codereview_2`; testes passam. |
| RNF-03 | Regressão: suíte verde; `mcp` sem mudança | `McpCommand.cs` sem diff contra a base | suíte completa | conforme | 462 testes, 0 falhas; `git diff --stat c5f5ea8 -- BuildTools/Commands/McpCommand.cs` vazio. |
| RNF-04 | `dotnet publish` Release trimmed sem avisos novos | — | rebuild + publish | conforme | 0 avisos com `Rebuild;Publish`. |
| TC-01..TC-07 | Testes da TechSpec | ver linhas acima | ver linhas acima | conforme | Classes da feature: 25 testes, 0 falhas. |
| TC-08 | `.iss` revisado e compilado | `_build/build-tools.iss` | ISCC 6 (`codereview_2`) | conforme | Evidência reaproveitada: o `.iss` não mudou depois da compilação registrada em `codereview_2` ("Successful compile", nenhum aviso). |
| codereview_2/M-02 → T06 | Exceção ao iniciar a CLI de um cliente vira `Falha` desse cliente; o outro continua; outras exceções propagam | `InstaladorMcpService.cs:52,55,84,116-126` | `InstalarAsync_QuandoACliDeUmClienteNaoInicia_DeveReportarFalhaESeguirParaOOutro` (`:132-143`), `RemoverAsync_QuandoACliDeUmClienteNaoInicia_DeveReportarFalhaESeguirParaOOutro` (`:146-157`) | conforme | O filtro `when (ex is Win32Exception or InvalidOperationException)` limita a conversão às 2 exceções da T06; a mensagem vai para `Erro` e `Detalhar` a devolve. Os 3 pontos de chamada do executor usam o método privado. |
| codereview_2/M-04 → T07 | Teste do RF-06 com os 2 clientes ausentes | `McpInstalarCommandTestes.cs:77-94` | o próprio teste | conforme | Saída 0, 1 `[WARN]` por cliente, nenhum `[ERROR]`; nenhum código de produção alterado por T07. |

## Conformidade com rules e skills

| Regra ou skill | Estado | Evidência |
| --- | --- | --- |
| AGENTS.md — Commands fazem parsing; regras nos Services | OK | A conversão de exceção da T06 ficou no serviço (`InstaladorMcpService.cs:116-126`). |
| AGENTS.md — registros em `Startup.ConfigureServices`, contratos `I*` | OK | `Startup.cs:139-148`; `StartupTestes.cs:35-37`. |
| AGENTS.md — namespaces file-scoped, `public sealed`, `_camelCase`, kebab-case, XML doc | OK | O método privado novo `ExecutarAsync` tem documentação XML (`:109-115`). |
| AGENTS.md:22 — "Em comandos, … relance a exceção"; "em lotes, acumule falhas no resultado quando esse for o padrão do serviço" | OK no serviço; NOK com precedente nos Comandos | O `catch` novo do serviço acumula a falha no resultado por cliente, como a segunda parte da regra permite. `McpInstalarCommand.cs:81-85` e `McpRemoverCommand.cs:73-77` continuam a devolver 1 sem relançar (M-01, aceito por DEC-A08). |
| AGENTS.md — opções globais `--silencioso`, `--sem-cor`, `--resumo` | OK parcial | `--resumo` não é lido, como em `McpCommand`. PRD e TechSpec não exigem `--resumo`. |
| AGENTS.md — testes espelham pastas, sufixo `Testes`, `Metodo_Cenario_DeveComportamento`, AAA | OK | Os 3 testes novos seguem o padrão e têm `// Arrange`, `// Act`, `// Assert`. |
| `dotnet-efficient-validation` | OK | restore, build, runner nativo xUnit e publish executados uma vez cada. |
| Política desktop .NET (E2E) | N/A | E2E omitido por política; a omissão não é teste aprovado. |

## Perfil de qualidade

Arquivos: os 13 arquivos C# novos de produção, os 6 de teste, `BuildTools/Startup.cs` e `BuildTools.Testes/StartupTestes.cs` (21 arquivos).

| ID | Regra | Classe | Comando | Hits | Estado |
| --- | --- | --- | --- | --- | --- |
| QA-01 | `async void`, `.Result`, `.Wait()`, `GetResult()` | bloqueante | `rg -n -P --type cs '<regex QA-01>' $arquivos` | 0 | OK |
| QA-02 | `GetRequiredService`/`GetService` fora de raiz | bloqueante | `rg -n -P --type cs 'GetRequiredService<\|GetService<' $arquivos` | 5 novos de 28 | `Startup.cs:147-148` (2): justificado pela TechSpec (raiz de composição). `StartupTestes.cs:35-37` (3): teste da raiz de composição. Pré-existente na base: 8 em `Startup.cs` e 15 em `StartupTestes.cs`. Sem mudança desde `codereview_2`. |
| QA-03 | `catch { }` vazio | bloqueante | `rg -n -P --type cs 'catch\s*\{\s*\}' $arquivos` | 0 | OK. O `catch` novo (`InstaladorMcpService.cs:122`) tem filtro e devolve resultado. |
| QA-04 | `#nullable disable` / `#pragma warning disable` | bloqueante | `rg -n -P --type cs '#nullable disable\|#pragma warning disable' $arquivos` | 0 | OK |
| QA-07 | `throw new Exception(`, `DateTime.Now/UtcNow` | ressalva | `rg -n -P --type cs 'throw new Exception\(\|DateTime\.(Now\|UtcNow)' $arquivos` | 0 | OK |
| QA-08 | 4+ parâmetros em métodos novos; arquivo > 500 linhas | ressalva | `rg -n -P --type cs '\w+\((?:[^),]+,){3,}[^)]*\)' $arquivos` + inspeção dos construtores em várias linhas | 17 brutos; 5 reais, 0 novos desde `codereview_2` | ressalva: `McpInstalarCommand.HandleAsync` (`:67`), construtor `McpInstalarCommand` (`:30-36`), construtor `McpRemoverCommand` (`:25-31`), record `ClienteCli` (`InstaladorMcpService.cs:141`), `[Theory]` `RemoverAsync_ConformeSaidaDaCli…` (`InstaladorMcpServiceTestes.cs:105`). Os outros 12 hits são chamadas e literais. O método novo `ExecutarAsync` tem 2 parâmetros. Maior arquivo: `Startup.cs`, 205 linhas. |

- Baseline do terreno: aplicado da TechSpec para `Startup.cs`. A TechSpec não lista `StartupTestes.cs`; os 15 hits QA-02 desse arquivo na base foram conferidos com `git show c5f5ea8:BuildTools.Testes/StartupTestes.cs`.
- Hits descontados por baseline: 23 (8 em `Startup.cs`, 15 em `StartupTestes.cs`).
- Ressalvas acumuladas na feature: 5 (QA-08).
- Escalonamento sugerido: gatilho não definido no perfil da TechSpec; nenhum escalonamento sugerido.

## Aderência à TechSpec

| Decisão ou contrato | Estado | Evidência |
| --- | --- | --- |
| DEC-01 — CLIs oficiais; `remove` + `add` | SIM | `InstaladorMcpService.cs:51-55`; nenhum acesso a `~/.claude.json` ou `config.toml`. |
| DEC-02 — `ComandoServidorMcp.Montar` e `IProcessoAtual` | SIM | Sem mudança desde `codereview_2`. |
| DEC-03 — PATH × PATHEXT | SIM | `LocalizadorExecutavel.cs`, sem mudança. |
| DEC-04 — `ArgumentList` para `.exe`; `cmd /d /s /c` para `.cmd`; tempo limite 60 s | SIM (desvio registrado) | `ExecutorProcessos.cs:12,45-79`; contrato assíncrono registrado em AUTO-07/DEC-A07. |
| DEC-05 — serviço com `Instalar`/`Remover`; mensagens `[INFO]/[WARN]/[ERROR]/[SUCCESS]` | SIM (desvio registrado) | O serviço devolve `ResultadoClienteMcp`; `SaidaClienteMcp` escreve no console (AUTO-07/DEC-A07). |
| DEC-06 — Comandos, `--cliente/-c`, `--permitir-producao/-pp`, saída 1 com `Falha` | SIM | `--help` do exe publicado; `McpInstalarCommandTestes`. |
| DEC-07 — `[Run]`/`[UninstallRun]` literais | SIM | `_build/build-tools.iss:57,61`; `usPostUninstall` (`:150-151`) por AUTO-05/DEC-A05. |
| Erros e bordas — "`add` falha → erro com stderr, segue para o próximo cliente"; "tempo limite → `Falha`"; "`remove` ausente → `NaoRegistrado`" | SIM | `InstaladorMcpService.cs:100-107,116-126`; a parte "segue para o próximo cliente" agora vale também quando a CLI não inicia (T06). |
| Contratos — argumentos exatos | SIM | `InstaladorMcpServiceTestes.cs:56-64,79,115`. |

## Tasks verificadas

| Task | Localização | Estado | Handoff e evidência |
| --- | --- | --- | --- |
| T01 | `done/task_01.md` | COMPLETA | Verificada em `codereview_2`; sem mudança depois. Desvio coberto por DEC-A07. |
| T02 | `done/task_02.md` | COMPLETA | Verificada em `codereview_2`; sem mudança depois. |
| T03 | `done/task_03.md` | COMPLETA | Verificada em `codereview_2`; sem mudança depois. Desvio coberto por DEC-A05. |
| T04 | `codereview_1/done/task_04.md` | COMPLETA | Verificada em `codereview_2`; `SituacaoRemocao` sem mudança de lógica. |
| T05 | `codereview_1/done/task_05.md` | COMPLETA | Verificada em `codereview_2`; AUTO-07/DEC-A07 presentes; TechSpec com o hash aprovado. |
| T06 | `codereview_2/done/task_06.md` | COMPLETA | T06.1 e T06.2 marcadas. Só `InstaladorMcpService.cs` e `InstaladorMcpServiceTestes.cs` mudaram. Os 2 testes passam; suíte 462 verde; build 0 avisos; QA-01..QA-04 sem hit novo. |
| T07 | `codereview_2/done/task_07.md` | COMPLETA | T07.1 marcada. Só `McpInstalarCommandTestes.cs` mudou; o teste novo passa; suíte verde. |

Links de `tasks.md` para `done/task_0N.md` estão íntegros. Dependências T01 → T02 → T03 coerentes. `tasks.md#Estado` marca T01..T03 como concluídas. T06 e T07 não têm dependências e estão em `codereview_2/done/`. DEC-A08/AUTO-08 registra a destinação das ressalvas de `codereview_2`.

## Validações executadas

- Perfil e exclusões: .NET 10, xUnit v3 com runner nativo; E2E omitido por política desktop .NET.
- Estado validado: worktree atual sobre `c5f5ea8` (depois de T06 e T07), Release, `net10.0`; publish `win-x64` single file, self-contained, trimmed.
- Evidência reaproveitada: a compilação ISCC (TC-08) e as saídas reais de `claude mcp remove`/`codex mcp remove` com nome inexistente, de `codereview_2`. Razão: o `.iss` não mudou depois de `codereview_2/codereview.md` (`find -newer`), e o critério `MENSAGEM_NAO_REGISTRADO`/`SituacaoRemocao` não mudou; a versão das CLIs não foi alterada pelo diff.
- Aceite manual: opcional e não essencial segundo a TechSpec; não executado (ver limitações).

| Comando | Resultado | Obrigações cobertas |
| --- | --- | --- |
| `dotnet restore BuildTools.sln` | passou | — |
| `dotnet build BuildTools.sln --configuration Release --no-restore --no-incremental` | passou (0 erros, 0 avisos) | RNF-03, T06, T07 |
| `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll` | passou: 462 total, 0 falhas, 0 ignorados | TC-01..TC-07, RF-01..RF-09, RNF-01..RNF-03 |
| `… BuildTools.Testes.dll -class …InstaladorMcpServiceTestes -class …McpInstalarCommandTestes -class …McpRemoverCommandTestes` | passou: 25 total, 0 falhas | RF-01..RF-09, T06, T07 |
| `… BuildTools.Testes.dll -method '*QuandoACliDeUmClienteNaoInicia*' -method '*SemNenhumClienteNoPath*'` | passou: 3 total, 0 falhas | T06, T07 |
| `dotnet msbuild BuildTools/BuildTools.csproj -restore -t:Rebuild;Publish -p:Configuration=Release -p:PublishSingleFile=true -p:SelfContained=true -p:PublishTrimmed=true -p:RuntimeIdentifier=win-x64 -p:PublishDir=<scratchpad>` | passou (0 avisos) | RNF-04, TC-07 |
| `<exe publicado> mcp-instalar --help` | passou (`-c, --cliente <claude\|codex\|todos>` com `[default: todos]`; `-pp, --permitir-producao`) | RF-03, RF-04 |
| `sha256sum prd.md techspec.md tasks.md` | PRD e TechSpec iguais ao aprovado; `tasks.md` igual a `codereview_2` | fontes |
| Perfil de qualidade (`rg` QA-01..QA-08) | ver seção Perfil | QA-01..QA-08 |
| ISCC 6 sobre cópia do `.iss` (de `codereview_2`) | passou ("Successful compile"), reaproveitado | RF-10, TC-08 |

## Achados

Nenhum achado novo nesta revisão.

### Melhorias opcionais

| ID | Origem | Evidência | Sugestão |
| --- | --- | --- | --- |
| M-01 | AGENTS.md:22 (Comandos relançam a exceção) | `McpInstalarCommand.cs:81-85`, `McpRemoverCommand.cs:73-77` devolvem 1 sem relançar. | Aceita por DEC-A08 (precedente `NotificarMarketCommand`). Nenhuma ação nesta feature. |
| M-02 | RNF-02 | `ExecutorProcessos.cs:76-79` não trata `%` na linha do `cmd`. | Aceita por DEC-A08 (caso raro). Nenhuma ação nesta feature. |
| M-03 | QA-08 (ressalva) | 5 membros com 4 parâmetros (ver Perfil). | Aceita por DEC-A08. Os construtores seguem o padrão dos Comandos. |

## Achados anteriores (somente em re-revisão)

| Revisão/ID | Estado | Evidência atual |
| --- | --- | --- |
| codereview_2/M-01 | persistente — aceito por DEC-A08 | `McpInstalarCommand.cs:81-85`, `McpRemoverCommand.cs:73-77` sem mudança. Nesta revisão: M-01. |
| codereview_2/M-02 | resolvido | `InstaladorMcpService.cs:116-126` converte `Win32Exception` e `InvalidOperationException` em `ResultadoProcesso(-1, "", mensagem)`; chamadas em `:52,55,84`. Testes `:132-143` e `:146-157` passam. |
| codereview_2/M-03 | persistente — aceito por DEC-A08 | `ExecutorProcessos.cs:76-79` sem mudança. Nesta revisão: M-02. |
| codereview_2/M-04 | resolvido | `McpInstalarCommandTestes.cs:77-94` (`InvokeAsync_SemNenhumClienteNoPath_DeveRetornarZeroEExibirUmAvisoPorCliente`) passa. |
| codereview_2/M-05 | persistente — aceito por DEC-A08 | Os mesmos 5 hits QA-08; nenhum novo. Nesta revisão: M-03. |
| codereview_1/CR-01 | resolvido (continua) | `SituacaoRemocao` (`InstaladorMcpService.cs:100-107`) sem mudança de lógica; 5 casos `:100-105` passam. |
| codereview_1/CR-02 | resolvido (continua) | AUTO-07/DEC-A07 presentes; TechSpec com sha256 aprovado `e315b905…`. |

## Limitações e pendências

- Aceite manual (instalar, `claude mcp get buildtools`, `codex mcp get buildtools`, desinstalar) não executado: o contrato desta revisão proíbe executar o instalador e os comandos `mcp-instalar`/`mcp-remover` reais. A TechSpec marca esse aceite como opcional e não essencial. OBJ-01 e o comportamento real do `[Run]`/`[UninstallRun]` ficam `não verificável`. Não altera o status.
- TC-08 e as saídas reais das CLIs para registro ausente são evidência reaproveitada de `codereview_2`, não executada de novo. O `.iss` e o critério de classificação não mudaram depois dela. Não altera o status.
- A saída de sucesso de `claude mcp remove`/`codex mcp remove` com registro existente não foi conferida, porque o contrato proíbe remover um registro real. Impacto baixo: `Removido` exige só código 0 sem a mensagem `No MCP server named`. Não altera o status.
- O critério de `NaoRegistrado` depende do texto em inglês das CLIs (AUTO-06). O risco está aceito nos Riscos da TechSpec.
- Snapshot atrasado: `cobre_ate: T01` e `etapa: tasks`, mas o manifesto mostra T01..T03 concluídas e as correções T04..T07 estão em `codereview_1/done/` e `codereview_2/done/`. O resumo do próximo passo foi tratado como obsoleto. `git_head` confere (`c5f5ea8`); o worktree cresceu depois do snapshot. Só cabeçalho, resumo, `Pendências abertas` e entradas `ao-executar` (A-01, A-02) foram carregados. P-01 (ISCC) continua resolvida por `codereview_2`.
- `tasks.md` tem sha256 `612765ff…`, diferente do aprovado `e19104ae…` (DEC-A04), igual ao de `codereview_2`. O arquivo não é rastreado no Git; não é possível provar que só `Estado` e `Problemas e soluções` mudaram.
- `decisoes-autonomas.md#AUTO-08` tem hora `2026-10-23 12:00`, anterior à de AUTO-07 (`15:20`) no mesmo dia. É inconsistência de cronologia do log de decisões, sem impacto no código nem no status.
- A TechSpec não define gatilho de escalonamento no perfil de qualidade; nenhuma skill de escalonamento foi sugerida.
- O Baseline do terreno da TechSpec não lista `BuildTools.Testes/StartupTestes.cs`; a classificação dos hits QA-02 desse arquivo usou a base Git.
- A revisão não registra nada em `workflow.md` (contrato do revisor delegado); a sessão chamadora decide o registro.

## Conclusão

As 3 tasks da feature e as 4 tasks de correção (T04..T07) estão completas. A suíte passa (462 testes), o build e o publish trimmed não têm avisos, e o `.iss` não mudou depois da compilação aprovada. Todas as obrigações da matriz estão conformes. As ressalvas M-02 e M-04 de `codereview_2` estão resolvidas: uma CLI que não inicia vira `Falha` só daquele cliente, e o caso "nenhum cliente no PATH → saída 0" tem teste. Não há hit bloqueante novo sem justificativa. O status é APROVADO COM RESSALVAS por 5 hits de ressalva QA-08 e pelas melhorias opcionais M-01..M-03, todas aceitas por DEC-A08 sem nova correção exigida.

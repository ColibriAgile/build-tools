# Relatório de code review — instalar-mcp

## Resumo

- Status: APROVADO COM RESSALVAS
- Execução: revisor delegado
- Escopo Git: `c5f5ea8e6ccf60ac4bcfa0600206458e7316218c..worktree atual` (HEAD = base; mudanças não commitadas e arquivos novos)
- Revisão anterior: `tasks/prd-instalar-mcp/codereview_1/codereview.md`

## Fontes e escopo

| Fonte | Caminho ou referência | Estado |
| --- | --- | --- |
| PRD | `tasks/prd-instalar-mcp/prd.md` | lido; sha256 `2eeb0a…` igual ao aprovado (DEC-A03) |
| TechSpec | `tasks/prd-instalar-mcp/techspec.md` | lido; sha256 `e315b905…` igual ao aprovado (DEC-A04) |
| Manifesto | `tasks/prd-instalar-mcp/tasks.md` | lido; sha256 `612765…`, igual ao da revisão anterior e diferente do aprovado `e19104…` (ver limitações) |
| Decisões | `workflow.md`, `decisoes-autonomas.md` | lidos (DEC-H01..H05, DEC-A01..A07, AUTO-01..AUTO-07) |
| Handoffs | `done/task_01.md`, `done/task_02.md`, `done/task_03.md` | lidos |
| Correções | `codereview_1/done/task_04.md`, `codereview_1/done/task_05.md` | lidas; sem manifesto de correções (a skill `sdd-planejar-correcoes` não cria manifesto) |
| Snapshot | `snapshot-contexto.md` | carregado pelo filtro de etapa independente; atrasado (ver limitações) |
| Implementação | diff contra a base: `BuildTools/Startup.cs`, `BuildTools.Testes/StartupTestes.cs`, `_build/build-tools.iss`, `docs/HELP_CLI.md`; 13 arquivos novos de produção e 6 de teste | delimitado |

Conjunto das correções: depois de `codereview_1/codereview.md`, só estes arquivos têm data de modificação mais nova: `BuildTools/Services/InstaladorMcpService.cs`, `BuildTools.Testes/Services/InstaladorMcpServiceTestes.cs`, `codereview_1/done/task_04.md`, `codereview_1/done/task_05.md`, `decisoes-autonomas.md`, `workflow.md`, `checkpoint.json` e `checkpoint.previous.json`. Nenhum arquivo fora do escopo de T04 e T05 mudou. A matriz abaixo foi verificada de novo no estado atual.

Fora da implementação: `tasks/triagem-log.jsonl` (artefato de triagem) e `.claude/settings.local.json` (pessoal, preexistente segundo `workflow.md#estado-inicial`).

## Matriz de cobertura

| Origem | Obrigação | Implementação | Teste | Estado | Evidência |
| --- | --- | --- | --- | --- | --- |
| RF-01 | Registro no Claude (`-s user`) e no Codex com os argumentos exatos | `BuildTools/Services/InstaladorMcpService.cs:27-31,53` | `InstaladorMcpServiceTestes.InstalarAsync_ComOsDoisClientes_DeveRemoverEAdicionarComOsArgumentosExatos` | conforme | O teste compara as 4 linhas exatas de `remove` e `add` (`:55-63`). |
| RF-02 | Registro do executável em execução; modo `dotnet <dll> mcp` | `ComandoServidorMcp.cs` (`Montar`), `ProcessoAtual.cs:11,14` | `ComandoServidorMcpTestes` | conforme | `Environment.ProcessPath` e `AppContext.BaseDirectory` + `BuildTools.dll`. |
| RF-03 | `--cliente todos/claude/codex`; valor inválido é erro da CLI | `SaidaClienteMcp.cs:21-45`, `InstaladorMcpService.cs:108-109` | `McpInstalarCommandTestes.InvokeAsync_ConformeOpcoes…`, `…ComClienteInvalido…`; `McpRemoverCommandTestes.InvokeAsync_ConformeCliente…`; `InstalarAsync_SoCodex…` (`:79`) | conforme | `--help` do exe publicado mostra `-c, --cliente <claude\|codex\|todos>` com padrão `todos`. |
| RF-04 | `--permitir-producao` no fim dos argumentos | `ComandoServidorMcp.cs:33`, `McpInstalarCommand.cs:18-21` | `ComandoServidorMcpTestes` (`:13-14`), `InstalarAsync_SoCodexComProducao…` (`:78`) | conforme | Argumentos terminam em `mcp --permitir-producao`. |
| RF-05 | `remove` antes de `add`; falha do `remove` ignorada | `InstaladorMcpService.cs:50-54` | `InstalarAsync_SoCodexComProducaoERegistroAnteriorAusente_DeveIgnorarAFalhaDoRemove` | conforme | O resultado do `remove` continua descartado na instalação. |
| RF-06 | Cliente ausente: `[WARN]` e continua; nenhum cliente: saída 0 | `InstaladorMcpService.cs:41-48,74-81`, `SaidaClienteMcp.cs:84-91` | `InstalarAsync_ComClienteAusenteEFalhaNoOutro…`, `McpInstalarCommandTestes.InvokeAsync_ComRegistroEClienteAusente…` | conforme | O caso "os 2 ausentes" não tem teste; a lógica de saída é a mesma (M-04 persiste). |
| RF-07 | Falha do `add`: `[ERROR]` com cliente e stderr, saída 1; sucesso: `[SUCCESS]` | `InstaladorMcpService.cs:56-61,114-119`, `SaidaClienteMcp.cs:58-63,72-75,91` | `InstalarAsync_ComClienteAusenteEFalhaNoOutro…`, `McpInstalarCommandTestes.InvokeAsync_ComFalhaDeUmClienteEmModoSilencioso…` | conforme | `[ERROR]` sai também com `--silencioso`. |
| RF-08 | `mcp-remover`: argumentos exatos; registro ausente é `[INFO]`, não erro | `InstaladorMcpService.cs:68-91,99-106` (`SituacaoRemocao`) | `RemoverAsync_ConformeSaidaDaCli_DeveIndicarNaoRegistradoRemovidoOuFalha` (5 casos, `:99-103`), `RemoverAsync_ComFalha_DeveDevolverODetalheDaCli`, `McpRemoverCommandTestes` (3 testes) | conforme | A mensagem `No MCP server named` em stdout ou stderr dá `NaoRegistrado`; código 0 sem a mensagem dá `Removido`; os outros casos, inclusive `-1` do tempo limite, dão `Falha`. Saídas reais conferidas nesta revisão com nome inexistente: `claude` 2.1.309 → código 1, mensagem só no stderr; `codex-cli` 0.164.0 → código 0, mensagem no stdout. Argumentos do Claude conferidos em `:114`; do Codex, pelo mesmo `ArgumentosRemover` em `InstalarAsync_ComOsDoisClientes…` (`:60`). |
| RF-09 | Nenhum `-e`/`--env` | `InstaladorMcpService.cs:53,111-112` | `InstalarAsync_ComOsDoisClientes…:64` | conforme | Os argumentos vêm só de constantes e do processo atual. |
| RF-10 | Instalador executa `mcp-instalar` (usuário original, sem janela); desinstalador executa `mcp-remover` | `_build/build-tools.iss:54-61,150-151` | Compilação ISCC (TC-08) | conforme | Seções literais da DEC-07; `DeleteFile` em `usPostUninstall` (DEC-A05). A execução real do instalador não foi feita (ver limitações). |
| RF-11 | `docs/HELP_CLI.md` documenta os 2 comandos e cita a instalação automática | `docs/HELP_CLI.md:41-42,309-311,407-476` | revisão | conforme | A frase "Código de saída `1` quando um cliente falha" (seção 10) agora corresponde ao comportamento de `mcp-remover`. |
| RNF-01 | Processos e PATH injetáveis; testes não chamam CLIs reais | `IExecutorProcessos`, `ILocalizadorExecutavel`, `IProcessoAtual`; `Startup.cs:82-88` | `InstaladorMcpServiceTestes` com substitutos | conforme | `ExecutorProcessosTestes` usa um `.cmd` temporário. |
| RNF-02 | Cliente `.exe` ou `.cmd`; caminho com espaço | `ExecutorProcessos.cs:45-79`, `LocalizadorExecutavel.cs:10-19` | `ExecutorProcessosTestes.ExecutarAsync_ComCmdEmPastaComEspaco…`, `LocalizadorExecutavelTestes` | conforme | O `.cmd` real em pasta com espaço recebe os argumentos íntegros. |
| RNF-03 | Regressão: suíte verde; `mcp` sem mudança | `McpCommand.cs` sem diff contra a base | suíte completa | conforme | 459 testes, 0 falhas. |
| RNF-04 | `dotnet publish` Release trimmed sem avisos novos | — | rebuild + publish | conforme | 0 avisos com `Rebuild;Publish`. |
| TC-01..TC-07 | Testes da TechSpec | ver linhas acima | ver linhas acima | conforme | TC-04 e TC-05 agora cobrem o tempo limite e o erro da CLI na remoção. |
| TC-08 | `.iss` revisado e compilado | `_build/build-tools.iss` | ISCC 6 | conforme | "Successful compile"; `[Run]` linha 57 e `[UninstallRun]` linha 61 processadas; nenhum aviso. |
| codereview_1/CR-01 → T04 | Critério de situação em `RemoverAsync` (AUTO-06) | `InstaladorMcpService.cs:25,85-87,99-106` | 5 casos `:99-103` e `:117-128` | conforme | Os 5 casos dão `NaoRegistrado`, `NaoRegistrado`, `Removido`, `Falha`, `Falha`, como o critério de aceite da T04 exige. |
| codereview_1/CR-02 → T05 | Decisão para o desvio das DEC-04/DEC-05 | `decisoes-autonomas.md#AUTO-07`, `workflow.md` (DEC-A07) | `sha256sum techspec.md` | conforme | Hash da TechSpec igual ao aprovado. |

## Conformidade com rules e skills

| Regra ou skill | Estado | Evidência |
| --- | --- | --- |
| AGENTS.md — Commands fazem parsing; regras nos Services | OK | `McpInstalarCommand.cs`, `McpRemoverCommand.cs` delegam a `IInstaladorMcpService`; a classificação da remoção ficou no serviço. |
| AGENTS.md — registros em `Startup.ConfigureServices`, contratos `I*` | OK | `Startup.cs:82-88,147-148,158-159`. |
| AGENTS.md — namespaces file-scoped, `public sealed`, `_camelCase`, kebab-case, XML doc | OK | Arquivos novos de `BuildTools/`; `SituacaoRemocao` tem documentação XML. |
| AGENTS.md — "reporte `ex.Message` e relance a exceção" | NOK (com precedente) | `McpInstalarCommand.cs:81-86` e `McpRemoverCommand.cs:73-78` devolvem 1 sem relançar, como `NotificarMarketCommand`. M-01 persiste. |
| AGENTS.md — opções globais `--silencioso`, `--sem-cor`, `--resumo` | OK parcial | `--silencioso` e `--sem-cor` tratados; `--resumo` não é lido, como em `McpCommand`. PRD e TechSpec não exigem `--resumo`. |
| AGENTS.md — testes espelham pastas, sufixo `Testes`, `Metodo_Cenario_DeveComportamento`, AAA | OK | `RemoverAsync_ConformeSaidaDaCli_DeveIndicarNaoRegistradoRemovidoOuFalha`, `RemoverAsync_ComFalha_DeveDevolverODetalheDaCli`. |
| AGENTS.md — atualizar `docs/HELP_CLI.md` e testes do comando | OK | `docs/HELP_CLI.md` seções 9 e 10; `McpInstalarCommandTestes`, `McpRemoverCommandTestes`. |
| `dotnet-efficient-validation` | OK | restore, build, runner nativo xUnit e publish executados uma vez cada. |
| Política desktop .NET (E2E) | N/A | E2E omitido por política; a omissão não é teste aprovado. |

## Perfil de qualidade

Arquivos: os 13 arquivos C# novos de produção, os 6 de teste, `BuildTools/Startup.cs` e `BuildTools.Testes/StartupTestes.cs` (21 arquivos).

| ID | Regra | Classe | Comando | Hits | Estado |
| --- | --- | --- | --- | --- | --- |
| QA-01 | `async void`, `.Result`, `.Wait()`, `GetResult()` | bloqueante | `rg -n -P --type cs '<regex QA-01>' $arquivos` | 0 | OK |
| QA-02 | `GetRequiredService`/`GetService` fora de raiz | bloqueante | `rg -n -P --type cs 'GetRequiredService<\|GetService<' $arquivos` | 5 novos de 28 | `Startup.cs:147-148` (2 novos): justificado pela TechSpec (raiz de composição). `StartupTestes.cs:35-37` (3 novos): teste da raiz de composição, mesmo bloco preexistente. Pré-existente: 8 em `Startup.cs` e 15 em `StartupTestes.cs` na base. |
| QA-03 | `catch { }` vazio | bloqueante | `rg -n -P --type cs 'catch\s*\{\s*\}' $arquivos` | 0 | OK |
| QA-04 | `#nullable disable` / `#pragma warning disable` | bloqueante | `rg -n -P --type cs '#nullable disable\|#pragma warning disable' $arquivos` | 0 | OK |
| QA-07 | `throw new Exception(`, `DateTime.Now/UtcNow` | ressalva | `rg -n -P --type cs 'throw new Exception\(\|DateTime\.(Now\|UtcNow)' $arquivos` | 0 | OK |
| QA-08 | 4+ parâmetros em métodos novos; arquivo > 500 linhas | ressalva | `rg -n -P --type cs '\w+\((?:[^),]+,){3,}[^)]*\)' $arquivos` + inspeção dos construtores em várias linhas | 5 reais (1 novo desde a revisão anterior) | ressalva: `McpInstalarCommand.HandleAsync` (`:67`), construtor `McpInstalarCommand` (`:30-36`), construtor `McpRemoverCommand` (`:25-31`), record `ClienteCli` (`InstaladorMcpService.cs:121`) e, novo, `InstaladorMcpServiceTestes.RemoverAsync_ConformeSaidaDaCli…` (`:104`, `[Theory]` com 4 parâmetros). Os outros hits são chamadas e literais (falsos positivos). Maior arquivo: `Startup.cs`, 205 linhas. |

- Baseline do terreno: aplicado da TechSpec para `Startup.cs`. A TechSpec não lista `StartupTestes.cs`; os 15 hits QA-02 desse arquivo na base foram conferidos com `git show c5f5ea8:BuildTools.Testes/StartupTestes.cs`.
- Hits descontados por baseline: 23 (8 em `Startup.cs`, 15 em `StartupTestes.cs`).
- Ressalvas acumuladas na feature: 5 (QA-08).
- Escalonamento sugerido: gatilho não definido no perfil da TechSpec; nenhum escalonamento sugerido.

## Aderência à TechSpec

| Decisão ou contrato | Estado | Evidência |
| --- | --- | --- |
| DEC-01 — CLIs oficiais; `remove` + `add` | SIM | `InstaladorMcpService.cs:50-54`; nenhum acesso a `~/.claude.json` ou `config.toml`. |
| DEC-02 — `ComandoServidorMcp.Montar` e `IProcessoAtual` | SIM | O segundo parâmetro é a pasta base e `Montar` combina `BuildTools.dll`; o efeito é o mesmo. |
| DEC-03 — PATH × PATHEXT, padrão `.COM;.EXE;.BAT;.CMD` | SIM | `LocalizadorExecutavel.cs:10-19`. |
| DEC-04 — `ArgumentList` para `.exe`; `cmd /d /s /c` para `.cmd`; tempo limite 60 s | SIM (desvio registrado) | Comportamento igual. O contrato assíncrono (`ExecutarAsync` + `WaitForExitAsync`) está registrado em AUTO-07/DEC-A07. |
| DEC-05 — serviço com `Instalar`/`Remover`; mensagens `[INFO]/[WARN]/[ERROR]/[SUCCESS]` | SIM (desvio registrado) | O serviço devolve `ResultadoClienteMcp` e `SaidaClienteMcp.Exibir` escreve no console; desvio registrado em AUTO-07/DEC-A07. |
| DEC-06 — Comandos, `--cliente/-c`, `--permitir-producao/-pp`, saída 1 com `Falha` | SIM | `McpInstalarCommand.cs`, `McpRemoverCommand.cs`, `SaidaClienteMcp.cs:91`. |
| DEC-07 — `[Run]`/`[UninstallRun]` literais | SIM | `_build/build-tools.iss:54-61`; mudança `usUninstall` → `usPostUninstall` (`:150-151`) registrada em AUTO-05/DEC-A05. |
| Erros e bordas — "tempo limite → `Falha`"; "`remove` ausente na remoção → `NaoRegistrado`" | SIM | `InstaladorMcpService.cs:99-106`; critério da mensagem das CLIs em AUTO-06/DEC-A06. |
| Contratos — argumentos exatos | SIM | `InstaladorMcpServiceTestes.cs:55-63,78,114`. |

## Tasks verificadas

| Task | Localização | Estado | Handoff e evidência |
| --- | --- | --- | --- |
| T01 | `done/task_01.md` | COMPLETA | T01.1..T01.4 marcadas; arquivos do handoff existem; TC-01..TC-05 presentes. Desvio da DEC-05 agora registrado (DEC-A07). |
| T02 | `done/task_02.md` | COMPLETA | T02.1..T02.4 marcadas; Comandos, `Startup`, `StartupTestes`, `HELP_CLI.md` no diff. Arquivo extra `SaidaClienteMcp.cs` declarado como decisão local. |
| T03 | `done/task_03.md` | COMPLETA | T03.1..T03.2 marcadas; `.iss` no diff; desvio coberto por DEC-A05. |
| T04 | `codereview_1/done/task_04.md` | COMPLETA | T04.1..T04.2 marcadas; só `InstaladorMcpService.cs` e `InstaladorMcpServiceTestes.cs` mudaram; os 5 cenários dão o resultado exigido; suíte 459 verde; build 0 avisos. |
| T05 | `codereview_1/done/task_05.md` | COMPLETA | T05.1..T05.2 marcadas; AUTO-07 e DEC-A07 presentes com razão e fonte; sha256 da TechSpec igual ao aprovado. |

Links de `tasks.md` para `done/task_0N.md` estão íntegros. Dependências T01 → T02 → T03 coerentes com o grafo. `tasks.md#Estado` marca T01..T03 como concluídas. T04 e T05 não têm dependências e estão em `codereview_1/done/`.

## Validações executadas

- Perfil e exclusões: .NET 10, xUnit v3 com runner nativo; E2E omitido por política desktop .NET.
- Estado validado: worktree atual sobre `c5f5ea8` (depois de T04 e T05), Release, `net10.0`; publish `win-x64` single file, self-contained, trimmed.
- Evidência reaproveitada: nenhuma. Todos os comandos abaixo rodaram nesta revisão. O publish foi para o scratchpad. A compilação ISCC usou uma cópia do `.iss` (idêntica por `cmp`), de `versao.ini` e de `_lib-inno` no scratchpad, com o exe publicado nesta revisão, para não criar `_build/temp/` no worktree.
- Aceite manual: opcional e não essencial segundo a TechSpec; não executado (ver limitações).

| Comando | Resultado | Obrigações cobertas |
| --- | --- | --- |
| `dotnet restore BuildTools.sln` | passou | — |
| `dotnet build BuildTools.sln --configuration Release --no-restore --no-incremental` | passou (0 erros, 0 avisos) | RNF-03, T04 |
| `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll` | passou: 459 total, 0 falhas, 0 ignorados | TC-01..TC-07, RF-01..RF-09, RNF-01..RNF-03, T04 |
| `dotnet msbuild BuildTools/BuildTools.csproj -restore -t:Rebuild;Publish -p:Configuration=Release -p:PublishSingleFile=true -p:SelfContained=true -p:PublishTrimmed=true -p:RuntimeIdentifier=win-x64 -p:PublishDir=<scratchpad>` | passou (0 avisos) | RNF-04, TC-07 |
| `<exe publicado> mcp-remover --help` | passou (opção `-c, --cliente <claude\|codex\|todos>`, padrão `todos`) | RF-03, RF-11 |
| `claude mcp remove zz-revisor-inexistente-7731 -s user` | código 1; `No MCP server named "zz-revisor-inexistente-7731" in user scope` só no stderr | RF-08, T04 (premissa AUTO-06) |
| `codex mcp remove zz-revisor-inexistente-7731` | código 0; `No MCP server named 'zz-revisor-inexistente-7731' found.` no stdout | RF-08, T04 (premissa AUTO-06) |
| `ISCC.exe /O<scratchpad> <scratchpad>\_build\build-tools.iss` | passou ("Successful compile", nenhum aviso) | RF-10, TC-08 |
| `sha256sum prd.md techspec.md tasks.md` | PRD e TechSpec iguais ao aprovado; `tasks.md` diferente | T05, fontes |
| Perfil de qualidade (`rg` QA-01..QA-08) | ver seção Perfil | QA-01..QA-08 |

## Achados

Nenhum achado novo nesta revisão.

### Melhorias opcionais

| ID | Origem | Evidência | Sugestão |
| --- | --- | --- | --- |
| M-01 | AGENTS.md (convenções de implementação) | `McpInstalarCommand.cs:81-86`, `McpRemoverCommand.cs:73-78` devolvem 1 sem relançar. | Alinhar com a regra "relance a exceção" ou registrar a exceção à regra. |
| M-02 | TechSpec `#erros-segurança-e-recuperação` ("segue para o próximo cliente") | `InstaladorMcpService.cs:51,54,83` não protegem `ExecutarAsync`; `ExecutorProcessos.cs:19` (`Process.Start`) pode lançar exceção. | Converter a exceção de um cliente em `Falha` por cliente, para o outro cliente continuar. |
| M-03 | RNF-02 | `ExecutorProcessos.cs:76-79` não trata `%` na linha do `cmd`. | Um caminho com `%NOME%` sofre expansão pelo `cmd` no cliente `.cmd`. Caso raro; avaliar escape ou documentar. |
| M-04 | RF-06 | `McpInstalarCommandTestes` não tem o caso "nenhum cliente no PATH → saída 0". | Acrescentar o caso com os 2 clientes ausentes. |
| M-05 | QA-08 (ressalva) | 5 membros com 4 parâmetros (ver Perfil). | Opcional; os construtores seguem o padrão dos Comandos existentes. |

## Achados anteriores (somente em re-revisão)

| Revisão/ID | Estado | Evidência atual |
| --- | --- | --- |
| codereview_1/CR-01 | resolvido | `InstaladorMcpService.cs:99-106` (`SituacaoRemocao`): a mensagem `No MCP server named` em stdout ou stderr dá `NaoRegistrado`; código 0 dá `Removido`; os outros casos, inclusive `-1`, dão `Falha` com o detalhe (`:87`). Testes `:97-115` e `:117-128` passam. As saídas reais de `claude` 2.1.309 e `codex-cli` 0.164.0 para registro ausente foram conferidas nesta revisão e correspondem ao critério. |
| codereview_1/CR-02 | resolvido | `decisoes-autonomas.md#AUTO-07` e `workflow.md` (DEC-A07) registram os contratos assíncronos e a saída no Comando, com a fonte `done/task_01.md#Handoff`. TechSpec sem mudança (sha256 `e315b905…`). |
| codereview_1/M-01 | persistente | `McpInstalarCommand.cs:81-86`, `McpRemoverCommand.cs:73-78` sem mudança. |
| codereview_1/M-02 | persistente | `InstaladorMcpService.cs:51,54,83` sem proteção. |
| codereview_1/M-03 | persistente | `ExecutorProcessos.cs:76-79` sem mudança. |
| codereview_1/M-04 | persistente | `McpInstalarCommandTestes` sem o caso dos 2 ausentes. |
| codereview_1/M-05 | persistente | 4 ressalvas QA-08 anteriores continuam; 1 nova em `InstaladorMcpServiceTestes.cs:104`. |

## Limitações e pendências

- Aceite manual (instalar, `claude mcp get buildtools`, `codex mcp get buildtools`, desinstalar) não executado: o contrato desta revisão proíbe executar o instalador e os comandos `mcp-instalar`/`mcp-remover` reais. A TechSpec marca esse aceite como opcional e não essencial; OBJ-01 e o comportamento do `[Run]`/`[UninstallRun]` em execução real ficam `não verificável`. Não altera o status.
- A saída de sucesso de `claude mcp remove` e `codex mcp remove` (registro existente) não foi conferida, porque o contrato proíbe remover um registro real. O teste `InstaladorMcpServiceTestes.cs:101` usa a saída `Removed MCP server buildtools`. Impacto baixo: `Removido` exige só código 0 sem a mensagem `No MCP server named`. Não altera o status.
- O critério de `NaoRegistrado` depende do texto em inglês das CLIs (AUTO-06). Se uma versão futura mudar o texto, o Claude sem registro passa a `Falha` e o Codex sem registro passa a `Removido`. O risco está aceito nos Riscos da TechSpec ("sintaxe das CLIs mudar").
- Snapshot atrasado: `cobre_ate: T01` e `etapa: tasks`, mas o manifesto mostra T01..T03 concluídas e as correções T04..T05 estão em `codereview_1/done/`. O resumo do próximo passo foi tratado como obsoleto. `git_head` confere (`c5f5ea8`); o worktree cresceu desde o snapshot. Entradas D-01 e M-01 do snapshot não foram usadas (etapa independente). P-01 (ISCC) resolvida: ISCC 6 está instalado e compilou o `.iss`.
- `tasks.md` tem sha256 `612765…`, diferente do aprovado `e19104…` (DEC-A04). O arquivo não é rastreado no Git, então não há diff. O hash é igual ao da revisão anterior; o conteúdo mostra atualizações de `Estado` e `Problemas e soluções`, compatíveis com a execução. Não foi possível provar que nenhuma outra parte mudou.
- A TechSpec não define gatilho de escalonamento no perfil de qualidade; nenhuma skill de escalonamento foi sugerida.
- O Baseline do terreno da TechSpec não lista `BuildTools.Testes/StartupTestes.cs`; a classificação dos hits QA-02 desse arquivo usou a base Git.
- A revisão não registra nada em `workflow.md` (contrato do revisor delegado); a sessão chamadora decide o registro.

## Conclusão

As 3 tasks da feature e as 2 tasks de correção estão completas. A suíte passa (459 testes), o build e o publish trimmed não têm avisos e o `.iss` compila. Todas as obrigações da matriz estão conformes. CR-01 está resolvido: `mcp-remover` separa registro ausente, remoção e falha, e o critério corresponde às saídas reais das CLIs instaladas. CR-02 está resolvido pelo registro AUTO-07/DEC-A07. Não há hit bloqueante novo sem justificativa. O status é APROVADO COM RESSALVAS por 5 ressalvas QA-08 e pelas melhorias opcionais M-01..M-05, que continuam abertas.

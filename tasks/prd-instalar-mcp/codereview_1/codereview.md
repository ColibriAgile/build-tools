# Relatório de code review — instalar-mcp

## Resumo

- Status: REPROVADO
- Execução: revisor delegado
- Escopo Git: `c5f5ea8e6ccf60ac4bcfa0600206458e7316218c..worktree atual` (HEAD = base; mudanças não commitadas e arquivos novos)
- Revisão anterior: —

## Fontes e escopo

| Fonte | Caminho ou referência | Estado |
| --- | --- | --- |
| PRD | `tasks/prd-instalar-mcp/prd.md` | lido; sha256 igual ao aprovado (DEC-A03) |
| TechSpec | `tasks/prd-instalar-mcp/techspec.md` | lido; sha256 igual ao aprovado (DEC-A04) |
| Manifesto | `tasks/prd-instalar-mcp/tasks.md` | lido; sha256 `612765…` diferente do aprovado `e19104…` (ver limitações) |
| Decisões | `workflow.md`, `decisoes-autonomas.md` | lidos (DEC-H01..H05, DEC-A01..A05, AUTO-01..AUTO-05) |
| Handoffs | `done/task_01.md`, `done/task_02.md`, `done/task_03.md` | lidos |
| Snapshot | `snapshot-contexto.md` | carregado pelo filtro de etapa independente; atrasado (ver limitações) |
| Implementação | diff contra a base: `BuildTools/Startup.cs`, `BuildTools.Testes/StartupTestes.cs`, `_build/build-tools.iss`, `docs/HELP_CLI.md`; 13 arquivos novos de produção e 6 de teste | delimitado |

Fora da implementação: `tasks/triagem-log.jsonl` (artefato de triagem, 1 linha nova) e `.claude/settings.local.json` (pessoal, preexistente segundo `workflow.md#estado-inicial`).

## Matriz de cobertura

| Origem | Obrigação | Implementação | Teste | Estado | Evidência |
| --- | --- | --- | --- | --- | --- |
| RF-01 | Registro no Claude (`-s user`) e no Codex com os argumentos exatos | `BuildTools/Services/InstaladorMcpService.cs:27-28,51` | `InstaladorMcpServiceTestes.InstalarAsync_ComOsDoisClientes_DeveRemoverEAdicionarComOsArgumentosExatos` | conforme | O teste compara as 4 linhas exatas de `remove` e `add`. |
| RF-02 | Registro do executável em execução; modo `dotnet <dll> mcp` | `ComandoServidorMcp.cs:23-36`, `ProcessoAtual.cs:10-14` | `ComandoServidorMcpTestes` (2 testes, 3 casos) | conforme | `Environment.ProcessPath` e `AppContext.BaseDirectory` + `BuildTools.dll`. |
| RF-03 | `--cliente todos/claude/codex`; valor inválido é erro da CLI | `SaidaClienteMcp.cs:21-45`, `InstaladorMcpService.cs:94-95` | `McpInstalarCommandTestes.InvokeAsync_ConformeOpcoes…`, `…ComClienteInvalido…`; `InstalarAsync_SoCodex…` confere que o Claude não é chamado | conforme | `AcceptOnlyFromAmong`; `--help` do exe publicado mostra `<claude\|codex\|todos>`. |
| RF-04 | `--permitir-producao` no fim dos argumentos | `ComandoServidorMcp.cs:32-33`, `McpInstalarCommand.cs:18-21` | `ComandoServidorMcpTestes`, `InstalarAsync_SoCodexComProducao…` | conforme | Argumentos terminam em `mcp --permitir-producao`. |
| RF-05 | `remove` antes de `add`; falha do `remove` ignorada | `InstaladorMcpService.cs:48-52` | `InstalarAsync_SoCodexComProducaoERegistroAnteriorAusente…` | conforme | Resultado do `remove` descartado. |
| RF-06 | Cliente ausente: `[WARN]` e continua; nenhum cliente: saída 0 | `InstaladorMcpService.cs:41-46`, `SaidaClienteMcp.cs:84-91` | `InstalarAsync_ComClienteAusenteEFalhaNoOutro…`, `McpInstalarCommandTestes.InvokeAsync_ComRegistroEClienteAusente…` | conforme | O caso "os 2 ausentes" não tem teste; a lógica de saída é a mesma (ver M-04). |
| RF-07 | Falha do `add`: `[ERROR]` com cliente e stderr, saída 1; sucesso: `[SUCCESS]` | `InstaladorMcpService.cs:54-59,100-105`, `SaidaClienteMcp.cs:58-63,72-75,91` | `InvokeAsync_ComFalhaDeUmClienteEmModoSilencioso…` | conforme | `[ERROR]` sai também com `--silencioso`. |
| RF-08 | `mcp-remover`: argumentos exatos; registro ausente é `[INFO]`, não erro | `InstaladorMcpService.cs:66-92` | `RemoverAsync_ConformeCodigoDeSaida…` | não conforme | Todo código diferente de 0 vira `NaoRegistrado`, inclusive o tempo limite. Ver CR-01. |
| RF-09 | Nenhum `-e`/`--env` | `InstaladorMcpService.cs:51,97-98` | `InstalarAsync_ComOsDoisClientes…:64` | conforme | Os argumentos vêm só de constantes e do processo atual. |
| RF-10 | Instalador executa `mcp-instalar` (usuário original, sem janela); desinstalador executa `mcp-remover` | `_build/build-tools.iss:54-61,150-151` | Compilação ISCC (TC-08) | conforme | Seções literais da DEC-07; `DeleteFile` movido para `usPostUninstall` (DEC-A05). A execução real do instalador não foi feita (ver limitações). |
| RF-11 | `docs/HELP_CLI.md` documenta os 2 comandos e cita a instalação automática | `docs/HELP_CLI.md:41-42,309-311,407-476` | revisão | conforme | O texto de `mcp-remover` promete saída 1 com falha; o serviço não produz falha nesse caminho (CR-01). |
| RNF-01 | Processos e PATH injetáveis; testes não chamam CLIs reais | `IExecutorProcessos`, `ILocalizadorExecutavel`, `IProcessoAtual`; `Startup.cs:83-88` | `InstaladorMcpServiceTestes` com substitutos | conforme | `rg` não encontra `claude`/`codex` reais em `ExecutorProcessosTestes` (usa `.cmd` temporário). |
| RNF-02 | Cliente `.exe` ou `.cmd`; caminho com espaço | `ExecutorProcessos.cs:45-79`, `LocalizadorExecutavel.cs:13-33` | `ExecutorProcessosTestes.ExecutarAsync_ComCmdEmPastaComEspaco…`, `LocalizadorExecutavelTestes` (4) | conforme | O `.cmd` real em pasta com espaço recebe os argumentos íntegros. |
| RNF-03 | Regressão: suíte verde; `mcp` sem mudança | `McpCommand.cs` fora do diff | suíte completa | conforme | 455 testes, 0 falhas. |
| RNF-04 | `dotnet publish` Release trimmed sem avisos novos | — | rebuild + publish | conforme | 0 avisos com `Rebuild;Publish` (trimmer executado de novo). |
| TC-01..TC-07 | Testes da TechSpec | ver linhas acima | ver linhas acima | conforme | TC-04 não cobre tempo limite; a TechSpec não exige esse caso no TC. |
| TC-08 | `.iss` revisado e compilado | `_build/build-tools.iss` | ISCC 6 | conforme | "Successful compile", 0 avisos. |

## Conformidade com rules e skills

| Regra ou skill | Estado | Evidência |
| --- | --- | --- |
| AGENTS.md — Commands fazem parsing; regras nos Services | OK | `McpInstalarCommand.cs`, `McpRemoverCommand.cs` delegam a `IInstaladorMcpService`. |
| AGENTS.md — registros em `Startup.ConfigureServices`, contratos `I*` | OK | `Startup.cs:82-88,147-148,158-159`. |
| AGENTS.md — namespaces file-scoped, `public sealed`, `_camelCase`, kebab-case, XML doc | OK | Arquivos novos de `BuildTools/`. |
| AGENTS.md — "reporte `ex.Message` e relance a exceção" | NOK (com precedente) | `McpInstalarCommand.cs:81-86` e `McpRemoverCommand.cs:73-78` devolvem 1 sem relançar. `NotificarMarketCommand.cs:115-119` faz o mesmo; `EmpacotarCommand.cs:148-152` relança. Ver M-01. |
| AGENTS.md — opções globais `--silencioso`, `--sem-cor`, `--resumo` | OK parcial | `--silencioso` e `--sem-cor` tratados; `--resumo` não é lido, como em `McpCommand` e `NotificarMarketCommand`. PRD e TechSpec não exigem `--resumo`. |
| AGENTS.md — testes espelham pastas, sufixo `Testes`, `Metodo_Cenario_DeveComportamento`, AAA | OK | `BuildTools.Testes/Commands/*`, `BuildTools.Testes/Services/*`. |
| AGENTS.md — atualizar `docs/HELP_CLI.md` e testes do comando | OK | `docs/HELP_CLI.md` §9 e §10; `McpInstalarCommandTestes`, `McpRemoverCommandTestes`. |
| `dotnet-efficient-validation` | OK | restore, build, runner nativo xUnit, publish executados uma vez cada. |
| Política desktop .NET (E2E) | N/A | E2E omitido por política; a omissão não é teste aprovado. |

## Perfil de qualidade

Arquivos: os 13 arquivos C# novos de produção, os 6 de teste, `BuildTools/Startup.cs` e `BuildTools.Testes/StartupTestes.cs`.

| ID | Regra | Classe | Comando | Hits | Estado |
| --- | --- | --- | --- | --- | --- |
| QA-01 | `async void`, `.Result`, `.Wait()`, `GetResult()` | bloqueante | `rg -n --type cs -P '<regex QA-01>' $arquivos` | 0 | OK |
| QA-02 | `GetRequiredService`/`GetService` fora de raiz | bloqueante | `rg -n --type cs -P 'GetRequiredService<\|GetService<' $arquivos` | 5 novos de 28 | `Startup.cs:147-148` (2 novos): justificado pela TechSpec (raiz de composição). `StartupTestes.cs:35-37` (3 novos): mesmo bloco de asserções preexistente (15 hits na base), teste que verifica a raiz de composição; padrão pré-existente, não é defeito. |
| QA-03 | `catch { }` vazio | bloqueante | `rg -n --type cs -P 'catch\s*\{\s*\}' $arquivos` | 0 | OK |
| QA-04 | `#nullable disable` / `#pragma warning disable` | bloqueante | `rg -n --type cs -P '#nullable disable\|#pragma warning disable' $arquivos` | 0 | OK |
| QA-07 | `throw new Exception(`, `DateTime.Now/UtcNow` | ressalva | `rg -n --type cs -P 'throw new Exception\(\|DateTime\.(Now\|UtcNow)' $arquivos` | 0 | OK |
| QA-08 | 4+ parâmetros em métodos novos; arquivo > 500 linhas | ressalva | `rg -n --type cs -P '\w+\((?:[^),]+,){3,}[^)]*\)' $arquivos` + inspeção de construtores em várias linhas | 4 reais | ressalva: `McpInstalarCommand.HandleAsync` (`:67`), construtor `McpInstalarCommand` (`:30-36`), construtor `McpRemoverCommand` (`:25-31`), record `ClienteCli` (`InstaladorMcpService.cs:107`). Os 2 construtores seguem o padrão dos outros Comandos. Os hits em testes são chamadas e literais de coleção (falsos positivos). Maior arquivo: `Startup.cs`, 205 linhas. |

- Baseline do terreno: aplicado da TechSpec para `Startup.cs`. A TechSpec não lista `StartupTestes.cs`; os 15 hits QA-02 desse arquivo na base foram conferidos com `git show c5f5ea8:BuildTools.Testes/StartupTestes.cs`.
- Hits descontados por baseline: 23 (8 em `Startup.cs`, 15 em `StartupTestes.cs`).
- Ressalvas acumuladas na feature: 4 (QA-08). O handoff da T02 registra só 1.
- Escalonamento sugerido: gatilho não definido no perfil da TechSpec; nenhum escalonamento sugerido.

## Aderência à TechSpec

| Decisão ou contrato | Estado | Evidência |
| --- | --- | --- |
| DEC-01 — CLIs oficiais; `remove` + `add` | SIM | `InstaladorMcpService.cs:49-52`; nenhum acesso a `~/.claude.json` ou `config.toml`. |
| DEC-02 — `ComandoServidorMcp.Montar` e `IProcessoAtual` | SIM | Variação: o segundo parâmetro é a pasta base e `Montar` combina `BuildTools.dll`; o efeito é o mesmo. |
| DEC-03 — PATH × PATHEXT, padrão `.COM;.EXE;.BAT;.CMD` | SIM | `LocalizadorExecutavel.cs:10-33`. |
| DEC-04 — `ArgumentList` para `.exe`; `cmd /d /s /c` para `.cmd`; tempo limite 60 s | PARCIAL | Comportamento SIM. Contrato síncrono `Executar` + `WaitForExit(int)` virou `ExecutarAsync` + `WaitForExitAsync` com `CancellationTokenSource` (`ExecutorProcessos.cs:16-37`). Desvio só no handoff da T01. |
| DEC-05 — serviço com `Instalar`/`Remover`; serviço escreve no `IAnsiConsole` | PARCIAL | O serviço não escreve no console; o Comando escreve (`SaidaClienteMcp.Exibir`). Assinaturas assíncronas `InstalarAsync`/`RemoverAsync`. Desvio só no handoff da T01, sem DEC. Ver CR-02. |
| DEC-06 — Comandos, `--cliente/-c`, `--permitir-producao/-pp`, saída 1 com `Falha` | SIM | `McpInstalarCommand.cs`, `McpRemoverCommand.cs`, `SaidaClienteMcp.cs:91`. |
| DEC-07 — `[Run]`/`[UninstallRun]` literais | SIM | `_build/build-tools.iss:54-61`. Mudança adicional `usUninstall` → `usPostUninstall` (`:150-151`) registrada em AUTO-05/DEC-A05. |
| Erros e bordas — "tempo limite → `Falha`"; "`remove` ausente na remoção → `NaoRegistrado`" | NÃO | `InstaladorMcpService.cs:85-87`: na remoção, o tempo limite (`-1`) e qualquer outro erro viram `NaoRegistrado`. Ver CR-01. |
| Contratos — argumentos exatos | SIM | `InstaladorMcpServiceTestes:55-63,110`. |

## Tasks verificadas

| Task | Localização | Estado | Handoff e evidência |
| --- | --- | --- | --- |
| T01 | `done/task_01.md` | COMPLETA | T01.1..T01.4 marcadas; arquivos do handoff existem; testes TC-01..TC-05 presentes. Desvio da DEC-05 declarado só no handoff. |
| T02 | `done/task_02.md` | COMPLETA | T02.1..T02.4 marcadas; Comandos, `Startup`, `StartupTestes`, `HELP_CLI.md` no diff. Arquivo extra `SaidaClienteMcp.cs` declarado como decisão local. |
| T03 | `done/task_03.md` | COMPLETA | T03.1..T03.2 marcadas; `.iss` no diff; desvio do critério "Nenhuma outra mudança no `.iss`" coberto por DEC-A05. |

Links de `tasks.md` para `done/task_0N.md` estão íntegros. Dependências T01 → T02 → T03 coerentes com o grafo. `tasks.md#Estado` marca as 3 tasks como concluídas.

## Validações executadas

- Perfil e exclusões: .NET 10, xUnit v3 com runner nativo; E2E omitido por política desktop .NET.
- Estado validado: worktree atual sobre `c5f5ea8`, Release, `net10.0`; publish `win-x64` single file, self-contained, trimmed.
- Evidência reaproveitada: nenhuma. Todos os comandos abaixo rodaram nesta revisão. A compilação ISCC usou uma cópia do `.iss` (idêntica por `cmp`) e de `_lib-inno` no scratchpad, para não criar `_build/temp/` no worktree.
- Aceite manual: opcional e não essencial segundo a TechSpec; não executado (ver limitações).

| Comando | Resultado | Obrigações cobertas |
| --- | --- | --- |
| `dotnet restore BuildTools.sln` | passou (0 avisos) | — |
| `dotnet build BuildTools.sln --configuration Release --no-restore` | passou (0 erros, 0 avisos) | RNF-03 |
| `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll` | passou: 455 total, 0 falhas, 0 ignorados | TC-01..TC-07, RF-01..RF-09, RNF-01..RNF-03 |
| `dotnet msbuild BuildTools/BuildTools.csproj -restore -t:Rebuild;Publish -p:Configuration=Release -p:PublishSingleFile=true -p:SelfContained=true -p:PublishTrimmed=true -p:RuntimeIdentifier=win-x64 -p:PublishDir=<scratchpad>` | passou (0 avisos; `linked/BuildTools.dll` regenerado) | RNF-04, TC-07 |
| `<exe publicado> mcp-instalar --help` e `mcp-remover --help` | passou (opções e aliases corretos) | RF-03, RF-04, RF-11 |
| `ISCC.exe /O<scratchpad> <scratchpad>\_build\build-tools.iss` | passou ("Successful compile", 0 avisos; seções `[Run]` linha 57 e `[UninstallRun]` linha 61 processadas) | RF-10, TC-08 |
| Perfil de qualidade (`rg` QA-01..QA-08) | ver seção Perfil | QA-01..QA-08 |

## Achados

| ID | Severidade | Origem | Evidência | Impacto | Recomendação comprovada |
| --- | --- | --- | --- | --- | --- |
| CR-01 | Média | RF-08; TechSpec `#erros-segurança-e-recuperação`; RF-11 | `BuildTools/Services/InstaladorMcpService.cs:85-87` — em `RemoverAsync`, todo `CodigoSaida != 0` vira `NaoRegistrado`, inclusive o `-1` que `ExecutorProcessos.cs:33` devolve no tempo limite. `SaidaClienteMcp.cs:80-82` escreve `[INFO] … não estava registrado` e descarta o `Detalhe`. `RemoverAsync` nunca produz `Falha`. | Um `mcp-remover` que falha (tempo limite ou erro da CLI) informa "não estava registrado" e sai com 0. O desinstalador não tem sinal da falha, e o registro pode continuar a apontar para o exe apagado. `docs/HELP_CLI.md:468` ("Código de saída `1` quando um cliente falha") não acontece em `mcp-remover`. `McpRemoverCommandTestes.InvokeAsync_ComFalhaDeUmCliente…` testa só um `Falha` simulado. | Em `RemoverAsync`, tratar o `-1` do tempo limite como `Falha` com o detalhe, conforme a TechSpec, e cobrir com teste. Para os outros códigos diferentes de 0, a distinção entre "registro ausente" e "erro da CLI" depende da saída de cada CLI, que esta revisão não conferiu: decidir o critério na correção e registrar. |
| CR-02 | Baixa | TechSpec DEC-05, DEC-04 | `BuildTools/Services/IInstaladorMcpService.cs:16,23`, `InstaladorMcpService.cs` (sem `IAnsiConsole`), `IExecutorProcessos.cs:14` — o serviço não escreve no console e os contratos são assíncronos, ao contrário da DEC-05 e da DEC-04. O desvio está só em `done/task_01.md#Handoff`; não há DEC em `workflow.md` nem em `decisoes-autonomas.md`, ao contrário do desvio da T03 (AUTO-05/DEC-A05). | A TechSpec aprovada descreve outro contrato. Uma correção ou re-revisão que siga a TechSpec move a saída de volta ao serviço e perde o tratamento de `--silencioso`. | Registrar o desvio como decisão (DEC-A) com a razão do handoff, ou atualizar a DEC-04/DEC-05 da TechSpec pelo fluxo de aprovação. O código não precisa mudar. |

### Melhorias opcionais

| ID | Origem | Evidência | Sugestão |
| --- | --- | --- | --- |
| M-01 | AGENTS.md (convenções de implementação) | `McpInstalarCommand.cs:81-86`, `McpRemoverCommand.cs:73-78` devolvem 1 sem relançar; `NotificarMarketCommand.cs:115-119` tem o mesmo padrão. | Alinhar com a regra "relance a exceção" ou registrar a exceção à regra. |
| M-02 | TechSpec `#erros-segurança-e-recuperação` ("segue para o próximo cliente") | `InstaladorMcpService.cs:49,52` não protege `ExecutarAsync`; `ExecutorProcessos.cs:19` (`Process.Start`) pode lançar exceção. | Se o início do processo de um cliente lançar exceção, o outro cliente não é processado e os resultados anteriores não são exibidos. Converter a exceção em `Falha` por cliente. |
| M-03 | RNF-02 | `ExecutorProcessos.cs:76-79` não trata `%` na linha do `cmd`. | Um caminho com `%NOME%` sofre expansão pelo `cmd` no cliente `.cmd`. Caso raro; avaliar escape ou documentar. |
| M-04 | RF-06 | Não há teste para "nenhum cliente no PATH → saída 0". | Acrescentar o caso com os 2 clientes ausentes em `McpInstalarCommandTestes`. |
| M-05 | QA-08 (ressalva) | 4 membros novos com 4 parâmetros (ver Perfil). | Opcional; os construtores seguem o padrão dos Comandos existentes. |

## Achados anteriores (somente em re-revisão)

Não se aplica: primeira revisão.

## Limitações e pendências

- Aceite manual (instalar, `claude mcp get buildtools`, `codex mcp get buildtools`, desinstalar) não executado: o contrato desta revisão proíbe executar o instalador e os comandos `mcp-instalar`/`mcp-remover` reais. A TechSpec marca esse aceite como opcional e não essencial; OBJ-01 e o comportamento do `[Run]`/`[UninstallRun]` em execução real ficam `não verificável`. Não altera o status.
- Sintaxe e códigos de saída reais de `claude mcp remove` e `codex mcp remove` para registro ausente não foram conferidos (mesmo motivo). Isso limita a recomendação de CR-01 para códigos diferentes de `-1`.
- Snapshot atrasado: `cobre_ate: T01` e `etapa: tasks`, mas `tasks.md` mostra T01..T03 concluídas. O resumo do próximo passo foi tratado como obsoleto. `git_head` confere (`c5f5ea8`); o worktree cresceu desde o snapshot. P-01 (ISCC) resolvida: ISCC 6 está instalado e compilou o `.iss`. Entradas D-01 e M-01 não foram usadas (etapa independente).
- `tasks.md` tem sha256 `612765…`, diferente do aprovado `e19104…` (DEC-A04). O arquivo não é rastreado no Git, então não há diff. O conteúdo atual mostra atualizações de `Estado` e `Problemas e soluções`, compatíveis com a execução; não foi possível provar que nenhuma outra parte mudou.
- A TechSpec não define gatilho de escalonamento no perfil de qualidade; nenhuma skill de escalonamento foi sugerida.
- O Baseline do terreno da TechSpec não lista `BuildTools.Testes/StartupTestes.cs`; a classificação dos hits QA-02 desse arquivo usou a base Git.
- A revisão não registra nada em `workflow.md` (contrato do revisor delegado); a sessão chamadora decide o registro.

## Conclusão

As 3 tasks estão completas, a suíte passa (455 testes), o publish trimmed não tem avisos e o `.iss` compila. 14 de 15 requisitos estão conformes. O status é REPROVADO por 1 obrigação não conforme: CR-01 (RF-08 e contrato de erros da TechSpec), porque `mcp-remover` informa falha real como "não estava registrado" e sai com 0. CR-02 pede o registro formal do desvio da DEC-04/DEC-05. Não há hit bloqueante novo sem justificativa. As melhorias M-01..M-05 são opcionais.

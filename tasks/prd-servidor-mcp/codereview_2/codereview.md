# Relatório de code review — servidor-mcp

## Resumo

- Status: APROVADO COM RESSALVAS
- Execução: revisor delegado
- Escopo Git: `ac5c8a6320d4bb0900175216e7db13bd5bb0c98b..worktree` (mudanças unstaged e arquivos não rastreados; `HEAD` = base, sem commits novos)
- Revisão anterior: `tasks/prd-servidor-mcp/codereview_1/codereview.md`

## Fontes e escopo

| Fonte | Caminho ou referência | Estado |
| --- | --- | --- |
| PRD | `tasks/prd-servidor-mcp/prd.md` | lido; sha256 `bbf24207…` igual ao aprovado em `checkpoint.json` (DEC-A03) |
| TechSpec | `tasks/prd-servidor-mcp/techspec.md` | lido; sha256 `914e084b…` igual ao novo hash aprovado em `checkpoint.json` (DEC-A06). O hash difere do `1bbcc856…` de `codereview_1` porque a T08.3 alinhou a linha do contrato `AnaliseScriptsMcp` (`techspec.md:82`) ao RF-16, sob AUTO-07 |
| Manifesto | `tasks/prd-servidor-mcp/tasks.md` | lido; sha256 `4d9f98ba…` igual ao aprovado (DEC-A05); 6 tasks `[x]` |
| Handoffs | `tasks/prd-servidor-mcp/done/task_01.md` .. `task_06.md` | lidos; 6 links do manifesto íntegros; 0 itens `[ ]` |
| Correções | `tasks/prd-servidor-mcp/codereview_1/done/task_07.md`, `task_08.md` | lidas; handoffs preenchidos; sem manifesto de correções (a skill `sdd-planejar-correcoes` não cria manifesto) |
| Decisões | `workflow.md`, `decisoes-autonomas.md` (AUTO-07), `docs/adr/0002-modelo-de-seguranca-do-servidor-mcp.md` | lidos |
| Snapshot | `snapshot-contexto.md` | ausente (não exigido) |
| Implementação | `git diff ac5c8a6` (12 arquivos rastreados) + arquivos novos em `BuildTools/`, `BuildTools.Testes/` | delimitado |

Fora do conjunto revisável: `.gitignore`, `.claude/`, `CONTEXT.md`, `docs/adr/`, `tasks/`. O `workflow.md#estado-inicial` registra estes caminhos como preexistentes ou artefatos SDD.

Arquivos de código alterados depois de `codereview_1` (`find -newer codereview_1/codereview.md`): `BuildTools/Services/PlanejadorDeployService.cs`, `BuildTools/Models/AnaliseScripts.cs`, `BuildTools/Mcp/Tools/ValidarScriptsTool.cs`, `BuildTools.Testes/Services/PlanejadorDeployServiceTestes.cs`, `BuildTools.Testes/Mcp/Tools/ValidarScriptsToolTestes.cs`. São os arquivos que T07 e T08 declaram. Os outros arquivos do conjunto revisável não mudaram depois de `codereview_1`. Esta revisão leu todos os arquivos alterados. Para os outros arquivos, ela reaproveita a inspeção de `codereview_1` e executa de novo todos os comandos.

## Matriz de cobertura

| Origem | Obrigação | Implementação | Teste | Estado | Evidência |
| --- | --- | --- | --- | --- | --- |
| RF-01 | `mcp` stdio com 11 Tools | `Commands/McpCommand.cs`, `Mcp/ServidorMcp.cs`, `Startup.ConfigureMcp` | `McpCommandTestes`, `ServidorMcpIntegracaoTestes` | conforme | TC-17 passou no build e no exe publicado; `tools/list` do exe publicado devolveu 11 Tools nesta sessão |
| RF-02 | stdout só com protocolo | `ServidorMcp.cs` (`Console.SetOut(Console.Error)`) | `ServidorMcpIntegracaoTestes` | conforme | TC-17/TC-18 passaram |
| RF-03 | Anotações | `[McpServerTool(...)]` nas 11 classes | `CatalogoToolsTestes` | conforme | sem mudança desde `codereview_1` |
| RF-04 | Nomes com underscore | idem | `CatalogoToolsTestes` | conforme | idem |
| RF-05 | `empacotar` | `Mcp/Tools/EmpacotarTool.cs` | `EmpacotarToolTestes`, TC-17 | conforme | idem |
| RF-06 | `usarSenha` + `BUILDTOOLS_SENHA_PACOTE` | `EmpacotarTool.cs`, `LeitorSegredosMcp.cs` | `EmpacotarToolTestes`, `LeitorSegredosMcpTestes` | conforme | idem |
| RF-07 | `empacotar_scripts` | `Mcp/Tools/EmpacotarScriptsTool.cs` | `EmpacotarScriptsToolTestes` | conforme | idem |
| RF-08 | `deploy` sem `simulado` e sem credencial | `Mcp/Tools/DeployTool.cs` | `DeployToolTestes` | conforme | idem |
| RF-09 | `notificar_market` | `Mcp/Tools/NotificarMarketTool.cs` | `NotificarMarketToolTestes` | conforme | manifesto único (AUTO-04) |
| RF-10 | `assinar` | `Mcp/Tools/AssinarTool.cs`, `Services/AssinaturaArquivoService.cs` | `AssinarToolTestes`, `AssinaturaArquivoServiceTestes` | conforme | idem |
| RF-11 | `gerar_perm` + `BUILDTOOLS_CHAVE_PERM` | `Mcp/Tools/GerarPermTool.cs` | `GerarPermToolTestes` | conforme | idem |
| RF-12 | `gerar_eventos` | `Mcp/Tools/GerarEventosTool.cs` | `GerarEventosToolTestes` | conforme | idem |
| RF-13 | `validar_assinatura` sem alterar arquivo | `Mcp/Tools/ValidarAssinaturaTool.cs` | `ValidarAssinaturaToolTestes` | conforme | idem |
| RF-14 | `planejar_deploy` | `Services/PlanejadorDeployService.cs`, `Services/LocalizadorPacotesDeploy.cs` | `PlanejadorDeployServiceTestes` (7 testes), `PlanejarDeployToolTestes` | conforme | sem escrita em disco; a reserva do cliente S3 (`PlanejadorDeployService.cs:24,38-40,87-101,122`) impede que uma chamada paralela troque o cliente de outra (CR-01 resolvido) |
| RF-15 | `ler_manifesto` | `Services/LeitorManifestoService.cs`, `Mcp/Tools/LerManifestoTool.cs` | `LeitorManifestoServiceTestes`, `LerManifestoToolTestes`, TC-17 | conforme | sem mudança |
| RF-16 | `validar_scripts` com modo `zip-pronto`/`bruto`/`invalido` | `Models/AnaliseScripts.cs:36-48` (`[JsonStringEnumMemberName]`), `Mcp/Tools/ValidarScriptsTool.cs` | `ValidarScriptsToolTestes.cs:42,45` | conforme | `tools/list` do exe publicado: `dados.modo` = `{"type":"string","enum":["zip-pronto","bruto","invalido"]}` (CR-02 resolvido) |
| RF-17 | Liberação de produção | `Mcp/GuardaProducao.cs`; `DeployTool`, `NotificarMarketTool` | `GuardaProducaoTestes`, `DeployToolTestes`, `NotificarMarketToolTestes`, TC-17 | conforme | ver melhoria M-01 (persistente) |
| RF-18 | Sem parâmetro de segredo | assinaturas das 11 Tools | `CatalogoToolsTestes` | conforme | sem mudança |
| RF-19 | Caminhos absolutos | `Mcp/ValidadorEntradaMcp.cs` | `ValidadorEntradaMcpTestes`, testes por Tool | conforme | sem mudança |
| RF-20 | Estruturado + markdown | `Mcp/ExecutorTool.cs`, `McpJsonContext`, `FormatadorMarkdownMcp` | `ExecutorToolTestes`, TC-17 | conforme | o markdown de `validar_scripts` usa o nome publicado (`ValidarScriptsTool.cs`, `JsonSerializer.Serialize(..., McpJsonContext.Default.ModoScripts)`) |
| RF-21 | Mensagens capturadas | `Mcp/ConsoleRoteado.cs`, `Mcp/CapturaConsole.cs` | `ConsoleRoteadoTestes`, `CapturaConsoleTestes`, TC-17 | conforme | sem mudança |
| RF-22 | Falha como erro de Tool | `ExecutorTool.cs` | `ExecutorToolTestes` | conforme | sem mudança |
| RF-23 | Ação serial, leitura paralela | `ExecutorTool.cs` (`SemaphoreSlim` só na ação); `PlanejadorDeployService.cs:24` (semáforo próprio do planejador) | `ExecutorToolTestes`, `PlanejadorDeployServiceTestes.cs:127` | conforme | O critério de aceite continua atendido: uma Tool de leitura não espera uma Tool de ação. A T07 introduziu uma restrição: 2 chamadas de `planejar_deploy` com credenciais AWS executam a parte S3 uma por vez. A T07 declara esta restrição no escopo (`codereview_1/done/task_07.md#dependências-e-limites`, "exclusão mútua só entre chamadas do planejador"), sob DEC-A06. Sem credenciais, não há reserva |
| RF-24 | Documentação | `docs/HELP_CLI.md`, `README.md` | TC-19 (leitura) | conforme | sem mudança; a descrição da Tool `validar_scripts` cita os valores novos |
| RNF-01 | Publicação trimmed | `BuildTools.csproj` | TC-18 | conforme | publish 0 avisos IL; TC-17 contra o exe publicado passou nesta sessão |
| RNF-02 | Segredos fora do resultado | `LeitorSegredosMcp.cs` | `LeitorSegredosMcpTestes`, `GerarPermToolTestes`, `EmpacotarToolTestes` | conforme | sem mudança; o planejador não coloca credenciais em mensagens |
| RNF-03 | CLI inalterada | extrações DEC-11, DEC-12, DEC-14 | suíte completa | conforme | 424 testes, 0 falhas; T07 e T08 não alteram arquivos da CLI |
| RNF-04 | Testes por Tool | `BuildTools.Testes/Mcp/**` | 11 classes `*ToolTestes` + componentes | conforme | sem mudança |
| DEC-11 | Localizador; `IS3Service` transient | `LocalizadorPacotesDeploy.cs`, `Startup.cs:48-49` | `DeployServiceTestes`, TC-12 | conforme | `DeployService` e `PlanejadorDeployService` singletons com instâncias próprias de `S3Service`; risco de `codereview_1/CR-01` removido |
| DEC-12 | Extração da assinatura | `AssinaturaArquivoService.cs`, `AssinaturaArquivoCommand.cs` | `AssinaturaArquivoCommandTestes` | conforme | sem mudança |
| DEC-14 | Regex `internal` | `EmpacotadorScriptsService.cs` | TC-14 | conforme | sem mudança |
| codereview_1/CR-01 | Sem corrida no cliente S3 do planejador | `PlanejadorDeployService.cs:24,38-40,87-101,122-125` | `PlanejadorDeployServiceTestes.cs:127` | conforme | T07: requisitos e aceite atendidos; teste passou em 5 execuções seguidas nesta sessão |
| codereview_1/CR-02 | Modo de `validar_scripts` igual ao PRD | `AnaliseScripts.cs:39,43,47`; `techspec.md:82` | `ValidarScriptsToolTestes.cs:42,45` | conforme | T08: requisitos e aceite atendidos; `outputSchema` conferido no exe publicado |

## Conformidade com rules e skills

| Regra ou skill | Estado | Evidência |
| --- | --- | --- |
| `AGENTS.md` — Comandos delegam a serviços; DI em `Startup` | OK | sem mudança desde `codereview_1` |
| `AGENTS.md` — namespaces, `public sealed`, XML docs | OK | `PlanejadorDeployService.cs` documenta a reserva; `AnaliseScripts.cs:34` documenta os nomes publicados |
| `AGENTS.md` — testes espelhados, `Metodo_Cenario_DeveComportamento`, Arrange/Act/Assert | OK | `PlanejadorDeployServiceTestes.cs:127` (`PlanejarAsync_ComDuasChamadasSimultaneas_DeveConsultarOS3SemTrocarOClienteNoMeio`) |
| `dotnet-efficient-validation` | OK | restore, build, test e publish executados uma vez cada, em série; repetição só do teste de concorrência |

## Perfil de qualidade

Conjunto verificado: 52 arquivos `.cs` de produção do diff (rastreados alterados + novos).

| ID | Regra | Classe | Comando | Hits | Estado |
| --- | --- | --- | --- | --- | --- |
| QA-01 | `async void`, `.Result`, `.Wait()`, `GetResult()` | bloqueante | `rg -n --type cs 'async void\|\.Result\b\|\.Wait\(\)\|GetAwaiter\(\)\.GetResult\(\)' $arquivos` | 0 | OK |
| QA-02 | `GetRequiredService` fora de raiz | bloqueante | `rg -n --type cs 'GetRequiredService<\|GetService<' $arquivos` | 1 novo (`Startup.cs:138`) + `ServidorMcp.cs:30`, de 9 | justificado por `DEC-02`; `Startup.cs:131-137` pré-existente |
| QA-03 | `catch {}` vazio | bloqueante | `rg -n --type cs 'catch\s*\{\s*\}\|catch \(Exception\w*\)\s*\{\s*\}' $arquivos` | 0 | OK; o `catch` de `ReservarS3Async` (`PlanejadorDeployService.cs:97-102`) libera o semáforo e relança |
| QA-04 | `#nullable disable` / `#pragma` | bloqueante | `rg -n --type cs '#nullable disable\|#pragma warning disable' $arquivos` | 0 | OK |
| QA-05 | escrita no stdout | bloqueante | `rg -n --type cs 'Console\.Write\|Console\.Out\b\|AnsiConsole\.(Markup\|Write\|Console)' BuildTools/Mcp BuildTools/Services` | 0 reais de 1 | OK; `ServidorMcp.cs:11` é `<see cref>` em comentário XML |
| QA-06 | reflexão sem trim-safety | bloqueante | `rg -n --type cs 'WithToolsFromAssembly\|JsonSerializer\.(Serialize\|Deserialize)\([^,]*\)\|Activator\.CreateInstance' $arquivos` | 0 | OK; `ValidarScriptsTool` serializa com `McpJsonContext.Default.ModoScripts` |
| QA-07 | `throw new Exception(`, `DateTime.Now/UtcNow` | ressalva | `rg -n --type cs 'throw new Exception\(\|DateTime\.(Now\|UtcNow)' $arquivos` | 0 novos de 2 | pré-existente (`DeployService.cs:60,90`) |
| QA-08 | 4+ parâmetros em métodos novos não-Tool; arquivo > 500 linhas | ressalva | `rg -n --type cs '\w+\((?:[^),]+,){3,}[^)]*\)' $arquivos` | 16 novos de 33 | ressalva; ver abaixo |

Contagem do QA-08:

- Total de 33 hits, igual a `codereview_1`. A enumeração de `codereview_1` continua válida: 11 pré-existentes, 5 em métodos de Tool (DEC-16), 1 movido sem mudança, 16 novos em código não-Tool.
- Nos arquivos alterados depois de `codereview_1`, os hits só mudaram de linha: `PlanejadorDeployService.cs` 25→27, 51→55, 80→84; `AnaliseScripts.cs` 29→31. `ValidarScriptsTool.cs` tem 0 hits. O método novo `ReservarS3Async` tem 3 parâmetros e não conta.
- Nenhum arquivo do conjunto passa de 500 linhas (maior: `DeployService.cs`, 366 linhas).

- Baseline do terreno: aplicado da TechSpec, com conferência na base Git para o QA-08 (método de `codereview_1`).
- Hits descontados por baseline: 15 (QA-02: 7; QA-07: 2; QA-08: 11 pré-existentes).
- Ressalvas acumuladas na feature: 16 (todas QA-08).
- Escalonamento sugerido: gatilho "8+ ressalvas" disparado (16 ≥ 8). Sugestão ao HIL: `sdd-planejar-refatoracao`, se o HIL considerar os parâmetros posicionais dos `record` de contrato um problema estrutural. Não executado nesta revisão. DEC-A06 já registra esta decisão como pendência humana (M-02). Duplicação em 3+ pontos: não medida.

## Aderência à TechSpec

| Decisão ou contrato | Estado | Evidência |
| --- | --- | --- |
| DEC-01 SDK sem Host, `WithTools<T>(opcoesJson)`, log no stderr | SIM | sem mudança desde `codereview_1` |
| DEC-02 `McpCommand` → `IServidorMcp` | SIM | sem mudança |
| DEC-03 `ConsoleRoteado` | SIM | sem mudança |
| DEC-04 `CapturaConsole` | SIM | sem mudança |
| DEC-05 `ExecutorTool` | PARCIAL | divergências registradas nos handoffs T01 e T02 (sem `CancellationToken` na leitura; `FormatoResposta<TDominio,T>`). Sem efeito nas obrigações |
| DEC-06 DTOs | PARCIAL | `PlanoDeploy`, `LeituraManifesto`, `AnaliseScripts` publicados pelos modelos (handoffs T04, T05). Contrato `AnaliseScriptsMcp` (`techspec.md:82`) igual ao `outputSchema` publicado |
| DEC-07 `RenderizadorMarkdown` | PARCIAL | função em `FormatadorMarkdownMcp.RenderizarResumo` (handoff T01) |
| DEC-08 a DEC-10 | SIM | sem mudança |
| DEC-11 Localizador, planejador, `IS3Service` transient | SIM | `Startup.cs:48-49`; reserva do cliente S3 no planejador (T07) completa a intenção de não compartilhar o cliente entre chamadas |
| DEC-12 a DEC-17 | SIM | sem mudança; DEC-14 com o enum publicado conforme RF-16 |

## Tasks verificadas

| Task | Localização | Estado | Handoff e evidência |
| --- | --- | --- | --- |
| T01 | `done/task_01.md` | COMPLETA | infraestrutura e smoke publicado |
| T02 | `done/task_02.md` | COMPLETA | 4 Tools de geração |
| T03 | `done/task_03.md` | COMPLETA | serviço de assinatura e 2 Tools |
| T04 | `done/task_04.md` | COMPLETA | localizador, planejador, 3 Tools |
| T05 | `done/task_05.md` | COMPLETA | 2 Tools de leitura; `EcoDiagnosticoTool` removida |
| T06 | `done/task_06.md` | COMPLETA | TC-15, TC-17, TC-18, `HELP_CLI.md` |
| T07 | `codereview_1/done/task_07.md` | COMPLETA | T07.1 e T07.2 `[x]`; arquivos declarados iguais aos alterados; teste novo presente e aprovado |
| T08 | `codereview_1/done/task_08.md` | COMPLETA | T08.1 a T08.3 `[x]`; arquivos declarados iguais aos alterados; `techspec.md:82` alinhado |

## Validações executadas

- Perfil e exclusões: `BuildTools` e `BuildTools.Testes`, `net10.0`, SDK .NET 10. E2E omitido por política desktop .NET; a omissão não é defeito nem teste aprovado.
- Estado validado: worktree em `ac5c8a6` + mudanças não commitadas, após T07 e T08, Release, `win-x64`, em 2026-10-23.
- Evidência reaproveitada: a mutação do handoff T07 ("teste reprovado 3/3 com a reserva desligada") não foi executada de novo, porque o revisor não pode editar código. Esta revisão aceita a evidência: o teste confere a ordem exata `configurar, consultar, configurar, consultar`, e sem a reserva as 2 chamadas configuram o cliente antes das consultas. A inspeção dos arquivos sem mudança vem de `codereview_1`; todos os comandos foram executados de novo.
- Aceite manual: não executado. A TechSpec o define como opcional e não essencial.

| Comando | Resultado | Obrigações cobertas |
| --- | --- | --- |
| `dotnet restore BuildTools.sln` | passou | — |
| `dotnet build BuildTools.sln --configuration Release --no-restore` | passou (0 avisos, 0 erros) | todas |
| `dotnet test BuildTools.Testes/BuildTools.Testes.csproj --configuration Release --no-build --no-restore` | passou (424 total, 0 falhas) | RF-01..RF-23, RNF-02..RNF-04, CR-01, CR-02 |
| `dotnet publish BuildTools/BuildTools.csproj --configuration Release -o <scratchpad>/publish` | passou (0 avisos, 0 IL2xxx/IL3xxx) | RNF-01 |
| `BUILDTOOLS_EXE_TESTE=<scratchpad>/publish/BuildTools.exe dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll -class BuildTools.Testes.Mcp.ServidorMcpIntegracaoTestes` | passou (1/1) | RF-01, RF-02, RF-17, RF-21, RNF-01 (TC-18) |
| `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll -class BuildTools.Testes.Services.PlanejadorDeployServiceTestes` (5 vezes) | passou (7/7 em cada execução) | RF-14, RF-23, CR-01 |
| Script `initialize` + `tools/list` contra `<scratchpad>/publish/BuildTools.exe mcp` | 11 Tools; `validar_scripts.outputSchema.dados.modo.enum` = `zip-pronto`, `bruto`, `invalido` | RF-01, RF-16, CR-02 |
| Comandos QA-01..QA-08 (tabela acima) | executados | perfil |

## Achados

Nenhum achado novo nesta revisão.

### Melhorias opcionais

| ID | Origem | Evidência | Sugestão |
| --- | --- | --- | --- |
| M-01 | ADR 0002, RF-17 | `DeployTool.cs` e `NotificarMarketTool.cs` aceitam `mktUrl` livre; `MarketplaceService.cs` usa o valor informado sem conferir o ambiente. Sem mudança desde `codereview_1`; `docs/adr/0002-modelo-de-seguranca-do-servidor-mcp.md:7` cobre só o Ambiente `producao` | Decisão de produto para o HIL (DEC-A06 a registra como pendência aceita): aplicar a guarda quando `mktUrl` aponta para a URL de produção, ou registrar o risco no ADR 0002 |
| M-02 | QA-08 | 16 ressalvas listadas no perfil | Avaliar parâmetros posicionais dos `record` de contrato e o método `PlanejarAsync` (5 parâmetros). Pendência humana por DEC-A06 |

## Achados anteriores (somente em re-revisão)

| Revisão/ID | Estado | Evidência atual |
| --- | --- | --- |
| codereview_1/CR-01 | resolvido | `BuildTools/Services/PlanejadorDeployService.cs:24` (`_semaforoS3`), `:38-40` (reserva só com credenciais), `:87-101` (`ReservarS3Async` configura o cliente com o semáforo adquirido e libera em falha), `:122-125` (`ReservaS3` libera no `Dispose`). A reserva cobre a configuração e todas as consultas `ArquivoExisteAsync` de uma chamada. Teste `PlanejadorDeployServiceTestes.cs:127` passou em 5 execuções |
| codereview_1/CR-02 | resolvido | `BuildTools/Models/AnaliseScripts.cs:39,43,47` (`[JsonStringEnumMemberName]`); `ValidarScriptsToolTestes.cs:42` (`modo` = `bruto`) e `:45` (markdown); `techspec.md:82` alinhado ao RF-16; `outputSchema` do exe publicado com `zip-pronto`, `bruto`, `invalido` |
| codereview_1/M-01 | persistente | nenhuma mudança em `DeployTool.cs`, `NotificarMarketTool.cs` nem no ADR 0002; pendência humana por DEC-A06 |
| codereview_1/M-02 | persistente | 16 ressalvas QA-08 iguais; pendência humana por DEC-A06 |

## Limitações e pendências

- `workflow.md:49`: a linha da tabela `DEC-A06` está dentro da seção `## Eventos` (`:46`), não na tabela `## Decisões autônomas` (`:36`). É um defeito de formato num artefato SDD. O contrato do revisor não permite editar `workflow.md`; a sessão autora decide a correção. Sem impacto no status.
- A mutação que prova que o teste de concorrência falha sem a reserva vem do handoff T07 e não foi executada de novo (o revisor não edita código). Sem impacto no status: a asserção de ordem do teste discrimina o defeito.
- A inspeção dos arquivos de código sem mudança depois de `codereview_1` foi reaproveitada daquela revisão; os comandos de build, testes, publicação e perfil foram executados de novo sobre o conjunto inteiro.
- Duplicação em 3+ pontos (gatilho de escalonamento) não foi medida; o perfil não define comando para ela.
- S3 e marketplace reais não foram exercitados (sem credenciais e sem marketplace; a TechSpec aceita substitutos).
- Aceite manual com um cliente MCP real não executado (opcional e não essencial pela TechSpec).

## Conclusão

Todas as obrigações RF-01..RF-24 e RNF-01..RNF-04 têm implementação, teste e evidência. As 6 tasks da feature e as 2 tasks de correção estão concluídas, e os links do manifesto estão íntegros. Os 2 achados de `codereview_1` estão resolvidos: o planejador reserva o cliente S3 por chamada (CR-01), e o modo de `validar_scripts` publica os valores do RF-16 (CR-02). A restrição que a T07 introduziu no paralelismo de `planejar_deploy` com credenciais está declarada no escopo da correção e não viola o critério de aceite do RF-23. Build, 424 testes, publicação trimmed e TC-17 contra o exe publicado passaram nesta sessão. O perfil de qualidade não tem hit bloqueante novo sem justificativa. As 16 ressalvas do QA-08 e a melhoria M-01 continuam como pendências humanas registradas em DEC-A06; o gatilho de escalonamento continua disparado como sugestão ao HIL. Status: APROVADO COM RESSALVAS.

# Relatório de code review — servidor-mcp

## Resumo

- Status: APROVADO COM RESSALVAS
- Execução: revisor delegado
- Escopo Git: `ac5c8a6320d4bb0900175216e7db13bd5bb0c98b..worktree` (mudanças unstaged e arquivos não rastreados; `HEAD` = base, sem commits novos)
- Revisão anterior: —

## Fontes e escopo

| Fonte | Caminho ou referência | Estado |
| --- | --- | --- |
| PRD | `tasks/prd-servidor-mcp/prd.md` | lido; sha256 `bbf24207…` igual ao aprovado em `checkpoint.json` (DEC-A03) |
| TechSpec | `tasks/prd-servidor-mcp/techspec.md` | lido; sha256 `1bbcc856…` igual ao aprovado (DEC-A05) |
| Manifesto | `tasks/prd-servidor-mcp/tasks.md` | lido; sha256 `4d9f98ba…` difere do aprovado `81b1c736…`. A diferença vem das seções mutáveis (Estado, links para `done/`, Problemas e soluções). Observação, não achado |
| Handoffs | `tasks/prd-servidor-mcp/done/task_01.md` .. `task_06.md` | lidos; 6 links do manifesto íntegros |
| Decisões | `workflow.md`, `decisoes-autonomas.md`, `docs/adr/0002-modelo-de-seguranca-do-servidor-mcp.md` | lidos |
| Snapshot | `snapshot-contexto.md` | ausente (não exigido) |
| Implementação | `git diff ac5c8a6` (12 arquivos rastreados) + arquivos novos em `BuildTools/`, `BuildTools.Testes/` | delimitado |

Fora do conjunto revisável: `.gitignore`, `.claude/`, `CONTEXT.md`, `docs/adr/`, `tasks/`. O `workflow.md#estado-inicial` registra estes caminhos como preexistentes ou artefatos SDD.

## Matriz de cobertura

| Origem | Obrigação | Implementação | Teste | Estado | Evidência |
| --- | --- | --- | --- | --- | --- |
| RF-01 | `mcp` stdio com 11 Tools | `Commands/McpCommand.cs`, `Mcp/ServidorMcp.cs`, `Startup.ConfigureMcp` (`Startup.cs:159-191`) | `McpCommandTestes`, `ServidorMcpIntegracaoTestes` (`:61` conta 11) | conforme | TC-17 passou no build e no exe publicado |
| RF-02 | stdout só com protocolo | `ServidorMcp.cs:20-22` (`Console.SetOut(Console.Error)`, console padrão no stderr) | `ServidorMcpIntegracaoTestes.cs:80` (toda linha é JSON-RPC 2.0) | conforme | TC-17/TC-18 passaram |
| RF-03 | Anotações | `[McpServerTool(...)]` nas 11 classes `Mcp/Tools/*Tool.cs` | `CatalogoToolsTestes` | conforme | anotações explícitas conforme DEC-15 |
| RF-04 | Nomes com underscore | idem | `CatalogoToolsTestes` | conforme | 11 nomes exatos |
| RF-05 | `empacotar` | `Mcp/Tools/EmpacotarTool.cs` | `EmpacotarToolTestes`, TC-17 (`empacotar` real) | conforme | mesmo serviço da CLI |
| RF-06 | `usarSenha` + `BUILDTOOLS_SENHA_PACOTE` | `EmpacotarTool.cs:66`, `LeitorSegredosMcp.cs` | `EmpacotarToolTestes`, `LeitorSegredosMcpTestes` | conforme | variável ausente lança antes do serviço |
| RF-07 | `empacotar_scripts` | `Mcp/Tools/EmpacotarScriptsTool.cs` | `EmpacotarScriptsToolTestes` | conforme | — |
| RF-08 | `deploy` sem `simulado` e sem credencial | `Mcp/Tools/DeployTool.cs` (`simulado: false`, `awsAccessKey: null`) | `DeployToolTestes` | conforme | credenciais pelo `DeployService` via `AWS_*` |
| RF-09 | `notificar_market` | `Mcp/Tools/NotificarMarketTool.cs` | `NotificarMarketToolTestes` | conforme | manifesto único (AUTO-04) |
| RF-10 | `assinar` | `Mcp/Tools/AssinarTool.cs`, `Services/AssinaturaArquivoService.cs` | `AssinarToolTestes`, `AssinaturaArquivoServiceTestes` | conforme | — |
| RF-11 | `gerar_perm` + `BUILDTOOLS_CHAVE_PERM`, `destino` obrigatório | `Mcp/Tools/GerarPermTool.cs` | `GerarPermToolTestes` | conforme | — |
| RF-12 | `gerar_eventos` | `Mcp/Tools/GerarEventosTool.cs` | `GerarEventosToolTestes` | conforme | — |
| RF-13 | `validar_assinatura` sem alterar arquivo | `Mcp/Tools/ValidarAssinaturaTool.cs` | `ValidarAssinaturaToolTestes` | conforme | — |
| RF-14 | `planejar_deploy` | `Services/PlanejadorDeployService.cs`, `Services/LocalizadorPacotesDeploy.cs` | `PlanejadorDeployServiceTestes`, `PlanejarDeployToolTestes` | conforme com ressalva | sem escrita em disco (nenhum `Move/Write/Delete`); ver CR-01 para chamadas paralelas |
| RF-15 | `ler_manifesto` | `Services/LeitorManifestoService.cs`, `Mcp/Tools/LerManifestoTool.cs` | `LeitorManifestoServiceTestes`, `LerManifestoToolTestes`, TC-17 (`POS 11.2.*`) | conforme | — |
| RF-16 | `validar_scripts` | `Services/AnalisadorScriptsService.cs`, `Models/AnaliseScripts.cs` | `AnalisadorScriptsServiceTestes`, `ValidarScriptsToolTestes` | conforme com ressalva | valores do modo divergem do texto do PRD (CR-02) |
| RF-17 | Liberação de produção | `Mcp/GuardaProducao.cs`; chamada em `DeployTool` e `NotificarMarketTool` antes de serviço; ausente em `PlanejarDeployTool` | `GuardaProducaoTestes`, `DeployToolTestes`, `NotificarMarketToolTestes`, TC-17 | conforme | ver melhoria M-01 |
| RF-18 | Sem parâmetro de segredo | assinaturas das 11 Tools | `CatalogoToolsTestes` | conforme | — |
| RF-19 | Caminhos absolutos | `Mcp/ValidadorEntradaMcp.cs` (`Path.IsPathFullyQualified`) | `ValidadorEntradaMcpTestes`, testes por Tool | conforme | — |
| RF-20 | Estruturado + markdown | `Mcp/ExecutorTool.cs:59-69`, `McpJsonContext`, `FormatadorMarkdownMcp` | `ExecutorToolTestes`, TC-17 | conforme | `OutputSchemaType` em todas (TC-15) |
| RF-21 | Mensagens capturadas | `Mcp/ConsoleRoteado.cs`, `Mcp/CapturaConsole.cs` | `ConsoleRoteadoTestes`, `CapturaConsoleTestes`, TC-17 (`[WARN]` em `empacotar`) | conforme | `S3Service.cs:305` passou a usar `_console` |
| RF-22 | Falha como erro de Tool | `ExecutorTool.cs:71-78` | `ExecutorToolTestes` | conforme | — |
| RF-23 | Ação serial, leitura paralela | `ExecutorTool.cs` (`SemaphoreSlim` só na ação) | `ExecutorToolTestes` | conforme com ressalva | ver CR-01 |
| RF-24 | Documentação | `docs/HELP_CLI.md:40`, `:301-395`; `README.md` | TC-19 (leitura) | conforme | flag, variáveis `AWS_*`/`BUILDTOOLS_*`/`STAGE`/`TEST`, 11 Tools, `.mcp.json` e `.vscode/mcp.json` |
| RNF-01 | Publicação trimmed | `BuildTools.csproj` | TC-18 | conforme | publish 0 avisos IL; TC-17 contra o exe publicado passou |
| RNF-02 | Segredos fora do resultado | `LeitorSegredosMcp.cs` (mensagem sem valor) | `LeitorSegredosMcpTestes`, `GerarPermToolTestes`, `EmpacotarToolTestes` | conforme | — |
| RNF-03 | CLI inalterada | extrações DEC-11, DEC-12, DEC-14 | suíte completa | conforme | 423 testes, 0 falhas; testes antigos alterados só em `AssinaturaArquivoCommandTestes.cs` (construção) e `StartupTestes.cs` (asserções novas) |
| RNF-04 | Testes por Tool | `BuildTools.Testes/Mcp/**` | 11 classes `*ToolTestes` + componentes | conforme | pasta espelhada, sufixo `Testes` |
| DEC-11 | Localizador; `IS3Service` transient | `LocalizadorPacotesDeploy.cs`, `Startup.cs:48` | `DeployServiceTestes`, TC-12 | conforme | ver CR-01 |
| DEC-12 | Extração da assinatura | `AssinaturaArquivoService.cs`, `AssinaturaArquivoCommand.cs` | `AssinaturaArquivoCommandTestes` | conforme | — |
| DEC-14 | Regex `internal` | `EmpacotadorScriptsService.cs:247-248` | TC-14 | conforme | — |

## Conformidade com rules e skills

| Regra ou skill | Estado | Evidência |
| --- | --- | --- |
| `AGENTS.md` — Comandos delegam a serviços; DI em `Startup` | OK | `McpCommand.cs` chama `IServidorMcp`; registros em `Startup.ConfigureServices`/`ConfigureMcp` |
| `AGENTS.md` — namespaces, `public sealed`, XML docs | OK | classes novas em `BuildTools/Mcp/**` |
| `AGENTS.md` — testes espelhados, xUnit/Shouldly/NSubstitute | OK | `BuildTools.Testes/Mcp/**`, `BuildTools.Testes/Services/*Testes.cs` |
| `AGENTS.md` — atualizar `HELP_CLI.md` ao adicionar comando | OK | `docs/HELP_CLI.md:40`, `:301` |
| `dotnet-efficient-validation` | OK | restore, build, test e publish executados uma vez cada, em série |

## Perfil de qualidade

Conjunto verificado: 52 arquivos `.cs` de produção do diff (rastreados alterados + novos).

| ID | Regra | Classe | Comando | Hits | Estado |
| --- | --- | --- | --- | --- | --- |
| QA-01 | `async void`, `.Result`, `.Wait()`, `GetResult()` | bloqueante | `rg -n --type cs 'async void\|\.Result\b\|…' $arquivos` | 0 | OK |
| QA-02 | `GetRequiredService` fora de raiz | bloqueante | `rg -n --type cs 'GetRequiredService<\|GetService<' $arquivos` | 1 novo (`Startup.cs:138`) + `ServidorMcp.cs:30` de 9 | justificado por `DEC-02`; `Startup.cs:131-137` pré-existente (baseline `117-123` deslocado) |
| QA-03 | `catch {}` vazio | bloqueante | idem perfil | 0 | OK |
| QA-04 | `#nullable disable` / `#pragma` | bloqueante | idem perfil | 0 | OK |
| QA-05 | escrita no stdout | bloqueante | `rg -n --type cs 'Console\.Write\|Console\.Out\b\|AnsiConsole\.(…)' BuildTools/Mcp BuildTools/Services` | 0 reais de 1 | OK; `ServidorMcp.cs:11` é `<see cref>` em comentário XML (falso positivo); `S3Service.cs:305` da T01 corrigido |
| QA-06 | reflexão sem trim-safety | bloqueante | idem perfil | 0 | OK |
| QA-07 | `throw new Exception(`, `DateTime.Now/UtcNow` | ressalva | idem perfil | 0 novos de 2 | pré-existente (`DeployService.cs:60,90`, baseline `62,92` deslocado) |
| QA-08 | 4+ parâmetros em métodos novos não-Tool; arquivo > 500 linhas | ressalva | `rg -n --type cs '\w+\((?:[^),]+,){3,}[^)]*\)' $arquivos` | 16 novos de 33 | ressalva; ver abaixo |

Contagem do QA-08:

- 11 hits em arquivos modificados existem na base (`git show ac5c8a6:<arquivo> \| rg -c`): `AssinaturaArquivoCommand.cs:77`, `DeployCommand.cs:131`, `DeployService.cs:80,86,150,307`, `S3Service.cs:38,120`, `EmpacotadorScriptsService.cs:55,79,107`.
- 5 hits em métodos de Tool (`EmpacotarTool.cs:68`, `EmpacotarScriptsTool.cs:59`, `NotificarMarketTool.cs:72`, `PlanejarDeployTool.cs:45,61`): justificados por DEC-16.
- 1 hit movido sem mudança (`LocalizadorPacotesDeploy.cs:43`, chamada que saiu do `DeployService`).
- 16 hits novos em código não-Tool: declaração `PlanejarAsync` com 5 parâmetros (`IPlanejadorDeployService.cs:19`, `PlanejadorDeployService.cs:25`); declarações de `record` com 4+ campos (`AnaliseScripts.cs:29`, `LeituraManifesto.cs:37`, `NotificarMarketResultadoMcp.cs:11`); construções de `record` (`AnalisadorScriptsService.cs:33,38,46,54,62,85`, `PlanejadorDeployService.cs:51,80`, `LocalizadorPacotesDeploy.cs:47,51`, `LeitorManifestoService.cs:65`).
- Nenhum arquivo do conjunto passa de 500 linhas.

- Baseline do terreno: aplicado da TechSpec, com conferência na base Git para o QA-08 (a tabela do baseline marca `nenhum` para arquivos que já tinham hits de QA-08).
- Hits descontados por baseline: 15 (QA-02: 7; QA-07: 2; QA-08: 11 pré-existentes; o hit movido do QA-08 não entra na soma de novos).
- Ressalvas acumuladas na feature: 16 (todas QA-08). Os handoffs T04 e T05 já registraram 15.
- Escalonamento sugerido: gatilho "8+ ressalvas" disparado (16 ≥ 8). Sugestão ao HIL: `sdd-planejar-refatoracao`, se o HIL considerar os parâmetros posicionais dos `record` de contrato um problema estrutural. A maioria dos hits são construções de `record` de contrato publicado (DEC-06), e só 1 método novo tem 5 parâmetros. Não executado nesta revisão. Duplicação em 3+ pontos: não medida.

## Aderência à TechSpec

| Decisão ou contrato | Estado | Evidência |
| --- | --- | --- |
| DEC-01 SDK sem Host, `WithTools<T>(opcoesJson)`, log no stderr, `JsonSerializerIsReflectionEnabledByDefault=false` | SIM | `Startup.cs:159-191`, `McpJsonContext.CriarOpcoesServidor`, `BuildTools.csproj:10` |
| DEC-02 `McpCommand` → `IServidorMcp` | SIM | `McpCommand.cs` |
| DEC-03 `ConsoleRoteado` com `AsyncLocal`; `Replace`; `SetOut(Console.Error)` | SIM | `ConsoleRoteado.cs`, `Startup.cs:162`, `ServidorMcp.cs:20` |
| DEC-04 `CapturaConsole` largura 4096, sem ANSI, não interativo | SIM | `CapturaConsole.cs:12,41-52` |
| DEC-05 `ExecutorTool` | PARCIAL | `ExecutarLeituraAsync` sem `CancellationToken`; `FormatoResposta<TDominio,T>` com `Mapear` (handoffs T01, T02). Sem efeito nas obrigações |
| DEC-06 DTOs em `Mcp/Resultados` | PARCIAL | `PlanoDeploy`, `LeituraManifesto`, `AnaliseScripts` publicados pelos modelos em `BuildTools/Models` (handoffs T04, T05). Campos iguais ao contrato (`PlanoDeploy.CredenciaisAws`, `PacotePlanejado.ExistenciaS3`) |
| DEC-07 `RenderizadorMarkdown` | PARCIAL | função em `FormatadorMarkdownMcp.RenderizarResumo` (handoff T01) |
| DEC-08 `ValidadorEntradaMcp` | SIM | `ValidadorEntradaMcp.cs` |
| DEC-09 `GuardaProducao` | SIM | `GuardaProducao.cs`; `DeployTool`, `NotificarMarketTool` |
| DEC-10 `IVariaveisAmbiente`, `LeitorSegredosMcp` | SIM | `Services/VariaveisAmbiente.cs`, `Mcp/LeitorSegredosMcp.cs` |
| DEC-11 Localizador, planejador, `IS3Service` transient | SIM | `LocalizadorPacotesDeploy.cs`, `PlanejadorDeployService.cs`, `Startup.cs:48`; risco residual em CR-01 |
| DEC-12 Serviço de assinatura | SIM | `AssinaturaArquivoService.cs`; Comando delega |
| DEC-13 Leitor de manifestos | SIM | `LeitorManifestoService.cs` |
| DEC-14 Analisador de scripts | SIM | `AnalisadorScriptsService.cs`; regra de subpastas mais precisa (handoff T05) |
| DEC-15 Anotações | SIM | `CatalogoToolsTestes` |
| DEC-16 Parâmetros | SIM | assinaturas das Tools; bucket padrão `DeployCommand.BUCKET_PADRAO` |
| DEC-17 Testes | SIM | `BuildTools.Testes/Mcp/**`, `ServidorMcpIntegracaoTestes` |

## Tasks verificadas

| Task | Localização | Estado | Handoff e evidência |
| --- | --- | --- | --- |
| T01 | `done/task_01.md` | COMPLETA | infraestrutura e smoke publicado; arquivos presentes |
| T02 | `done/task_02.md` | COMPLETA | 4 Tools de geração; testes presentes |
| T03 | `done/task_03.md` | COMPLETA | serviço de assinatura e 2 Tools |
| T04 | `done/task_04.md` | COMPLETA | localizador, planejador, 3 Tools; `S3Service.cs:305` corrigido |
| T05 | `done/task_05.md` | COMPLETA | 2 Tools de leitura; `EcoDiagnosticoTool` removida (arquivo ausente) |
| T06 | `done/task_06.md` | COMPLETA | TC-15, TC-17, TC-18, `HELP_CLI.md` |

## Validações executadas

- Perfil e exclusões: `BuildTools` e `BuildTools.Testes`, `net10.0`, SDK .NET 10. E2E omitido por política desktop .NET; a omissão não é defeito nem teste aprovado.
- Estado validado: worktree em `ac5c8a6` + mudanças não commitadas, Release, `win-x64`, em 2026-10-23.
- Evidência reaproveitada: nenhuma. Esta revisão executou de novo restore, build, testes, publish e TC-18.
- Aceite manual: não executado. A TechSpec o define como opcional e não essencial; TC-17 e TC-18 cobrem RF-01/RF-02.

| Comando | Resultado | Obrigações cobertas |
| --- | --- | --- |
| `dotnet restore BuildTools.sln` | passou | — |
| `dotnet build BuildTools.sln --configuration Release --no-restore` | passou (0 avisos, 0 erros) | todas |
| `dotnet test BuildTools.Testes/BuildTools.Testes.csproj --configuration Release --no-build --no-restore` | passou (423 total, 0 falhas) | RF-01..RF-23, RNF-02..RNF-04 |
| `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll` | passou (423 total, 0 falhas) | idem |
| `dotnet publish BuildTools/BuildTools.csproj --configuration Release -o <scratchpad>/publish` | passou (0 avisos, 0 IL2xxx/IL3xxx) | RNF-01 |
| `BUILDTOOLS_EXE_TESTE=<scratchpad>/publish/BuildTools.exe dotnet …BuildTools.Testes.dll -class BuildTools.Testes.Mcp.ServidorMcpIntegracaoTestes` | passou (1/1) | RF-01, RF-02, RF-17, RF-21, RNF-01 (TC-18) |
| Comandos QA-01..QA-08 (tabela acima) | executados | perfil |
| Leitura de `docs/HELP_CLI.md` | conforme | RF-24 (TC-19) |

## Achados

| ID | Severidade | Origem | Evidência | Impacto | Recomendação comprovada |
| --- | --- | --- | --- | --- | --- |
| CR-01 | Baixa | RF-23, RF-14, DEC-11 | `BuildTools/Services/PlanejadorDeployService.cs:36` chama `s3Service.ConfigurarCredenciais` em cada `PlanejarAsync`; `BuildTools/Services/S3Service.cs:52` descarta o cliente atual (`_s3Client?.Dispose()`). O planejador é singleton (`Startup.cs:49`) com 1 instância de `IS3Service`, e `PlanejarDeployTool` usa `ExecutarLeituraAsync` sem semáforo (`PlanejarDeployTool.cs:54`). | 2 chamadas paralelas de `planejar_deploy` com credenciais compartilham o cliente S3. Uma chamada pode descartar o cliente enquanto a outra executa `ArquivoExisteAsync` (`PlanejadorDeployService.cs:90`). Se o `awsRegion` for diferente, a outra chamada consulta a região errada. O `catch` em `ConsultarS3Async` converte a falha em `ExistenciaS3.Erro`; o processo não cai e nenhum arquivo muda. Nenhum teste cobre chamadas paralelas do planejador. | Não compartilhar o cliente S3 entre chamadas do planejador: criar o cliente por chamada (por exemplo, uma fábrica de `IS3Service` resolvida em `PlanejarAsync`) ou serializar `ConfigurarCredenciais` + consultas dentro do planejador. Adicionar teste com 2 `PlanejarAsync` simultâneos. |
| CR-02 | Baixa | RF-16 | `BuildTools/Models/AnaliseScripts.cs:34-37` (`enum ModoScripts { ZipPronto, Bruto, Invalido }`). O PRD RF-16 pede os valores `zip-pronto`, `bruto` e `invalido`; a TechSpec (contrato `AnaliseScriptsMcp`) define `ZipPronto`, `Bruto`, `Invalido`. | A implementação segue a TechSpec aprovada. Um cliente que use o texto do PRD não encontra os valores. A divergência está entre as fontes aprovadas, não no código. | Alinhar o PRD ou o contrato por decisão do HIL. Se o contrato mudar, usar `JsonStringEnumMemberName` nos membros do enum e ajustar `ValidarScriptsToolTestes`. |

### Melhorias opcionais

| ID | Origem | Evidência | Sugestão |
| --- | --- | --- | --- |
| M-01 | ADR 0002, RF-17 | `DeployTool.cs` e `NotificarMarketTool.cs` aceitam `mktUrl` livre; `MarketplaceService.cs:113-114` usa o valor informado sem conferir o ambiente. | Com `ambiente: desenvolvimento` e `mktUrl` igual à URL de produção (`MarketplaceService.cs:124`), as Tools notificam o marketplace de produção sem `--permitir-producao`. O RF-17 cobre só o parâmetro `ambiente`, e o PRD pede `mktUrl` como parâmetro. Decisão de produto para o HIL: aplicar a guarda também quando `mktUrl` aponta para a URL de produção, ou registrar o risco no ADR 0002. |
| M-02 | QA-08 | 16 ressalvas listadas no perfil | Avaliar parâmetros posicionais dos `record` de contrato e o método `PlanejarAsync` (5 parâmetros). |

## Limitações e pendências

- O manifesto `tasks.md` tem sha256 diferente do registrado em `checkpoint.json.approved_sources`. As seções alteradas são as mutáveis (Estado, links, Problemas e soluções). Sem impacto no status.
- `workflow.md#eventos` e `tasks.md#problemas-e-soluções` dizem que `dotnet test` (MTP) descobre 0 testes. Nesta revisão, o mesmo comando descobriu e aprovou 423 testes. A skill mandaria registrar isto em `workflow.md`; o contrato do revisor não permite editar esse arquivo. A sessão autora decide o registro.
- A tabela do Baseline do terreno na TechSpec marca `nenhum` hit para arquivos que já tinham hits de QA-08 na base. Esta revisão usou `git show ac5c8a6` para separar os hits pré-existentes.
- Duplicação em 3+ pontos (gatilho de escalonamento) não foi medida; o perfil não define comando para ela.
- S3 e marketplace reais não foram exercitados (sem credenciais e sem marketplace; a TechSpec aceita substitutos). O comportamento externo de `deploy`, `notificar_market` e da consulta S3 do `planejar_deploy` é verificado só por substitutos.
- Aceite manual com um cliente MCP real não executado (opcional e não essencial pela TechSpec).

## Conclusão

Todas as obrigações RF-01..RF-24 e RNF-01..RNF-04 têm implementação, teste e evidência. As 6 tasks estão concluídas, e os links do manifesto estão íntegros. Build, 423 testes, publicação trimmed e TC-17 contra o exe publicado passaram nesta sessão. O perfil de qualidade não tem hit bloqueante novo sem justificativa. Os 2 achados são de severidade Baixa: CR-01 degrada o resultado de `planejar_deploy` em chamadas paralelas sem efeito em disco, e CR-02 é uma divergência entre PRD e TechSpec que o código segue pela TechSpec. As 16 ressalvas do QA-08 disparam o gatilho de escalonamento, registrado como sugestão ao HIL. Status: APROVADO COM RESSALVAS.

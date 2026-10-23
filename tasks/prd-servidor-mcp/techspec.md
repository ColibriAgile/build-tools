# TechSpec — Servidor MCP do BuildTools

## Fontes e rastreabilidade

- PRD: `tasks/prd-servidor-mcp/prd.md` (RF-01..RF-24, RNF-01..RNF-04)
- Decisões humanas: `tasks/prd-servidor-mcp/workflow.md` (DEC-H01..DEC-H20); ADRs `docs/adr/0001-servidor-mcp-no-mesmo-executavel-via-stdio.md` e `docs/adr/0002-modelo-de-seguranca-do-servidor-mcp.md`; glossário `CONTEXT.md`.
- Instruções e skills aplicáveis: `AGENTS.md`, `dotnet-efficient-validation`, `csharp-tests`.
- Evidência no código existente:
  - Composição: `BuildTools/Program.cs:14`, `BuildTools/Startup.cs:22` (`ConfigureServices`), `BuildTools/Startup.cs:110` (`ConfigureCommands`).
  - Console singleton no stdout: `BuildTools/Startup.cs:24`; serviços que escrevem nele: `DeployService.cs:154`, `MarketplaceService.cs:33`, `EmpacotadorService.cs:91`, `EmpacotadorScriptsService.cs:61`, `GerarEventosService.cs:54`, `S3Service.cs:17`.
  - Lógica de assinatura no Comando: `BuildTools/Commands/AssinaturaArquivoCommand.cs:93-213`.
  - Deploy: localização e renomeação `DeployService.cs:205-258`, prefixo S3 `DeployService.cs:400-414`, credenciais `DeployService.cs:104-147`, bucket padrão `DeployCommand.cs:13`.
  - Regras de scripts: `EmpacotadorService.cs` (`DeveGerarZipsScripts`), `EmpacotadorScriptsService.cs` (`RegexPastasValidas`, `config.json`), `EmpacotadorConstantes.PATTERN_SCRIPTS`.
  - Manifestos: `ManifestoService.LerManifesto` (`manifesto.server` antes de `manifesto.local`), `ManifestoService.LerManifestoDeployAsync` (`manifesto.dat`), casamento de regras `ManifestoGeradorService.GerarManifestoExpandido`.
  - JSON gerado: `BuildTools/Serialization/BuildToolsJsonContext`.
  - Resumos markdown: `BuildTools/Resumos/Resumo*Markdown.cs` escrevem num `IAnsiConsole`.
- SDK: `ModelContextProtocol` 2.3.0 (NuGet, 2026-10-20), `IsAotCompatible`, `WithTools<T>()` sem `RequiresUnreferencedCode`, servidor sem Host com `ServiceCollection` + `McpServer.RunAsync` (repositório `modelcontextprotocol/csharp-sdk` tag v2.3.0, `tests/ModelContextProtocol.AotCompatibility.TestApp`).

## Resumo da solução

Um novo Comando `mcp` (`McpCommand`) delega a um `IServidorMcp`. O `ServidorMcp` é uma raiz de composição: monta um `ServiceCollection` com `ConfigureServices()` (os mesmos serviços da CLI), troca o `IAnsiConsole` por um `ConsoleRoteado`, registra o servidor MCP com transporte stdio e as 11 Tools por `WithTools<T>()`, e executa `McpServer.RunAsync`. O stdout fica só com o protocolo: o console padrão vai para o stderr e `Console.Out` é redirecionado para o stderr.

Cada Tool é uma classe em `BuildTools/Mcp/Tools` que valida a entrada, chama os serviços existentes e devolve um `CallToolResult` montado pelo `ExecutorTool`. O executor serializa as Tools de ação com um semáforo, captura as mensagens do console da chamada (por `AsyncLocal`) e monta resultado estruturado + markdown. Três extrações pequenas evitam duplicar lógica: a assinatura sai do Comando para um serviço, a localização de Pacotes sai do `DeployService` para um localizador estático, e a regex de pastas de scripts passa a `internal`. A CLI mantém comportamento e saída.

## Decisões técnicas

| ID | Obrigações do PRD | Decisão | Razão e evidência | Alternativas e trade-offs |
| --- | --- | --- | --- | --- |
| DEC-01 | RF-01, RNF-01 | Usar o pacote `ModelContextProtocol` 2.3.0 sem `Microsoft.Extensions.Hosting`: `services.AddMcpServer(...).WithStdioServerTransport().WithTools<T>(opcoesJson)` e `provider.GetRequiredService<McpServer>().RunAsync(ct)`. `opcoesJson` compõe os resolvedores: `new JsonSerializerOptions(McpJsonUtilities.DefaultOptions)` com `McpJsonContext.Default` acrescentado à `TypeInfoResolverChain`, para que o esquema de `OutputSchemaType` e os tipos do SDK resolvam pelo mesmo conjunto. Log: `services.AddLogging(b => b.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace).SetMinimumLevel(LogLevel.Warning))` com o pacote `Microsoft.Extensions.Logging.Console`, para o SDK registrar diagnóstico no stderr. `BuildTools.csproj` recebe `JsonSerializerIsReflectionEnabledByDefault=false` para que `dotnet test` falhe como o exe publicado quando faltar um tipo no contexto; se testes existentes da CLI quebrarem por isso, a task 1 remove a propriedade, registra os casos no handoff e confia no smoke publicado (TC-18). A task 1 confirma os nomes exatos da API no pacote restaurado (inclusive se `WithTools<T>` cria `T` por requisição) e registra divergências no handoff. | SDK oficial, AOT/trim compatível (ADR 0001). O app já usa `ServiceCollection` puro (`Program.cs:18`). | SDK próprio de JSON-RPC: mais código e risco de protocolo. Hosting genérico: dependência extra sem ganho. |
| DEC-02 | RF-01, RF-17 | `McpCommand` (`mcp`, opção `--permitir-producao`/`-pp`) depende de `IServidorMcp` e chama `ExecutarAsync(new OpcoesServidorMcp(permitirProducao), ct)`. `ServidorMcp` é a única raiz de composição do modo MCP; o uso de `GetRequiredService` nele é esperado (QA-02). | Comandos delegam a serviços (`AGENTS.md`); `IServidorMcp` permite testar o Comando com NSubstitute. | Montar o servidor no `Program.cs`: quebra "bootstrap mínimo" do `AGENTS.md`. |
| DEC-03 | RF-02, RF-21 | `ConsoleRoteado : IAnsiConsole` encaminha todos os membros para o console de destino atual, guardado num `AsyncLocal<IAnsiConsole?>`; sem destino, usa um console Spectre criado sobre `Console.Error` sem ANSI. No modo MCP, `ConsoleRoteado` substitui o registro `IAnsiConsole` (`ServiceCollectionDescriptorExtensions.Replace`), e `ServidorMcp` chama `Console.SetOut(Console.Error)` antes de `RunAsync`. | Os serviços recebem `IAnsiConsole` singleton no construtor (evidência acima); trocar a fonte por chamada sem mudar registros exige roteamento. `AsyncLocal` isola chamadas paralelas de leitura (RF-23). O transporte stdio usa `Console.OpenStandardOutput()`, independente de `Console.Out`. | Registrar serviços como scoped: muda o tempo de vida de 10+ serviços e da CLI. Capturar só na Tool: mensagens dos serviços iriam para o stdout. |
| DEC-04 | RF-21, RNF-02 | `CapturaConsole` cria um console Spectre sobre `StringWriter` (ANSI desligado, cores desligadas, largura 4096). Ao fim da chamada, cada linha não vazia vira `MensagemTool(Nivel, Texto)`; o nível vem do prefixo `[INFO]`, `[WARN]`, `[ERROR]`, `[SUCCESS]` ou `[DEBUG]` (removido do texto); linha sem prefixo tem nível `TEXTO`. | Os serviços já marcam o nível no texto (`DeployService.cs:225`). Sem ANSI, a marcação Spectre sai como texto puro. | Logger estruturado: exige reescrever todas as mensagens dos serviços. |
| DEC-05 | RF-20, RF-22, RF-23 | `ExecutorTool` (singleton) expõe `ExecutarAcaoAsync<T>` e `ExecutarLeituraAsync<T>`. Ambos: ativam uma `CapturaConsole` no `ConsoleRoteado`, executam a função, montam `CallToolResult`. A ação adquire um `SemaphoreSlim(1,1)` antes de capturar. Sucesso: `StructuredContent` = `RespostaTool<T>` serializado com `McpJsonContext`, `Content` = 1 bloco de texto markdown, `IsError` = resultado do predicado `sucesso(T)` negado. Exceção: `IsError = true`, `Content` = texto com `ex.Message` e as mensagens capturadas, sem `StructuredContent`. O servidor não cai. | O SDK converte exceção comum em mensagem genérica; devolver `CallToolResult` preserva a mensagem e as mensagens capturadas (RF-22). O predicado reproduz o código de saída 1 da CLI (`DeployCommand.cs:212-225`). | Lançar `McpException`: perde as mensagens capturadas. |
| DEC-06 | RF-20 | Resultados das Tools são DTOs `record` em `BuildTools/Mcp/Resultados`, mapeados dos modelos de domínio. Envelope `RespostaTool<T>(T Dados, IReadOnlyList<MensagemTool> Mensagens)`. `McpJsonContext` (source-gen, camelCase, enums como string com `JsonStringEnumConverter<T>` por enum) registra cada `RespostaTool<T>` fechado, cada DTO e cada enum. Cada Tool declara `UseStructuredContent = true` e `OutputSchemaType = typeof(RespostaTool<T>)`. | `EmpacotamentoScriptResultado` usa tupla (não serializa); `ManifestoDeploy.DadosCompletos` incha a resposta. Com `PublishTrimmed`, enums e tipos próprios exigem contexto gerado (ADR 0001). | Serializar modelos de domínio direto: acopla o contrato MCP a modelos internos e falha com tuplas. |
| DEC-07 | RF-20 | O markdown reutiliza `Resumo*Markdown` renderizando num `CapturaConsole` separado (`RenderizadorMarkdown.Renderizar(Func<IAnsiConsole, IResumo>)`). Tools sem resumo existente (`notificar_market`, Tools de leitura) montam markdown curto em `FormatadorMarkdownMcp`. | Reuso direto; os resumos já escrevem só no console recebido (`ResumoDeployMarkdown.cs:52`). | Duplicar os textos dos resumos. |
| DEC-08 | RF-19 | `ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nomeParametro, valor)` usa `Path.IsPathFullyQualified`; falha com `ArgumentException` cuja mensagem cita o parâmetro. Toda validação roda dentro do executor, antes do serviço. Máscara (`C:\x\*.yml`) é aceita. | Cliente MCP define o diretório de trabalho (ADR 0002). | Resolver relativo aos roots: não suportado por todos os clientes (DEC-H13). |
| DEC-09 | RF-17 | `OpcoesServidorMcp(bool PermitirProducao)` singleton. `GuardaProducao.Verificar(ambiente, opcoes)` lança `InvalidOperationException` citando `--permitir-producao` quando `ambiente` é `producao` (sem distinção de maiúsculas) e a flag é falsa. `deploy` e `notificar_market` chamam a guarda antes de qualquer serviço; `planejar_deploy` não chama. | DEC-H12; ADR 0002. | Guarda no `DeployService`: afetaria a CLI. |
| DEC-10 | RF-06, RF-11, RF-14, RF-18, RNF-02 | `IVariaveisAmbiente` (novo, `VariaveisAmbiente` usa `Environment.GetEnvironmentVariable`) e `LeitorSegredosMcp` com `ObterSenhaPacote()` (`BUILDTOOLS_SENHA_PACOTE`) e `ObterChavePerm()` (`BUILDTOOLS_CHAVE_PERM`): valor ausente ou vazio lança `InvalidOperationException` que cita a variável e nunca inclui valores. AWS continua pelo `DeployService` (parâmetros `null` → variáveis). Nenhuma Tool declara parâmetro de segredo. | DEC-H06, DEC-H10, DEC-H11; `DeployService.cs:111-121` já lê `AWS_*`. Abstração permite teste sem tocar no ambiente do processo. | Ler `Environment` direto nas Tools: testes dependeriam do ambiente global. |
| DEC-11 | RF-08, RF-14 | Extrair de `DeployService.EncontrarArquivosParaDeployAsync` um `LocalizadorPacotesDeploy` estático (`LocalizarAsync(IFileSystem, string pasta)`) que devolve `PacoteLocalizado` (manifesto, nome `.cmpkg`, caminho, existe, origem da renomeação, erro) sem alterar arquivos. `DeployService` passa a usar o localizador e executa as renomeações e as mesmas mensagens de console. `ObterPrefixoS3` e o bucket padrão viram `internal`. Novo `PlanejadorDeployService : IPlanejadorDeployService` usa o localizador, monta chave/URL S3, URL do marketplace e, se `AWS_ACCESS_KEY_ID` e `AWS_SECRET_ACCESS_KEY` existem, consulta `IS3Service.ArquivoExisteAsync`. `IS3Service` passa a ser registrado como transient. `DeployService` e `PlanejadorDeployService` continuam singletons; cada um recebe e guarda a própria instância de `S3Service` na construção, então o planejador não compartilha o cliente S3 do deploy (não é uma instância por chamada). | Absorção (refatoracao-preparatoria): extração local, sem mudar contrato público, cabe numa task. `S3Service.ConfigurarCredenciais` descarta o cliente atual (`S3Service.cs` `ConfigurarCredenciais`), então compartilhar a instância entre leitura paralela e deploy é corrida. | Rodar `planejar_deploy` sob o semáforo de ação: viola RF-23. Adicionar `simulado` sem renomear: muda a CLI (fora do escopo). |
| DEC-12 | RF-10, RF-13 | Extrair a lógica de `AssinaturaArquivoCommand.Handle` (validação de existência e extensão, chamada ao `IAssinadorArquivo`, mensagens) para `AssinaturaArquivoService : IAssinaturaArquivoService` com `Executar(caminho, validar, forcar) : AssinaturaArquivoResultado`. Falhas de entrada lançam exceção com o mesmo texto que o Comando imprime hoje. O Comando mantém saída e códigos de retorno. | Evita duplicar regras de mensagem em 2 Tools; `AssinaturaArquivoCommandTestes` protegem o comportamento. | Duplicar a lógica nas Tools. |
| DEC-13 | RF-15 | `LeitorManifestoService : ILeitorManifestoService`. Manifesto de origem: arquivo usado por existência (`manifesto.server` antes de `manifesto.local`), conteúdo por `IManifestoService.LerManifesto`; para cada regra, arquivos da pasta (nível superior, sem distinção de maiúsculas) que casam por `nome` exato ou por `_pattern_nome` (regex), sem lançar quando não há casamento. Manifesto expandido: `manifesto.dat` lido por `IManifestoService.LerManifestoDeployAsync`, lista `arquivos` de `DadosCompletos`. Dependências: objeto `dependencias` (de `Extras` ou `DadosCompletos`) convertido para `Dictionary<string,string>`; valores não string são ignorados com mensagem `[WARN]`. Nenhum manifesto: `FileNotFoundException`. | Reuso dos leitores existentes; `GerarManifestoExpandido` lança quando um pattern não casa, o que impede relatar a lacuna. | Chamar `GerarManifestoExpandido`: falha em vez de informar. |
| DEC-14 | RF-16 | `AnalisadorScriptsService : IAnalisadorScriptsService` aplica as mesmas regras do empacotamento: zips `*scripts*.zip` → `ZipPronto`; senão `.sql`/`.migration` recursivos ou `config.json` → `Bruto`; senão `Invalido`. Em `Bruto`: `config.json` presente e JSON válido, subpastas com nome casando `RegexPastasValidas` (tornada `internal`) e contagem de scripts; problemas listados como texto. Não cria arquivos. | `EmpacotadorService.DeveGerarZipsScripts` e `EmpacotadorScriptsService` são a fonte das regras. | Executar o empacotamento numa pasta temporária: lento e com efeito em disco. |
| DEC-15 | RF-03, RF-04 | Anotações por Tool (`[McpServerTool(Name=..., ReadOnly=..., Destructive=..., Idempotent=..., OpenWorld=...)]`), todas explícitas: leitura → `ReadOnly=true, OpenWorld=false` (exceto `planejar_deploy`: `OpenWorld=true`, consulta S3); `empacotar`, `empacotar_scripts`, `gerar_perm`, `gerar_eventos` → `ReadOnly=false, Destructive=true, OpenWorld=false`; `assinar` → `Destructive=true, OpenWorld=false`; `deploy`, `notificar_market` → `Destructive=true, OpenWorld=true`. Descrições em português com `[Description]` em métodos e parâmetros. | O SDK só envia hint definido explicitamente; padrão da spec é destrutivo e open world. | — |
| DEC-16 | RF-05..RF-12 | Mapeamento de parâmetros: `empacotar(pasta, saida, versao?, develop=false, scripts?, usarSenha=false)`; `empacotar_scripts(pasta, saida, padronizarNomes=true)`; `deploy(pasta, ambiente="desenvolvimento", mktUrl?, forcar=false, bucket?, awsRegion?)` com bucket padrão `ncr-colibri-prod`; `notificar_market(pasta, ambiente="desenvolvimento", mktUrl?)`; `assinar(arquivo, forcar=false)`; `gerar_perm(origem, destino)`; `gerar_eventos(pastasOrigem[], arquivoDestino)`; `validar_assinatura(arquivo)`; `planejar_deploy(pasta, ambiente="desenvolvimento", mktUrl?, bucket?, awsRegion?)`; `ler_manifesto(pasta)`; `validar_scripts(pasta)`. `ambiente` validado por `AmbienteValidator.ValidarAmbiente`. | PRD RF-05..RF-16, AUTO-02. | — |
| DEC-17 | RNF-04 | Testes unitários por Tool em `BuildTools.Testes/Mcp/Tools/*Testes.cs` com serviços substituídos (NSubstitute) e `ExecutorTool` real; testes dos componentes em `BuildTools.Testes/Mcp/*Testes.cs`; teste de integração `ServidorMcpIntegracaoTestes` inicia `BuildTools.exe mcp` do diretório de saída com o cliente do SDK (`StdioClientTransport`) e confere `tools/list`, uma Tool de leitura e a limpeza do stdout. | `AGENTS.md` (pasta espelhada, sufixo `Testes`). | Só testes unitários: não provam RF-01/RF-02 no processo real. |

## Componentes e fluxo

| ID | Componente | Novo ou modificado | Responsabilidade | Dependências |
| --- | --- | --- | --- | --- |
| CMP-01 | `BuildTools/Commands/McpCommand.cs` | Novo | Comando `mcp` e `--permitir-producao`; chama `IServidorMcp` | DEC-02 |
| CMP-02 | `BuildTools/Mcp/ServidorMcp.cs`, `IServidorMcp.cs`, `OpcoesServidorMcp.cs` | Novo | Raiz de composição do modo MCP, stdout limpo, `RunAsync` | DEC-01, DEC-02, DEC-03 |
| CMP-03 | `BuildTools/Mcp/ConsoleRoteado.cs`, `CapturaConsole.cs`, `MensagemTool.cs` | Novo | Roteamento e captura do console por chamada | DEC-03, DEC-04 |
| CMP-04 | `BuildTools/Mcp/ExecutorTool.cs`, `RespostaTool.cs`, `RenderizadorMarkdown.cs`, `FormatadorMarkdownMcp.cs` | Novo | Execução serial/paralela, montagem do `CallToolResult`, markdown | DEC-05, DEC-07 |
| CMP-05 | `BuildTools/Mcp/ValidadorEntradaMcp.cs`, `GuardaProducao.cs`, `LeitorSegredosMcp.cs`; `BuildTools/Services/IVariaveisAmbiente.cs`, `VariaveisAmbiente.cs` | Novo | Caminhos absolutos, Liberação de produção, segredos | DEC-08, DEC-09, DEC-10 |
| CMP-06 | `BuildTools/Mcp/McpJsonContext.cs`, `BuildTools/Mcp/Resultados/*.cs` | Novo | DTOs e serialização gerada | DEC-06 |
| CMP-07 | `BuildTools/Mcp/Tools/*Tool.cs` (11 classes) | Novo | Uma Tool por classe | DEC-15, DEC-16 |
| CMP-08 | `BuildTools/Services/AssinaturaArquivoService.cs`, `IAssinaturaArquivoService.cs`; `Commands/AssinaturaArquivoCommand.cs` | Novo/modificado | Regras de assinatura compartilhadas | DEC-12 |
| CMP-09 | `BuildTools/Services/LocalizadorPacotesDeploy.cs`, `PlanejadorDeployService.cs`, `IPlanejadorDeployService.cs`; `DeployService.cs`, `DeployCommand.cs` | Novo/modificado | Localização sem efeito, planejamento de deploy | DEC-11 |
| CMP-10 | `BuildTools/Services/LeitorManifestoService.cs`, `ILeitorManifestoService.cs`, `AnalisadorScriptsService.cs`, `IAnalisadorScriptsService.cs`; `EmpacotadorScriptsService.cs` | Novo/modificado | Leitura de manifestos e análise de scripts | DEC-13, DEC-14 |
| CMP-11 | `BuildTools/Startup.cs` | Modificado | Registrar `McpCommand`, `IServidorMcp`, novos serviços; `IS3Service` transient; extensão `ConfigureMcp(this IServiceCollection, OpcoesServidorMcp)` com `AddMcpServer` e `WithTools<T>` | DEC-01, DEC-11 |
| CMP-12 | `BuildTools/BuildTools.csproj` | Modificado | `PackageReference ModelContextProtocol 2.3.0` e `Microsoft.Extensions.Logging.Console` (versão alinhada às `Microsoft.Extensions.*` 10.0.13); `JsonSerializerIsReflectionEnabledByDefault=false` | DEC-01 |
| CMP-13 | `docs/HELP_CLI.md`, `README.md` | Modificado | Seção `mcp` e exemplos | RF-24 |

Fluxo de uma chamada: o cliente envia `tools/call` → o SDK cria a classe da Tool pela DI e chama o método → a Tool chama `ExecutorTool.ExecutarAcaoAsync` (ou `Leitura`) com a função de trabalho → o executor adquire o semáforo (ação), ativa a captura no `ConsoleRoteado`, executa validações (`ValidadorEntradaMcp`, `GuardaProducao`, `LeitorSegredosMcp`) e o serviço → desativa a captura → monta `RespostaTool<T>` com o DTO mapeado e as mensagens → serializa com `McpJsonContext` → devolve `CallToolResult`.

## Contratos e dados

- `mcp` (CLI): `BuildTools.exe mcp [--permitir-producao|-pp]`. Opções globais (`--silencioso`, `--sem-cor`, `--resumo`) não têm efeito no modo MCP.
- `MensagemTool`: `{ nivel: "INFO"|"WARN"|"ERROR"|"SUCCESS"|"DEBUG"|"TEXTO", texto: string }`.
- `RespostaTool<T>`: `{ dados: T, mensagens: MensagemTool[] }`.
- DTOs (campos camelCase; caminhos absolutos):
  - `EmpacotarResultadoMcp { caminhoPacote, caminhoManifestoExpandido, arquivosIncluidos: [{ caminhoRelativo, tamanhoBytes }] }`
  - `EmpacotarScriptsResultadoMcp { arquivosGerados: string[], arquivosRenomeados: [{ antigo, novo }] }`
  - `DeployResultadoMcp { ambiente, bucket, regiao, urlMarketplace, tempoExecucaoSegundos, enviados, ignorados, falharam: [{ nomeArquivoS3, caminhoArquivo, nome, versao, develop, urlS3?, mensagemErro? }] }`
  - `NotificarMarketResultadoMcp { urlMarketplace, nome, versao, develop, sucesso }`
  - `AssinaturaResultadoMcp { caminhoArquivo, operacao: "assinatura"|"validacao", sucesso, mensagem, tamanhoBytes, forcar }` (em `validar_assinatura`, `sucesso` = assinatura válida; `IsError` falso)
  - `GerarPermResultadoMcp { pastaDestino, arquivos: [{ arquivoOriginal, arquivoPerm, tamanhoBytes }] }`
  - `GerarEventosResultadoMcp { arquivoGerado, eventos: { tipo: string[] }, arquivosProcessados, pastasVerificadas }`
  - `PlanoDeployMcp { ambiente, bucket, regiao, urlMarketplace, credenciaisAws: bool, pacotes: [{ manifesto, nome, versao, develop, nomeArquivoCmpkg, cmpkgEncontrado, renomearDe?, chaveS3, urlS3, existenciaS3: "Existe"|"NaoExiste"|"NaoVerificado"|"Erro", detalhe? }] }`
  - `LeituraManifestoMcp { pasta, origem?: { arquivo, nome, versao, siglaEmpresa?, regras: [{ nome?, padrao?, destino?, arquivos: string[] }], dependencias }, expandido?: { arquivo, nome, versao, develop, siglaEmpresa?, arquivos: string[], dependencias } }`
  - `AnaliseScriptsMcp { pasta, modo: "zip-pronto"|"bruto"|"invalido", zips: string[], configJson: "Ausente"|"Valido"|"Invalido", subpastas: [{ nome, valida, scripts }], problemas: string[] }`
- Predicados de sucesso (`IsError` = !sucesso): `deploy` → `falharam` vazio e `enviados` não vazio; `notificar_market` → `sucesso`; `assinar` → `sucesso`; demais → sempre sucesso quando não há exceção.

## Integrações e interfaces

- Transporte: JSON-RPC em linhas no stdin/stdout; diagnóstico no stderr. Sem autenticação (processo local).
- S3 e marketplace: os mesmos serviços e timeouts da CLI (`HttpClient` 5 min em `Startup.cs:44`). Sem notificações de progresso (DEC-H16); o cliente MCP aplica seu próprio timeout.
- Variáveis de ambiente lidas no modo MCP: `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY`, `AWS_REGION`, `BUILDTOOLS_SENHA_PACOTE`, `BUILDTOOLS_CHAVE_PERM`, `STAGE` (`DeployService.cs:405`), `TEST` (`MarketplaceService.cs:116`).

## Erros, segurança e recuperação

- Erros e bordas: caminho relativo, ambiente inválido, variável ausente, produção sem flag, pasta inexistente → `IsError: true` com mensagem; o processo continua. Exceção inesperada de serialização também vira `IsError`. Cancelamento do cliente: o `CancellationToken` da Tool é repassado onde os serviços aceitam; os serviços síncronos terminam a operação.
- Autorização e dados sensíveis: ADR 0002. As mensagens de credencial do `DeployService` já mascaram (`MascararSegredo`). `LeitorSegredosMcp` nunca coloca valores em mensagens. Teste dedicado confere que o valor de `BUILDTOOLS_SENHA_PACOTE`/`BUILDTOOLS_CHAVE_PERM` não aparece no `CallToolResult`.
- Concorrência e idempotência: Tools de ação exclusivas (semáforo); Tools de leitura sem semáforo, isoladas por `AsyncLocal`. `IS3Service` transient evita estado compartilhado entre `planejar_deploy` e `deploy`. Nenhuma Tool de ação é idempotente além do que a CLI já é.
- Rollback ou reversão: remover o Comando `mcp` e o pacote; as extrações (DEC-11, DEC-12, DEC-14) preservam comportamento da CLI e não precisam ser revertidas.

## Sequenciamento

| Etapa | Depende de | Resultado verificável |
| --- | --- | --- |
| 1. Infraestrutura MCP (CMP-01..CMP-06, CMP-11, CMP-12) + smoke de publicação | — | `mcp` inicia; testes de `ConsoleRoteado`, `CapturaConsole`, `ExecutorTool`, `ValidadorEntradaMcp`, `GuardaProducao`, `LeitorSegredosMcp`, `McpCommand`; exe publicado com trimming responde `tools/list` e chama uma Tool provisória de leitura com `string[]` e `record` (removida ou substituída na task 5) |
| 2. Tools de geração (`empacotar`, `empacotar_scripts`, `gerar_perm`, `gerar_eventos`) | 1 | Testes por Tool |
| 3. Assinatura (CMP-08, `assinar`, `validar_assinatura`) | 1 | Testes por Tool + testes do Comando sem alteração de comportamento |
| 4. Deploy (CMP-09, `deploy`, `notificar_market`, `planejar_deploy`) | 1 | Testes por Tool + `DeployServiceTestes` verdes |
| 5. Leitura (CMP-10, `ler_manifesto`, `validar_scripts`) | 1 | Testes por Tool e por serviço |
| 6. Integração, publicação e documentação (CMP-13) | 2, 3, 4, 5 | Teste de integração stdio, `dotnet publish` sem avisos novos, `HELP_CLI.md` |

## Abordagem de testes

- Perfil: `BuildTools` (`net10.0`, `OutputType Exe`, `win-x64`, CLI de console, sem UI: Spectre.Console + System.CommandLine) e `BuildTools.Testes` (`net10.0`, xUnit v3 4.0.2, Microsoft.Testing.Platform por `global.json`, `TestingPlatformDotnetTestSupport`). SDK .NET 10. Execução pela skill `dotnet-efficient-validation`.
- E2E: omitido por política desktop .NET (aplicação de console local; o teste de integração stdio é de processo, não de UI).
- Pré-requisitos e exclusões: nenhum serviço externo; testes de deploy usam substitutos de `IS3Service`/`IMarketplaceService`. Variáveis de ambiente lidas via `IVariaveisAmbiente` substituído. O teste de integração inicia `BuildTools.exe` da pasta de saída do build e define as variáveis só no processo filho.
- Comandos: `dotnet restore BuildTools.sln`; `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet test BuildTools.Testes/BuildTools.Testes.csproj --configuration Release --no-build --no-restore`; publicação: `dotnet publish BuildTools/BuildTools.csproj --configuration Release -o <scratchpad>`.
- Aceite manual (responsável: pessoa desenvolvedora, opcional para o aceite automático): configurar `.mcp.json` com o exe publicado num Claude Code, pedir `ler_manifesto` de uma pasta real e `planejar_deploy` de uma pasta de saída. Resultado esperado: as Tools aparecem e respondem. Não é validação essencial: TC-17 e TC-18 cobrem RF-01/RF-02 automaticamente.

| ID | Obrigações | Nível | Cenário | Resultado esperado | Comando ou projeto |
| --- | --- | --- | --- | --- | --- |
| TC-01 | RF-02, RF-21 | Unitário | `ConsoleRoteado` com captura ativa em 2 contextos async paralelos | Cada captura só tem as próprias linhas; sem captura, escrita vai ao console padrão | `BuildTools.Testes/Mcp/ConsoleRoteadoTestes.cs` |
| TC-02 | RF-21 | Unitário | `CapturaConsole` com linhas `[INFO]`, `[WARN]`, `[ERROR]`, markup e texto livre | Níveis e textos corretos, sem marcação | `Mcp/CapturaConsoleTestes.cs` |
| TC-03 | RF-20, RF-22, RF-23 | Unitário | `ExecutorTool`: sucesso, predicado falso, exceção; 2 ações simultâneas; leitura durante ação | `StructuredContent`/`IsError` corretos; ações não se sobrepõem; leitura termina antes da ação liberar | `Mcp/ExecutorToolTestes.cs` |
| TC-04 | RF-19 | Unitário | Caminho relativo, absoluto, máscara | Relativo falha citando o parâmetro | `Mcp/ValidadorEntradaMcpTestes.cs` |
| TC-05 | RF-17 | Unitário | `GuardaProducao` com `producao`/`PRODUCAO`/`stage`, flag on/off | Só `producao` sem flag falha | `Mcp/GuardaProducaoTestes.cs` |
| TC-06 | RF-06, RF-11, RNF-02 | Unitário | `LeitorSegredosMcp` com variável presente, vazia, ausente | Ausente/vazia falha citando a variável, sem valor | `Mcp/LeitorSegredosMcpTestes.cs` |
| TC-07 | RF-01, RF-17 | Unitário | `McpCommand` com e sem `--permitir-producao` | `IServidorMcp.ExecutarAsync` recebe a opção correta | `Commands/McpCommandTestes.cs` |
| TC-08 | RF-05, RF-06 | Unitário | `empacotar` com `usarSenha` true/false, variável ausente, caminho relativo | Serviço recebe a senha certa; erros sem chamar o serviço | `Mcp/Tools/EmpacotarToolTestes.cs` |
| TC-09 | RF-07, RF-11, RF-12 | Unitário | `empacotar_scripts`, `gerar_perm` (chave por variável), `gerar_eventos` | DTO e markdown corretos | `Mcp/Tools/*ToolTestes.cs` |
| TC-10 | RF-10, RF-13 | Unitário | `assinar` e `validar_assinatura` com arquivo real temporário | Assinatura muda arquivo; validação não muda hash | `Mcp/Tools/AssinarToolTestes.cs`, `ValidarAssinaturaToolTestes.cs`, `Services/AssinaturaArquivoServiceTestes.cs` |
| TC-11 | RF-08, RF-09, RF-17, RF-21 | Unitário | `deploy`/`notificar_market` com `producao` sem flag; deploy com `[WARN]` de `.cmpkg` ausente | Erro sem chamar serviço; `[WARN]` nas mensagens | `Mcp/Tools/DeployToolTestes.cs`, `NotificarMarketToolTestes.cs` |
| TC-12 | RF-14 | Unitário | `planejar_deploy` com `.cmpkg` de nome diferente, sem credenciais, com S3 existente | Renomeação só planejada (arquivo intacto); `NaoVerificado` sem credenciais; `Existe` com substituto | `Mcp/Tools/PlanejarDeployToolTestes.cs`, `Services/PlanejadorDeployServiceTestes.cs` |
| TC-13 | RF-15 | Unitário | `ler_manifesto` com server+dat, só local, regra sem casamento, `dependencias`, nenhum manifesto | Campos corretos; regra sem arquivo listada vazia; erro sem manifesto | `Services/LeitorManifestoServiceTestes.cs`, `Mcp/Tools/LerManifestoToolTestes.cs` |
| TC-14 | RF-16 | Unitário | `validar_scripts` com zip pronto, bruto válido, bruto sem `config.json`, vazio | Modo e problemas corretos; nenhum arquivo criado | `Services/AnalisadorScriptsServiceTestes.cs`, `Mcp/Tools/ValidarScriptsToolTestes.cs` |
| TC-15 | RF-03, RF-04, RF-18 | Unitário | Reflexão sobre os atributos `[McpServerTool]` das 11 classes | Nomes exatos, anotações da DEC-15, nenhum parâmetro de segredo | `Mcp/Tools/CatalogoToolsTestes.cs` |
| TC-16 | RNF-03 | Regressão | Suíte atual | Todos os testes existentes passam | `dotnet test` |
| TC-17 | RF-01, RF-02, RF-21 | Integração | `Process` com `dotnet <BuildTools.dll> mcp` (dll da saída do projeto referenciado) e `RedirectStandardOutput`; JSON-RPC escrito à mão no stdin: `initialize`, `notifications/initialized`, `tools/list`, `tools/call` de `ler_manifesto` numa pasta temporária, `tools/call` de `empacotar` numa pasta temporária com manifesto (gera `[INFO]`/`[WARN]` dos serviços) e `tools/call` de `deploy` em `producao` sem flag | 11 Tools; `ler_manifesto` e `empacotar` com `structuredContent`; mensagens `[WARN]` dentro do resultado de `empacotar`; erro de produção com `isError`; toda linha não vazia do stdout bruto faz parse como envelope JSON-RPC 2.0 | `Mcp/ServidorMcpIntegracaoTestes.cs` |
| TC-18 | RNF-01 | Build | `dotnet publish` Release do `BuildTools.csproj`; o mesmo teste do TC-17 apontado ao exe publicado pela variável `BUILDTOOLS_EXE_TESTE` | Sem avisos IL2xxx/IL3xxx em arquivos `BuildTools/Mcp/**`; exe publicado passa no TC-17. Um smoke mínimo (1 Tool de leitura com parâmetro `string[]` e retorno `record`) roda já na task 1 | publish + teste |
| TC-19 | RF-24 | Revisão | `docs/HELP_CLI.md` | Seção `mcp` com flag, variáveis, 11 Tools e 2 exemplos de config | leitura na revisão |

## Perfil de qualidade

| ID | Regra | Classe | Comando de verificação | Justificativa prévia |
| --- | --- | --- | --- | --- |
| QA-01 | `async void`, `.Result`, `.Wait()`, `GetAwaiter().GetResult()` | bloqueante | `rtk rg -n --type cs 'async void\|\.Result\b\|\.Wait\(\)\|GetAwaiter\(\)\.GetResult\(\)' $arquivos` | — |
| QA-02 | `GetRequiredService`/`GetService` fora de raiz de composição | bloqueante | `rtk rg -n --type cs 'GetRequiredService<\|GetService<' $arquivos` | DEC-02: `ServidorMcp.cs` e `Startup.cs` são raízes de composição |
| QA-03 | `catch { }` vazio | bloqueante | `rtk rg -n --type cs 'catch\s*\{\s*\}\|catch \(Exception\w*\)\s*\{\s*\}' $arquivos` | — |
| QA-04 | `#nullable disable` / `#pragma warning disable` | bloqueante | `rtk rg -n --type cs '#nullable disable\|#pragma warning disable' $arquivos` | — |
| QA-05 | Escrita no stdout fora do protocolo no modo MCP (`Console.Write`, `Console.Out`, `AnsiConsole.` estático) | bloqueante | `rtk rg -n --type cs 'Console\.Write\|Console\.Out\b\|AnsiConsole\.(Markup\|Write\|Console)' BuildTools/Mcp BuildTools/Services` | `ServidorMcp` usa `Console.Error`/`Console.SetOut(Console.Error)` (DEC-03); `Startup.cs:24` usa `AnsiConsole.Console` (baseline) |
| QA-06 | Reflexão sem trim-safety (`WithToolsFromAssembly`, `JsonSerializer` sem contexto, `Activator.CreateInstance`) | bloqueante | `rtk rg -n --type cs 'WithToolsFromAssembly\|JsonSerializer\.(Serialize\|Deserialize)\([^,]*\)\|Activator\.CreateInstance' $arquivos` | — |
| QA-07 | `throw new Exception(` e `DateTime.Now/UtcNow` em lógica nova | ressalva | `rtk rg -n --type cs 'throw new Exception\(\|DateTime\.(Now\|UtcNow)' $arquivos` | — |
| QA-08 | 4+ parâmetros em métodos novos não-Tool; arquivo acima de 500 linhas | ressalva | `rtk rg -n --type cs '\w+\((?:[^),]+,){3,}[^)]*\)' $arquivos` | Métodos de Tool espelham parâmetros do PRD (DEC-16) |

- Escopo da verificação: arquivos do diff de cada task.
- Gatilho de escalonamento: 8+ ressalvas, arquivo acima de 500 linhas, ou duplicação em 3+ pontos.

### Baseline do terreno

| Arquivo | Linhas | Membros públicos | Deps no construtor | Casos | Hits pré-existentes | Destino |
| --- | --- | --- | --- | --- | --- | --- |
| `BuildTools/Services/DeployService.cs` | 415 | 1 (+2 internal) | 4 | 0 | `QA-07: DeployService.cs:62`, `QA-07: DeployService.cs:92` | absorvido em DEC-11 (extração local) |
| `BuildTools/Startup.cs` | 135 | 2 | — | 0 | `QA-02: Startup.cs:117-123` (raiz de composição), `QA-05: Startup.cs:24` | registrado |
| `BuildTools/Commands/AssinaturaArquivoCommand.cs` | 240 | 2 | 5 | 0 | nenhum | absorvido em DEC-12 |
| `BuildTools/Commands/DeployCommand.cs` | 259 | 2 | 6 | 0 | nenhum | registrado (só `BUCKET_PADRAO` vira `internal`) |
| `BuildTools/Services/EmpacotadorScriptsService.cs` | ~260 | 1 | 3 | 0 | nenhum | registrado (só visibilidade da regex) |
| `BuildTools/Services/S3Service.cs` | 324 | 3 | 1 | 0 | nenhum | registrado (só registro DI muda) |

- Refatoração preparatória: não recomendada. Nenhum arquivo alvo cruza limiar estrutural (500 linhas, 10 membros públicos, 6+ dependências com contato novo, 10 casos); as extrações DEC-11, DEC-12 e DEC-14 são absorvidas nas tasks.

## Observabilidade e rollout

- Sinais: mensagens capturadas por chamada no resultado; diagnóstico do servidor no stderr (o cliente MCP costuma gravar em log).
- Migração e compatibilidade: nenhuma persistência nova; CLI inalterada.
- Rollout e rollback: o comando `mcp` é opt-in; sai no mesmo instalador. Rollback = nova versão sem o comando.

## Riscos e pendências

- Risco: nomes da API do SDK 2.3.0 divergirem do pesquisado (média/baixo). Mitigação: task 1 confere no pacote restaurado e ajusta; DEC-01 permite.
- Risco: avisos de trimming do SDK ou do `Microsoft.Extensions.AI.Abstractions` transitivo (baixa/médio). Mitigação: TC-18 separa avisos de `BuildTools/Mcp/**` (bloqueante) de avisos de pacotes (registrados no handoff).
- Risco: `ConsoleRoteado` não cobrir um membro de `IAnsiConsole` usado por `Status()`/`Progress()` (baixa/baixo): os serviços atuais não usam esses recursos.
- Risco: `IS3Service` transient muda o descarte do cliente S3 (baixa/baixo): `S3Service` é `IDisposable` e o provedor raiz o descarta no fim do processo.
- Premissa (AUTO-04): `notificar_market` lê um único `manifesto.dat` da pasta, como a CLI (`NotificarMarketCommand` → `LerManifestoDeployAsync`). O "cada Pacote" do RF-09 vale para esse único Pacote; o DTO é singular.
- Nota para as tasks: `CapturaConsole` define `Profile.Width` grande e `Interactive = No`; sem isso, o Spectre quebra linhas em 80 colunas e um `[WARN]` longo vira 2 mensagens.
- Pendente: nenhum.

## Arquivos relevantes

- Modificar: `BuildTools/BuildTools.csproj`, `BuildTools/Startup.cs`, `BuildTools/Commands/AssinaturaArquivoCommand.cs`, `BuildTools/Commands/DeployCommand.cs`, `BuildTools/Services/DeployService.cs`, `BuildTools/Services/EmpacotadorScriptsService.cs`, `BuildTools.Testes/StartupTestes.cs`, `docs/HELP_CLI.md`, `README.md`.
- Criar: `BuildTools/Commands/McpCommand.cs`, `BuildTools/Mcp/**`, `BuildTools/Services/{IVariaveisAmbiente,VariaveisAmbiente,IAssinaturaArquivoService,AssinaturaArquivoService,LocalizadorPacotesDeploy,IPlanejadorDeployService,PlanejadorDeployService,ILeitorManifestoService,LeitorManifestoService,IAnalisadorScriptsService,AnalisadorScriptsService}.cs`, `BuildTools.Testes/Mcp/**`, `BuildTools.Testes/Commands/McpCommandTestes.cs`, `BuildTools.Testes/Services/{AssinaturaArquivoService,PlanejadorDeployService,LeitorManifestoService,AnalisadorScriptsService}Testes.cs`.

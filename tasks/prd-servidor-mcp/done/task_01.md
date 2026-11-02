# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-servidor-mcp/prd.md`
2. `tasks/prd-servidor-mcp/techspec.md`
3. Este arquivo

Use as versões atuais de PRD e TechSpec já carregadas; recupere somente fontes ausentes ou alteradas. Esta ordem não garante cache hit do host.

---

# T01 — Infraestrutura do servidor MCP

## Resultado

`BuildTools.exe mcp [--permitir-producao]` inicia um servidor MCP stdio. O stdout só tem protocolo. A infraestrutura comum (console roteado, captura, executor, envelope, validação de caminho, Liberação de produção, segredos) existe e tem testes. Uma Tool provisória de leitura (`eco_diagnostico`, parâmetro `string[]`, retorno `record`) prova a serialização gerada no exe publicado com trimming.

## Dependências e limites

- Depende de: —
- Desbloqueia: T02, T03, T04, T05
- Dentro do escopo: CMP-01..CMP-06, CMP-11 (registros base e `ConfigureMcp`), CMP-12; smoke de publicação.
- Fora do escopo: as 11 Tools do PRD; documentação (T06).

## Rastreabilidade

| Origem | Seção | Obrigação coberta |
| --- | --- | --- |
| RF-01, RF-02 | `prd.md#servidor` | Comando `mcp`, stdout limpo |
| RF-17, RF-19, RF-20, RF-21, RF-22, RF-23 | `prd.md#regras-transversais` | Infraestrutura transversal |
| RNF-01, RNF-02 | `prd.md#requisitos-não-funcionais` | Trimming, segredos |
| DEC-01..DEC-10 | `techspec.md#decisões-técnicas` | Desenho da infraestrutura |
| TC-01..TC-07, TC-18 (smoke) | `techspec.md#abordagem-de-testes` | Testes |

## Contexto a recuperar sob demanda

- Skills aplicáveis: `dotnet-efficient-validation`, `csharp-tests`.
- Código existente: `BuildTools/Startup.cs`, `BuildTools/Program.cs`, `BuildTools/Commands/EmpacotarCommand.cs` (padrão de Comando), `BuildTools/Serialization/BuildToolsJsonContext.cs` (padrão de contexto), `BuildTools.Testes/StartupTestes.cs`.
- SDK: pacote `ModelContextProtocol` 2.3.0 restaurado em `~/.nuget/packages/modelcontextprotocol*` (XML docs) e repositório `modelcontextprotocol/csharp-sdk` tag v2.3.0 (`McpServerBuilderExtensions`, `McpServerToolAttribute`, `CallToolResult`, `McpJsonUtilities`).

## Trabalho

- [x] T01.1 Adicionar `ModelContextProtocol` 2.3.0 e `Microsoft.Extensions.Logging.Console` ao `BuildTools.csproj`; adicionar `JsonSerializerIsReflectionEnabledByDefault=false` e rodar a suíte atual (se quebrar, aplicar a regra da DEC-01).
- [x] T01.2 Conferir no pacote a API real (registro sem Host, `WithTools<T>(JsonSerializerOptions)`, `McpServerTool` com `ReadOnly/Destructive/Idempotent/OpenWorld/UseStructuredContent/OutputSchemaType`, `CallToolResult`, criação da classe da Tool por requisição) e registrar divergências no handoff.
- [x] T01.3 `ConsoleRoteado`, `CapturaConsole` (largura grande, `Interactive = No`, sem ANSI), `MensagemTool` + testes TC-01, TC-02.
- [x] T01.4 `RespostaTool<T>`, `McpJsonContext`, `RenderizadorMarkdown`, `FormatadorMarkdownMcp`, `ExecutorTool` + testes TC-03.
- [x] T01.5 `ValidadorEntradaMcp`, `GuardaProducao`, `OpcoesServidorMcp`, `IVariaveisAmbiente`/`VariaveisAmbiente`, `LeitorSegredosMcp` + testes TC-04, TC-05, TC-06.
- [x] T01.6 `IServidorMcp`/`ServidorMcp` (composição, `Replace` do `IAnsiConsole`, `Console.SetOut(Console.Error)`, logging no stderr), `Startup.ConfigureMcp`, `McpCommand` registrado em `ConfigureServices`/`ConfigureCommands` + teste TC-07 e ajuste do `StartupTestes`.
- [x] T01.7 Tool provisória `eco_diagnostico` (leitura); publicar Release no scratchpad e chamar `initialize`, `tools/list` e `tools/call` no exe publicado por um script; registrar avisos de trimming no handoff.

## Critérios de aceite

- `BuildTools.exe mcp` responde `initialize` e `tools/list`; o stdout só tem linhas JSON-RPC.
- Captura isolada por chamada; ações serializadas; leitura não espera ação.
- Caminho relativo, produção sem flag e variável de segredo ausente viram `isError` com mensagem que cita a causa, sem valor de segredo.
- O exe publicado (trimmed, single file) chama `eco_diagnostico` e devolve `structuredContent` correto.
- A suíte atual passa.

## Verificação

- Unitário: TC-01..TC-07.
- Integração: smoke do exe publicado (script no scratchpad); o teste de processo completo fica na T06.
- E2E: omitido por política desktop .NET.
- Manual: nenhum.
- Comandos: `dotnet restore BuildTools.sln`; `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet test BuildTools.Testes/BuildTools.Testes.csproj --configuration Release --no-build --no-restore` (via skill `dotnet-efficient-validation`); `dotnet publish BuildTools/BuildTools.csproj --configuration Release -o <scratchpad>/publish`
- Dependência de ambiente: nenhuma.
- Evidência esperada: contagem de testes aprovados; saída do smoke com `tools/list` e resposta do `eco_diagnostico`; lista de avisos IL do publish.

## Arquivos afetados

- Modificar: `BuildTools/BuildTools.csproj`, `BuildTools/Startup.cs`, `BuildTools.Testes/StartupTestes.cs`
- Criar: `BuildTools/Commands/McpCommand.cs`, `BuildTools/Mcp/{IServidorMcp,ServidorMcp,OpcoesServidorMcp,ConsoleRoteado,CapturaConsole,MensagemTool,RespostaTool,ExecutorTool,RenderizadorMarkdown,FormatadorMarkdownMcp,ValidadorEntradaMcp,GuardaProducao,LeitorSegredosMcp,McpJsonContext}.cs`, `BuildTools/Mcp/Tools/EcoDiagnosticoTool.cs`, `BuildTools/Services/{IVariaveisAmbiente,VariaveisAmbiente}.cs`, `BuildTools.Testes/Mcp/*Testes.cs`, `BuildTools.Testes/Commands/McpCommandTestes.cs`

## Observabilidade e recuperação

- Sinal operacional: diagnóstico do SDK no stderr (nível Warning).
- Recuperação: remover o registro do Comando `mcp`.

## Handoff

> Atualizado por `sdd-executar-task` durante a implementação.

- Resultado produzido: `BuildTools.exe mcp [--permitir-producao|-pp]` inicia o servidor MCP stdio (SDK `ModelContextProtocol` 2.3.0, sem Host). Infraestrutura: `ConsoleRoteado` (AsyncLocal), `CapturaConsole` (largura 4096, sem ANSI, não interativo, parse de níveis), `ExecutorTool` (semáforo de ação, `CallToolResult` com `StructuredContent` + markdown + avisos, erro com mensagens capturadas), `RespostaTool<T>`/`FormatoResposta<T>`, `McpJsonContext` (camelCase, enums string, `CriarOpcoesServidor` com o contexto antes do resolvedor do SDK), `ValidadorEntradaMcp`, `GuardaProducao`, `OpcoesServidorMcp`, `LeitorSegredosMcp`, `IVariaveisAmbiente`. Tool provisória `eco_diagnostico`.
- Divergências da TechSpec: (1) `RenderizadorMarkdown` não virou arquivo próprio; a função é `FormatadorMarkdownMcp.RenderizarResumo` (mesmo papel, um componente a menos). (2) `ExecutarLeituraAsync` não recebe `CancellationToken` (sem semáforo, nada a cancelar). (3) API do SDK conferida no pacote: `WithTools<T>(JsonSerializerOptions)` cria a instância da Tool a cada chamada; `CallToolResult.StructuredContent` é `JsonElement?`; `McpServerToolAttribute` tem `ReadOnly/Destructive/Idempotent/OpenWorld/UseStructuredContent/OutputSchemaType`; `McpServer.RunAsync(CancellationToken)`. `IAnsiConsole` do Spectre 0.57 exige também `WriteAnsi(Action<AnsiWriter>)`.
- Arquivos alterados: `BuildTools/BuildTools.csproj` (pacotes + `JsonSerializerIsReflectionEnabledByDefault=false`), `BuildTools/Startup.cs` (registros + `ConfigureMcp`), `BuildTools.Testes/StartupTestes.cs`; criados `BuildTools/Commands/McpCommand.cs`, `BuildTools/Mcp/{CapturaConsole,ConsoleRoteado,ExecutorTool,FormatadorMarkdownMcp,GuardaProducao,IServidorMcp,LeitorSegredosMcp,McpJsonContext,MensagemTool,OpcoesServidorMcp,RespostaTool,ServidorMcp,ValidadorEntradaMcp}.cs`, `BuildTools/Mcp/Tools/EcoDiagnosticoTool.cs`, `BuildTools/Services/{IVariaveisAmbiente,VariaveisAmbiente}.cs`, `BuildTools.Testes/Mcp/{ConsoleRoteado,CapturaConsole,ExecutorTool,ValidadoresMcp}Testes.cs`, `BuildTools.Testes/Commands/McpCommandTestes.cs`.
- Verificações: `dotnet restore BuildTools.sln` OK; `dotnet build BuildTools.sln -c Release --no-restore` 0 erros, 0 avisos; runner nativo xUnit `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll` → 362 testes, 0 falhas (linha de base 331; `dotnet test` MTP descobre 0 testes, preexistente, ver `workflow.md#eventos`). Smoke stdio com `dotnet BuildTools.dll mcp` e com o exe publicado (`dotnet publish -c Release`, trimmed + single file, 0 avisos IL): `initialize`, `tools/list` (schema de entrada, `outputSchema` e anotações corretas) e `tools/call eco_diagnostico` com `structuredContent`; stdout só com JSON-RPC; stderr vazio. Script: scratchpad `smoke_mcp.py`.
- Perfil de qualidade: QA-01, QA-03, QA-04, QA-06, QA-07, QA-08 sem hits. QA-02: `Startup.cs:133` (raiz de composição, DEC-02) e `ServidorMcp.cs:30` (DEC-02). QA-05: `S3Service.cs:305` `Console.WriteLine` preexistente (fora do baseline): no modo MCP vai ao stderr por `Console.SetOut`, mas a mensagem não entra no resultado da Tool; tratar na T04 trocando por `_console`. Hits de ressalva: 0.
- Estado validado: código do worktree após T01, Release, net10.0 win-x64, SDK 10.0.401.
- Pendências: nenhuma da T01. Para a T04: `S3Service.cs:305`.

### Candidatas a ADR

Nenhuma — implementação direta da TechSpec e do ADR 0001.

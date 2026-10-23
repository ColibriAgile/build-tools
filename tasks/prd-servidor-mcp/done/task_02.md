# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-servidor-mcp/prd.md`
2. `tasks/prd-servidor-mcp/techspec.md`
3. Este arquivo

Use as versões atuais de PRD e TechSpec já carregadas; recupere somente fontes ausentes ou alteradas. Esta ordem não garante cache hit do host.

---

# T02 — Tools de geração

## Resultado

Um agente chama `empacotar`, `empacotar_scripts`, `gerar_perm` e `gerar_eventos` e recebe o mesmo resultado da CLI, em JSON estruturado + markdown + mensagens capturadas.

## Dependências e limites

- Depende de: T01
- Desbloqueia: T06
- Dentro do escopo: 4 classes de Tool, DTOs, registro no `McpJsonContext` e em `ConfigureMcp`, testes.
- Fora do escopo: mudança nos serviços de empacotamento ou na CLI.

## Rastreabilidade

| Origem | Seção | Obrigação coberta |
| --- | --- | --- |
| RF-05, RF-06, RF-07, RF-11, RF-12 | `prd.md#tools-de-ação` | Tools de geração |
| RF-03, RF-04, RF-18, RF-19, RF-20 | `prd.md` | Anotações, nomes, sem segredo, caminhos, resultado |
| DEC-06, DEC-07, DEC-10, DEC-15, DEC-16 | `techspec.md#decisões-técnicas` | Contrato |
| TC-08, TC-09 | `techspec.md#abordagem-de-testes` | Testes |

## Contexto a recuperar sob demanda

- Skills aplicáveis: `dotnet-efficient-validation`, `csharp-tests`.
- Código existente: `BuildTools/Commands/{EmpacotarCommand,EmpacotarScriptsCommand,GerarPermCommand,GerarEventosCommand}.cs` (paridade), `BuildTools/Resumos/Resumo{Cmpkg,Scripts,GerarPerm,GerarEventos}Markdown.cs`, interfaces dos serviços.
- Contrato: `techspec.md#contratos-e-dados`.

## Trabalho

- [x] T02.1 `EmpacotarTool` (`usarSenha` → `LeitorSegredosMcp.ObterSenhaPacote`) + DTO + testes TC-08.
- [x] T02.2 `EmpacotarScriptsTool` (`silencioso: false` para capturar mensagens) + DTO (tupla → `{antigo, novo}`) + testes.
- [x] T02.3 `GerarPermTool` (chave por `ObterChavePerm`, `destino` obrigatório) + DTO + testes, incluindo valor da chave ausente do resultado.
- [x] T02.4 `GerarEventosTool` (`pastasOrigem` lista, cada item absoluto) + DTO + testes.
- [x] T02.5 Registrar as 4 Tools em `ConfigureMcp` e os tipos no `McpJsonContext`.

## Critérios de aceite

- O resultado é igual ao da CLI para a mesma entrada (mesmo serviço, mesmos argumentos).
- `usarSenha: true` sem variável falha sem chamar o serviço; com variável, o serviço recebe a senha; o valor não aparece no resultado.
- Caminho relativo em qualquer parâmetro de caminho falha e cita o parâmetro.

## Verificação

- Unitário: TC-08, TC-09.
- Integração: coberta na T06 (`empacotar` real no TC-17).
- E2E: omitido por política desktop .NET.
- Manual: nenhum.
- Comandos: `dotnet restore BuildTools.sln`; `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet test BuildTools.Testes/BuildTools.Testes.csproj --configuration Release --no-build --no-restore` (via skill `dotnet-efficient-validation`)
- Dependência de ambiente: nenhuma.
- Evidência esperada: testes novos aprovados; suíte total verde.

## Arquivos afetados

- Modificar: `BuildTools/Startup.cs`, `BuildTools/Mcp/McpJsonContext.cs`
- Criar: `BuildTools/Mcp/Tools/{EmpacotarTool,EmpacotarScriptsTool,GerarPermTool,GerarEventosTool}.cs`, `BuildTools/Mcp/Resultados/{EmpacotarResultadoMcp,EmpacotarScriptsResultadoMcp,GerarPermResultadoMcp,GerarEventosResultadoMcp}.cs`, `BuildTools.Testes/Mcp/Tools/*ToolTestes.cs`

## Observabilidade e recuperação

- Sinal operacional: mensagens capturadas no resultado.
- Recuperação: remover os registros `WithTools<T>`.

## Handoff

> Atualizado por `sdd-executar-task` durante a implementação.

- Resultado produzido: Tools `empacotar` (com `usarSenha` → `BUILDTOOLS_SENHA_PACOTE`), `empacotar_scripts` (`silencioso: false` para capturar mensagens), `gerar_perm` (chave por `BUILDTOOLS_CHAVE_PERM`, `destino` obrigatório) e `gerar_eventos` (`pastasOrigem` lista, cada item absoluto). DTOs em `BuildTools/Mcp/Resultados`; markdown pelos `Resumo*Markdown` existentes.
- Ajuste de infraestrutura (dentro da DEC-05/DEC-07): `FormatoResposta` passou a `FormatoResposta<TDominio, T>` com `Mapear`, para que o markdown use o modelo de domínio (os resumos da CLI exigem o modelo de domínio) e o estruturado use o DTO. `EcoDiagnosticoTool` e `ExecutorToolTestes` ajustados.
- Decisão local: serviços síncronos rodam em `Task.Run` dentro do trabalho da Tool, para não bloquear o laço de leitura do transporte durante empacotamentos longos (Tools de leitura continuam a responder, RF-23); o `AsyncLocal` do `ConsoleRoteado` flui para o `Task.Run`.
- Arquivos alterados: `BuildTools/Mcp/{ExecutorTool,RespostaTool,McpJsonContext}.cs`, `BuildTools/Mcp/Tools/EcoDiagnosticoTool.cs`, `BuildTools/Startup.cs`, `BuildTools.Testes/Mcp/ExecutorToolTestes.cs`; criados `BuildTools/Mcp/Tools/{EmpacotarTool,EmpacotarScriptsTool,GerarPermTool,GerarEventosTool}.cs`, `BuildTools/Mcp/Resultados/{EmpacotarResultadoMcp,EmpacotarScriptsResultadoMcp,GerarPermResultadoMcp,GerarEventosResultadoMcp}.cs`, `BuildTools.Testes/Mcp/Tools/{ContextoTool,EmpacotarToolTestes,EmpacotarScriptsToolTestes,GerarPermToolTestes,GerarEventosToolTestes}.cs`. Os testes de infraestrutura da T01 foram separados por classe (`ValidadorEntradaMcpTestes`, `GuardaProducaoTestes`, `LeitorSegredosMcpTestes`) conforme o `AGENTS.md`.
- Verificações: build Release da solução 0 erros, 0 avisos; runner nativo xUnit → 375 testes, 0 falhas.
- Perfil de qualidade: QA-01..QA-07 sem hits nos arquivos da task. QA-08: só métodos de Tool (DEC-16). Hits de ressalva: 0.
- Estado validado: worktree após T02, Release, net10.0 win-x64.
- Pendências: nenhuma. Integração por processo (`empacotar` real) fica na T06.

### Candidatas a ADR

Nenhuma — implementação direta da TechSpec ou decisão local.

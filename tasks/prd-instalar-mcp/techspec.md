# TechSpec — Instalação do servidor MCP no Claude Code e no Codex

## Fontes e rastreabilidade

- PRD: `tasks/prd-instalar-mcp/prd.md` (RF-01..RF-11, RNF-01..RNF-04)
- Decisões: `workflow.md` (DEC-H01..DEC-H05, DEC-A01..DEC-A03); `docs/adr/0002-modelo-de-seguranca-do-servidor-mcp.md`.
- Instruções e skills: `AGENTS.md`, `dotnet-efficient-validation`, `csharp-tests`.
- Evidência no código:
  - Padrão de Comando com opções globais: `BuildTools/Commands/EmpacotarCommand.cs`; registro em `BuildTools/Startup.cs` (`ConfigureServices`, `ConfigureCommands`).
  - `IVariaveisAmbiente`: `BuildTools/Services/IVariaveisAmbiente.cs`.
  - Comando do servidor: `BuildTools/Commands/McpCommand.cs` (`mcp`, `--permitir-producao`).
  - Instalador: `_build/build-tools.iss` (exe em `{app}\bin\tools`, roda elevado: grava em HKLM; `CurUninstallStepChanged` apaga o exe em `usUninstall`).
- CLIs (conferidas nesta máquina): `claude mcp add [-s user] <nome> -- <comando> [args]`, `claude mcp remove <nome> [-s user]`; `codex mcp add <nome> -- <comando> [args]`, `codex mcp remove <nome>`. `claude.exe` em `~\.local\bin`, `codex.exe` em `%LOCALAPPDATA%\Programs\OpenAI\Codex\bin`; instalação npm gera `claude.cmd`.

## Resumo da solução

Dois Comandos novos, `mcp-instalar` e `mcp-remover`, delegam a um `InstaladorMcpService`. O serviço monta a linha do servidor a partir do processo atual (`ComandoServidorMcp`), localiza cada cliente no PATH (`LocalizadorExecutavel`) e executa as CLIs oficiais por um `ExecutorProcessos` injetável: `remove` seguido de `add` na instalação, `remove` na remoção. Nada é gravado diretamente nos arquivos de configuração dos clientes, e nenhum `--env` é passado.

O instalador Inno executa `mcp-instalar` como o usuário original depois da instalação e `mcp-remover` na desinstalação; falhas desses comandos não interrompem o instalador.

## Decisões técnicas

| ID | Obrigações | Decisão | Razão e evidência | Alternativas |
| --- | --- | --- | --- | --- |
| DEC-01 | RF-01, RF-05, RF-08, RF-09 | Chamar as CLIs oficiais (`claude mcp`, `codex mcp`), nunca editar `~/.claude.json`/`~/.codex/config.toml`. Instalação = `remove` (falha ignorada) + `add`. | O formato dos arquivos pertence a cada cliente; as CLIs validam. `remove` antes de `add` torna a reinstalação idempotente e atualiza o caminho. | Editar JSON/TOML: acopla a formatos internos. `get` antes de `add`: 1 chamada a mais sem ganho. |
| DEC-02 | RF-02, RF-04 | `ComandoServidorMcp.Montar(caminhoProcesso, caminhoAssembly, permitirProducao)` (estático, puro): se o nome do processo é `dotnet`, comando = `caminhoProcesso`, argumentos = `[caminhoAssembly, "mcp"]`; senão comando = `caminhoProcesso`, argumentos = `["mcp"]`; `--permitir-producao` ao fim quando pedido. `IProcessoAtual` (novo; `ProcessoAtual` usa `Environment.ProcessPath` e `AppContext.BaseDirectory` + `BuildTools.dll`) fornece os caminhos. | No exe single file, `Assembly.Location` é vazio; `AppContext.BaseDirectory` funciona nos 2 modos. | `Assembly.Location`: vazio no single file. |
| DEC-03 | RF-06, RNF-02 | `LocalizadorExecutavel.Localizar(nome)`: percorre as pastas de `PATH` e as extensões de `PATHEXT` (padrão `.COM;.EXE;.BAT;.CMD`), via `IVariaveisAmbiente` e `IFileSystem`; devolve o primeiro arquivo existente ou `null`. | `Process.Start("claude")` sem shell não resolve `.cmd`; o caminho resolvido permite tratar `.cmd`. | `where.exe`: processo extra e saída a interpretar. |
| DEC-04 | RNF-02 | `ExecutorProcessos.Executar(arquivo, argumentos)`: `.exe`/`.com` com `ProcessStartInfo.ArgumentList`; `.cmd`/`.bat` com `%ComSpec%` e `Arguments = /d /s /c ""<arquivo>" <args citados>"`; argumento com espaço ou aspas é citado. Sem shell, sem janela, saídas redirecionadas, tempo limite de 60 s (processo morto e falha com mensagem). Devolve `ResultadoProcesso(CodigoSaida, Saida, Erro)`. | Caminho do exe tem espaço (`C:\Sistema Colibri\...`); `cmd /s /c` com aspas externas é a forma estável para `.cmd`. | `UseShellExecute`: sem captura de saída. |
| DEC-05 | RF-03, RF-06, RF-07, RF-08 | `InstaladorMcpService` (`IInstaladorMcpService`): `Instalar(ClienteMcp, bool permitirProducao)` e `Remover(ClienteMcp)` devolvem `IReadOnlyList<ResultadoClienteMcp>` com `Cliente`, `Situacao` (`Registrado`, `Removido`, `NaoRegistrado`, `ClienteAusente`, `Falha`) e `Detalhe`. Escreve `[INFO]/[WARN]/[ERROR]/[SUCCESS]` no `IAnsiConsole`. Nome do servidor: `buildtools`. `ClienteMcp`: `Todos`, `Claude`, `Codex`. | Comandos delegam a serviços (`AGENTS.md`). | — |
| DEC-06 | RF-01..RF-08 | `McpInstalarCommand` (`mcp-instalar`, `--cliente/-c` com valores `todos|claude|codex`, padrão `todos`; `--permitir-producao/-pp`) e `McpRemoverCommand` (`mcp-remover`, `--cliente/-c`). Opções globais `--silencioso` e `--sem-cor` como nos outros Comandos. Código de saída 1 quando algum cliente tem `Falha`; senão 0. | Padrão dos Comandos existentes. | — |
| DEC-07 | RF-10 | `_build/build-tools.iss`: seção `[Run]` com `Filename: "{app}\bin\tools\BuildTools.exe"; Parameters: "mcp-instalar --sem-cor"; Flags: runasoriginaluser runhidden waituntilterminated`; seção `[UninstallRun]` com `Parameters: "mcp-remover --sem-cor"; Flags: runhidden waituntilterminated; RunOnceId: "RemoverMcpBuildTools"`. | `runasoriginaluser` grava no perfil de quem instala, não no do administrador. `[UninstallRun]` roda antes da remoção de arquivos. O Inno não interrompe a instalação por código de saída de `[Run]`. | Pascal Script com `ExecAsOriginalUser`: mais código para o mesmo efeito. |

## Componentes e fluxo

| ID | Componente | Novo ou modificado | Responsabilidade | Dependências |
| --- | --- | --- | --- | --- |
| CMP-01 | `BuildTools/Commands/McpInstalarCommand.cs`, `McpRemoverCommand.cs` | Novo | Parsing e saída | DEC-06 |
| CMP-02 | `BuildTools/Services/IInstaladorMcpService.cs`, `InstaladorMcpService.cs`, `BuildTools/Models/InstalacaoMcp.cs` (`ClienteMcp`, `SituacaoClienteMcp`, `ResultadoClienteMcp`) | Novo | Orquestração por cliente | DEC-01, DEC-05 |
| CMP-03 | `BuildTools/Services/ComandoServidorMcp.cs`, `IProcessoAtual.cs`, `ProcessoAtual.cs` | Novo | Linha do servidor | DEC-02 |
| CMP-04 | `BuildTools/Services/ILocalizadorExecutavel.cs`, `LocalizadorExecutavel.cs` | Novo | PATH × PATHEXT | DEC-03 |
| CMP-05 | `BuildTools/Services/IExecutorProcessos.cs`, `ExecutorProcessos.cs`, `ResultadoProcesso` | Novo | Execução de processos | DEC-04 |
| CMP-06 | `BuildTools/Startup.cs` | Modificado | Registros e Comandos | DEC-06 |
| CMP-07 | `_build/build-tools.iss` | Modificado | Registro na instalação | DEC-07 |
| CMP-08 | `docs/HELP_CLI.md` | Modificado | Documentação | RF-11 |

Fluxo de `mcp-instalar`: Comando → `InstaladorMcpService.Instalar` → `ComandoServidorMcp.Montar` → para cada cliente: `LocalizadorExecutavel.Localizar("claude"|"codex")` → ausente: `ClienteAusente` + `[WARN]` → presente: `remove` (resultado ignorado) e `add` → código 0: `Registrado` + `[SUCCESS]`; senão `Falha` + `[ERROR]` com a saída de erro.

## Contratos e dados

- `mcp-instalar [--cliente todos|claude|codex] [--permitir-producao] [opções globais]`; `mcp-remover [--cliente todos|claude|codex] [opções globais]`.
- Argumentos exatos: Claude add `mcp add buildtools -s user -- <comando> <args...>`; Claude remove `mcp remove buildtools -s user`; Codex add `mcp add buildtools -- <comando> <args...>`; Codex remove `mcp remove buildtools`.

## Erros, segurança e recuperação

- Erros e bordas: cliente ausente → aviso; `add` falha → erro com stderr, segue para o próximo cliente; tempo limite → `Falha` com "tempo limite"; `remove` ausente na remoção → `NaoRegistrado` (`[INFO]`).
- Segurança: nenhum `-e/--env`; `--permitir-producao` só por opção explícita (ADR 0002). Argumentos montados pelo próprio programa; nenhum texto do usuário vai à linha do `cmd` além do caminho do exe.
- Limitação: `[UninstallRun]` roda elevado e, com outra conta administradora, remove do perfil dessa conta. Registrado; a pessoa pode rodar `mcp-remover` à mão.
- Reversão: `mcp-remover`; remover as seções do `.iss`.

## Sequenciamento

| Etapa | Depende de | Resultado verificável |
| --- | --- | --- |
| 1. Serviços (CMP-02..CMP-05) | — | Testes TC-01..TC-05 |
| 2. Comandos, registros e documentação (CMP-01, CMP-06, CMP-08) | 1 | TC-06, TC-07, suíte e publish |
| 3. Instalador (CMP-07) | 2 | TC-08 |

## Abordagem de testes

- Perfil: igual à feature `servidor-mcp` (`net10.0`, xUnit v3; runner nativo `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll` ou `dotnet test BuildTools.Testes/BuildTools.Testes.csproj`).
- E2E: omitido por política desktop .NET.
- Aceite manual (opcional, não essencial; responsável: pessoa desenvolvedora): rodar o instalador, depois `claude mcp get buildtools` e `codex mcp get buildtools`. Os testes automáticos não chamam as CLIs reais nem alteram a configuração do usuário.

| ID | Obrigações | Nível | Cenário | Resultado esperado | Projeto |
| --- | --- | --- | --- | --- | --- |
| TC-01 | RF-02, RF-04 | Unitário | `ComandoServidorMcp.Montar` com exe, com `dotnet`, com e sem produção | Comando e argumentos exatos | `Services/ComandoServidorMcpTestes.cs` |
| TC-02 | RF-06, RNF-02 | Unitário | `LocalizadorExecutavel` com `.exe`, só `.cmd`, ausente, PATHEXT vazio | Primeiro arquivo existente ou `null` | `Services/LocalizadorExecutavelTestes.cs` |
| TC-03 | RNF-02 | Integração (processo local) | `ExecutorProcessos` executa um `.cmd` temporário com argumento contendo espaço e devolve o eco | Argumentos chegam íntegros; código de saída correto | `Services/ExecutorProcessosTestes.cs` |
| TC-04 | RF-01, RF-03, RF-05..RF-09 | Unitário | `InstaladorMcpService` com executor e localizador substituídos: os 2 clientes, só um, ausente, falha do `add`, falha do `remove` | Argumentos exatos; situações e mensagens; nenhum `-e`/`--env` | `Services/InstaladorMcpServiceTestes.cs` |
| TC-05 | RF-08 | Unitário | `Remover` com sucesso e com registro ausente | `Removido`/`NaoRegistrado` | idem |
| TC-06 | RF-03, RF-04, RF-07 | Unitário | Comandos: parsing de `--cliente`, `--permitir-producao`, código de saída | Serviço chamado com valores certos; 1 com `Falha` | `Commands/McpInstalarCommandTestes.cs`, `McpRemoverCommandTestes.cs` |
| TC-07 | RNF-03, RNF-04 | Regressão/Build | Suíte e `dotnet publish` Release | Verde; 0 avisos | comandos |
| TC-08 | RF-10 | Revisão + compilação | `.iss` com `[Run]`/`[UninstallRun]`; compilar com ISCC se disponível | Seções corretas; compilação OK ou limitação registrada | `_build/build-tools.iss` |

## Perfil de qualidade

| ID | Regra | Classe | Comando | Justificativa prévia |
| --- | --- | --- | --- | --- |
| QA-01 | `async void`, `.Result`, `.Wait()`, `GetResult()` | bloqueante | `rg -n --type cs 'async void\|\.Result\b\|\.Wait\(\)\|GetAwaiter\(\)\.GetResult\(\)' $arquivos` | `ExecutorProcessos` usa `WaitForExit(int)` (síncrono, com tempo limite): não casa com `.Wait()` |
| QA-02 | `GetRequiredService` fora de raiz | bloqueante | `rg -n --type cs 'GetRequiredService<\|GetService<' $arquivos` | `Startup.cs` é raiz de composição |
| QA-03 | `catch { }` vazio | bloqueante | `rg -n --type cs 'catch\s*\{\s*\}' $arquivos` | — |
| QA-04 | `#nullable disable` / `#pragma warning disable` | bloqueante | `rg -n --type cs '#nullable disable\|#pragma warning disable' $arquivos` | — |
| QA-07 | `throw new Exception(`, `DateTime.Now/UtcNow` | ressalva | `rg -n --type cs 'throw new Exception\(\|DateTime\.(Now\|UtcNow)' $arquivos` | — |
| QA-08 | 4+ parâmetros em métodos novos; arquivo > 500 linhas | ressalva | `rg -n --type cs '\w+\((?:[^),]+,){3,}[^)]*\)' $arquivos` | — |

### Baseline do terreno

| Arquivo | Linhas | Hits pré-existentes | Destino |
| --- | --- | --- | --- |
| `BuildTools/Startup.cs` | ~195 | `QA-02: Startup.cs:131-138` (raiz de composição) | registrado |
| `_build/build-tools.iss` | 163 | não se aplica (não C#) | registrado |
| `docs/HELP_CLI.md` | ~420 | não se aplica | registrado |

- Refatoração preparatória: não recomendada (arquivos alvo pequenos; contato só em registros).

## Riscos e pendências

- Risco: sintaxe das CLIs mudar em versões futuras (média/baixo). Mitigação: argumentos centralizados no serviço; testes conferem a forma.
- Risco: `[Run]` com `runasoriginaluser` não acha o cliente se o PATH do usuário mudou depois do login (baixa/baixo). Mitigação: `[WARN]` e execução manual.
- Pendente: nenhum.

## Arquivos relevantes

- Modificar: `BuildTools/Startup.cs`, `BuildTools.Testes/StartupTestes.cs`, `_build/build-tools.iss`, `docs/HELP_CLI.md`.
- Criar: arquivos de CMP-01..CMP-05 e testes correspondentes.

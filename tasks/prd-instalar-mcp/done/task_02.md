# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-instalar-mcp/prd.md`
2. `tasks/prd-instalar-mcp/techspec.md`
3. Este arquivo

Use as versões atuais de PRD e TechSpec já carregadas; recupere somente fontes ausentes ou alteradas. Esta ordem não garante cache hit do host.

---

# T02 — Comandos `mcp-instalar` e `mcp-remover`

## Resultado

A CLI tem `mcp-instalar` e `mcp-remover`, registrados no `Startup` e documentados em `docs/HELP_CLI.md`.

## Dependências e limites

- Depende de: T01
- Desbloqueia: T03
- Dentro do escopo: CMP-01, CMP-06, CMP-08.
- Fora do escopo: Instalador.

## Rastreabilidade

| Origem | Seção | Obrigação coberta |
| --- | --- | --- |
| RF-03, RF-04, RF-06, RF-07, RF-08, RF-11 | `prd.md#requisitos-funcionais` | Comandos e documentação |
| RNF-03, RNF-04 | `prd.md` | Regressão e publish |
| DEC-06 | `techspec.md#decisões-técnicas` | Comandos |
| TC-06, TC-07 | `techspec.md#abordagem-de-testes` | Testes |

## Contexto a recuperar sob demanda

- Skills aplicáveis: `dotnet-efficient-validation`, `csharp-tests`.
- Código: `BuildTools/Commands/EmpacotarCommand.cs` (padrão), `BuildTools/Startup.cs`, `BuildTools.Testes/StartupTestes.cs`, `docs/HELP_CLI.md`.

## Trabalho

- [x] T02.1 `McpInstalarCommand` e `McpRemoverCommand` + TC-06.
- [x] T02.2 Registros em `Startup` (serviços e Comandos) + ajuste do `StartupTestes`.
- [x] T02.3 `docs/HELP_CLI.md`: tabela de comandos, seções dos 2 comandos e menção na seção `mcp`.
- [x] T02.4 Suíte completa e `dotnet publish` Release (TC-07).

## Critérios de aceite

- `--cliente` aceita só `todos|claude|codex`; código de saída 1 só com `Falha`.
- Suíte verde; publish sem avisos.

## Verificação

- Unitário: TC-06.
- Integração: não se aplica.
- E2E: omitido por política desktop .NET.
- Comandos: `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll` (runner nativo xUnit)
- Dependência de ambiente: nenhuma.
- Evidência esperada: testes aprovados; build sem avisos.

## Arquivos afetados

- Modificar: `BuildTools/Startup.cs`, `BuildTools.Testes/StartupTestes.cs`, `docs/HELP_CLI.md`.
- Criar: `BuildTools/Commands/{McpInstalarCommand,McpRemoverCommand}.cs`, `BuildTools.Testes/Commands/{McpInstalarCommandTestes,McpRemoverCommandTestes}.cs`.

## Observabilidade e recuperação

- Sinal operacional: mensagens `[INFO]/[WARN]/[ERROR]/[SUCCESS]` do comando.
- Recuperação: `mcp-remover`; reverter o diff.

## Handoff

> Atualizado por `sdd-executar-task` durante a implementação.

- Resultado produzido: `McpInstalarCommand` (`mcp-instalar`, `--cliente/-c` com `todos|claude|codex` por `AcceptOnlyFromAmong`, padrão `todos`; `--permitir-producao/-pp`) e `McpRemoverCommand` (`mcp-remover`, `--cliente/-c`). O helper interno `SaidaClienteMcp` cria a opção `--cliente`, converte o valor para `ClienteMcp` e escreve uma linha por cliente: `[SUCCESS]` (com "Reinicie o <cliente>") para `Registrado`, `[SUCCESS]` para `Removido`, `[INFO]` para `NaoRegistrado`, `[WARN]` para `ClienteAusente`, `[ERROR]` para `Falha` (sempre, também com `--silencioso`). Código de saída 1 só com `Falha` ou exceção do serviço. Serviços de T01 e os 2 Comandos registrados no `Startup` e no comando raiz. `docs/HELP_CLI.md`: linhas na tabela de comandos, subseção "Instalação automática" na seção 8 e seções 9 (`mcp-instalar`) e 10 (`mcp-remover`).
- Decisão local (TechSpec não decide): `SaidaClienteMcp` (arquivo extra, `internal static`) evita duplicar a opção e a saída nos 2 Comandos; coerente com `AmbienteValidator.CriarOpcaoAmbiente` (D-01, M-01 do snapshot).
- Arquivos alterados: criados `BuildTools/Commands/{McpInstalarCommand,McpRemoverCommand,SaidaClienteMcp}.cs`, `BuildTools.Testes/Commands/{McpInstalarCommandTestes,McpRemoverCommandTestes}.cs`; modificados `BuildTools/Startup.cs`, `BuildTools.Testes/StartupTestes.cs`, `docs/HELP_CLI.md`.
- Verificações: `dotnet build BuildTools.sln -c Release --no-restore` → 0 erros, 0 avisos; runner nativo xUnit → 455 testes, 0 falhas (442 + 13 novos: TC-06 e asserções do `StartupTestes`); `dotnet publish BuildTools/BuildTools.csproj -c Release -p:PublishSingleFile=true -p:SelfContained=true -p:PublishTrimmed=true -p:RuntimeIdentifier=win-x64` (saída no scratchpad) → 0 avisos (TC-07); exe publicado: `mcp-instalar --help` lista as opções, `mcp-remover --cliente cursor` → erro de validação e código 1. Nenhum teste nem conferência chamou `claude`/`codex` reais.
- Perfil de qualidade: QA-01..QA-04 sem hits nos arquivos tocados; QA-07 sem hits. Ressalva QA-08: `BuildTools/Commands/McpInstalarCommand.cs:67` `HandleAsync(string, bool, bool, bool)` com 4 parâmetros, no padrão dos outros Comandos (`NotificarMarketCommand.HandleAsync` tem 5).
- Estado validado: worktree após T02, Release, net10.0 win-x64.
- Pendências: nenhuma.

### Candidatas a ADR

Nenhuma — implementação direta da TechSpec ou decisão local.

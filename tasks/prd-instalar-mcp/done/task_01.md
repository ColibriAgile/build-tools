# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-instalar-mcp/prd.md`
2. `tasks/prd-instalar-mcp/techspec.md`
3. Este arquivo

Use as versões atuais de PRD e TechSpec já carregadas; recupere somente fontes ausentes ou alteradas. Esta ordem não garante cache hit do host.

---

# T01 — Serviços de instalação do MCP

## Resultado

`InstaladorMcpService`, `ComandoServidorMcp`, `LocalizadorExecutavel` e `ExecutorProcessos` existem e têm testes; nenhuma CLI real é chamada nos testes.

## Dependências e limites

- Depende de: —
- Desbloqueia: T02
- Dentro do escopo: CMP-02..CMP-05; modelos `ClienteMcp`, `SituacaoClienteMcp`, `ResultadoClienteMcp`.
- Fora do escopo: Comandos, Startup, instalador.

## Rastreabilidade

| Origem | Seção | Obrigação coberta |
| --- | --- | --- |
| RF-01..RF-09 | `prd.md#requisitos-funcionais` | Regras de instalação e remoção |
| RNF-01, RNF-02 | `prd.md#requisitos-não-funcionais` | Injeção, `.cmd` e espaços |
| DEC-01..DEC-05 | `techspec.md#decisões-técnicas` | Desenho |
| TC-01..TC-05 | `techspec.md#abordagem-de-testes` | Testes |

## Contexto a recuperar sob demanda

- Skills aplicáveis: `dotnet-efficient-validation`, `csharp-tests`.
- Código: `BuildTools/Services/IVariaveisAmbiente.cs`, `BuildTools/Commands/McpCommand.cs` (`--permitir-producao`).

## Trabalho

- [x] T01.1 `ComandoServidorMcp` + `IProcessoAtual`/`ProcessoAtual` + TC-01.
- [x] T01.2 `LocalizadorExecutavel` + TC-02.
- [x] T01.3 `ExecutorProcessos` + TC-03 (processo local com `.cmd` temporário).
- [x] T01.4 `InstaladorMcpService` + modelos + TC-04, TC-05.

## Critérios de aceite

- Argumentos exatos do TechSpec `#contratos-e-dados` para os 2 clientes.
- Nenhum `-e`/`--env`; cliente ausente vira `ClienteAusente`; falha do `remove` antes do `add` é ignorada.

## Verificação

- Unitário: TC-01, TC-02, TC-04, TC-05.
- Integração: TC-03 (processo local).
- E2E: omitido por política desktop .NET.
- Comandos: `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll` (runner nativo xUnit)
- Dependência de ambiente: nenhuma.
- Evidência esperada: testes aprovados; build sem avisos.

## Arquivos afetados

- Criar: `BuildTools/Services/{IInstaladorMcpService,InstaladorMcpService,ComandoServidorMcp,IProcessoAtual,ProcessoAtual,ILocalizadorExecutavel,LocalizadorExecutavel,IExecutorProcessos,ExecutorProcessos}.cs`, `BuildTools/Models/InstalacaoMcp.cs`, testes em `BuildTools.Testes/Services/`.

## Observabilidade e recuperação

- Sinal operacional: mensagens `[INFO]/[WARN]/[ERROR]/[SUCCESS]` do comando.
- Recuperação: `mcp-remover`; reverter o diff.

## Handoff

> Atualizado por `sdd-executar-task` durante a implementação.

- Resultado produzido: `ComandoServidorMcp.Montar` (exe publicado → `<exe> mcp`; processo `dotnet` → `dotnet <PastaBase>\BuildTools.dll mcp`; `--permitir-producao` opcional), `IProcessoAtual`/`ProcessoAtual` (`Environment.ProcessPath`, `AppContext.BaseDirectory`), `LocalizadorExecutavel` (PATH × PATHEXT, padrão `.COM;.EXE;.BAT;.CMD`, aspas removidas), `ExecutorProcessos` (`.exe` com `ArgumentList`; `.cmd`/`.bat` com `cmd /d /s /c "..."`; tempo limite 60 s; assíncrono para evitar `.Result`), `InstaladorMcpService` (`remove` ignorado + `add`; `ClienteAusente`, `Falha` com stderr; `RemoverAsync` com `Removido`/`NaoRegistrado`), modelos em `BuildTools/Models/InstalacaoMcp.cs`.
- Divergência da DEC-05: o serviço não escreve no console; devolve `ResultadoClienteMcp` e o Comando (T02) imprime as mensagens, para respeitar `--silencioso` como os outros Comandos. `IInstaladorMcpService` é assíncrono (`InstalarAsync`/`RemoverAsync`).
- Arquivos alterados: criados `BuildTools/Models/InstalacaoMcp.cs`, `BuildTools/Services/{IProcessoAtual,ProcessoAtual,ComandoServidorMcp,ILocalizadorExecutavel,LocalizadorExecutavel,IExecutorProcessos,ExecutorProcessos,IInstaladorMcpService,InstaladorMcpService}.cs`, `BuildTools.Testes/Services/{ComandoServidorMcp,LocalizadorExecutavel,ExecutorProcessos,InstaladorMcpService}Testes.cs`.
- Verificações: build Release 0 erros, 0 avisos; runner nativo xUnit → 442 testes, 0 falhas (TC-03 executa um `.cmd` real em pasta com espaço). Nenhum teste chama `claude` ou `codex`. Os serviços ainda não estão registrados no `Startup` (T02).
- Perfil de qualidade: bloqueantes e QA-07 sem hits. QA-08: nenhuma assinatura nova com 4+ parâmetros.
- Estado validado: worktree após T01, Release, net10.0 win-x64.
- Pendências: nenhuma.

### Candidatas a ADR

Nenhuma — implementação direta da TechSpec ou decisão local.

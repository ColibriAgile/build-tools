# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-servidor-mcp/prd.md`
2. `tasks/prd-servidor-mcp/techspec.md`
3. Este arquivo

Use as versões atuais de PRD e TechSpec já carregadas; recupere somente fontes ausentes ou alteradas. Esta ordem não garante cache hit do host.

---

# T03 — Tools de assinatura

## Resultado

A lógica de assinatura sai do `AssinaturaArquivoCommand` para o `AssinaturaArquivoService`, sem mudar a CLI. Um agente chama `assinar` (altera o .exe) e `validar_assinatura` (só lê).

## Dependências e limites

- Depende de: T01
- Desbloqueia: T06
- Dentro do escopo: CMP-08, 2 Tools, DTO, testes.
- Fora do escopo: algoritmo de assinatura (`AssinadorArquivo`).

## Rastreabilidade

| Origem | Seção | Obrigação coberta |
| --- | --- | --- |
| RF-10, RF-13 | `prd.md` | `assinar`, `validar_assinatura` |
| RNF-03 | `prd.md` | CLI inalterada |
| DEC-12, DEC-15, DEC-16 | `techspec.md#decisões-técnicas` | Extração e contrato |
| TC-10 | `techspec.md#abordagem-de-testes` | Testes |

## Contexto a recuperar sob demanda

- Skills aplicáveis: `dotnet-efficient-validation`, `csharp-tests`.
- Código existente: `BuildTools/Commands/AssinaturaArquivoCommand.cs:93-213`, `BuildTools/Services/AssinadorDeArquivo.cs`, `BuildTools.Testes/Commands/AssinaturaArquivoCommandTestes.cs`, `BuildTools.Testes/Services/AssinadorDeArquivoTestes.cs`, `BuildTools/Resumos/ResumoAssinaturaArquivoMarkdown.cs`.

## Trabalho

- [x] T03.1 `IAssinaturaArquivoService`/`AssinaturaArquivoService.Executar(caminho, validar, forcar)` com as mesmas mensagens; testes do serviço.
- [x] T03.2 `AssinaturaArquivoCommand` usa o serviço; saída e códigos de retorno iguais (testes existentes verdes, ajuste só de construção).
- [x] T03.3 `AssinarTool` (`sucesso` → `IsError`) e `ValidarAssinaturaTool` (`IsError` só por exceção) + DTO + testes com arquivo temporário (hash inalterado na validação).
- [x] T03.4 Registros em `Startup` e `McpJsonContext`.

## Critérios de aceite

- `AssinaturaArquivoCommandTestes` passam sem mudar asserções de saída.
- `validar_assinatura` não altera o arquivo; `assinar` com arquivo já assinado e sem `forcar` devolve `IsError` com a mesma mensagem da CLI.

## Verificação

- Unitário: TC-10.
- Integração: nenhuma adicional.
- E2E: omitido por política desktop .NET.
- Manual: nenhum.
- Comandos: `dotnet restore BuildTools.sln`; `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet test BuildTools.Testes/BuildTools.Testes.csproj --configuration Release --no-build --no-restore` (via skill `dotnet-efficient-validation`)
- Dependência de ambiente: nenhuma.
- Evidência esperada: testes novos e existentes aprovados.

## Arquivos afetados

- Modificar: `BuildTools/Commands/AssinaturaArquivoCommand.cs`, `BuildTools/Startup.cs`, `BuildTools/Mcp/McpJsonContext.cs`, `BuildTools.Testes/Commands/AssinaturaArquivoCommandTestes.cs` (só construção)
- Criar: `BuildTools/Services/{IAssinaturaArquivoService,AssinaturaArquivoService}.cs`, `BuildTools/Mcp/Tools/{AssinarTool,ValidarAssinaturaTool}.cs`, `BuildTools/Mcp/Resultados/AssinaturaResultadoMcp.cs`, testes correspondentes

## Observabilidade e recuperação

- Sinal operacional: mensagem do resultado.
- Recuperação: reverter a extração restaura o Comando original.

## Handoff

> Atualizado por `sdd-executar-task` durante a implementação.

- Resultado produzido: `AssinaturaArquivoService` (`ValidarEntrada` + `Executar`) com as mesmas mensagens e a mesma sequência de chamadas ao `IAssinadorArquivo` do Comando antigo (inclusive `ValidarArquivo` após falha de assinatura). `AssinaturaArquivoCommand` delega ao serviço: a validação de entrada lança exceção e o `catch` existente imprime `[ERROR] {ex.Message}` e devolve 1 (mesma saída dos retornos antecipados anteriores); o tempo exibido vem de `resultado.TempoExecucao`. Tools `assinar` (`IsError` = `!sucesso`) e `validar_assinatura` (`IsError` só por exceção; `sucesso` = assinatura válida). DTO `AssinaturaResultadoMcp`.
- Arquivos alterados: `BuildTools/Commands/AssinaturaArquivoCommand.cs`, `BuildTools/Startup.cs`, `BuildTools/Mcp/McpJsonContext.cs`, `BuildTools.Testes/Commands/AssinaturaArquivoCommandTestes.cs` (só a construção: `new AssinaturaArquivoService(_assinadorArquivo)`); criados `BuildTools/Services/{IAssinaturaArquivoService,AssinaturaArquivoService}.cs`, `BuildTools/Mcp/Tools/{AssinarTool,ValidarAssinaturaTool}.cs`, `BuildTools/Mcp/Resultados/AssinaturaResultadoMcp.cs`, `BuildTools.Testes/Services/AssinaturaArquivoServiceTestes.cs`, `BuildTools.Testes/Mcp/Tools/{AssinarToolTestes,ValidarAssinaturaToolTestes}.cs`.
- Verificações: build Release 0 erros, 0 avisos; runner nativo xUnit → 390 testes, 0 falhas; `AssinaturaArquivoCommandTestes` sem alteração de asserções.
- Perfil de qualidade: QA-01..QA-07 sem hits. Hits de ressalva: 0.
- Estado validado: worktree após T03, Release, net10.0 win-x64.
- Pendências: nenhuma.

### Candidatas a ADR

Nenhuma — implementação direta da TechSpec (DEC-12).

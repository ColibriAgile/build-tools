# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-servidor-mcp/codereview_1/codereview.md`
2. Este arquivo

Use a versão do relatório já carregada; recupere contratos e código pertinentes depois. Esta ordem não garante cache hit do host.

---

# T08 — Valores do modo de `validar_scripts` iguais ao PRD

## Resultado

O campo `modo` de `validar_scripts` publica `zip-pronto`, `bruto` ou `invalido`, como o critério de aceite do RF-16.

## Dependências e limites

- Depende de: —
- Desbloqueia: —
- Dentro do escopo: nome JSON dos membros de `ModoScripts` (`JsonStringEnumMemberName`); markdown da Tool com os mesmos valores; teste; linha do contrato `AnaliseScriptsMcp` na TechSpec alinhada ao PRD (AUTO-07).
- Fora do escopo: outros enums (`ExistenciaS3`, `EstadoConfigJson`), que o PRD não define.

## Rastreabilidade

| Origem | Seção | Achado coberto |
| --- | --- | --- |
| codereview_1/CR-02 | `codereview.md#achados` | `ModoScripts` publica `ZipPronto/Bruto/Invalido`; o RF-16 pede `zip-pronto/bruto/invalido` |

## Requisitos

- `structuredContent.dados.modo` ∈ {`zip-pronto`, `bruto`, `invalido`}.
- O `outputSchema` publica os mesmos valores (source-gen com `UseStringEnumConverter`).

## Contexto a recuperar sob demanda

- PRD: RF-16. TechSpec: `#contratos-e-dados` (`AnaliseScriptsMcp`).
- Código: `BuildTools/Models/AnaliseScripts.cs`, `BuildTools/Mcp/Tools/ValidarScriptsTool.cs`, `BuildTools.Testes/Mcp/Tools/ValidarScriptsToolTestes.cs`.

## Trabalho

- [x] T08.1 `[JsonStringEnumMemberName]` em `ModoScripts`; markdown da Tool com o valor publicado.
- [x] T08.2 Teste da Tool espera `bruto`; conferir o valor no exe por `tools/list` (enum no `outputSchema`) ou por teste.
- [x] T08.3 Alinhar a linha `AnaliseScriptsMcp` da TechSpec.

## Critérios de aceite

- `ValidarScriptsToolTestes` confere `modo` = `bruto`.
- Suíte verde; publish trimmed sem avisos IL.

## Verificação

- Unitário: `ValidarScriptsToolTestes`.
- Integração: `tools/list` do servidor mostra os valores no `outputSchema` (smoke).
- E2E: omitido por política desktop .NET.
- Manual: nenhum.
- Dependência de ambiente: nenhuma.
- Comandos: `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll` (runner nativo xUnit)
- Evidência esperada: suíte verde; valor `bruto` no teste.

## Arquivos afetados

- Modificar: `BuildTools/Models/AnaliseScripts.cs`, `BuildTools/Mcp/Tools/ValidarScriptsTool.cs`, `BuildTools.Testes/Mcp/Tools/ValidarScriptsToolTestes.cs`, `tasks/prd-servidor-mcp/techspec.md` (linha do contrato)

## Observabilidade e recuperação

- Sinal operacional: não se aplica.
- Recuperação: remover o atributo.

## Handoff

> Atualizado por `sdd-executar-correcoes` durante a implementação.

- Resultado produzido: `ModoScripts` publica `zip-pronto`, `bruto`, `invalido` (`[JsonStringEnumMemberName]`), no `structuredContent` e no `outputSchema`. O markdown da Tool usa o mesmo nome publicado (serialização pelo `McpJsonContext`). A descrição da Tool cita os novos valores. A linha do contrato `AnaliseScriptsMcp` da TechSpec foi alinhada ao RF-16 (AUTO-07).
- Arquivos alterados: `BuildTools/Models/AnaliseScripts.cs`, `BuildTools/Mcp/Tools/ValidarScriptsTool.cs`, `BuildTools.Testes/Mcp/Tools/ValidarScriptsToolTestes.cs`, `tasks/prd-servidor-mcp/techspec.md`.
- Verificações: build Release 0 erros, 0 avisos; runner nativo xUnit → 424 testes, 0 falhas; `dotnet publish` Release (trimmed) → 0 avisos; `ServidorMcpIntegracaoTestes` contra o exe publicado → 1/1; `tools/list` do exe publicado: `outputSchema.dados.modo` = `{"type":"string","enum":["zip-pronto","bruto","invalido"]}`.
- Estado validado: worktree após T08, Release, net10.0 win-x64.
- Pendências: nenhuma.

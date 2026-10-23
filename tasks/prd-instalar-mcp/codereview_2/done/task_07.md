# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-instalar-mcp/codereview_2/codereview.md`
2. Este arquivo

Use a versão do relatório já carregada; recupere contratos e código pertinentes depois. Esta ordem não garante cache hit do host.

---

# T07 — Teste do `mcp-instalar` sem nenhum cliente no PATH

## Resultado

Um teste prova o RF-06 no Comando: sem os 2 clientes, `mcp-instalar` escreve 2 `[WARN]` e sai com 0.

## Dependências e limites

- Depende de: —
- Desbloqueia: —
- Dentro do escopo: `McpInstalarCommandTestes`.
- Fora do escopo: código de produção.

## Rastreabilidade

| Origem | Seção | Achado coberto |
| --- | --- | --- |
| codereview_2/M-04 | `codereview.md#melhorias-opcionais` | Falta o caso "nenhum cliente no PATH → saída 0" |
| RF-06 | `prd.md#requisitos-funcionais` | "Se nenhum cliente existe, o código de saída é 0." |
| AUTO-08 | `decisoes-autonomas.md` | Ressalva corrigida |

## Requisitos

- O serviço substituído devolve `ClienteAusente` para Claude Code e para Codex.
- O Comando devolve 0 e escreve 1 `[WARN]` por cliente.

## Contexto a recuperar sob demanda

- Rules/skills: `csharp-tests`.
- Código: `BuildTools.Testes/Commands/McpInstalarCommandTestes.cs`.

## Trabalho

- [x] T07.1 Acrescentar o teste.

## Critérios de aceite

- O teste novo passa; suíte completa verde.

## Verificação

- Unitário: `McpInstalarCommandTestes`.
- Integração: não se aplica.
- E2E: omitido por política desktop .NET.
- Manual: não exigido.
- Dependência de ambiente: nenhuma.
- Comandos: `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll`
- Evidência esperada: testes aprovados.

## Arquivos afetados

- Modificar: `BuildTools.Testes/Commands/McpInstalarCommandTestes.cs`.

## Observabilidade e recuperação

- Sinal operacional: não se aplica.
- Recuperação: reverter o diff.

## Handoff

> Atualizado por `sdd-executar-correcoes` durante a implementação.

- Resultado produzido: teste `InvokeAsync_SemNenhumClienteNoPath_DeveRetornarZeroEExibirUmAvisoPorCliente`: com os 2 clientes `ClienteAusente`, `mcp-instalar` devolve 0, escreve 2 `[WARN]` e nenhum `[ERROR]`.
- Arquivos alterados: `BuildTools.Testes/Commands/McpInstalarCommandTestes.cs`.
- Verificações: `dotnet build BuildTools.sln -c Release --no-restore` → 0 erros, 0 avisos; runner nativo xUnit → 462 testes, 0 falhas; `dotnet publish` Release trimmed single file `win-x64` (saída no scratchpad) → 0 avisos.
- Perfil de qualidade: QA-01..QA-04 e QA-07 sem hits nos arquivos tocados.
- Estado validado: worktree após T06 e T07, Release, net10.0.
- Pendências: nenhuma.

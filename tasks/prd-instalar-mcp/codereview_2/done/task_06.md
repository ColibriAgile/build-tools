# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-instalar-mcp/codereview_2/codereview.md`
2. Este arquivo

Use a versão do relatório já carregada; recupere contratos e código pertinentes depois. Esta ordem não garante cache hit do host.

---

# T06 — Falha ao iniciar a CLI de um cliente não interrompe o outro

## Resultado

Se a CLI de um cliente não inicia (exceção de `Process.Start`), esse cliente fica com `Falha` e a mensagem da exceção. O outro cliente continua, e o Comando mostra os 2 resultados.

## Dependências e limites

- Depende de: —
- Desbloqueia: —
- Dentro do escopo: `InstaladorMcpService` (chamadas ao `IExecutorProcessos`) e testes do serviço.
- Fora do escopo: `ExecutorProcessos`; M-01, M-03, M-05 (pendências aceitas, AUTO-08).

## Rastreabilidade

| Origem | Seção | Achado coberto |
| --- | --- | --- |
| codereview_2/M-02 | `codereview.md#melhorias-opcionais` | `InstaladorMcpService.cs:51,54,83` não protegem `ExecutarAsync` |
| TechSpec | `techspec.md#erros-segurança-e-recuperação` | "`add` falha → erro com stderr, segue para o próximo cliente" |
| AUTO-08 | `decisoes-autonomas.md` | Ressalva corrigida |

## Requisitos

- Uma `Win32Exception` ou `InvalidOperationException` de `IExecutorProcessos.ExecutarAsync` vira, para aquele cliente, o mesmo resultado de uma CLI que falhou: código `-1` e a mensagem da exceção como erro.
- Na instalação, a exceção no `remove` é ignorada como qualquer falha do `remove` (RF-05); a exceção no `add` dá `Falha`. Na remoção, dá `Falha`.
- Outras exceções continuam a propagar (o Comando as mostra com `[ERROR]` e código 1).

## Contexto a recuperar sob demanda

- Rules/skills: `csharp-tests`, `dotnet-efficient-validation`.
- Código: `BuildTools/Services/InstaladorMcpService.cs` — `InstalarAsync`, `RemoverAsync`.

## Trabalho

- [x] T06.1 Envolver as chamadas ao executor num método privado que converte as 2 exceções em `ResultadoProcesso(-1, "", mensagem)`.
- [x] T06.2 Testes: instalação com `Todos` e exceção no `add` do Claude → Claude `Falha` com a mensagem, Codex `Registrado`; remoção com exceção no Claude → Claude `Falha`, Codex processado.

## Critérios de aceite

- Os 2 testes de T06.2 passam.
- Suíte completa verde; build Release sem avisos; perfil QA-01..QA-04 sem hit novo.

## Verificação

- Unitário: `InstaladorMcpServiceTestes`.
- Integração: não se aplica.
- E2E: omitido por política desktop .NET.
- Manual: não exigido.
- Dependência de ambiente: nenhuma.
- Comandos: `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll`
- Evidência esperada: testes aprovados; 0 avisos.

## Arquivos afetados

- Modificar: `BuildTools/Services/InstaladorMcpService.cs`, `BuildTools.Testes/Services/InstaladorMcpServiceTestes.cs`.

## Observabilidade e recuperação

- Sinal operacional: `[ERROR] <cliente>: <mensagem>`.
- Recuperação: reverter o diff.

## Handoff

> Atualizado por `sdd-executar-correcoes` durante a implementação.

- Resultado produzido: `InstaladorMcpService` chama o executor pelo método privado `ExecutarAsync`, que converte `Win32Exception` e `InvalidOperationException` em `ResultadoProcesso(-1, "", mensagem)`. Na instalação, a exceção no `remove` é ignorada e a exceção no `add` dá `Falha`; na remoção, dá `Falha`. O outro cliente continua. Outras exceções continuam a propagar.
- Arquivos alterados: `BuildTools/Services/InstaladorMcpService.cs`, `BuildTools.Testes/Services/InstaladorMcpServiceTestes.cs` (2 testes: `InstalarAsync_QuandoACliDeUmClienteNaoInicia…`, `RemoverAsync_QuandoACliDeUmClienteNaoInicia…`).
- Verificações: `dotnet build BuildTools.sln -c Release --no-restore` → 0 erros, 0 avisos; runner nativo xUnit → 462 testes, 0 falhas; `dotnet publish` Release trimmed single file `win-x64` (saída no scratchpad) → 0 avisos.
- Perfil de qualidade: QA-01..QA-04 e QA-07 sem hits nos arquivos tocados.
- Estado validado: worktree após T06 e T07, Release, net10.0.
- Pendências: nenhuma.

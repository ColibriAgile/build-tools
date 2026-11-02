# Decisões autônomas — instalar-mcp

## AUTO-01 — HIL 0 / sdd-triar — 2026-10-23 12:30

- Pergunta: Qual nível de processo?
- Opções: sdd-completo (rubrica) — S1 e S8 presentes; sdd-enxuto — recomendado antes na conversa por tamanho.
- Escolha: sdd-completo
- Motivo: a rubrica manda `sdd-completo` com S1 (comandos novos e escrita em config do cliente) ou S8 (altera configuração externa). Linha em `tasks/triagem-log.jsonl`.
- Reversão: nenhuma necessária.

## AUTO-02 — sdd-criar-prd / premissas — 2026-10-23 12:40

- Pergunta: Nome do servidor, nomes dos comandos e remoção no desinstalador?
- Opções: (A, recomendada) `buildtools`; `mcp-instalar`/`mcp-remover`; desinstalador chama `mcp-remover`; (B) sem comando de remoção.
- Escolha: A
- Motivo: `buildtools` já aparece nos exemplos de `docs/HELP_CLI.md`; kebab-case é o padrão da CLI (`notificar-market`); a remoção foi proposta na análise aceita (DEC-H05) e evita registro apontando para exe apagado.
- Reversão: renomear comandos/servidor; custo baixo.

## AUTO-03 — HIL 1 — 2026-10-23 12:42

- Pergunta: Aprovar `prd.md`?
- Escolha: aprovar
- Motivo: cobre DEC-H01..DEC-H05; RF com aceite observável; sem pendência bloqueante.
- Reversão: editar o PRD invalida derivados.

## AUTO-04 — HIL 2 — 2026-10-23 12:55

- Pergunta: Aprovar TechSpec e tasks T01..T03 e autorizar implementação e correções dentro do contrato? Refatoração preparatória?
- Escolha: aprovar; sem refatoração preparatória (baseline sem limiar cruzado).
- Motivo: RF/RNF cobertos no gate de `tasks.md`; DEC-01..DEC-07 com evidência das CLIs instaladas e do `.iss`.
- Reversão: alterar a TechSpec invalida as tasks afetadas.

## AUTO-05 — sdd-executar-task T03 / desvio de implementação — 2026-10-23 14:10

- Pergunta: O `.iss` atual apaga `BuildTools.exe` em `CurUninstallStepChanged(usUninstall)`. O Inno chama `usUninstall` antes de `PerformUninstall`, que executa o `[UninstallRun]` (`issrc/Projects/Src/Setup.Uninstall.pas:721` e `:726`; `usPostUninstall` em `:762`). Com a DEC-07 literal, `mcp-remover` não encontra o exe. Como cumprir RF-10?
- Opções: (A, recomendada) manter a DEC-07 literal e mover o `DeleteFile` existente de `usUninstall` para `usPostUninstall` — 1 identificador; (B) chamar `mcp-remover` por `Exec` no Pascal antes do `DeleteFile` — contradiz o mecanismo escolhido na DEC-07.
- Escolha: A
- Motivo: preserva RF-10 e a DEC-07 (entradas, parâmetros, flags e `RunOnceId`); o exe tem `uninsneveruninstall`, então só o código próprio o apaga, e `usPostUninstall` roda depois do `[UninstallRun]`. A pasta de arquivo `uninsneveruninstall` não entra no log de desinstalação (`Setup.Install.pas:1040`, `mdNoUninstall`), então a remoção de pastas não muda. Desvia só do critério de T03 "Nenhuma outra mudança no `.iss`"; a TechSpec não é editada (a frase da DEC-07 "`[UninstallRun]` roda antes da remoção de arquivos" vale para os arquivos do Inno, não para o `DeleteFile` próprio).
- Reversão: voltar `usPostUninstall` para `usUninstall`; custo baixo.

## AUTO-06 — sdd-planejar-correcoes / codereview_1 — 2026-10-23 15:00

- Pergunta: Como destinar os itens de `codereview_1` (REPROVADO) e qual critério separa "registro ausente" de "falha" no `mcp-remover` (CR-01)?
- Opções: (A, recomendada) CR-01 → T04 com critério pela mensagem `No MCP server named` em stdout ou stderr (`NaoRegistrado`), senão código 0 (`Removido`), senão `Falha`; CR-02 → T05 (registro de decisão); M-01..M-05 informativos, sem task; (B) CR-01 só com `-1` como `Falha` — mantém o Codex sem registro como `Removido` e o erro do Claude como `NaoRegistrado`.
- Escolha: A
- Motivo: conferido nas CLIs instaladas com nome inexistente: `claude mcp remove x -s user` → código 1 e stderr `No MCP server named "x" in user scope`; `codex mcp remove x` → código 0 e stdout `No MCP server named 'x' found.` (`claude` 2.1.309, `codex-cli` 0.164.0). A TechSpec manda "tempo limite → `Falha`" e "`remove` ausente → `NaoRegistrado`" sem fixar o critério; o risco de mudança da mensagem já está aceito nos Riscos da TechSpec. Em `REPROVADO` a skill cobre violações; M-01..M-05 são melhorias opcionais do relatório.
- Reversão: trocar o critério em `RemoverAsync`; custo baixo.

## AUTO-07 — sdd-executar-correcoes T05 / codereview_1 CR-02 — 2026-10-23 15:20

- Pergunta: Como registrar o desvio da T01 em relação às DEC-04 e DEC-05?
- Opções: (A, recomendada) decisão autônoma: contratos assíncronos (`IExecutorProcessos.ExecutarAsync`, `IInstaladorMcpService.InstalarAsync`/`RemoverAsync`) e o serviço devolve `ResultadoClienteMcp` sem escrever no console; o Comando escreve por `SaidaClienteMcp.Exibir`; (B) editar a TechSpec — invalida o hash aprovado e as tasks derivadas.
- Escolha: A
- Motivo: `done/task_01.md#Handoff`: assíncrono evita `.Result`/`.Wait()` (QA-01 bloqueante) com `WaitForExitAsync` e tempo limite; a saída no Comando respeita `--silencioso` e `--sem-cor` como os outros Comandos (`NotificarMarketCommand`, `EmpacotarCommand`). O comportamento observável da DEC-05 (mensagens `[INFO]/[WARN]/[ERROR]/[SUCCESS]`) e o tempo limite de 60 s da DEC-04 continuam iguais. Achado CR-02 de `codereview_1`.
- Reversão: mover a saída para o serviço; custo médio e perda do tratamento de `--silencioso`.

## AUTO-08 — HIL de ressalvas / codereview_2 — 2026-10-23 12:00

- Pergunta: `codereview_2` saiu `APROVADO COM RESSALVAS` (CR-01 e CR-02 resolvidos; M-01..M-05 abertas). Quais ressalvas corrigir e quais aceitar?
- Opções: (A, recomendada) corrigir M-02 (exceção ao iniciar a CLI de um cliente vira `Falha` desse cliente e o outro continua — TechSpec `#erros-segurança-e-recuperação`, "segue para o próximo cliente") e M-04 (teste do RF-06 "nenhum cliente → saída 0"); aceitar M-01, M-03 e M-05; (B) finalizar sem correções; (C) corrigir todas.
- Escolha: A
- Motivo: M-02 e M-04 cabem no contrato aprovado (TechSpec e RF-06) sem ampliar escopo. M-01: devolver 1 sem relançar segue o precedente `NotificarMarketCommand.cs:115-119` e a DEC-06 (código 1). M-03: `%` num caminho de cliente `.cmd` é caso raro, sem escape confiável dentro de `cmd /s /c "..."`. M-05: os construtores seguem o padrão dos Comandos; o `[Theory]` de 4 parâmetros é teste. Nenhuma ressalva deixa requisito, segurança ou validação essencial pendente.
- Reversão: reverter as tasks T06 e T07; custo baixo.

## AUTO-09 — HIL 3 / aceite automático — 2026-10-23 12:01

- Pergunta: Aceitar a entrega atual?
- Opções: (A, recomendada) aceite automático; (B) escalonar.
- Escolha: A — aceite automático.
- Motivo: última revisão `codereview_3/codereview.md` = `APROVADO COM RESSALVAS`, sem achado novo; as ressalvas abertas (M-01, M-02 = antiga M-03, M-03 = antiga M-05) já foram destinadas como pendências aceitas em AUTO-08. CR-01 e CR-02 (`codereview_1`) e M-02 e M-04 (`codereview_2`) resolvidos. Nenhuma obrigação bloqueante; aceite manual do instalador é opcional e não essencial na TechSpec; a feature não tem interface visual. Suíte 462 testes verdes; build e publish trimmed sem avisos; `.iss` compilado pelo ISCC.
- Reversão: reabrir a feature com nova revisão; custo médio.
- Nota: as horas de AUTO-05..AUTO-08 foram estimadas na sessão e não seguem o relógio (AUTO-08 aparece antes de AUTO-07). A ordem correta é a dos IDs.

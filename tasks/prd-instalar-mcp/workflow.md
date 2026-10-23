# Workflow — instalar-mcp

## Estado inicial

- Base Git: `c5f5ea8e6ccf60ac4bcfa0600206458e7316218c` (branch `master`, sincronizada com `origin/master`).
- Mudanças preexistentes não commitadas: `.claude/settings.local.json` (não rastreado, pessoal; fora do escopo).
- Sessão coordenadora: `session_019B85p4JGytAfckYUy8j94D`.

## Decisões humanas

| ID | Decisão | Origem |
| --- | --- | --- |
| DEC-H01 | Criar um comando no BuildTools que registra o servidor MCP no Claude Code e no Codex. | Pedido do usuário e resposta à análise de viabilidade, 2026-10-23 |
| DEC-H02 | Escopo do Claude Code: `user`. | `/sdd-orquestrar-fluxo --modo auto escopo user, instalador chama sim` |
| DEC-H03 | O instalador Inno chama o comando. | idem |
| DEC-H04 | Modo autônomo ativado; log em `decisoes-autonomas.md`. | idem |
| DEC-H05 | Herdadas da análise aceita na conversa: não gravar segredos na configuração do cliente; registrar sem `--permitir-producao` por padrão, com opção explícita; reinstalação substitui o registro; cliente ausente gera aviso. | Proposta apresentada ao usuário antes do pedido de fluxo; o usuário respondeu só às 2 perguntas abertas |

## Decisões autônomas

| ID | Decisão | Log |
| --- | --- | --- |
| DEC-A01 | HIL 0: `sdd-completo`. | AUTO-01 |
| DEC-A02 | Premissas de PRD (nome, comandos, desinstalador). | AUTO-02 |
| DEC-A03 | HIL 1: PRD aprovado. | AUTO-03 |
| DEC-A04 | HIL 2: TechSpec + T01..T03 aprovadas; implementação e correções autorizadas. | AUTO-04 |
| DEC-A05 | T03: `DeleteFile` do exe passa de `usUninstall` para `usPostUninstall`, para o `[UninstallRun]` da DEC-07 encontrar o exe. | AUTO-05 |
| DEC-A06 | Correções de `codereview_1`: CR-01 → T04 (critério pela mensagem das CLIs), CR-02 → T05; M-01..M-05 sem task. | AUTO-06 |
| DEC-A07 | Desvio da T01 sobre DEC-04/DEC-05: contratos assíncronos; o serviço devolve `ResultadoClienteMcp` e o Comando escreve no console (`SaidaClienteMcp`). TechSpec não editada. | AUTO-07 |
| DEC-A08 | Ressalvas de `codereview_2`: corrigir M-02 (T06) e M-04 (T07); M-01, M-03, M-05 viram pendências aceitas. | AUTO-08 |
| DEC-A09 | HIL 3: aceite automático com `codereview_3` (`APROVADO COM RESSALVAS`, ressalvas destinadas em DEC-A08). Pendências aceitas: M-01, M-03, M-05 de `codereview_2`; aceite manual opcional do instalador não executado. | AUTO-09 |

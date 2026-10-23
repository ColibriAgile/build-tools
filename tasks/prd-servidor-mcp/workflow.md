# Workflow — servidor-mcp

## Estado inicial

- Base Git: `ac5c8a6320d4bb0900175216e7db13bd5bb0c98b` (branch `master`).
- Mudanças preexistentes não commitadas: `.gitignore` (modificado), `.claude/` (não rastreado). Criados na sessão de questionamento, antes deste fluxo: `CONTEXT.md`, `docs/adr/0001-servidor-mcp-no-mesmo-executavel-via-stdio.md`, `docs/adr/0002-modelo-de-seguranca-do-servidor-mcp.md`.
- Sessão coordenadora: `session_019B85p4JGytAfckYUy8j94D`.

## Decisões humanas

Origem: sessão de questionamento (`/grill-with-docs`) de 2026-10-23, respostas do usuário pela ferramenta de perguntas.

| ID | Decisão | Escopo |
| --- | --- | --- |
| DEC-H01 | Escopo: só os 7 Comandos da CLI; GitHub Actions fora. | PRD |
| DEC-H02 | Transporte stdio. | PRD, TechSpec |
| DEC-H03 | Servidor como novo comando `mcp` no mesmo executável. | TechSpec |
| DEC-H04 | 1 Tool por Comando + Tools de leitura. | PRD |
| DEC-H05 | Anotações MCP + Liberação de produção por flag (`mcp --permitir-producao`). | PRD |
| DEC-H06 | Segredos só por variável de ambiente. | PRD |
| DEC-H07 | Mensagens `[INFO]/[WARN]/[ERROR]` capturadas e devolvidas no resultado. | PRD |
| DEC-H08 | Resultado: JSON estruturado + resumo markdown. | PRD |
| DEC-H09 | Tools de leitura: `validar_assinatura`, `planejar_deploy`, `ler_manifesto`, `validar_scripts`; mais consulta de Dependências. | PRD |
| DEC-H10 | Senha do Pacote: parâmetro `usarSenha` + variável de ambiente. | PRD |
| DEC-H11 | Uma só chave de `.perm`, por variável de ambiente. | PRD |
| DEC-H12 | A flag bloqueia só `deploy` e `notificar_market` em `producao`. | PRD |
| DEC-H13 | Só caminhos absolutos. | PRD |
| DEC-H14 | Concorrência: Tools de ação uma por vez; Tools de leitura em paralelo. | PRD, TechSpec |
| DEC-H15 | `deploy` sem `simulado`; `planejar_deploy` cobre o caso. | PRD |
| DEC-H16 | Sem notificações de progresso na v1. | PRD |
| DEC-H17 | Dependências: só consulta, dentro de `ler_manifesto`; `ler_manifesto` lê Manifesto de origem e Manifesto expandido. | PRD |
| DEC-H18 | Nomes das Tools com underscore; documentação em `HELP_CLI.md` com exemplos. | PRD |
| DEC-H19 | Termos do `CONTEXT.md` e 2 ADRs aprovados. | PRD, TechSpec |
| DEC-H20 | Modo autônomo ativado: `/sdd-orquestrar-fluxo --modo auto`. Log em `decisoes-autonomas.md`. | Fluxo inteiro |

## Decisões autônomas

| ID | Decisão | Log |
| --- | --- | --- |
| DEC-A01 | HIL 0: nível `sdd-completo`. | AUTO-01 |
| DEC-A02 | Premissas de PRD (awsRegion, destino de gerar_perm, camelCase). | AUTO-02 |
| DEC-A03 | HIL 1: PRD aprovado. | AUTO-03 |
| DEC-A04 | Premissa: `notificar_market` singular; sem refatoração preparatória. | AUTO-04, AUTO-05 |
| DEC-A05 | HIL 2: TechSpec + tasks T01..T06 aprovadas; implementação e correções dentro do contrato autorizadas. | AUTO-06 |
| DEC-A06 | Ressalvas de `codereview_1`: corrigir CR-01 e CR-02; M-01 e M-02 viram pendências aceitas para decisão humana. | AUTO-07 |
| DEC-A07 | Aceite automático com `codereview_2` (`APROVADO COM RESSALVAS`, ressalvas destinadas por DEC-A06). | AUTO-08 |

## Eventos

- 2026-10-23: linha de base antes da T01 — `dotnet build` Release OK; `dotnet test --project BuildTools.Testes` (MTP nativo) descobre 0 testes (código 5, preexistente, fora do escopo). Rota de validação adotada: runner nativo do xUnit v3, `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll` → 331 testes, 0 falhas.

- 2026-10-23: revisão delegada `codereview_1` recebida — status `APROVADO COM RESSALVAS`, `Execução: revisor delegado`; worktree sem contaminação (só `codereview_1/` e checkpoints do coordenador).
- 2026-10-23: correção do evento da linha de base — `dotnet test BuildTools.Testes/BuildTools.Testes.csproj` (caminho posicional) descobre e executa 423 testes (revisão `codereview_1`). O 0 da linha de base veio da forma `dotnet test --project ...`; as duas rotas foram usadas na validação.
- 2026-10-23: correções T07 (CR-01) e T08 (CR-02) concluídas em `codereview_1/done/`; TechSpec alinhada ao RF-16 na linha do contrato `AnaliseScriptsMcp` (DEC-A06, hash atualizado no checkpoint). Hash de `tasks.md` atualizado: só seções mutáveis mudaram (limitação apontada em `codereview_1`).
- 2026-10-23: re-revisão delegada `codereview_2` recebida — `APROVADO COM RESSALVAS`, `Execução: revisor delegado`, nenhum achado novo; CR-01 e CR-02 resolvidos; worktree sem contaminação. Linha DEC-A06 movida para a tabela de decisões (limitação de `codereview_2`).

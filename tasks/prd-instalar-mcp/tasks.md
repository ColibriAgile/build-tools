# Plano de implementação — Instalação do servidor MCP

## Fontes estáveis

- PRD: `tasks/prd-instalar-mcp/prd.md`
- TechSpec: `tasks/prd-instalar-mcp/techspec.md`

## Grafo de dependências

| ID | Entrega | Depende de | Desbloqueia |
| --- | --- | --- | --- |
| T01 | Serviços de instalação com testes | — | T02 |
| T02 | Comandos `mcp-instalar`/`mcp-remover`, registros e documentação | T01 | T03 |
| T03 | Instalador Inno chama os comandos | T02 | — |

## Matriz de rastreabilidade

| ID de origem | Seção da fonte | Obrigação | Tarefas | Evidência ou teste |
| --- | --- | --- | --- | --- |
| RF-01, RF-05, RF-09 | `prd.md#requisitos-funcionais` | Registro idempotente, sem segredos | T01 | TC-04 |
| RF-02, RF-04 | idem | Linha do servidor, produção opcional | T01, T02 | TC-01, TC-06 |
| RF-03, RF-06, RF-07, RF-08 | idem | Clientes, ausência, falha, remoção | T01, T02 | TC-04, TC-05, TC-06 |
| RF-10 | idem | Instalador | T03 | TC-08 |
| RF-11 | idem | Documentação | T02 | revisão |
| RNF-01, RNF-02 | `prd.md#requisitos-não-funcionais` | Injeção, `.cmd`, espaços | T01 | TC-02, TC-03 |
| RNF-03, RNF-04 | idem | Regressão, publish | T02 | TC-07 |

## Tarefas

- [T01 — Serviços de instalação do MCP](done/task_01.md): serviços e testes.
- [T02 — Comandos `mcp-instalar` e `mcp-remover`](done/task_02.md): CLI, registros e documentação.
- [T03 — Instalador registra e remove o servidor MCP](done/task_03.md): `.iss`.

## Gate de cobertura

- Cobertura: pass — RF-01..RF-11, RNF-01..RNF-04.
- Rastreabilidade: pass.
- Dependências: pass — cadeia T01 → T02 → T03.
- Atomicidade: pass.
- Executabilidade: pass.
- Perfil de validação: pass — E2E omitido; testes não chamam CLIs reais.
- Idempotência: pass.

## Premissas e pendências

- Premissa: AUTO-02.
- Pendente: nenhum.
- Ambiente necessário: ISCC para compilar o `.iss` (opcional; ausência vira limitação).

## Estado

- [x] T01 — concluída
- [x] T02 — concluída
- [x] T03 — concluída

## Problemas e soluções

- T03: o `DeleteFile` do exe em `usUninstall` rodava antes do `[UninstallRun]`; movido para `usPostUninstall` (AUTO-05, DEC-A05).

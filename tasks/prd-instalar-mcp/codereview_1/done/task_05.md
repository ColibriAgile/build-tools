# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-instalar-mcp/codereview_1/codereview.md`
2. Este arquivo

Use a versão do relatório já carregada; recupere contratos e código pertinentes depois. Esta ordem não garante cache hit do host.

---

# T05 — Registrar o desvio das DEC-04 e DEC-05 como decisão

## Resultado

O desvio da T01 (contratos assíncronos; o Comando escreve no console, não o serviço) tem decisão própria em `decisoes-autonomas.md` e em `workflow.md`. Uma correção ou re-revisão não move a saída de volta ao serviço.

## Dependências e limites

- Depende de: —
- Desbloqueia: —
- Dentro do escopo: 1 entrada `AUTO-NN` e 1 linha `DEC-A07` em `workflow.md`.
- Fora do escopo: código; edição de `techspec.md` (manter o hash aprovado).

## Rastreabilidade

| Origem | Seção | Achado coberto |
| --- | --- | --- |
| codereview_1/CR-02 | `codereview.md#achados` | Desvio das DEC-04/DEC-05 só no handoff da T01 |

## Requisitos

- A decisão cita: `IInstaladorMcpService.InstalarAsync`/`RemoverAsync` e `IExecutorProcessos.ExecutarAsync` assíncronos (evita `.Result`, QA-01); o serviço devolve `ResultadoClienteMcp` e `SaidaClienteMcp.Exibir` escreve no console (respeita `--silencioso` e `--sem-cor` como os outros Comandos); fonte `done/task_01.md#Handoff`.
- Proveniência `autonoma`, conforme `modo-autonomo.md`.

## Contexto a recuperar sob demanda

- Código: `done/task_01.md#Handoff` — razão do desvio.

## Trabalho

- [x] T05.1 Acrescentar a entrada `AUTO-NN` em `decisoes-autonomas.md`.
- [x] T05.2 Acrescentar a linha `DEC-A07` em `workflow.md#decisões-autônomas`.

## Critérios de aceite

- `workflow.md` e `decisoes-autonomas.md` têm a decisão com a razão e a fonte.
- `techspec.md` sem mudança (sha256 igual ao aprovado).

## Verificação

- Unitário: não se aplica.
- Integração: não se aplica.
- E2E: omitido por política desktop .NET.
- Manual: leitura dos 2 registros.
- Dependência de ambiente: nenhuma.
- Comandos: `sha256sum tasks/prd-instalar-mcp/techspec.md`
- Evidência esperada: hash `e315b905…` igual ao de `approved_sources`.

## Arquivos afetados

- Modificar: `tasks/prd-instalar-mcp/decisoes-autonomas.md`, `tasks/prd-instalar-mcp/workflow.md`.

## Observabilidade e recuperação

- Sinal operacional: não se aplica.
- Recuperação: remover as 2 entradas.

## Handoff

> Atualizado por `sdd-executar-correcoes` durante a implementação.

- Resultado produzido: entrada `AUTO-07` em `decisoes-autonomas.md` e linha `DEC-A07` em `workflow.md#decisões-autônomas`, com a razão e a fonte (`done/task_01.md#Handoff`).
- Arquivos alterados: `tasks/prd-instalar-mcp/decisoes-autonomas.md`, `tasks/prd-instalar-mcp/workflow.md`.
- Verificações: `sha256sum tasks/prd-instalar-mcp/techspec.md` → igual ao `approved_sources` (`e315b905…`); leitura dos 2 registros.
- Estado validado: artefatos da feature após T05; nenhum código alterado.
- Pendências: nenhuma.

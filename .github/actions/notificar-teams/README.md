# Notificar Teams Action

Esta action personalizada envia notificacoes de build para o Microsoft Teams via webhook, reaproveitando o mesmo contexto de artefatos e metadados usado na notificacao de Slack.

## Funcionalidades

- Resumo do build com status, branch, versao e titulo do commit
- Suporte a `workflow_run`, `push`, `pull_request` e `schedule`
- Link para build, commit e download publico do `.cmpkg` quando houver artefato disponivel
- Link para o workflow de deploy quando detectar build em branch `production` concluido com sucesso
- Aviso de build em andamento ("Na fila" / "Em execucao") quando disparada por `workflow_run` com `types: [requested]` ou `[in_progress]`; nesse caso nao baixa artefatos nem publica `.cmpkg`. Veja o exemplo de workflow em [notificar-slack](../notificar-slack/README.md#notificação-de-início-build-em-andamento)

## Inputs

### `webhook`

Obrigatorio. URL do webhook do Teams.

### `commit-title`

Obrigatorio. Titulo do commit a ser exibido na notificacao.

### `run-id`

Opcional. ID do workflow run de origem para baixar artefatos.

### `token`

Opcional. Token com permissao `actions:read` para baixar artefatos de outro run.

## Exemplo de uso

```yaml
- name: Notificar no Teams
  uses: ColibriAgile/build-tools/.github/actions/notificar-teams@master
  with:
    webhook: ${{ secrets.TEAMS_WEBHOOK }}
    commit-title: ${{ github.event.workflow_run.head_commit.message }}
```

## Formato da notificacao

A action usa `Adaptive Card`, com metadados e rodape em estilo mais discreto para ficar mais compacta no Teams.

## Requisitos

- Runner com `bash`, `sh`, `curl` e utilitarios GNU basicos
- Webhook do Teams configurado para receber o payload JSON
- Permissao `actions:read` para baixar artefatos quando a notificacao roda em `workflow_run`

## Observacoes

- O formato foi mantido separado do Slack porque o payload do Teams e diferente do Slack Blocks.
- A notificacao usa `Adaptive Card`, o que permite controlar melhor hierarquia visual do que `MessageCard` no Teams.
- O link de download continua publico, com a mesma estrategia atual: `gofile` com fallback para `temp.sh`.

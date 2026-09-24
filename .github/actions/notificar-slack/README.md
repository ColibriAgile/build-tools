# Notificar Slack Action

Esta action personalizada envia notificações formatadas para o Slack via webhook, com suporte a diferentes contextos de workflow do GitHub Actions.

## Funcionalidades

- 📱 **Notificações Rich**: Utiliza Slack Blocks para formatação avançada
- 🎨 **Status Visual**: Emojis coloridos baseados no resultado do job/workflow
- 🔄 **Contexto Inteligente**: Detecta automaticamente diferentes tipos de eventos (push, schedule, workflow_run)
- 👤 **Informações do Autor**: Inclui avatar e link do GitHub do autor
- 🔗 **Links Úteis**: Links diretos para commit, build, download público e repositório
- 🌿 **Suporte a Branch**: Exibe a branch onde o workflow está executando

## Inputs

### `webhook`

**Obrigatório** - URL do Slack Webhook para enviar a notificação.

### `commit-title`

**Obrigatório** - Título do commit que será exibido na notificação. Geralmente obtido através do título do commit ou mensagem personalizada.

### `run-id`

**Opcional** - ID do workflow run de origem para baixar artefatos (quando o workflow atual não é o mesmo que gerou os artefatos). Em workflows disparados por `workflow_run`, o action usa automaticamente o run de origem.

### `token`

**Opcional** - Token do GitHub com permissão `actions:read` para baixar os artefatos do run de origem. Caso não seja informado, o action utiliza automaticamente `${{ github.token }}` disponibilizado pelo workflow.

## Contextos Suportados

### 1. Contexto Traditional (push, pull_request, schedule)

- Utiliza variáveis padrão do GitHub Actions como `github.sha`, `github.actor`, etc.
- Ideal para workflows disparados diretamente por eventos do repositório

### 2. Contexto workflow_run

- Especial para workflows disparados por outros workflows
- Utiliza variáveis do evento `workflow_run` para obter informações corretas
- Mantém a rastreabilidade entre workflows relacionados

## Exemplo de Uso

### Uso Básico

```yaml
- name: Notificar sucesso no Slack
  uses: ColibriAgile/build-tools/.github/actions/notificar-slack@master
  with:
    webhook: ${{ secrets.SLACK_WEBHOOK }}
    commit-title: ${{ github.event.head_commit.message }}
```

### Uso em Workflow com workflow_run

```yaml
name: Notificar Deploy
on:
  workflow_run:
    workflows: ["Build e Deploy"]
    types: [completed]

jobs:
  notify:
    runs-on: ubuntu-latest
    steps:
      - name: Checkout
        uses: actions/checkout@v4
        
      - name: Notificar resultado
        uses: ColibriAgile/build-tools/.github/actions/notificar-slack@master
        with:
          webhook: ${{ secrets.SLACK_WEBHOOK_DEPLOY }}
          commit-title: "Deploy realizado com sucesso"
```

### Uso com Título Personalizado

```yaml
- name: Notificar release
  uses: ColibriAgile/build-tools/.github/actions/notificar-slack  @master
  with:
    webhook: ${{ secrets.SLACK_WEBHOOK }}
    commit-title: "Nova versão ${{ github.event.release.tag_name }} publicada"
```

## Formato da Notificação

A notificação no Slack segue este formato:

```text
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

🟢 meu-repositorio   `main`

**Título do Commit ou Workflow**

**Workflow:** #42  **Commit:** abc1234  **Publicado por:** 👤 usuario  🌎 Download Público
```

## Status e Emojis

- `success` 🟢 — Workflow executado com sucesso
- `failure` 🔴 — Workflow falhou
- `cancelled` ⭕ — Workflow foi cancelado
- `requested`/`queued`/`waiting`/`pending` ⏳ — Workflow na fila (_Na fila_)
- `in_progress` 🔵 — Workflow em execução (_Em execução_)
- `outros` ⚪ — Status desconhecido

## Notificação de início (build em andamento)

Em workflows disparados por `workflow_run` com `types: [requested]` ou `[in_progress]`, o run de origem ainda não terminou. Nesse caso a action:

- usa o `status` do run (a `conclusion` só existe ao final) para montar o card ⏳ / 🔵;
- não baixa artefatos nem procura/publica `.cmpkg`;
- não exibe o link de Deploy (ele só aparece em build `production` concluído com `success`).

Para receber o aviso de início de builds demorados, adicione ao repositório um workflow separado (além do `notificar-chat.yml`, que continua enviando o card final):

```yaml
name: Notificar Início

on:
  workflow_run:
    workflows:
      - Build production
    types:
      - in_progress   # ou "requested" para avisar já ao entrar na fila

jobs:
  notificar:
    uses: ColibriAgile/build-tools/.github/workflows/chats.yml@master
    with:
      commit-title: ${{ github.event.workflow_run.head_commit.message }}
    secrets: inherit
```

> `in_progress` pode disparar mais de uma vez em workflows com vários jobs (um card por job iniciado).

## Tipos de Evento

### Push/Pull Request

- **Título**: Primeira linha da mensagem do commit
- **Rodapé**: "Publicado por:"

### Schedule

- **Título**: Nome do workflow
- **Rodapé**: "Agendado"

### Outros Eventos

- **Título**: Nome do workflow  
- **Rodapé**: "Executado por:"

## Configuração do Webhook

1. Crie um Slack App em <https://api.slack.com/apps>
2. Ative Incoming Webhooks
3. Crie um webhook para o canal desejado
4. Adicione a URL como secret no repositório GitHub

```yaml
# Exemplo de configuração de secrets
SLACK_WEBHOOK: https://hooks.slack.com/services/T00000000/B00000000/XXXXXXXXXXXXXXXXXXXXXXXX
```

## Requisitos

- GitHub Actions environment
- Slack webhook configurado
- Shell `sh` disponível (padrão em runners Ubuntu/macOS)
- `GITHUB_TOKEN` com permissão `actions:read` (padrão) para baixar artefatos de outro run quando necessário

## Limitações

- Utiliza shell `sh`, portanto é compatível principalmente com runners Linux/macOS
- Requer acesso à internet para envio da notificação
- Depende da disponibilidade da API do Slack
- O link de download é público (qualquer pessoa com o link consegue baixar)
- O provider primário de upload é `https://upload.gofile.io/uploadfile`, usando o `downloadPage` público retornado pelo JSON da API
- Se o Gofile falhar, a action usa fallback automático para `https://temp.sh/upload`
- No fallback `temp.sh`, a action tenta configurar `Max-Downloads: 100` no upload para reduzir bloqueios por limite de download (se o serviço suportar esse header)
- O payload do Slack envia `unfurl_links: false` e `unfurl_media: false` para evitar que o Slack faça pré-busca do link (o que pode consumir downloads)

## Desenvolvimento

Esta action é implementada como uma **composite action** usando shell script, tornando-a:

- ✅ Leve e rápida
- ✅ Sem dependências externas  
- ✅ Fácil de manter e customizar
- ✅ Compatible com qualquer runner Unix-like

## Troubleshooting

### Notificação não enviada

- Verifique se o webhook URL está correto
- Confirme se o secret está configurado corretamente
- Verifique os logs do workflow para mensagens de erro do curl

### Formatação incorreta

- Certifique-se de que `commit-title` não contém caracteres especiais que quebrem o JSON
- Verifique se as variáveis do GitHub Actions estão disponíveis no contexto
- Caso o link de download não apareça, confirme que há ao menos um arquivo `.cmpkg` dentro dos artefatos baixados (o `download-artifact` extrai o artefato no workspace) e que o token configurado possui permissão de leitura (`actions:read`) para baixar esses artefatos

### Upload para link público falha

- Se aparecer warning de falha no provider primário `gofile`, a action tentará fallback para `temp.sh`
- Se também falhar em `temp.sh`, pode ser indisponibilidade do serviço ou bloqueio de rede (firewall/DNS) no runner
- Mesmo com falha de upload, a notificação no Slack deve ser enviada (apenas sem o link público)

### Contexto workflow_run

- Para workflows disparados por `workflow_run`, certifique-se de que as permissões estão corretas
- O token padrão pode precisar de permissões adicionais dependendo do contexto

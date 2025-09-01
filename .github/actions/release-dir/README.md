# Release Diretório Action

Action personalizada para criar releases de diretórios específicos com compactação automática e gerenciamento de versões.

## Funcionalidades

- ✅ Verifica se o diretório especificado existe com mensagens informativas
- 📦 Compacta o conteúdo do diretório usando 7-Zip com instalação automática
- � Exibe informações sobre o tamanho do arquivo gerado
- �🔧 Upload de artefatos na branch `master` (sem compressão adicional)
- 🚀 Criação de releases no GitHub na branch `production` com notas automáticas
- 🗑️ Limpeza automática de releases antigos
- 📋 Listagem detalhada do conteúdo do diretório com tamanhos dos arquivos

## Inputs

| Input | Descrição | Obrigatório | Padrão |
|-------|-----------|-------------|---------|
| `versao` | Versão do release | ✅ Sim | - |
| `caminho` | Caminho do diretório a ser liberado | ✅ Sim | - |
| `tag-prefix` | Prefixo da tag a ser criada | ❌ Não | `''` |
| `keep-latest` | Número de releases a manter | ❌ Não | `'5'` |
| `repo-key` | Token de acesso ao repositório | ✅ Sim | - |

## Comportamento por Branch

### Branch `master`

- Cria artefato com o arquivo compactado
- Retenção de 2 dias para o artefato

### Branch `production`

- Cria release público no GitHub
- Anexa o arquivo compactado ao release
- Remove releases antigos mantendo apenas os últimos especificados

### Outras branches

- Apenas compacta e lista o conteúdo (útil para testes)

## Exemplo de Uso

```yaml
name: Deploy Release

on:
  push:
    branches: [master, production]

jobs:
  release:
    runs-on: ubuntu-latest
    steps:
      - name: Checkout
        uses: actions/checkout@v4

      - name: Release do diretório dist
        uses: ./.github/actions/release-dir
        with:
          versao: '1.2.3'
          caminho: 'dist'
          tag-prefix: 'v'
          keep-latest: '10'
          repo-key: ${{ secrets.GITHUB_TOKEN }}
```

## Pré-requisitos

- 7-Zip será instalado automaticamente se não estiver disponível
- Token `GITHUB_TOKEN` com permissões para criar releases e gerenciar artefatos

## Estrutura de Arquivos Gerados

- **Arquivo ZIP**: `{caminho}_{versao}.zip`
- **Tag do Release**: `{tag-prefix}{versao}`
- **Nome do Release**: `{nome-do-repo} v{versao}`

## Notas Técnicas

- A action utiliza PowerShell como shell padrão
- O 7-Zip é instalado automaticamente via `winget` com parâmetros silent
- Arquivos zip existentes são removidos antes da criação de novos
- Exibe informações de progresso e tamanho dos arquivos
- Releases são criados apenas na branch `production` com notas automáticas
- Artefatos são criados apenas na branch `master` sem compressão adicional
- A limpeza de releases antigos preserva as tags (apenas remove os releases)
- Listagem de arquivos inclui tamanhos formatados (B, KB, MB)

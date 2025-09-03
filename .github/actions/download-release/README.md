# Download Release Action

Esta action GitHub permite fazer download de artefatos de releases de qualquer repositório GitHub, com opção de filtrar por prefixo de tag ou baixar o último release publicado.

## Características

- ✅ Download do último release ou filtrado por prefixo de tag
- ✅ Suporte a qualquer repositório público ou privado (com token adequado)
- ✅ Busca otimizada usando a API do GitHub (sem necessidade de clone)
- ✅ Suporte a múltiplos arquivos por release
- ✅ Configuração flexível do diretório de saída
- ✅ Listagem detalhada dos arquivos baixados com tamanhos
- ✅ Criação automática do diretório de saída
- ✅ Outputs informativos (tag baixada e contagem de arquivos)
- ✅ Tratamento robusto de erros com mensagens informativas

## Inputs

| Parâmetro | Descrição | Obrigatório | Padrão |
|-----------|-----------|-------------|--------|
| `token` | Token de autenticação do GitHub | ✅ | - |
| `repository` | Nome do repositório (formato: 'owner/repo') | ✅ | - |
| `tag-prefix` | Prefixo da tag do release para filtrar | ❌ | '' |
| `output-path` | Caminho de saída para os artefatos | ❌ | './pacote' |

## Outputs

| Output | Descrição |
|--------|-----------|
| `tag` | Tag do release que foi baixado |
| `files-count` | Número de arquivos baixados |

## Comportamento

### Com `tag-prefix` especificado

1. Busca todos os releases do repositório
2. Filtra releases cujas tags começam com o prefixo informado
3. Seleciona o release mais recente que corresponde ao filtro
4. Faz download de todos os artefatos desse release

### Sem `tag-prefix` (vazio)

1. Faz download do último release publicado
2. Baixa todos os artefatos disponíveis

## Exemplos de Uso

### Exemplo 1: Download do último release

```yaml
- name: Baixar último release
  uses: ./.github/actions/download-release
  with:
    token: ${{ secrets.GITHUB_TOKEN }}
    repository: 'ColibriAgile/ColibriLock'
    output-path: './downloads'
```

### Exemplo 2: Download com filtro por prefixo

```yaml
- name: Baixar release v2.x
  uses: ./.github/actions/download-release
  with:
    token: ${{ secrets.GITHUB_TOKEN }}
    repository: 'ColibriAgile/ColibriLock'
    tag-prefix: 'v2.'
    output-path: './releases/v2'
```

### Exemplo 3: Usando outputs da action

```yaml
- name: Baixar release
  id: download
  uses: ./.github/actions/download-release
  with:
    token: ${{ secrets.GITHUB_TOKEN }}
    repository: 'ColibriAgile/ColibriLock'
    tag-prefix: 'v1.'
    output-path: './artifacts'

- name: Processar informações do download
  run: |
    echo "Tag baixada: ${{ steps.download.outputs.tag }}"
    echo "Arquivos baixados: ${{ steps.download.outputs.files-count }}"
    
    if [ "${{ steps.download.outputs.files-count }}" -gt "0" ]; then
      echo "Download realizado com sucesso!"
    else
      echo "Nenhum arquivo foi baixado"
      exit 1
    fi
```

### Exemplo 4: Download em workflow completo

```yaml
- name: Baixar release
  id: download
  uses: ./.github/actions/download-release
  with:
    token: ${{ secrets.GITHUB_TOKEN }}
    tag-prefix: 'v1.'
    output-path: './artifacts'

- name: Processar informações do download
  run: |
    echo "Tag baixada: ${{ steps.download.outputs.tag }}"
    echo "Arquivos baixados: ${{ steps.download.outputs.files-count }}"
    
    if [ "${{ steps.download.outputs.files-count }}" -gt "0" ]; then
      echo "Download realizado com sucesso!"
    else
      echo "Nenhum arquivo foi baixado"
      exit 1
    fi
```

```yaml
name: Deploy com Download de Release

on:
  workflow_dispatch:
    inputs:
      repository:
        description: 'Repositório (owner/repo)'
        required: true
        default: 'ColibriAgile/ColibriLock'
      version_prefix:
        description: 'Prefixo da versão (ex: v1.0)'
        required: false

jobs:
  download-and-deploy:
    runs-on: ubuntu-latest
    steps:
      - name: Checkout código
        uses: actions/checkout@v4

      - name: Baixar artefatos do release
        uses: ./.github/actions/download-release
        with:
          token: ${{ secrets.GITHUB_TOKEN }}
          repository: ${{ github.event.inputs.repository }}
          tag-prefix: ${{ github.event.inputs.version_prefix }}
          output-path: './build-artifacts'

      - name: Processar arquivos baixados
        run: |
          echo "Arquivos baixados:"
          ls -la ./build-artifacts/
          
      - name: Deploy
        run: |
          # Seus comandos de deploy aqui
          echo "Executando deploy..."
```

### Exemplo 5: Download de múltiplos repositórios

```yaml
- name: Baixar ColibriLock
  uses: ./.github/actions/download-release
  with:
    token: ${{ secrets.GITHUB_TOKEN }}
    repository: 'ColibriAgile/ColibriLock'
    tag-prefix: 'v6.'
    output-path: './artifacts/lock'

- name: Baixar ColibriDB
  uses: ./.github/actions/download-release
  with:
    token: ${{ secrets.GITHUB_TOKEN }}
    repository: 'ColibriAgile/ColibriDB'
    output-path: './artifacts/db'
```

## Como a Action Funciona

### Fluxo com Prefixo de Tag

```mermaid
graph TD
    A[Início] --> B{tag-prefix informado?}
    B -->|Sim| C[Buscar releases via API]
    C --> D[Filtrar por prefixo]
    D --> E[Ordenar por data]
    E --> F[Selecionar mais recente]
    F --> G[Download dos artefatos]
    B -->|Não| H[Download do último release]
    H --> I[Download dos artefatos]
    G --> J[Listar arquivos baixados]
    I --> J
    J --> K[Fim]
```

### Estrutura de Saída

Após a execução, os arquivos serão organizados no diretório especificado:

```text
output-path/
├── arquivo1.zip (2.5 MB)
├── arquivo2.exe (15.3 MB)
├── arquivo3.tar.gz (856 KB)
└── subdir/
    └── config.json (1.2 KB)
```

A action exibirá um resumo detalhado:

```text
📋 Arquivos baixados em './downloads':
==================================================
📄 ColibriLock_6.6.1.12.zip (15.23 MB)
📄 checksums.txt (256 B)
==================================================
✅ Total: 2 arquivo(s) - 15.23 MB
```

## Dependências

Esta action utiliza:

- [robinraju/release-downloader@v1](https://github.com/robinraju/release-downloader) - Para download dos artefatos
- GitHub CLI (`gh`) - Para busca via API
- PowerShell - Para lógica de filtros e listagem

## Casos de Uso Comuns

### 1. CI/CD com Versionamento Semântico

```yaml
# Baixar última versão major v2.x
tag-prefix: 'v2.'
```

### 2. Download de Builds Específicos

```yaml
# Baixar builds de produção
tag-prefix: 'prod-'
```

### 3. Artifacts para Testes

```yaml
# Baixar builds de development
tag-prefix: 'dev-'
output-path: './test-artifacts'
```

## Tratamento de Erros

A action falha nos seguintes casos:

- Token inválido ou sem permissões
- Nenhuma tag encontrada com o prefixo especificado
- Release não possui artefatos
- Problemas de rede durante o download

## Limitações

- Requer permissões de leitura no repositório
- Downloads grandes podem atingir limites de timeout
- Filtro por prefixo usa correspondência simples (não regex)

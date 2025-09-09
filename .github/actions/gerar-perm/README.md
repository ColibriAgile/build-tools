# Gerar Arquivos .perm

Esta action automatiza a geração de arquivos `.perm` criptografados a partir de arquivos `.yml` utilizando o BuildTools.

## Descrição

A action baixa automaticamente a versão mais recente do `BuildTools.exe` do repositório ColibriAgile/build-tools e executa o comando `gerar-perm` para criptografar arquivos de configuração. É ideal para pipelines CI/CD que precisam gerar arquivos de configuração criptografados de forma automatizada.

## Funcionalidades

- ✅ Baixa automaticamente a versão mais recente do BuildTools
- ✅ Gera arquivos `.perm` criptografados usando AES
- ✅ Suporte a arquivos individuais ou máscaras de arquivo
- ✅ Configuração flexível de pasta de destino
- ✅ Opções de controle de saída (silencioso, sem cores, formato de resumo)
- ✅ Outputs com informações dos arquivos gerados

## Inputs

| Input | Descrição | Obrigatório | Padrão |
|-------|-----------|-------------|--------|
| `source` | Caminho para um arquivo .yml ou máscara tipo 'pasta/*.yml' | ✅ | - |
| `key` | Chave string para criptografia dos arquivos | ✅ | - |
| `destination` | Pasta de destino para os arquivos .perm | ❌ | Diretório atual |
| `silent` | Executa o comando de forma silenciosa (true/false) | ❌ | `false` |
| `no-color` | Desabilita cores ANSI na saída (true/false) | ❌ | `false` |
| `summary` | Formato do resumo (nenhum, console, markdown) | ❌ | `console` |
| `extras` | Parâmetros extras para o BuildTools | ❌ | - |
| `token` | PAT para acessar o repositório | ✅ | - |

## Outputs

| Output | Descrição |
|--------|-----------|
| `perm-files-count` | Número de arquivos .perm gerados |
| `perm-files-list` | Lista dos arquivos .perm gerados (separados por vírgula) |
| `destination-folder` | Pasta onde os arquivos .perm foram gerados |

## Exemplo de uso básico

```yaml
- name: Gerar arquivos .perm
  uses: ./.github/actions/gerar-perm
  with:
    source: 'config/*.yml'
    key: 'minha-chave-secreta'
    token: ${{ secrets.GITHUB_TOKEN }}
```

## Exemplo com pasta de destino

```yaml
- name: Gerar arquivos .perm para produção
  uses: ./.github/actions/gerar-perm
  with:
    source: 'config/production.yml'
    key: ${{ secrets.ENCRYPTION_KEY }}
    destination: 'dist/config'
    token: ${{ secrets.GITHUB_TOKEN }}
```

## Exemplo com opções avançadas

```yaml
- name: Gerar arquivos .perm (silencioso)
  uses: ./.github/actions/gerar-perm
  with:
    source: 'configs/*.yml'
    key: ${{ secrets.CONFIG_KEY }}
    destination: 'output'
    silent: 'true'
    no-color: 'true'
    summary: 'markdown'
    token: ${{ secrets.GITHUB_TOKEN }}
  id: gerar-config

- name: Exibir resultado
  run: |
    echo "Arquivos gerados: ${{ steps.gerar-config.outputs.perm-files-count }}"
    echo "Lista: ${{ steps.gerar-config.outputs.perm-files-list }}"
    echo "Pasta: ${{ steps.gerar-config.outputs.destination-folder }}"
```

## Exemplo com workflow matrix

```yaml
strategy:
  matrix:
    environment: [dev, staging, prod]

steps:
- name: Gerar arquivos .perm para ${{ matrix.environment }}
  uses: ./.github/actions/gerar-perm
  with:
    source: 'config/${{ matrix.environment }}/*.yml'
    key: ${{ secrets[format('{0}_ENCRYPTION_KEY', matrix.environment)] }}
    destination: 'dist/${{ matrix.environment }}'
    token: ${{ secrets.GITHUB_TOKEN }}
```

## Dependências

- **BuildTools.exe**: Baixado automaticamente da release mais recente
- **PowerShell**: Para execução dos scripts
- **robinraju/release-downloader@v1**: Para download do BuildTools

## Notas importantes

- A chave de criptografia deve ser mantida como secret no repositório
- O token é necessário para acessar as releases do repositório ColibriAgile/build-tools
- Os arquivos `.perm` gerados usam criptografia AES compatível com implementações Python
- A action falha se nenhum arquivo `.perm` for gerado

## Troubleshooting

### Erro: "Nenhum arquivo .perm encontrado"

- Verifique se os arquivos de origem especificados em `source` existem
- Confirme se a chave de criptografia está correta
- Verifique se há permissões de escrita na pasta de destino

### Erro: "BuildTools.exe retornou código de saída não zero"

- Verifique os logs detalhados para identificar o erro específico
- Confirme se os parâmetros de entrada estão corretos
- Verifique se o formato dos arquivos `.yml` de origem está válido

### Erro: "Falha no download do BuildTools.exe"

- Verifique se o token tem permissões para acessar o repositório
- Confirme se há conectividade com o GitHub
- Verifique se existe uma release disponível no repositório ColibriAgile/build-tools

# Validar Arquivos

Esta action valida a existência de uma lista de arquivos e opcionalmente aborta a execução em caso de arquivos não encontrados.

## Descrição

A action `validar-arquivos` permite verificar se um conjunto de arquivos existe no sistema de arquivos. É útil para validar dependências, artefatos ou qualquer arquivo necessário antes de prosseguir com outras etapas do workflow.

## Entradas (Inputs)

| Nome | Descrição | Obrigatório | Padrão |
|------|-----------|-------------|--------|
| `files` | Lista de arquivos para validar, separados por quebra de linha ou ponto e vírgula | ✅ Sim | - |
| `abort-on-error` | Se deve abortar a action em caso de arquivo não encontrado (`true`/`false`) | ❌ Não | `false` |
| `base-path` | Caminho base para resolução de caminhos relativos | ❌ Não | `.` |

## Saídas (Outputs)

| Nome | Descrição |
|------|-----------|
| `all-files-exist` | Indica se todos os arquivos existem (`true`/`false`) |
| `missing-files-count` | Número de arquivos não encontrados |
| `existing-files-count` | Número de arquivos encontrados |

## Formato dos Arquivos

A entrada `files` aceita arquivos separados por:

- **Quebra de linha** (`\n`)
- **Ponto e vírgula** (`;`)

### Exemplos de formato

```yaml
# Usando quebra de linha
files: |
  arquivo1.txt
  pasta/arquivo2.dll
  ../outro/arquivo3.exe

# Usando ponto e vírgula
files: 'arquivo1.txt;pasta/arquivo2.dll;../outro/arquivo3.exe'
```

## Comportamento

### Caminhos

- **Caminhos absolutos**: São usados diretamente
- **Caminhos relativos**: São resolvidos em relação ao `base-path`
- O `base-path` padrão é o diretório de trabalho atual (`.`)

### Validação

- A action verifica se cada arquivo existe usando `Test-Path -PathType Leaf`
- Imprime `✅ OK` para arquivos encontrados
- Imprime `❌ ERRO` para arquivos não encontrados
- Mostra um resumo final com contadores

### Controle de Erro

- Se `abort-on-error=false` (padrão): continua execução mesmo com arquivos não encontrados
- Se `abort-on-error=true`: aborta a execução (exit 1) se algum arquivo não for encontrado

## Exemplos de Uso

### Exemplo 1: Validação simples sem abortar

```yaml
- name: Validar arquivos necessários
  uses: ./.github/actions/validar-arquivos
  with:
    files: |
      build/app.exe
      build/config.json
      docs/README.md
    abort-on-error: false
```

### Exemplo 2: Validação com abort em erro

```yaml
- name: Validar artefatos críticos
  uses: ./.github/actions/validar-arquivos
  with:
    files: 'release/installer.exe;release/checksums.txt'
    abort-on-error: true
    base-path: './output'
```

### Exemplo 3: Usando outputs para controle condicional

```yaml
- name: Validar arquivos opcionais
  id: validate-optional
  uses: ./.github/actions/validar-arquivos
  with:
    files: |
      docs/manual.pdf
      assets/logo.png
    abort-on-error: false

- name: Processar apenas se todos existem
  if: steps.validate-optional.outputs.all-files-exist == 'true'
  run: echo "Todos os arquivos opcionais estão disponíveis"

- name: Relatório de arquivos
  run: |
    echo "Arquivos encontrados: ${{ steps.validate-optional.outputs.existing-files-count }}"
    echo "Arquivos não encontrados: ${{ steps.validate-optional.outputs.missing-files-count }}"
```

### Exemplo 4: Validação em diferentes diretórios

```yaml
- name: Validar arquivos de build
  uses: ./.github/actions/validar-arquivos
  with:
    files: |
      MyApp.exe
      MyApp.dll
      config.xml
    base-path: './bin/Release'
    abort-on-error: true
```

## Casos de Uso

1. **Validação de Artefatos de Build**: Verificar se todos os arquivos esperados foram gerados
2. **Pré-requisitos de Deploy**: Garantir que todos os arquivos necessários existem antes do deploy
3. **Verificação de Dependências**: Validar se bibliotecas ou recursos externos estão disponíveis
4. **Controle de Quality Gate**: Abortar pipeline se arquivos críticos não forem encontrados
5. **Relatórios de Build**: Gerar informações sobre quais arquivos estão disponíveis

## Notas e Dicas

- A action normaliza todos os caminhos para evitar problemas com separadores de diretório
- Arquivos são validados individualmente, permitindo relatórios detalhados
- Use `abort-on-error=true` para arquivos críticos que impedem a continuação
- Use `abort-on-error=false` para arquivos opcionais e controle manual via outputs
- O output `all-files-exist` é útil para condições em steps subsequentes

## Troubleshooting

### Arquivo não encontrado com caminho aparentemente correto

- Verifique se o `base-path` está configurado corretamente
- Confirme se o arquivo existe no runner (pode ter sido gerado em step anterior)
- Use a action `listar-pasta` para verificar o conteúdo do diretório

### Erros de normalização de caminho

- Evite caracteres especiais nos nomes de arquivos
- Use barras normais (`/`) em vez de barras invertidas (`\`) para compatibilidade
- Verifique se não há espaços extras no início/fim dos nomes de arquivos

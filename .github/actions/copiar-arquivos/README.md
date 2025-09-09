# Action: Copiar Arquivos e Pastas

Copia arquivos e pastas de acordo com uma lista de mapeamentos no formato `source->target`. Suporta wildcards, validação de origem, limpeza de destino e múltiplos mapeamentos em uma única execução.

## Funcionalidades

- ✅ **Múltiplos mapeamentos**: Processa vários mapeamentos `source->target` em uma única execução
- 🔍 **Suporte a wildcards**: Permite uso de `*`, `?` e `[]` nos caminhos de origem
- 🛡️ **Validação opcional**: Verifica se origem existe antes da cópia
- 🧹 **Limpeza de destino**: Remove conteúdo da pasta de destino antes da cópia
- 📁 **Criação automática**: Cria diretórios de destino automaticamente
- 📊 **Relatórios detalhados**: Contabiliza arquivos, pastas e mapeamentos processados
- 🔄 **Sobrescrita configurável**: Controla se deve sobrescrever arquivos existentes

## Inputs

| Nome | Descrição | Obrigatório | Padrão |
|------|-----------|-------------|---------|
| `source-targets` | Lista de mapeamentos no formato `source->target`, separados por quebra de linha | ✅ | - |
| `validate-source` | Valida se arquivo/pasta de origem existe e interrompe com erro se não existir | ❌ | `true` |
| `overwrite` | Sobrescreve o destino se já existir | ❌ | `true` |
| `clean-target` | Limpa a pasta de destino antes da cópia (somente quando destino é pasta) | ❌ | `false` |

## Outputs

| Nome | Descrição |
|------|-----------|
| `files-copied` | Número total de arquivos copiados |
| `folders-copied` | Número total de pastas copiadas |
| `mappings-processed` | Número de mapeamentos processados com sucesso |

## Formatos de Mapeamento

### 1. Arquivo para Arquivo

```text
src/config.json->dist/config.json
```

### 2. Arquivo para Pasta

```text
src/app.exe->dist/
```

### 3. Pasta para Pasta

```text
src/assets->dist/assets
```

### 4. Conteúdo de Pasta para Pasta

```text
src/lib/->dist/dependencies/
```

### 5. Wildcards

```text
src/*.dll->dist/libs/
src/**/*.json->config/
```

## Exemplos de Uso

### Exemplo Básico - Cópia Simples

```yaml
- name: Copiar arquivos de configuração
  uses: ColibriAgile/build-tools/.github/actions/copiar-arquivos@master
  with:
    source-targets: |
      config/app.json->dist/config.json
      assets/logo.png->dist/assets/
      docs/README.md->dist/docs/
```

### Exemplo Avançado - Múltiplas Operações

```yaml
- name: Preparar distribuição
  id: copy-files
  uses: ColibriAgile/build-tools/.github/actions/copiar-arquivos@master
  with:
    source-targets: |
      build/Release/*.exe->dist/bin/
      config/*.json->dist/config/
      assets/icons/*->dist/assets/icons/
      docs/manual.pdf->dist/docs/
      libs/*.dll->dist/libs/
    validate-source: true
    overwrite: true
    clean-target: true

- name: Mostrar estatísticas
  run: |
    echo "Arquivos copiados: ${{ steps.copy-files.outputs.files-copied }}"
    echo "Pastas copiadas: ${{ steps.copy-files.outputs.folders-copied }}"
    echo "Mapeamentos processados: ${{ steps.copy-files.outputs.mappings-processed }}"
```

### Exemplo com Wildcards Avançados

```yaml
- name: Copiar bibliotecas e dependências
  uses: ColibriAgile/build-tools/.github/actions/copiar-arquivos@master
  with:
    source-targets: |
      **/*.dll->dist/libs/
      **/bin/Release/*.exe->dist/applications/
      config/**/*.json->dist/config/
      assets/**/*.png->dist/resources/images/
    validate-source: false
    clean-target: true
```

### Exemplo para Deploy Estruturado

```yaml
- name: Estruturar aplicação para deploy
  uses: ColibriAgile/build-tools/.github/actions/copiar-arquivos@master
  with:
    source-targets: |
      publish/MeuApp.exe->deploy/bin/
      config/production.json->deploy/config/app.json
      scripts/*.sql->deploy/database/
      assets/->deploy/wwwroot/
      docs/manual.pdf->deploy/docs/
      LICENSE->deploy/
    clean-target: true
    overwrite: true
```

### Exemplo para Backup e Versionamento

```yaml
- name: Backup de artefatos por versão
  uses: ColibriAgile/build-tools/.github/actions/copiar-arquivos@master
  with:
    source-targets: |
      dist/app.exe->backup/v${{ github.run_number }}/
      dist/config.json->backup/v${{ github.run_number }}/
      logs/build.log->backup/v${{ github.run_number }}/logs/
    validate-source: true
```

## Comportamentos Especiais

### Detecção Automática de Tipo de Destino

A action detecta automaticamente se o destino é um arquivo ou pasta:

- **Pasta**: Se termina com `/` ou `\`, se origem é pasta, ou se origem tem wildcards
- **Arquivo**: Em outros casos

### Wildcards Suportados

| Wildcard | Descrição | Exemplo |
|----------|-----------|---------|
| `*` | Qualquer caractere (exceto separador de caminho) | `*.dll` |
| `**` | Qualquer caractere incluindo separadores (recursivo) | `**/bin/**/*.exe` |
| `?` | Um único caractere | `config?.json` |
| `[...]` | Conjunto de caracteres | `file[123].txt` |

### Limpeza de Destino

Quando `clean-target: true`:

- Remove **todo** o conteúdo da pasta de destino antes da cópia
- Aplica-se apenas quando o destino é identificado como pasta
- Útil para garantir distribuições limpas

### Validação de Origem

Quando `validate-source: true` (padrão):

- Verifica se cada origem existe antes da cópia
- **Não** valida wildcards (permite padrões que podem não encontrar arquivos)
- Interrompe execução se origem específica não for encontrada

## Tratamento de Erros

A action falha nos seguintes casos:

1. **Formato inválido**: Mapeamento não segue padrão `source->target`
2. **Origem não encontrada**: Quando `validate-source: true` e origem específica não existe
3. **Erro de cópia**: Problemas de permissão ou espaço em disco
4. **Formato de entrada**: Lista de mapeamentos mal formatada

## Logs e Debugging

A action usa logging estruturado com grupos expansíveis:

```text
📋 Configurações da Action
📂 Processando: src/app.exe -> dist/bin/
✅ Arquivo copiado
📊 Resumo da Execução
```

Para debugging detalhado, verifique os logs agrupados no GitHub Actions.

## Limitações

- Não suporta cópia entre diferentes sistemas de arquivos remotos
- Wildcards complexos podem ter performance reduzida em diretórios muito grandes
- Permissões de arquivo são preservadas, mas podem causar conflitos em alguns cenários

## Casos de Uso Comuns

- **📦 Preparação de distribuição**: Organizar artefatos para release
- **🚀 Estruturação de deploy**: Preparar aplicação para publicação
- **📋 Backup seletivo**: Copiar arquivos específicos para backup
- **🔄 Reorganização**: Mover arquivos entre estruturas de pastas
- **📁 Agregação**: Reunir arquivos dispersos em local centralizado

---

**Nota**: Esta action é otimizada para operações de cópia em workflows de CI/CD, oferecendo controle granular e relatórios detalhados para automação eficiente.

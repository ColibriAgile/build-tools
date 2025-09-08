# Limpar Ambiente Action

Esta action remove recursivamente todos os arquivos e pastas especificadas para limpar o ambiente de trabalho do GitHub Actions.

## Funcionalidades

- ✅ Remove múltiplas pastas recursivamente
- ✅ Suporte a lista de pastas separadas por vírgula ou quebra de linha
- ✅ **[NOVO]** Exclusão seletiva de pastas e arquivos da limpeza
- ✅ Opção para criar pastas se não existirem antes de limpar
- ✅ Opção para continuar execução mesmo com erros
- ✅ Modo verbose para informações detalhadas
- ✅ Resumo completo da operação
- ✅ Tratamento robusto de erros

## Inputs

| Input | Descrição | Obrigatório | Padrão |
|-------|-----------|-------------|---------|
| `folders` | Lista de pastas para limpar (separadas por vírgula ou nova linha) | ✅ | - |
| `excludes` | Lista de pastas ou arquivos a serem excluídos da limpeza (separados por vírgula ou nova linha) | ❌ | `""` |
| `create-if-not-exist` | Criar a pasta se ela não existir | ❌ | `false` |
| `continue-on-error` | Continuar execução mesmo se ocorrer erro ao limpar alguma pasta | ❌ | `true` |
| `verbose` | Exibir informações detalhadas durante a limpeza | ❌ | `false` |

## Exemplos de Uso

### Exemplo Básico

```yaml
- name: Limpar workspace
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    folders: |
      dist
      build
      node_modules
```

### Exemplo com Exclusões

```yaml
- name: Limpar workspace preservando configurações
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    folders: |
      dist
      build
      temp
    excludes: |
      dist/config
      build/*.config
      temp/importante.txt
    verbose: true
```

### Exemplo com Múltiplas Pastas (separadas por vírgula)

```yaml
- name: Limpar arquivos temporários
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    folders: "temp, logs, cache, .tmp"
    excludes: "logs/important.log, cache/config.json"
```

### Exemplo com Variáveis de Ambiente

```yaml
- name: Limpar workspace anterior
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    folders: |
      ${{ env.PASTA_ORIGEM }}
      ${{ env.PASTA_DESTINO }}
      temp
    continue-on-error: true
    verbose: true
```

### Exemplo Avançado com Configurações Personalizadas

```yaml
- name: Limpeza completa do ambiente
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    folders: |
      dist
      build
      node_modules
      coverage
      .nyc_output
      logs
    excludes: |
      dist/production
      build/Release
      logs/sistema.log
      *.config
    continue-on-error: false  # Falha se não conseguir limpar alguma pasta
    verbose: true         # Informações detalhadas
```

### Exemplo com Caminhos Absolutos

```yaml
- name: Limpar pastas específicas
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    folders: |
      D:\temp\projeto
      C:\builds\artifacts
      ./local/cache
```

### Exemplo com Criação de Pastas

```yaml
- name: Limpar e garantir que pastas existam
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    folders: |
      dist
      build
      temp
    create-if-not-exist: true  # Cria as pastas se não existirem
    verbose: true
```

## Comportamento

### Exclusões Seletivas

O parâmetro `excludes` permite especificar pastas e arquivos que devem ser preservados durante a limpeza:

- **Exclusão de pasta inteira**: Se uma pasta está na lista de exclusões, ela é completamente ignorada na limpeza
- **Exclusão seletiva**: Se há exclusões configuradas, apenas os itens que não estão na lista de exclusões são removidos
- **Suporte a wildcards**: Aceita padrões como `*.config`, `temp*`, `build/Release/*`, etc.
- **Caminhos relativos e absolutos**: Funciona com ambos os tipos de caminho
- **Múltiplos separadores**: Use vírgula ou nova linha para separar múltiplas exclusões

### Tratamento de Erros

- **`continue-on-error: true`** (padrão): Se uma pasta não puder ser removida, o erro será registrado mas a execução continuará com as próximas pastas
- **`continue-on-error: false`**: Se uma pasta não puder ser removida, a action falhará imediatamente

### Criação de Pastas

- **`create-if-not-exist: false`** (padrão): Pastas inexistentes são ignoradas silenciosamente
- **`create-if-not-exist: true`**: Se uma pasta não existir, ela será criada antes de tentar limpá-la (útil para garantir que diretórios necessários existam após a limpeza)

### Modo Verbose

Quando `verbose: true`, a action exibirá:

- Configurações utilizadas
- Lista detalhada das pastas a serem processadas
- **Lista de exclusões configuradas**
- Status de cada operação de limpeza
- **Itens excluídos da limpeza**
- Emojis e cores para melhor visualização

### Resumo

Ao final da execução, a action sempre exibe:

- Total de pastas processadas
- Número de pastas limpas com sucesso
- **Número de exclusões aplicadas**
- Número de pastas que apresentaram erros (se houver)

## Casos de Uso Comuns

### Limpeza de Build Artifacts

```yaml
- name: Limpar artifacts de build anteriores
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    folders: |
      dist
      build
      out
      target
```

### Limpeza Seletiva Preservando Configurações

```yaml
- name: Limpar build preservando configurações de produção
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    folders: |
      dist
      build
      temp
    excludes: |
      dist/config/production.json
      build/Release
      *.config
      .env.production
```

### Limpeza de Dependencies

```yaml
- name: Limpar dependências para instalação limpa
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    folders: |
      node_modules
      package-lock.json
      yarn.lock
```

### Limpeza de Logs e Temporários

```yaml
- name: Limpar arquivos temporários preservando logs importantes
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    folders: |
      logs
      temp
      .tmp
      cache
    excludes: |
      logs/sistema.log
      logs/error.log
      temp/session-*
    continue-on-error: true
```

### Preparação de Estrutura de Diretórios

```yaml
- name: Limpar e preparar estrutura de build
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    folders: |
      dist
      build/output
      build/temp
      logs
    create-if-not-exist: true  # Garante que os diretórios existam após limpeza
    continue-on-error: false
```

## Notas Importantes

1. **Cuidado com Caminhos**: Certifique-se de que os caminhos especificados estão corretos, pois a remoção é irreversível
2. **Permissões**: A action precisa de permissões de escrita nas pastas especificadas
3. **Separadores**: Você pode usar vírgula (`,`) ou quebra de linha como separadores na lista de pastas e exclusões
4. **Espaços**: Espaços em branco ao redor dos nomes das pastas são automaticamente removidos
5. **Pastas Inexistentes**: Por padrão, pastas que não existem são ignoradas silenciosamente
6. **Criação de Pastas**: Quando `create-if-not-exist: true`, pastas inexistentes serão criadas antes da limpeza, garantindo que existam após o processo
7. **Estrutura de Diretórios**: Use `create-if-not-exist: true` quando precisar garantir que determinados diretórios existam após a limpeza (útil para estruturas de build)
8. **[NOVO] Exclusões Flexíveis**: O parâmetro `excludes` oferece máxima flexibilidade:
   - Use wildcards (`*.config`, `temp*`) para padrões
   - Combine caminhos relativos e absolutos
   - Exclua pastas inteiras ou arquivos específicos
   - A verificação de exclusões é case-insensitive por padrão
9. **[NOVO] Comportamento das Exclusões**:
   - Se uma pasta está na lista de exclusões, ela é completamente ignorada
   - Se há exclusões configuradas, a limpeza dentro das pastas torna-se seletiva
   - Exclusões têm prioridade sobre a limpeza (sempre preserva o que está excluído)

## Branding

- **Ícone**: trash-2 🗑️
- **Cor**: red ❤️

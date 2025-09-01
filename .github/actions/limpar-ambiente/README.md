# Limpar Ambiente Action

Esta action remove recursivamente todos os arquivos e pastas especificadas para limpar o ambiente de trabalho do GitHub Actions.

## Funcionalidades

- ✅ Remove múltiplas pastas recursivamente
- ✅ Suporte a lista de pastas separadas por vírgula ou quebra de linha
- ✅ Opção para continuar execução mesmo com erros
- ✅ Modo verbose para informações detalhadas
- ✅ Resumo completo da operação
- ✅ Tratamento robusto de erros

## Inputs

| Input | Descrição | Obrigatório | Padrão |
|-------|-----------|-------------|---------|
| `pastas` | Lista de pastas para limpar (separadas por vírgula ou nova linha) | ✅ | - |
| `continuar-erro` | Continuar execução mesmo se ocorrer erro ao limpar alguma pasta | ❌ | `true` |
| `verbose` | Exibir informações detalhadas durante a limpeza | ❌ | `false` |

## Exemplos de Uso

### Exemplo Básico

```yaml
- name: Limpar workspace
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    pastas: |
      dist
      build
      node_modules
```

### Exemplo com Múltiplas Pastas (separadas por vírgula)

```yaml
- name: Limpar arquivos temporários
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    pastas: "temp, logs, cache, .tmp"
```

### Exemplo com Variáveis de Ambiente

```yaml
- name: Limpar workspace anterior
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    pastas: |
      ${{ env.PASTA_ORIGEM }}
      ${{ env.PASTA_DESTINO }}
      temp
    continuar-erro: true
    verbose: true
```

### Exemplo Avançado com Configurações Personalizadas

```yaml
- name: Limpeza completa do ambiente
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    pastas: |
      dist
      build
      node_modules
      coverage
      .nyc_output
      logs
    continuar-erro: false  # Falha se não conseguir limpar alguma pasta
    verbose: true         # Informações detalhadas
```

### Exemplo com Caminhos Absolutos

```yaml
- name: Limpar pastas específicas
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    pastas: |
      D:\temp\projeto
      C:\builds\artifacts
      ./local/cache
```

## Comportamento

### Tratamento de Erros

- **`continuar-erro: true`** (padrão): Se uma pasta não puder ser removida, o erro será registrado mas a execução continuará com as próximas pastas
- **`continuar-erro: false`**: Se uma pasta não puder ser removida, a action falhará imediatamente

### Modo Verbose

Quando `verbose: true`, a action exibirá:

- Configurações utilizadas
- Lista detalhada das pastas a serem processadas
- Status de cada operação de limpeza
- Emojis e cores para melhor visualização

### Resumo

Ao final da execução, a action sempre exibe:

- Total de pastas processadas
- Número de pastas limpas com sucesso
- Número de pastas que apresentaram erros (se houver)

## Casos de Uso Comuns

### Limpeza de Build Artifacts

```yaml
- name: Limpar artifacts de build anteriores
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    pastas: |
      dist
      build
      out
      target
```

### Limpeza de Dependencies

```yaml
- name: Limpar dependências para instalação limpa
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    pastas: |
      node_modules
      package-lock.json
      yarn.lock
```

### Limpeza de Logs e Temporários

```yaml
- name: Limpar arquivos temporários
  uses: ColibriAgile/build-tools/.github/actions/limpar-ambiente@master
  with:
    pastas: |
      logs
      temp
      .tmp
      *.log
    continuar-erro: true
```

## Notas Importantes

1. **Cuidado com Caminhos**: Certifique-se de que os caminhos especificados estão corretos, pois a remoção é irreversível
2. **Permissões**: A action precisa de permissões de escrita nas pastas especificadas
3. **Separadores**: Você pode usar vírgula (`,`) ou quebra de linha como separadores na lista de pastas
4. **Espaços**: Espaços em branco ao redor dos nomes das pastas são automaticamente removidos
5. **Pastas Inexistentes**: Pastas que não existem são ignoradas silenciosamente

## Branding

- **Ícone**: trash-2 🗑️
- **Cor**: red ❤️

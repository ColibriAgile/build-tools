# Action: Limpar com Filtro

Remove arquivos e pastas vazias recursivamente com base em padrões de filtro fornecidos.

## 📋 Descrição

Esta action permite remover arquivos seletivamente usando padrões glob (wildcards) e depois limpa automaticamente as pastas que ficaram vazias. É útil para limpeza de artefatos de build, arquivos temporários, ou qualquer padrão específico de arquivos.

## 🔧 Inputs

| Nome | Descrição | Obrigatório | Padrão |
|------|-----------|-------------|---------|
| `patterns` | Lista de padrões de caminhos para remoção, separados por quebras de linha ou pipe (\|). Suporta wildcards: `*` (arquivos), `**` (recursivo). Ex: `**/bin/*.*` ou `temp/**\|*.log` | ✅ | - |
| `base-path` | Caminho base para execução da limpeza | ❌ | `.` |
| `continue-on-error` | Continuar execução mesmo se houver erros na remoção de arquivos | ❌ | `true` |
| `verbose` | Exibir informações detalhadas sobre a operação | ❌ | `false` |

## 📤 Outputs

| Nome | Descrição |
|------|-----------|
| `files-removed` | Número de arquivos removidos |
| `folders-removed` | Número de pastas vazias removidas |
| `success` | Indica se a operação foi bem-sucedida (`true`/`false`) |

## 🎯 Padrões de Filtro Suportados

### Wildcards
- `*` - Corresponde a qualquer sequência de caracteres (exceto separadores de diretório)
- `**` - Corresponde a qualquer sequência de caracteres incluindo separadores (busca recursiva)

### Exemplos de Padrões
```yaml
# Remover todos os arquivos .log
patterns: "*.log"

# Remover recursivamente arquivos em pastas bin
patterns: "**/bin/*.*"

# Múltiplos padrões (quebra de linha)
patterns: |
  **/bin/*.*
  **/obj/*.*
  temp/**
  *.tmp

# Múltiplos padrões (pipe)
patterns: "**/bin/*.*|**/obj/*.*|temp/**|*.tmp"
```

## 📝 Exemplos de Uso

### Uso Básico

```yaml
- name: Limpar arquivos temporários
  uses: ColibriAgile/build-tools/.github/actions/limpar-com-filtro@master
  with:
    patterns: |
      *.tmp
      *.log
      temp/**
```

### Limpeza de Build .NET

```yaml
- name: Limpar artefatos de build
  uses: ColibriAgile/build-tools/.github/actions/limpar-com-filtro@master
  with:
    patterns: |
      **/bin/*.*
      **/obj/*.*
      **/*.pdb
      **/*.xml
    base-path: ./src
    continue-on-error: true
```

### Limpeza com Tratamento de Erros

```yaml
- name: Limpar arquivos críticos
  id: limpar
  uses: ColibriAgile/build-tools/.github/actions/limpar-com-filtro@master
  with:
    patterns: "**/cache/**"
    continue-on-error: false
    verbose: true

- name: Verificar resultado
  run: |
    echo "Arquivos removidos: ${{ steps.limpar.outputs.files-removed }}"
    echo "Pastas removidas: ${{ steps.limpar.outputs.folders-removed }}"
    echo "Sucesso: ${{ steps.limpar.outputs.success }}"
```

### Limpeza Avançada com Multiple Padrões

```yaml
- name: Limpeza completa do workspace
  uses: ColibriAgile/build-tools/.github/actions/limpar-com-filtro@master
  with:
    patterns: |
      # Arquivos temporários
      *.tmp
      *.bak
      *~
      
      # Arquivos de build
      **/bin/*.*
      **/obj/*.*
      
      # Logs e cache
      **/*.log
      **/cache/**
      **/temp/**
      
      # Arquivos específicos do Windows
      **/desktop.ini
      **/Thumbs.db
    base-path: .
    verbose: true
```

## ⚠️ Notas Importantes

### Segurança

- **Cuidado com padrões muito amplos**: Padrões como `**/*.*` podem remover todos os arquivos do projeto
- **Teste primeiro**: Sempre teste os padrões em um ambiente seguro antes de usar em produção
- **Use `verbose: true`** para ver exatamente quais arquivos serão removidos

### Comportamento

- A action remove **primeiro os arquivos** que correspondem aos padrões
- **Depois remove as pastas vazias** recursivamente
- Se `continue-on-error: false`, a action falha no primeiro erro encontrado
- Se `continue-on-error: true`, registra warnings mas continua a execução

### Performance

- Para grandes volumes de arquivos, a operação pode demorar
- Use padrões específicos para melhorar a performance
- A remoção de pastas vazias é feita iterativamente até não haver mais pastas vazias

### Correção de Conflito de Parâmetros

- O parâmetro interno `VerboseMode` foi renomeado para evitar conflito com o parâmetro comum `-Verbose` do PowerShell
- Isso resolve erros como "A parameter with the name 'Verbose' was defined multiple times"

## 🐛 Troubleshooting

### Arquivos não sendo removidos
1. Verifique se o padrão está correto usando `verbose: true`
2. Confirme que os arquivos não estão em uso por outros processos
3. Verifique permissões de arquivo (especialmente no Windows)

### Erros de permissão
```yaml
# Use continue-on-error para pular arquivos bloqueados
- uses: ColibriAgile/build-tools/.github/actions/limpar-com-filtro@master
  with:
    patterns: "**/*.log"
    continue-on-error: true
```

### Debug de padrões
```yaml
# Use verbose para ver quais padrões estão sendo aplicados
- uses: ColibriAgile/build-tools/.github/actions/limpar-com-filtro@master
  with:
    patterns: "**/bin/*.*"
    verbose: true
```

## 📚 Referências

- [Padrões Glob](https://en.wikipedia.org/wiki/Glob_(programming))
- [PowerShell Get-ChildItem](https://docs.microsoft.com/en-us/powershell/module/microsoft.powershell.management/get-childitem)
- [GitHub Actions](https://docs.github.com/en/actions)

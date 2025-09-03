# Listar conteúdo da pasta

Esta GitHub Action lista o conteúdo de uma pasta com filtros personalizáveis e formata o resultado em uma tabela organizada.

## 📋 Funcionalidades

- ✅ Lista arquivos de uma pasta específica
- 🔍 Suporte a filtros de inclusão e exclusão com wildcards
- 🔄 Busca recursiva opcional
- 📊 Formatação em tabela com caminhos relativos e tamanhos em MB
- 📈 Estatísticas resumidas (total de arquivos e tamanho total)
- ❌ Tratamento de erros robusto

## 📥 Inputs

| Input | Descrição | Obrigatório | Padrão |
|-------|-----------|-------------|--------|
| `path` | Caminho da pasta para listar (relativo ao working directory) | ✅ | `.` |
| `include` | Máscara de inclusão (wildcards aceitos, ex: `*.txt`, `*.dll`) | ❌ | `*` |
| `exclude` | Máscara de exclusão (wildcards aceitos, ex: `*.tmp`, `*.log`) | ❌ | `''` |
| `recursive` | Se deve buscar recursivamente em subpastas | ❌ | `false` |

## 🚀 Exemplos de Uso

### Exemplo 1: Listar todos os arquivos da pasta atual

```yaml
- name: Listar arquivos da pasta atual
  uses: ColibriAgile/build-tools/.github/actions/listar-pasta@master
  with:
    path: '.'
```

### Exemplo 2: Listar apenas arquivos .exe recursivamente

```yaml
- name: Listar executáveis
  uses: ColibriAgile/build-tools/.github/actions/listar-pasta@master
  with:
    path: './bin'
    include: '*.exe'
    recursive: 'true'
```

### Exemplo 3: Listar DLLs excluindo arquivos temporários

```yaml
- name: Listar bibliotecas
  uses: ColibriAgile/build-tools/.github/actions/listar-pasta@master
  with:
    path: './output'
    include: '*.dll'
    exclude: '*.tmp'
    recursive: 'true'
```

### Exemplo 4: Listar arquivos de log excluindo backups

```yaml
- name: Listar logs
  uses: ColibriAgile/build-tools/.github/actions/listar-pasta@master
  with:
    path: './logs'
    include: '*.log'
    exclude: '*.bak'
```

### Exemplo 5: Auditoria completa de uma release

```yaml
- name: Auditar arquivos de release
  uses: ColibriAgile/build-tools/.github/actions/listar-pasta@master
  with:
    path: './release'
    exclude: '*.pdb'
    recursive: 'true'
```

## 📄 Formato de Saída

A action produz uma tabela formatada com as seguintes colunas:

| Caminho Relativo | Tamanho (MB) |
|------------------|--------------|
| `src/app.exe` | 2.45 |
| `lib/utils.dll` | 0.12 |
| `docs/readme.txt` | 0.01 |

Ao final, exibe um resumo com:

- Total de arquivos encontrados
- Tamanho total em MB

## 🎯 Casos de Uso

### 🔧 Build e Deploy

- Verificar quais arquivos foram gerados após um build
- Auditar o conteúdo de pacotes de deployment
- Validar a presença de dependências necessárias

### 📦 Análise de Artefatos

- Listar e verificar tamanhos de executáveis
- Identificar bibliotecas e suas versões
- Monitorar crescimento de arquivos ao longo do tempo

### 🧹 Limpeza e Manutenção

- Identificar arquivos temporários para exclusão
- Encontrar arquivos grandes que consomem espaço
- Listar logs antigos para arquivamento

### 🔍 Debug e Troubleshooting

- Verificar se todos os arquivos esperados estão presentes
- Comparar conteúdo entre diferentes builds
- Identificar arquivos ausentes ou corrompidos

## ⚠️ Considerações

- **Caminhos Relativos**: Todos os caminhos são exibidos relativos ao working directory atual
- **Wildcards**: Suporte completo a padrões PowerShell (`*`, `?`, `[]`)
- **Performance**: Use filtros para evitar processar muitos arquivos desnecessariamente
- **Recursão**: Tenha cuidado com recursão em pastas muito grandes

## 📝 Notas Técnicas

- Utiliza `Get-ChildItem` do PowerShell para máxima compatibilidade
- Tamanhos são calculados em MB com 2 casas decimais
- Ordenação automática por caminho relativo
- Tratamento de erros para caminhos inexistentes ou inacessíveis

## 🐛 Troubleshooting

**Erro "caminho não existe":**

- Verifique se o caminho especificado está correto
- Certifique-se de usar caminhos relativos ao working directory

**Nenhum arquivo encontrado:**

- Verifique os filtros de inclusão/exclusão
- Teste os wildcards manualmente no PowerShell

**Arquivos não aparecem:**

- Verifique se não estão sendo filtrados pelo `exclude`
- Use `recursive: true` se os arquivos estão em subpastas

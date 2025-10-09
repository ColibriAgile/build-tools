# Publicar Artefatos ou release

Action para publicar artefatos empacotados (.cmpkg) no GitHub, criando releases e fazendo upload de artefatos conforme a branch.

## 📋 Descrição

Este action empacota artefatos, publica releases no GitHub e gerencia a limpeza de releases antigos. Tem comportamentos diferentes dependendo da branch:

- **Branch `production`**: Cria releases no GitHub com os arquivos anexados e remove releases antigos
- **Outras branches**: Faz upload dos arquivos .cmpkg como artefatos do GitHub Actions
- **Qualquer branch com `force-release: true`**: Força criação de release independente do branch

## 📥 Inputs

| Input | Descrição | Obrigatório | Padrão |
|-------|-----------|-------------|---------|
| `cmpkg-path` | Caminho completo do arquivo .cmpkg ou pasta contendo arquivos .cmpkg | ✅ | - |
| `version` | Versão do projeto para o release | ✅ | - |
| `tag-prefix` | Prefixo da tag a ser usada no release | ❌ | `''` |
| `repo-key` | Token para operações no repositório | ✅ | - |
| `keep-latest` | Número de releases a manter (releases mais antigas serão removidas) | ❌ | `5` |
| `force-release` | Se true, força publicação como release independente do branch | ❌ | `false` |

## 📤 Outputs

| Output | Descrição |
|--------|-----------|
| `cmpkg-files` | Lista dos arquivos .cmpkg encontrados (separados por vírgula) |
| `cmpkg-count` | Quantidade de arquivos .cmpkg encontrados |
| `cmpkg-dir` | Diretório base dos arquivos .cmpkg |
| `tag-prefix-formatado` | Prefixo da tag formatado com barra no final (se informado) |
| `artifact-name` | Nome final gerado para o artefato |

## 🔧 Funcionalidades

### 1. Extração de Informações

- Extrai o nome e diretório do arquivo .cmpkg fornecido
- Disponibiliza essas informações como outputs

### 2. Upload de Artefatos (Branches Não-Production)

- **Condição**: `github.ref != 'refs/heads/production' && force-release != 'true'`
- Faz upload do arquivo .cmpkg como artefato do GitHub Actions
- Retenção de 2 dias
- Falha se o arquivo não for encontrado

### 3. Criação de Release (Branch Production ou Force Release)

- **Condição**: `github.ref == 'refs/heads/production' || force-release == 'true'`
- Cria uma release no GitHub com nome formatado
- Anexa o arquivo .cmpkg e manifesto.dat
- Gera notas de release automaticamente
- Aponta para o commit da branch atual

### 4. Limpeza de Releases Antigos

- **Condição**: `github.ref == 'refs/heads/production' || force-release == 'true'`
- Remove releases antigos mantendo apenas os mais recentes
- Respeita o prefixo de tag se fornecido
- Não remove as tags Git

### 5. Listagem de Conteúdo

- Lista recursivamente o conteúdo da pasta do .cmpkg
- Útil para debug e verificação

## 🚀 Exemplo de Uso

### Uso Básico

```yaml
- name: Publicar Artefatos
  uses: ColibriAgile/build-tools/.github/actions/publicar-artefatos@master
  with:
    cmpkg-path: ./dist/MeuApp-v1.0.0.cmpkg
    version: 1.0.0
    repo-key: ${{ secrets.GITHUB_TOKEN }}
```

### Uso Avançado com Prefixo de Tag

```yaml
- name: Publicar Artefatos com Prefixo
  uses: ColibriAgile/build-tools/.github/actions/publicar-artefatos@master
  with:
    cmpkg-path: ./dist/MeuApp-v1.0.0.cmpkg
    version: 1.0.0
    tag-prefix: "app-"
    repo-key: ${{ secrets.GITHUB_TOKEN }}
    keep-latest: 10
```

### Forçar Release em Qualquer Branch

```yaml
- name: Publicar Release Forçado
  uses: ColibriAgile/build-tools/.github/actions/publicar-artefatos@master
  with:
    cmpkg-path: ./dist/MeuApp-v1.0.0.cmpkg
    version: 1.0.0
    repo-key: ${{ secrets.GITHUB_TOKEN }}
    force-release: true  # Força criação de release mesmo não estando na branch production
```

### Uso com Múltiplos Arquivos (Nomeação Automática)

```yaml
- name: Publicar Múltiplos Artefatos
  uses: ColibriAgile/build-tools/.github/actions/publicar-artefatos@master
  with:
    cmpkg-path: ./dist/  # Pasta com: WebApp-v1.0.0.cmpkg, WebAPI-v1.0.0.cmpkg
    version: 1.0.0
    repo-key: ${{ secrets.GITHUB_TOKEN }}
    # Resultado: artefato será nomeado como "Web-multi-123" (onde 123 é o run_number)
```

### Uso com Arquivo Único (Nomeação pelo Arquivo)

```yaml
- name: Publicar Artefato Único
  uses: ColibriAgile/build-tools/.github/actions/publicar-artefatos@master
  with:
    cmpkg-path: ./dist/MeuSistema-Web-v2.1.0.cmpkg
    version: 2.1.0
    repo-key: ${{ secrets.GITHUB_TOKEN }}
    # Resultado: artefato será nomeado como "MeuSistema-Web-v2.1.0-123"
```

### Integração com Outros Actions

```yaml
- name: Empacotar
  id: empacotar
  uses: ColibriAgile/build-tools/.github/actions/empacotar@master
  with:
    pasta-origem: ./build
    pasta-destino: ./dist
    versao: ${{ steps.version.outputs.versao }}

- name: Publicar Artefatos
  uses: ColibriAgile/build-tools/.github/actions/publicar-artefatos@master
  with:
    cmpkg-path: ${{ steps.empacotar.outputs.caminho-cmpkg }}
    version: ${{ steps.version.outputs.versao }}
    repo-key: ${{ secrets.GITHUB_TOKEN }}
```

## 🎯 Nomeação Inteligente de Artefatos

O action implementa uma lógica inteligente para nomear os artefatos automaticamente baseada nos arquivos encontrados:

| Cenário | Exemplo de Arquivos | Nome Gerado |
|---------|-------------------|-------------|
| **Arquivo único** | `WebApp-v1.0.0.cmpkg` | `WebApp-v1.0.0-123` |
| **Prefixo comum** | `WebApp-API.cmpkg` + `WebApp-UI.cmpkg` | `WebApp-multi-123` |
| **Nomes similares** | `Sistema-Web.cmpkg` + `Sistema-API.cmpkg` | `Sistema-multi-123` |
| **Poucos arquivos** | `Frontend.cmpkg` + `Backend.cmpkg` | `Frontend-Backend-123` |
| **Muitos arquivos** | 5+ arquivos diferentes | `cmpkg-multi-5-123` |

*Onde 123 é o `github.run_number`*

### Vantagens da Nomeação Inteligente

- ✅ **Identificação clara**: Vê o que foi empacotado pelo nome do artefato
- ✅ **Automático**: Não precisa configurar nada, funciona automaticamente
- ✅ **Retrocompatibilidade**: Funciona com código existente sem modificações
- ✅ **Inteligência**: Detecta padrões nos nomes dos arquivos .cmpkg

## 📋 Arquivos Incluídos no Release

O action anexa automaticamente ao release:

1. **Arquivo .cmpkg**: O pacote principal gerado
2. **manifesto.dat**: Arquivo de manifesto (se existir na pasta do .cmpkg)

## ⚙️ Comportamento por Branch

| Branch/Condição | Comportamento |
|--------|---------------|
| `master` | Upload como artefato do GitHub Actions (retenção: 2 dias) |
| `production` | Criação de release + anexo de arquivos + limpeza de releases antigos |
| Qualquer branch + `force-release: true` | Força criação de release independente do branch |
| Outras | Upload como artefato do GitHub Actions (retenção: 2 dias) |

## 🔍 Dependências

### GitHub Actions Utilizados

- `actions/upload-artifact@v4` - Upload de artefatos
- `softprops/action-gh-release@v2` - Criação de releases
- `dev-drprasad/delete-older-releases@v0.3.4` - Limpeza de releases

### Pré-requisitos

- Arquivo .cmpkg já gerado
- Token GitHub com permissões adequadas
- Estrutura de branches master/production (opcional)

## 📝 Notas

1. **Retenção de Artefatos**: Os artefatos em branches não-production são mantidos por apenas 2 dias para economia de espaço
2. **Tags**: O action não remove as tags Git, apenas os releases
3. **Manifesto**: O arquivo `manifesto.dat` é incluído automaticamente se existir
4. **Filtros de Tag**: Se usar `tag-prefix`, apenas releases com esse prefixo serão considerados para limpeza
5. **Falhas**: O action falha se o arquivo .cmpkg não for encontrado
6. **Force Release**: Use `force-release: true` para criar releases em qualquer branch, útil para testes ou releases de hotfix

## 🔧 Troubleshooting

### Problema: Arquivo .cmpkg não encontrado

- Verifique se o caminho está correto
- Certifique-se que o step anterior gerou o arquivo com sucesso

### Problema: Release não criado

- Verifique se está na branch `production`
- Confirme que o token tem permissões de escrita

### Problema: Muitos releases antigos

- Ajuste o valor de `keep-latest` conforme necessário
- Verifique se o `tag-prefix` está correto

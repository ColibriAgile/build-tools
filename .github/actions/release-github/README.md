# Release GitHub Action

Esta action é responsável por gerar instalador (opcional), empacotar artefatos e publicar usando a action `publicar-artefatos`, que gerencia uploads/releases conforme a branch.

## Funcionalidades

- Gera instalador usando Inno Setup (opcional)
- Empacota artefatos automaticamente usando a action `empacotar`
- **Renomeia automaticamente o arquivo .cmpkg para incluir o nome do branch** (ex: `COL-App_master_1_0_0.cmpkg`)
- **Delega publicação para `publicar-artefatos`** que faz:
  - Upload do arquivo .cmpkg como artefato no GitHub (branch `master`)
  - Criação de release no GitHub automaticamente (branch `production`)
  - Anexa artefatos (.cmpkg e manifesto.dat) ao release
  - Gera release notes automaticamente
  - Remove releases antigos, mantendo apenas os mais recentes

## Inputs

| Input | Descrição | Obrigatório | Padrão |
|-------|-----------|-------------|--------|
| `version` | Versão do projeto para o release | Sim | - |
| `iss-file` | Caminho do arquivo .iss a ser usado na geração do instalador | Não | `''` |
| `scripts-folder` | Pasta opcional de scripts SQL para serem empacotados | Não | `''` |
| `tag-prefix` | Prefixo da tag a ser usada no release | Não | `''` |
| `source-folder` | Pasta onde estão os arquivos a serem empacotados | Sim | - |
| `target-folder` | Pasta onde serão gerados os artefatos empacotados | Sim | - |
| `repo-key` | Token para operações no repositório | Sim | - |
| `keep-latest` | Número de releases a manter (releases mais antigas serão removidas) | Não | `'5'` |
| `develop` | Se está em modo desenvolvimento (branch master) | Não | `'false'` |

## Outputs

| Output | Descrição |
|--------|-----------|
| `cmpkg-path` | Caminho completo do arquivo .cmpkg gerado |
| `cmpkg-name` | Nome do arquivo .cmpkg gerado |

## Exemplo de Uso

```yaml
- name: Empacotar e publicar release
  id: release
  uses: ColibriAgile/build-tools/.github/actions/release-github@master
  with:
    version: ${{ steps.obter-versao.outputs.versao }}
    iss-file: 'caminho/para/instalador.iss'  # opcional
    scripts-folder: './database/scripts'     # opcional
    tag-prefix: 'v'
    source-folder: ${{ env.PASTA_ORIGEM }}
    target-folder: ${{ env.PASTA_DESTINO }}
    repo-key: ${{ secrets.REPO_KEY }}
    keep-latest: '10'
    develop: ${{ github.ref == 'refs/heads/master' }}

# Usar os outputs se necessário
- name: Exibir informações do pacote
  run: |
    echo "CMPKG gerado: ${{ steps.release.outputs.cmpkg-name }}"
    echo "Caminho: ${{ steps.release.outputs.cmpkg-path }}"
```

## Comportamento

### Fluxo de Execução

1. **Gerar Instalador** (opcional, se `iss-file` fornecido)
   - Usa `gerar-instalador` para criar instalador com Inno Setup
   
2. **Empacotar Artefatos**
   - Usa `empacotar` para gerar arquivo .cmpkg
   - Inclui scripts SQL se `scripts-folder` fornecido
   
3. **Renomear Artefato com Nome do Branch**
   - Renomeia automaticamente o arquivo .cmpkg para incluir o nome do branch atual
   - O nome do branch é obtido automaticamente de `github.ref_name`
   - Caracteres inválidos no nome do branch são substituídos por underscore
   - Formato do nome: `{prefixo}_{branch}_{versao}.cmpkg`
   - Exemplo: `COL-MeuApp_1_0_0.cmpkg` → `COL-MeuApp_master_1_0_0.cmpkg`
   
4. **Publicar Artefatos**
   - Usa `publicar-artefatos` que se comporta conforme a branch:

### Condições de Execução por Branch

**Branch `master`:**

- Gera instalador (se configurado)
- Empacota os artefatos
- **Upload como artefato** GitHub Actions (2 dias de retenção)

**Branch `production`:**

- Gera instalador (se configurado)  
- Empacota os artefatos
- **Cria release** no GitHub + remove releases antigos

Todos os steps só executam se os anteriores foram bem-sucedidos (`success()`).

### Geração do Instalador (Opcional)

Quando um arquivo `.iss` é fornecido no input `iss-file`:

1. Usa a action `gerar-instalador`
2. Executa o Inno Setup Compiler (ISCC.exe)
3. Usa o arquivo .iss especificado como template
4. Define a pasta de saída como `source-folder`
5. Passa a versão como parâmetros `/dAppVersion` e `/dFileVersion`
6. Lista o conteúdo da pasta origem após geração (para debug)

**Nota:** Esta funcionalidade requer que o Inno Setup esteja instalado no ambiente de execução.

### Empacotamento

A action sempre executa o empacotamento:

1. Usa a action `empacotar`
2. Empacota arquivos da `source-folder` para `target-folder`  
3. Inclui scripts SQL se `scripts-folder` fornecido
4. Gera arquivo .cmpkg e manifesto.dat
5. Disponibiliza outputs com informações do pacote gerado

### Nomenclatura do Artefato com Nome do Branch

Após o empacotamento, a action automaticamente renomeia o arquivo .cmpkg para incluir o nome do branch:

**Comportamento:**
- O nome do branch é obtido automaticamente de `github.ref_name`
- Caracteres inválidos (`\/:*?"<>|`) são substituídos por underscore (`_`)
- O nome do branch é inserido entre o prefixo e a versão do arquivo

**Exemplos de Nomenclatura:**

| Branch | Nome Original | Nome com Branch |
|--------|--------------|-----------------|
| `master` | `COL-MeuApp_1_0_0.cmpkg` | `COL-MeuApp_master_1_0_0.cmpkg` |
| `production` | `COL-MeuApp_2_5_3.cmpkg` | `COL-MeuApp_production_2_5_3.cmpkg` |
| `feature/nova-funcionalidade` | `MeuApp_1_2_0.cmpkg` | `MeuApp_feature_nova-funcionalidade_1_2_0.cmpkg` |
| `hotfix/correcao-bug` | `APP_3_0_1.cmpkg` | `APP_hotfix_correcao-bug_3_0_1.cmpkg` |

**Benefícios:**
- Facilita a identificação da origem do artefato
- Permite múltiplos artefatos da mesma versão de branches diferentes
- Melhora a rastreabilidade em ambientes de CI/CD
- Não requer alterações no código ou manifesto do projeto

### Publicação

Após empacotamento e renomeação, usa a action `publicar-artefatos`:

1. Recebe o caminho do .cmpkg gerado
2. Comportamento automático conforme a branch
3. Gerencia upload/release e limpeza automática

### Upload de Artefato (Branch Master)

Quando executada na branch `master`:

1. Faz upload do arquivo .cmpkg como artefato
2. Nome do artefato: valor do output `nome-cmpkg`
3. Retenção: 2 dias
4. Falha se arquivo não encontrado

### Release Creation (Branch Production)

Quando executada na branch `production`:

1. Cria uma release com o nome: `{repository-name} v{versao}`
2. Usa a tag: `{tag-prefix}{versao}`
3. Define o commit de destino como `production`
4. Gera release notes automaticamente
5. Anexa os seguintes arquivos:
   - `{pasta-destino}/{nome-cmpkg}` (do output do empacotamento)
   - `{pasta-destino}/manifesto.dat`

### Cleanup de Releases

Após criar o release, a action:

1. Mantém apenas os `keep-latest` releases mais recentes
2. Remove releases antigos automaticamente
3. **Não** remove as tags associadas (`delete_tags: false`)
4. Filtra por padrão de tag usando `{tag-prefix}*`

## Dependências

Esta action utiliza as seguintes actions internas:

- `ColibriAgile/build-tools/.github/actions/gerar-instalador@master` - Para gerar instalador (opcional)
- `ColibriAgile/build-tools/.github/actions/empacotar@master` - Para empacotar artefatos
- `ColibriAgile/build-tools/.github/actions/publicar-artefatos@master` - Para publicar conforme branch

### Dependências Transitivas

Através da action `publicar-artefatos`:

- `actions/upload-artifact@v4` - Para upload de artefatos
- `softprops/action-gh-release@v2` - Para criar releases  
- `dev-drprasad/delete-older-releases@v0.3.4` - Para remover releases antigos

## Pré-requisitos

### Inno Setup (Opcional)

Para usar a funcionalidade de geração de instalador:

- Inno Setup deve estar instalado no runner
- O comando `ISCC.exe` deve estar disponível no PATH
- O arquivo `.iss` fornecido deve ser um script válido do Inno Setup

### Permissões do Token

O token fornecido em `repo-key` deve ter as seguintes permissões:

- `contents: write` - Para criar releases
- `metadata: read` - Para ler informações do repositório

## Notas

- A action integra geração de instalador, empacotamento, upload de artefatos e criação de releases em uma única solução
- A geração do instalador é opcional e executa apenas quando `arquivo-iss` é fornecido
- O empacotamento é sempre executado, independente da branch
- Executa upload de artefatos apenas na branch `master`
- Cria releases apenas na branch `production` para evitar releases acidentais
- O comportamento de cleanup preserva as tags, removendo apenas as releases
- Os outputs permitem acesso às informações do pacote gerado para uso em steps subsequentes
- Inclui steps de debug que listam o conteúdo das pastas origem e destino

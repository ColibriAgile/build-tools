# Release GitHub Action

Esta action é responsável por empacotar artefatos, publicar releases no GitHub e gerenciar releases antigos, mantendo apenas os mais recentes.

## Funcionalidades

- Gera instalador usando Inno Setup (opcional)
- Empacota artefatos automaticamente usando a action `empacotar`
- Faz upload do arquivo .cmpkg como artefato no GitHub (branch `master`)
- Cria release no GitHub automaticamente quando executada na branch `production`
- Anexa artefatos (.cmpkg e manifesto.dat) ao release
- Gera release notes automaticamente
- Remove releases antigos, mantendo apenas os mais recentes (configurável)

## Inputs

| Input | Descrição | Obrigatório | Padrão |
|-------|-----------|-------------|--------|
| `versao` | Versão do projeto para o release | Sim | - |
| `arquivo-iss` | Caminho do arquivo .iss a ser usado na geração do instalador | Não | `''` |
| `pasta-scripts` | Caminho opcional da pasta contendo os scripts a serem empacotados. | Não | `''` |
| `tag-prefix` | Prefixo da tag a ser usada no release | Não | `''` |
| `pasta-origem` | Pasta onde estão os arquivos a serem empacotados | Sim | - |
| `pasta-destino` | Pasta onde serão gerados os artefatos empacotados | Sim | - |
| `repo-key` | Token para operações no repositório | Sim | - |
| `keep-latest` | Número de releases a manter (releases mais antigas serão removidas) | Não | `'5'` |
| `develop` | Se está em modo desenvolvimento (branch master) | Não | `'false'` |

## Outputs

| Output | Descrição |
|--------|-----------|
| `caminho-cmpkg` | Caminho completo do arquivo .cmpkg gerado |
| `nome-cmpkg` | Nome do arquivo .cmpkg gerado |

## Exemplo de Uso

```yaml
- name: Empacotar e publicar release
  id: release
  uses: ColibriAgile/build-tools/.github/actions/release-github@master
  with:
    versao: ${{ steps.obter-versao.outputs.versao }}
    arquivo-iss: 'caminho/para/instalador.iss'  # opcional
    tag-prefix: 'v'
    pasta-origem: ${{ env.PASTA_ORIGEM }}
    pasta-destino: ${{ env.PASTA_DESTINO }}
    repo-key: ${{ secrets.REPO_KEY }}
    keep-latest: '10'
    develop: ${{ github.ref == 'refs/heads/master' }}

# Usar os outputs se necessário
- name: Exibir informações do pacote
  run: |
    echo "CMPKG gerado: ${{ steps.release.outputs.nome-cmpkg }}"
    echo "Caminho: ${{ steps.release.outputs.caminho-cmpkg }}"
```

## Comportamento

### Condições de Execução

A action executa diferentes steps baseado na branch:

**Branch `master`:**

- Gera instalador usando Inno Setup (se arquivo .iss fornecido)
- Empacota os artefatos da pasta origem
- Faz upload do arquivo .cmpkg como artefato
- Artefato fica disponível por 2 dias

**Branch `production`:**

- Gera instalador usando Inno Setup (se arquivo .iss fornecido)
- Empacota os artefatos da pasta origem
- Cria release no GitHub
- Remove releases antigos

Todos os steps só executam se os anteriores foram bem-sucedidos (`success()`).

### Geração do Instalador (Opcional)

Quando um arquivo `.iss` é fornecido no input `arquivo-iss`:

1. Executa o Inno Setup Compiler (ISCC.exe)
2. Usa o arquivo .iss especificado como template
3. Define a pasta de saída como `pasta-origem`
4. Passa a versão como parâmetros `/dAppVersion` e `/dFileVersion`
5. Lista o conteúdo da pasta origem após geração (para debug)

**Nota:** Esta funcionalidade requer que o Inno Setup esteja instalado no ambiente de execução.

### Empacotamento

A action sempre executa o empacotamento primeiro:

1. Usa a action `ColibriAgile/build-tools/.github/actions/empacotar@production`
2. Empacota arquivos da `pasta-origem` para `pasta-destino`
3. Gera arquivo .cmpkg e manifesto.dat
4. Disponibiliza outputs com informações do pacote gerado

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

Esta action utiliza as seguintes actions externas:

- `ColibriAgile/build-tools/.github/actions/empacotar@production` - Para empacotar artefatos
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

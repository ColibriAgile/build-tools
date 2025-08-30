# Build .NET Action

Esta action automatiza o processo completo de build, empacotamento e distribuição de aplicações .NET, incluindo a geração de instaladores usando Inno Setup e a criação de pacotes `.cmpkg`.

## Funcionalidades

- ✅ Build automatizado de projetos .NET com múltiplas configurações de publicação
- ✅ Suporte a publicação single-file, self-contained, trimming e AOT
- ✅ Geração automática de instaladores usando Inno Setup
- ✅ Empacotamento em formato `.cmpkg`
- ✅ Upload de artefatos para GitHub (branch master)
- ✅ Criação automática de releases no GitHub (branch production)
- ✅ Limpeza automática de releases antigas (mantém as 5 mais recentes)
- ✅ Suporte a submódulos Git com autenticação SSH

## Uso

```yaml
- name: Build aplicação .NET
  uses: ColibriAgile/build-tools/.github/actions/build.net@production
  with:
    pasta-base: 'src'
    arquivo-versao-ini: 'src/versao.ini'
    pasta-origem: 'dist/origem'
    pasta-destino: 'dist/destino'
    pasta-temp: 'dist/temp'
    arquivo-csproj: 'src/MeuProjeto/MeuProjeto.csproj'
    arquivo-iss: 'installer/setup.iss'
    publish-single-file: 'true'
    publish-self-contained: 'true'
    platform-target: 'x64'
    runtime-identifier: 'win-x64'
    tag-prefix: 'dconnect'
    submodules-token: ${{ secrets.SUBMODULES_TOKEN }}
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
    github-token: ${{ secrets.GITHUB_TOKEN }}
```

## Parâmetros de Entrada

### Obrigatórios

| Parâmetro | Descrição |
|-----------|-----------|
| `pasta-base` | Caminho da pasta base onde o repositório principal será clonado |
| `arquivo-versao-ini` | Caminho do arquivo de versão .ini |
| `pasta-origem` | Pasta de origem dos arquivos usados pelo instalador |
| `pasta-destino` | Pasta onde o arquivo .cmpkg será gerado |
| `pasta-temp` | Pasta temporária para arquivos de build |
| `arquivo-csproj` | Caminho do arquivo .csproj a ser construído |
| `arquivo-iss` | Caminho do arquivo de script do InnoSetup |
| `submodules-token` | Token para acesso a submódulos privados |
| `ssh-private-key` | Chave SSH para autenticação com repositórios |
| `repo-key` | Token para operações no repositório durante empacotamento |
| `github-token` | Token padrão do GitHub |

### Opcionais

| Parâmetro | Descrição | Padrão |
|-----------|-----------|--------|
| `publish-single-file` | Se deve publicar o projeto como um único arquivo | `false` |
| `publish-self-contained` | Se deve publicar o projeto como um aplicativo independente de .NET | `false` |
| `publish-trim` | Se deve publicar o projeto com trimming (remover código não utilizado) | `false` |
| `publish-aot` | Se deve publicar o projeto com Ahead-of-Time compilation | `false` |
| `platform-target` | Platform Target para publicação (ex: x86, x64, AnyCPU, arm64) | `x64` |
| `runtime-identifier` | Runtime Identifier para publicação (ex: win-x64, linux-x64, osx-x64) | `win-x64` |
| `tag-prefix` | Prefixo da tag a ser usada no release (ex: dconnect). Se especificado, a tag será `{prefixo}{versão}` | `''` |

## Parâmetros de Saída

| Parâmetro | Descrição |
|-----------|-----------|
| `versao` | Versão do projeto obtida do arquivo versao.ini |
| `caminho-cmpkg` | Caminho completo do arquivo .cmpkg gerado |
| `nome-cmpkg` | Nome do arquivo .cmpkg gerado |

## Fluxo de Trabalho

### 1. Checkout do Código

- **Branch production**: Faz checkout da branch production com histórico completo
- **Outras branches**: Faz checkout da branch atual
- Suporte a submódulos com autenticação SSH

### 2. Checkout do Repositório Comum

- Faz checkout do repositório `ColibriAgile/comum` para dependências compartilhadas

### 3. Obtenção da Versão

- Lê a versão do projeto a partir do arquivo `versao.ini` especificado
- Utiliza a action `ColibriAgile/build-tools/.github/actions/versao-ini@production`

### 4. Preparação do Ambiente

- Cria os diretórios auxiliares necessários
- Limpa diretórios existentes se necessário

### 5. Publicação da Aplicação .NET

- Executa `dotnet publish` com as configurações especificadas
- Aplica otimizações como single-file, self-contained, trimming e AOT conforme configurado
- Define versão do assembly automaticamente

### 6. Geração do Instalador

- Executa o Inno Setup Compiler (ISCC.exe) para gerar o instalador
- Passa a versão automaticamente para o script

### 7. Empacotamento

- Utiliza a action `ColibriAgile/build-tools/.github/actions/empacotar@production`
- Gera o arquivo `.cmpkg` e manifesto

### 8. Distribuição

- **Branch master**: Upload do .cmpkg como artefato do GitHub (retenção: 2 dias)
- **Branch production**: Criação de release no GitHub com arquivos anexados
  - A tag do release será criada usando o formato `{tag-prefix}{versão}`
  - Se `tag-prefix` não for especificado, usa apenas a versão

### 9. Limpeza

- Remove releases antigas, mantendo apenas as 5 mais recentes
- Remove tags antigas que correspondam ao padrão `{tag-prefix}*`
- Permite reutilização de tags com o mesmo prefixo

## Versionamento e Tags

O parâmetro `tag-prefix` permite personalizar como as tags de release são criadas:

- **Sem prefixo**: `tag-prefix: ''` → Tag: `1.2.3`
- **Com prefixo**: `tag-prefix: 'v'` → Tag: `v1.2.3`  
- **Com prefixo personalizado**: `tag-prefix: 'dconnect-'` → Tag: `dconnect-1.2.3`

Durante a limpeza de releases antigas, todas as tags que começam com o mesmo prefixo (`{tag-prefix}*`) são consideradas para remoção, permitindo o reaproveitamento de tags com o mesmo padrão.

## Dependências

Esta action requer as seguintes ferramentas no runner:

- **Inno Setup Compiler** (`ISCC.exe`) disponível no PATH
- **.NET SDK** compatível com o projeto
- **Git** com suporte a SSH para submódulos

### Tokens e Autenticação

A action requer que os seguintes secrets sejam passados como inputs:

- `submodules-token`: Token para acesso a submódulos privados
- `ssh-private-key`: Chave SSH para autenticação com repositórios
- `repo-key`: Token para operações no repositório durante empacotamento  
- `github-token`: Token padrão do GitHub (use `${{ secrets.GITHUB_TOKEN }}`)

## Exemplo Completo

```yaml
name: Build e Deploy

on:
  push:
    branches: [ master, production ]
  pull_request:
    branches: [ master ]

jobs:
  build:
    runs-on: windows-latest
    
    steps:
    - name: Build aplicação
      uses: ColibriAgile/build-tools/.github/actions/build.net@production
      with:
        pasta-base: 'src'
        arquivo-versao-ini: 'src/versao.ini'
        pasta-origem: 'build/origem'
        pasta-destino: 'build/destino'
        pasta-temp: 'build/temp'
        arquivo-csproj: 'src/MinhAplicacao/MinhAplicacao.csproj'
        arquivo-iss: 'installer/setup.iss'
        publish-single-file: 'true'
        publish-self-contained: 'true'
        publish-trim: 'true'
        platform-target: 'x64'
        runtime-identifier: 'win-x64'
        tag-prefix: 'app-v'
        submodules-token: ${{ secrets.SUBMODULES_TOKEN }}
        ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
        repo-key: ${{ secrets.REPO_KEY }}
        github-token: ${{ secrets.GITHUB_TOKEN }}
    
    - name: Usar saídas da action
      run: |
        echo "Versão gerada: ${{ steps.build.outputs.versao }}"
        echo "Arquivo CMPKG: ${{ steps.build.outputs.nome-cmpkg }}"
        echo "Caminho completo: ${{ steps.build.outputs.caminho-cmpkg }}"
```

## Estrutura de Arquivos Esperada

```text
projeto/
├── src/
│   ├── versao.ini              # Arquivo de versão
│   └── MeuProjeto/
│       └── MeuProjeto.csproj   # Projeto principal
├── installer/
│   └── setup.iss               # Script do Inno Setup
└── build/                      # Diretórios de build (criados automaticamente)
    ├── origem/
    ├── destino/
    └── temp/
```

## Formato do Arquivo versao.ini

```ini
[Version]
Major=1
Minor=0
Build=0
Revision=123
```

## Troubleshooting

### Erro: "ISCC.exe não encontrado"

- Verifique se o Inno Setup está instalado no runner
- Adicione o Inno Setup ao PATH do sistema

### Erro: "Submódulo não acessível"

- Verifique se o `SSH_PRIVATE_KEY` está configurado corretamente
- Certifique-se de que a chave tem acesso aos repositórios de submódulos

### Erro: "Arquivo .csproj não encontrado"

- Verifique se o caminho em `arquivo-csproj` está correto
- Use caminhos relativos à pasta base especificada

### Release não criada na branch production

- Verifique se está fazendo push para a branch `production`
- Confirme se todos os passos anteriores foram executados com sucesso

### Tag já existe

- Se a tag já existir, o GitHub Actions pode falhar na criação da release
- Use um `tag-prefix` diferente ou incremente a versão no arquivo `versao.ini`
- A action automaticamente remove tags antigas com o mesmo prefixo durante a limpeza

### Erro: "Unrecognized named-value: 'secrets'"

- Este erro ocorre quando os tokens não são passados corretamente como inputs
- Certifique-se de incluir todos os inputs obrigatórios de tokens:
  - `submodules-token: ${{ secrets.SUBMODULES_TOKEN }}`
  - `ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}`
  - `repo-key: ${{ secrets.REPO_KEY }}`
  - `github-token: ${{ secrets.GITHUB_TOKEN }}`

## Versionamento

Esta action segue o versionamento semântico. Use sempre a versão `@production` para garantir estabilidade em produção.

## Contribuição

Para contribuir com melhorias nesta action:

1. Faça fork do repositório
2. Crie uma branch para sua feature
3. Faça commit das alterações
4. Abra um Pull Request

## Créditos

Esta action utiliza as seguintes ferramentas e bibliotecas de terceiros:

- [actions/checkout](https://github.com/actions/checkout) - Para checkout de repositórios
- [actions/upload-artifact](https://github.com/actions/upload-artifact) - Para upload de artefatos
- [softprops/action-gh-release](https://github.com/softprops/action-gh-release) - Para criação de releases
- [dev-drprasad/delete-older-releases](https://github.com/dev-drprasad/delete-older-releases) - Para limpeza de releases antigas
- [Inno Setup](https://jrsoftware.org/isinfo.php) - Para geração de instaladores Windows

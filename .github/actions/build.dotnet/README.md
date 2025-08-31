# Build .NET Action

Esta action automatiza o processo completo de build, empacotamento e distribuição de aplicações .NET, incluindo a geração de instaladores usando Inno Setup e a criação de pacotes `.cmpkg`.

## ✨ Principais Melhorias (Versão Simplificada)

- 🎯 **Configuração 40% mais simples**: Reduzido de 15 para 9 parâmetros de entrada
- 📁 **Convenções padronizadas**: Uma única `pasta-build` define automaticamente toda a estrutura de pastas
- 🔍 **Auto-descoberta**: Localiza automaticamente arquivos `versao.ini` e `.iss` por convenção
- ⚙️ **Configuração flexível**: Parâmetro `additional-publish-arguments` substitui 6 parâmetros específicos
- 🚀 **Menos configuração, mais produtividade**: Foco no essencial para começar rapidamente

## Funcionalidades

- ✅ Build automatizado de projetos .NET com configuração flexível de publicação
- ✅ **Suporte a múltiplos projetos**: Publica projeto principal + projetos extras em sequência
- ✅ **Configuração simplificada** com estrutura de pastas padronizada
- ✅ **Auto-descoberta** de arquivos e pastas baseada em convenções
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
    pasta-build: 'src'
    arquivo-csproj: 'src/MeuProjeto/MeuProjeto.csproj'
    additionals-publish-args: '--property:PublishSingleFile=true --property:SelfContained=true'
    tag-prefix: 'dconnect'    
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

### Exemplo com múltiplos projetos

```yaml
- name: Build aplicação .NET com múltiplos projetos
  uses: ColibriAgile/build-tools/.github/actions/build.net@production
  with:
    pasta-build: 'src'
    arquivo-csproj: 'src/MeuProjeto.API/MeuProjeto.API.csproj'    # Projeto principal
    arquivos-csproj-extras: |                                     # Projetos adicionais
      src/MeuProjeto.Worker/MeuProjeto.Worker.csproj
      src/MeuProjeto.Console/MeuProjeto.Console.csproj
    additionals-publish-args: '--property:PublishSingleFile=true --property:SelfContained=true'  # Usado para todos
    tag-prefix: 'dconnect'    
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

### Exemplo com argumentos específicos por projeto

```yaml
- name: Build com argumentos diferentes por projeto
  uses: ColibriAgile/build-tools/.github/actions/build.net@production
  with:
    pasta-build: 'src'
    arquivo-csproj: 'src/MyApp.API/MyApp.API.csproj'              # Projeto principal
    arquivos-csproj-extras: |                                     # Projetos adicionais
      src/MyApp.Worker/MyApp.Worker.csproj
      src/MyApp.Console/MyApp.Console.csproj
    additionals-publish-args: |                                   # Argumentos específicos
      --property:PublishSingleFile=true --property:SelfContained=true     # Para API (principal)
      --property:PublishSingleFile=false                                  # Para Worker
      --property:PublishSingleFile=true --property:RuntimeIdentifier=win-x64  # Para Console (reutilizado para demais)
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

## Parâmetros de Entrada

### Obrigatórios

| Parâmetro | Descrição |
|-----------|-----------|
| `pasta-build` | Pasta onde os arquivos .iss e versao.ini estão localizados. **Define automaticamente** todas as outras pastas |
| `arquivo-csproj` | Caminho do arquivo .csproj principal a ser construído (sempre publicado primeiro) |
| `ssh-private-key` | Chave SSH para autenticação com repositórios |
| `repo-key` | Token para operações no repositório durante empacotamento |

### Opcionais

| Parâmetro | Descrição | Padrão |
|-----------|-----------|--------|
| `nome-pasta-temp` | Nome da pasta a ser criada dentro da pasta temp. Se vazio, usa apenas "temp" | `''` |
| `arquivos-csproj-extras` | Lista de caminhos dos arquivos .csproj adicionais (separados por linha). Publicados após o projeto principal | `''` |
| `additionals-publish-args` | Lista de argumentos de publicação (separados por linha). **1 item**: usado para todos. **Múltiplos**: distribuídos por projeto (último reutilizado se necessário) | `''` |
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
- **Auto-descoberta**: Extrai automaticamente a pasta base a partir da `pasta-build`

### 2. Checkout do Repositório Comum

- Faz checkout do repositório `ColibriAgile/comum` para dependências compartilhadas

### 3. Obtenção da Versão

- **Convenção**: Lê automaticamente o arquivo `versao.ini` de `{pasta-build}/versao.ini`
- Utiliza a action `ColibriAgile/build-tools/.github/actions/versao-ini@production`

### 4. Preparação do Ambiente

- **Estrutura padronizada**: Cria automaticamente os diretórios:
  - `{pasta-build}/temp/{nome-pasta-temp}` - Pasta temporária para build do projeto principal
  - `{pasta-build}/temp/{nome-projeto-sem-extensao}` - Subpastas para cada projeto extra (evita conflitos)
  - `{pasta-build}/pacote` - Pasta de origem para o instalador
  - `{pasta-build}/saída` - Pasta de destino do .cmpkg

### 5. Publicação da Aplicação .NET

- **Projeto principal**: Sempre publica primeiro o projeto especificado em `arquivo-csproj` na pasta `{pasta-build}/temp/{nome-pasta-temp}`
- **Projetos extras**: Se `arquivos-csproj-extras` for fornecido, cada projeto adicional é publicado em sua própria subpasta `{pasta-build}/temp/{nome-projeto-sem-extensao}`
- **Isolamento de arquivos**: Cada projeto é publicado em pasta separada para evitar conflitos de arquivos compartilhados (appsettings.json, DLLs, etc.)
- **Argumentos inteligentes**: `additionals-publish-args` suporta distribuição por projeto:
  - **1 linha**: Usado para todos os projetos
  - **Múltiplas linhas**: Primeira linha para primeiro projeto, segunda para segundo, etc.
  - **Reutilização**: Se há mais projetos que argumentos, o último é reutilizado para os demais
- **Controle de versão**: Define versão do assembly automaticamente para todos os projetos
- **Tratamento de erros**: Para a execução se qualquer projeto falhar no publish

### 6. Geração do Instalador

- **Auto-descoberta**: Usa automaticamente o arquivo `{pasta-build}/{pasta-base}.iss`
- Executa o Inno Setup Compiler (ISCC.exe) para gerar o instalador
- Gera na pasta de origem (`{pasta-build}/pacote`)
- Passa a versão automaticamente para o script

### 7. Empacotamento

- Utiliza a action `ColibriAgile/build-tools/.github/actions/empacotar@production`
- Gera o arquivo `.cmpkg` e manifesto na pasta de saída (`{pasta-build}/saída`)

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

## Suporte a Múltiplos Projetos

A action suporta a publicação de múltiplos projetos .NET em uma única execução:

### Como Funciona

1. **Projeto Principal**: O arquivo especificado em `arquivo-csproj` é sempre publicado primeiro na pasta `{pasta-build}/temp/{nome-pasta-temp}`
2. **Projetos Extras**: Os arquivos listados em `arquivos-csproj-extras` são publicados em subpastas específicas: `{pasta-build}/temp/{nome-projeto-sem-extensao}`
3. **Isolamento de Arquivos**: Cada projeto é publicado em pasta separada para evitar conflitos de arquivos compartilhados
4. **Argumentos Inteligentes**: `additionals-publish-args` oferece máxima flexibilidade:
   - **1 argumento**: Aplicado a todos os projetos
   - **Múltiplos argumentos**: Distribuição sequencial por projeto
   - **Fallback automático**: Último argumento reutilizado para projetos restantes

### Casos de Uso

- **Aplicação com Workers**: API + Worker Services
- **Microserviços**: Múltiplos serviços relacionados
- **Ferramentas**: Aplicação principal + utilitários de linha de comando
- **Arquitetura Modular**: Diferentes componentes da aplicação

### Estrutura de Pastas de Publicação

Quando múltiplos projetos são utilizados, a action cria a seguinte estrutura:

```text
projeto/
├── src/                           # pasta-build
│   ├── temp/                      # Pasta base temporária
│   │   ├── minha-pasta/          # nome-pasta-temp (projeto principal)
│   │   │   ├── MeuApp.exe
│   │   │   ├── appsettings.json
│   │   │   └── ...
│   │   ├── MeuWorker/            # Projeto extra (nome extraído do .csproj)
│   │   │   ├── MeuWorker.exe
│   │   │   ├── appsettings.json  # Sem conflito com o principal
│   │   │   └── ...
│   │   └── MeuConsole/           # Outro projeto extra
│   │       ├── MeuConsole.exe
│   │       └── ...
│   └── ...
```

### Prevenção de Conflitos

A separação em subpastas evita conflitos com arquivos comuns como:

- `appsettings.json` e `appsettings.{ambiente}.json`
- DLLs de dependências com versões diferentes
- Arquivos de configuração específicos
- Recursos estáticos (imagens, arquivos, etc.)
- Arquivos de runtime específicos

## Argumentos de Publicação Inteligentes

O parâmetro `additionals-publish-args` oferece máxima flexibilidade para configurar argumentos específicos por projeto:

### Cenário 1: Argumentos Únicos (Todos os Projetos)

```yaml
additionals-publish-args: '--property:PublishSingleFile=true --property:SelfContained=true'
```

**Resultado**: Todos os projetos usam os mesmos argumentos.

### Cenário 2: Argumentos Específicos por Projeto

```yaml
arquivo-csproj: 'src/MyApp.API/MyApp.API.csproj'        # Projeto 1
arquivos-csproj-extras: |
  src/MyApp.Worker/MyApp.Worker.csproj                  # Projeto 2  
  src/MyApp.Console/MyApp.Console.csproj                # Projeto 3
  
additionals-publish-args: |
  --property:PublishSingleFile=true                     # Para Projeto 1 (API)
  --property:PublishSingleFile=false                    # Para Projeto 2 (Worker) 
  --property:RuntimeIdentifier=win-x64                  # Para Projeto 3 (Console)
```

**Resultado**: Cada projeto usa argumentos específicos.

### Cenário 3: Reutilização Automática

```yaml
arquivo-csproj: 'src/MyApp.API/MyApp.API.csproj'        # Projeto 1
arquivos-csproj-extras: |
  src/MyApp.Worker/MyApp.Worker.csproj                  # Projeto 2
  src/MyApp.Console/MyApp.Console.csproj                # Projeto 3
  src/MyApp.Service/MyApp.Service.csproj                # Projeto 4
  
additionals-publish-args: |
  --property:PublishSingleFile=true                     # Para Projeto 1 (API)
  --property:RuntimeIdentifier=win-x64                  # Para Projetos 2, 3 e 4 (reutilizado)
```

**Resultado**:

- Projeto 1 usa argumentos específicos
- Projetos 2, 3 e 4 reutilizam o último argumento fornecido

### Casos de Uso Avançados

#### Diferentes Runtimes por Projeto

```yaml
additionals-publish-args: |
  --property:RuntimeIdentifier=win-x64 --property:PublishSingleFile=true    # API para Windows
  --property:RuntimeIdentifier=linux-x64                                   # Worker para Linux  
  --property:RuntimeIdentifier=win-x64 --property:SelfContained=false      # Console leve
```

#### Configurações de Build Específicas

```yaml
additionals-publish-args: |
  --property:PublishTrimmed=true --property:PublishSingleFile=true          # App principal otimizada
  --property:PublishTrimmed=false                                          # Worker com reflexão
  --property:DebugType=portable                                            # Console com debug
```

### Tratamento de Erros

- Se qualquer projeto falhar, a execução é interrompida
- Logs detalhados mostram qual projeto está sendo publicado
- Distinção clara entre projeto "principal" e "extra" nos logs

## Dependências

Esta action requer as seguintes ferramentas no runner:

- **Inno Setup Compiler** (`ISCC.exe`) disponível no PATH
- **.NET SDK** compatível com o projeto
- **Git** com suporte a SSH para submódulos

### Tokens e Autenticação

A action requer que os seguintes secrets sejam passados como inputs:

- `ssh-private-key`: Chave SSH para autenticação com repositórios
- `repo-key`: Token para operações no repositório durante empacotamento  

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
        pasta-build: 'src'
        arquivo-csproj: 'src/MinhAplicacao/MinhAplicacao.csproj'
        additional-publish-arguments: '--property:PublishSingleFile=true --property:SelfContained=true --property:PublishTrimmed=true --property:RuntimeIdentifier=win-x64 --property:PlatformTarget=x64'
        tag-prefix: 'app-v'        
        ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
        repo-key: ${{ secrets.REPO_KEY }}        
    
    - name: Usar saídas da action
      run: |
        echo "Versão gerada: ${{ steps.build.outputs.versao }}"
        echo "Arquivo CMPKG: ${{ steps.build.outputs.nome-cmpkg }}"
        echo "Caminho completo: ${{ steps.build.outputs.caminho-cmpkg }}"
```

### Exemplo Completo com Múltiplos Projetos

```yaml
name: Build e Deploy com Múltiplos Projetos

on:
  push:
    branches: [ master, production ]

jobs:
  build:
    runs-on: windows-latest
    
    steps:
    - name: Build aplicação com múltiplos projetos
      uses: ColibriAgile/build-tools/.github/actions/build.net@production
      with:
        pasta-build: 'src'
        arquivo-csproj: 'src/MinhAplicacao.API/MinhAplicacao.API.csproj'    # Projeto principal
        arquivos-csproj-extras: |                                           # Projetos adicionais
          src/MinhAplicacao.Worker/MinhAplicacao.Worker.csproj
          src/MinhAplicacao.Console/MinhAplicacao.Console.csproj
          src/MinhAplicacao.Service/MinhAplicacao.Service.csproj
        additionals-publish-args: |
          --property:PublishSingleFile=true --property:SelfContained=true --property:PublishTrimmed=true --property:RuntimeIdentifier=win-x64 --property:PlatformTarget=x64
          --property:PublishSingleFile=false --property:SelfContained=true --property:RuntimeIdentifier=win-x64
          --property:PublishSingleFile=true --property:RuntimeIdentifier=win-x64
        tag-prefix: 'multi-app-v'        
        ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
        repo-key: ${{ secrets.REPO_KEY }}
```

## Estrutura de Arquivos Esperada

A action segue uma **convenção padronizada** baseada na `pasta-build`:

```text
projeto/
├── src/                        # pasta-build
│   ├── versao.ini             # Arquivo de versão (convenção)
│   ├── src.iss                # Script do Inno Setup (auto-descoberto: {pasta-base}.iss)
│   ├── pacote/                # Pasta de origem (criada automaticamente)
│   ├── saída/                 # Pasta de destino (criada automaticamente)
│   ├── temp/                  # Pasta temporária (criada automaticamente)
│   └── MeuProjeto/
│       └── MeuProjeto.csproj  # Projeto principal
└── comum/                     # Repositório comum (checkout automático)
```

### Convenções de Pasta

| Caminho | Descrição | Criação |
|---------|-----------|---------|
| `{pasta-build}/versao.ini` | Arquivo de versão | Deve existir |
| `{pasta-build}/{pasta-base}.iss` | Script do Inno Setup | Deve existir |
| `{pasta-build}/pacote` | Pasta de origem do instalador | Criada automaticamente |
| `{pasta-build}/saída` | Pasta de destino do .cmpkg | Criada automaticamente |
| `{pasta-build}/temp/{nome-pasta-temp}` | Pasta temporária do projeto principal | Criada automaticamente |
| `{pasta-build}/temp/{nome-projeto-sem-extensao}` | Pasta temporária de cada projeto extra | Criada automaticamente |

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

### Erro: "Arquivo .iss não encontrado"

- A action procura automaticamente por `{pasta-build}/{pasta-base}.iss`
- Certifique-se de que o arquivo .iss está na pasta de build com o nome da pasta base
- Exemplo: se `pasta-build` é `src`, o arquivo deve ser `src/src.iss`

### Erro: "Arquivo versao.ini não encontrado"

- A action procura automaticamente por `{pasta-build}/versao.ini`  
- Certifique-se de que o arquivo existe na pasta de build especificada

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
  - `ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}`
  - `repo-key: ${{ secrets.REPO_KEY }}`  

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

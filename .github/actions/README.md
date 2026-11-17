# Actions do Build Tools

Este diretório contém actions customizados reutilizáveis para automatizar processos de build, teste, empacotamento e deploy de aplicações.

## Índice

- [Visão Geral](#visão-geral)
- [Scripts Compartilhados](#scripts-compartilhados)
- [Diagrama de Dependências](#diagrama-de-dependências)
- [Actions Disponíveis](#actions-disponíveis)
- [Workflows Típicos](#workflows-típicos)
- [Dependências Externas](#dependências-externas)

## Visão Geral

Os actions estão organizados em categorias funcionais:

- **🔧 Build**: Compilação de diferentes tecnologias (Delphi, .NET, Python)
- **📦 Empacotamento**: Geração de pacotes e instaladores
- **🚀 Deploy**: Publicação e distribuição
- **🧪 Testes**: Execução de testes e cobertura
- **⚙️ Utilitários**: Funções auxiliares e configuração

## Scripts Compartilhados

Para evitar duplicação de código, as actions utilizam módulos PowerShell compartilhados localizados em `.github/scripts/`:

### DelphiUtils.psm1

Módulo com funções utilitárias para compilação Delphi:

- `Split-CommandLineArgs`: Divide argumentos de linha de comando respeitando aspas
- `Invoke-DelphiCompiler`: Executa o compilador Delphi com controle de argumentos  
- `Set-DelphiEnvironment`: Configura o ambiente Delphi (PATH, bibliotecas)
- `Get-DelphiCompileOptions`: Gera opções padrão de compilação
- `Invoke-XE2MSBuild`: Compila um projeto Delphi usando o MSBUILD

**Actions que utilizam**: `build-delphi`, `build-delphi-msbuild`

**Importação**: Utiliza `${{ github.action_path }}` para localizar o módulo corretamente quando usado em repositórios externos.

Ver [documentação completa dos scripts](./scripts/README.md) para mais detalhes.

## Diagrama de Dependências

O diagrama abaixo mostra a **ordem de execução** dos actions e suas dependências:

```mermaid
graph TD
    %% Workflow principal build-dotnet-simples
    Start([🚀 build-dotnet-simples])
    
    %% Sequência de execução
    Step1(1️⃣ checkout<br/>📥 Clone repositórios)
    Step2(2️⃣ versao-ini<br/>📋 Ler versão)
    Step3(3️⃣ publish-dotnet<br/>🔧 Publicar .NET)
    Step4(4️⃣ release-github<br/>🚀 Release completo)
    
    %% Sub-steps do release-github
    Step4a(4a️⃣ gerar-instalador<br/>📦 Criar instalador)
    Step4b(4b️⃣ empacotar<br/>📦 Gerar .cmpkg)
    Step4c(4c️⃣ publicar-artefatos<br/>🚀 Publicar no GitHub)
    
    %% Actions independentes
    test-workflow([🧪 test-dotnet])
    test-step1(1️⃣ checkout<br/>📥 Clone repositórios)
    
    %% Actions utilitários independentes
    deploy-workflow([🚀 deploy-s3])
    download-workflow([📥 download-release])
    publicar-artefatos-workflow([📦 publicar-artefatos])
    notification([📢 notificar-slack])
    cleanup([🧹 limpar-ambiente])
    limpar-filtro([🧹 limpar-com-filtro])
    ssh-config([🔐 ssh])
    validar-arquivos-workflow([✅ validar-arquivos])
    copiar-arquivos-workflow([📁 copiar-arquivos])
    
    %% Build específicos independentes
    build-delphi-workflow([🔧 build-delphi])
    build-delphi-msbuild-workflow([🔧 build-delphi-msbuild])
    build-sln-workflow([🔧 build-sln])
    build-python-workflow([🔧 build-python])
    invoke-workflow([📦 invoke])
    release-dir-workflow([🚀 release-dir])
    assinar-workflow([🔐 assinar])
    empacotar-scripts-workflow([📦 empacotar-scripts])
    gerar-perm-workflow([🔐 gerar-perm])
    gerar-eventos-json-workflow([📄 gerar-eventos-json])
    
    %% Fluxo principal build-dotnet-simples
    Start --> Step1
    Step1 --> Step2
    Step2 --> Step3
    Step3 --> Step4
    Step4 --> Step4a
    Step4a --> Step4b
    Step4b --> Step4c
    
    %% Fluxo test-dotnet
    test-workflow --> test-step1
    
    %% Dependencies externas (BuildTools.exe)
    BuildTools{{BuildTools.exe<br/>Auto-download}}
    Step4b -.-> BuildTools
    deploy-workflow -.-> BuildTools
    assinar-workflow -.-> BuildTools
    empacotar-scripts-workflow -.-> BuildTools
    gerar-perm-workflow -.-> BuildTools
    gerar-eventos-json-workflow -.-> BuildTools
    
    %% Estilos por categoria
    classDef mainWorkflow fill:#e1f5fe,stroke:#01579b,stroke-width:3px
    classDef sequentialStep fill:#e8f5e8,stroke:#2e7d32,stroke-width:2px
    classDef subStep fill:#fff3e0,stroke:#f57c00,stroke-width:2px
    classDef independent fill:#f3e5f5,stroke:#7b1fa2,stroke-width:2px
    classDef buildTool fill:#ffebee,stroke:#c62828,stroke-width:2px
    classDef external fill:#fafafa,stroke:#616161,stroke-width:1px,stroke-dasharray: 5 5
    
    %% Aplicar estilos
    class Start mainWorkflow
    class Step1,Step2,Step3,Step4,test-step1 sequentialStep
    class Step4a,Step4b,Step4c subStep
    class test-workflow,deploy-workflow,download-workflow,publicar-artefatos-workflow,notification,cleanup,limpar-filtro,ssh-config,validar-arquivos-workflow,copiar-arquivos-workflow independent
    class build-delphi-workflow,build-delphi-msbuild-workflow,build-sln-workflow,build-python-workflow,invoke-workflow,release-dir-workflow,assinar-workflow,empacotar-scripts-workflow,gerar-perm-workflow,gerar-eventos-json-workflow buildTool
    class BuildTools external
```

### 🔄 Ordem de Execução Detalhada

#### Workflow Principal: `build-dotnet-simples`

1. **🚀 build-dotnet-simples** - Action principal que orquestra todo o processo
2. **1️⃣ checkout** - Clone dos repositórios (principal + comum)
3. **2️⃣ versao-ini** - Leitura da versão do arquivo `versao.ini`
4. **3️⃣ publish-dotnet** - Compilação e publicação da aplicação .NET
5. **4️⃣ release-github** - Processo completo de release que inclui:
   - **4a️⃣ gerar-instalador** - Criação do instalador (se configurado)
   - **4b️⃣ empacotar** - Geração do arquivo `.cmpkg`
   - **4c️⃣ publicar-artefatos** - Publicação no GitHub com comportamento por branch

#### Workflow de Testes: `test-dotnet`

1. **🧪 test-dotnet** - Action principal de testes
2. **1️⃣ checkout** - Clone dos repositórios com submódulos

#### Actions Independentes

- **🔧 build-delphi** - Compilação Delphi (standalone)
- **🔧 build-delphi-msbuild** - Compilação de projetos Delphi usando o MSBUILD (standalone)
- **🔧 build-sln** - Build de soluções .NET (standalone)
- **🔧 build-python** - Build Python com PyInstaller (standalone)
- **🤖 build-android** - Build Android com Gradle, assinado (APK/AAB) (standalone)
- **🔐 assinar** - Assinatura de arquivos .exe (standalone)
- **📦 publicar-artefatos** - Publicação de artefatos .cmpkg (standalone)
- **🚀 deploy-s3** - Deploy para S3 (usa releases existentes)
- **📥 download-release** - Download de artefatos (standalone)
- **📦 invoke** - Empacotamento com Invoke+cxFreeze (standalone)
- **🚀 release-dir** - Release de diretório (standalone)
- **📦 empacotar-scripts** - Empacotamento de scripts (standalone)
- **🔐 gerar-perm** - Geração de arquivos .perm criptografados (standalone)
- **📄 gerar-eventos-json** - Geração do arquivo eventos.json a partir de arquivos .eventos.pas (standalone)
- **📢 notificar-slack** - Notificações (standalone)
- **📢 notificar-teams** - Notificações para Microsoft Teams (standalone)
- **🧹 limpar-ambiente** - Limpeza de pastas (standalone)
- **🧹 limpar-com-filtro** - Limpeza com filtros de padrão (standalone)
- **🔐 ssh** - Configuração SSH (standalone)
- **📁 copiar-arquivos** - Cópia de arquivos e pastas com mapeamentos (standalone)

### 📦 Dependências Externas Automáticas

Alguns actions fazem download automático do `BuildTools.exe`:

- `assinar` (assinatura de arquivos .exe)
- `empacotar` (usado por `release-github`)
- `empacotar-scripts`
- `gerar-perm` (geração de arquivos .perm criptografados)
- `gerar-eventos-json` (geração do arquivo eventos.json a partir de arquivos .eventos.pas)
- `deploy-s3`

## Actions Disponíveis

### 🔧 Build e Compilação

#### build-delphi

- **Função**: Compila projetos Delphi XE2
- **Inputs**: `arquivo-dpr`, `pasta-base`, `pasta-exe`
- **Características**: Suporte a bibliotecas Agile e Colibri, compilação de recursos

#### build-delphi-msbuild

- **Função**: Compila projetos Delphi (.dproj)
- **Inputs**: `dproj-file`, `base-folder`, `exe-output-folder`, `dcu-folder` (opcional)
- **Características**: Compilação de projetos Delphi (.dproj), usando o MSBUILD.

#### build-sln

- **Função**: Constrói soluções .NET (.sln) com múltiplos projetos
- **Inputs**: `sln-file`, `configuration`, `version`, `target-framework`, `additional-build-args`, `restore-packages`, `output-path`
- **Outputs**: `build-path`
- **Características**: Restore automático de pacotes, versioning consistente, suporte a frameworks específicos, otimizações para produção

#### build-dotnet-simples

- **Função**: Workflow completo para projetos .NET simples
- **Inputs**: `pasta-build`, `arquivo-csproj`, `ssh-private-key`, `repo-key`
- **Outputs**: `versao`, `caminho-cmpkg`, `nome-cmpkg`
- **Dependências**: checkout → versao-ini → publish-dotnet → release-github

#### build-python

- **Função**: Gera executáveis Python com PyInstaller
- **Inputs**: `exe-name`, `script`, `python-version`, `onefile`
- **Características**: Suporte a virtual environments, informações de versão, arquivos extras

#### publish-dotnet

- **Função**: Publica aplicações .NET (suporta múltiplos projetos)
- **Inputs**: `csproj-file` (único ou múltiplos), `target-folder`, `version`, `additional-publish-args`
- **Características**: Configurações customizáveis, argumentos adicionais, processamento sequencial de múltiplos projetos, logs organizados

#### build-android

- **Função**: Compila um projeto Android com Gradle e assina as saídas de release (APK e AAB)
- **Inputs**: `project-dir`, `version`, `tasks`, `gradle-args`, `keystore-base64`, `keystore-password`, `key-alias`, `key-password` (opcional), `java-version` (padrão `21`), `artifact-name`, `artifact-filter` (padrão `*.aab`), `retention-days` (padrão `30`)
- **Outputs**: `version-code`, `apk-files`, `aab-files` (um caminho por linha)
- **Características**: `versionCode` pela fórmula padrão (`major*100000000 + minor*1000000 + patch*10000 + build`) passado com `-PcolibriVersionName`/`-PcolibriVersionCode`; assinatura injetada (`android.injected.signing.*`), sem depender do `build.gradle`; keystore restaurado e apagado no mesmo passo; confere a assinatura de cada saída (`apksigner` e `jarsigner`); publica as saídas como artefato quando `artifact-name` vem preenchido
- **Contrato com o projeto**: o `build.gradle` lê `colibriVersionName`/`colibriVersionCode` para `versionName`/`versionCode` e não precisa de `signingConfigs`. O que vem antes do Gradle (`npm run build`, `npx cap sync`) fica no workflow do projeto

#### dotnet (wrapper)

- **Função**: Wrapper simples para executar um comando `dotnet` específico (build/publish/test) em um arquivo `.csproj` ou `.sln`.
- **Inputs**: `file`, `command`, `target-folder`, `additional-args`
- **Uso**: Recomendado para passos simples onde não é necessário o comportamento completo do `publish-dotnet`.
- **Documentação**: `.github/actions/dotnet/README.md`

### 📦 Empacotamento

#### assinar

- **Função**: Assina ou valida assinatura de arquivos .exe usando BuildTools
- **Inputs**: `file-path`, `validate`, `force`, `extras`, `token`
- **Outputs**: `success`, `message`, `file-size`, `execution-time`
- **Dependência Externa**: Downloads BuildTools.exe automaticamente
- **Características**: Suporte a validação, re-assinatura forçada, logging detalhado

#### empacotar

- **Função**: Empacota arquivos usando BuildTools
- **Inputs**: `pasta-origem`, `pasta-destino`, `versao`, `develop`
- **Outputs**: `caminho-cmpkg`, `nome-cmpkg`
- **Dependência Externa**: Downloads BuildTools.exe automaticamente (ou usa o executável local informado em `buildtools-exe`)

#### empacotar-scripts

- **Função**: Empacota scripts SQL
- **Inputs**: `pasta-scripts`, `pasta-saida`
- **Dependência Externa**: Downloads BuildTools.exe automaticamente

#### gerar-perm

- **Função**: Gera arquivos .perm criptografados a partir de arquivos .yml
- **Inputs**: `source`, `key`, `destination`, `silent`, `no-color`, `summary`, `extras`, `token`
- **Outputs**: `perm-files-count`, `perm-files-list`, `destination-folder`
- **Dependência Externa**: Downloads BuildTools.exe automaticamente
- **Características**: Criptografia AES compatível com Python, suporte a máscaras de arquivo, configuração flexível

#### gerar-eventos-json

- **Função**: Gera o arquivo eventos.json dinamicamente a partir de arquivos .eventos.pas
- **Inputs**: `source-folders`, `target-file`, `silent`, `no-color`, `summary`, `extras`, `token`
- **Outputs**: `eventos-json-file`, `eventos-count`, `files-processed`, `folders-verified`
- **Dependência Externa**: Downloads BuildTools.exe automaticamente
- **Características**: Busca recursiva em múltiplas pastas, extração via regex, JSON estruturado ordenado

#### gerar-instalador

- **Função**: Gera instaladores com Inno Setup
- **Inputs**: `pasta-saida`, `versao`, `arquivo-iss`
- **Características**: Suporte a múltiplos arquivos .iss

#### invoke

- **Função**: Executa empacotamento com Invoke e cxFreeze
- **Inputs**: `working-dir`, `tasks`, `workon_home`
- **Características**: Suporte a ambientes virtuais Python, múltiplas tarefas

### 🚀 Deploy e Release

#### publicar-artefatos

- **Função**: Publica artefatos (.cmpkg) no GitHub com comportamento por branch
- **Inputs**: `cmpkg-path`, `version`, `tag-prefix`, `repo-key`, `keep-latest`
- **Outputs**: `cmpkg-name`, `cmpkg-dir`
- **Características**: Upload artefatos (master), releases (production), limpeza automática

#### release-github

- **Função**: Workflow completo de release no GitHub usando publicar-artefatos
- **Inputs**: `version`, `iss-file`, `scripts-folder`, `tag-prefix`, `source-folder`, `target-folder`, `repo-key`, `keep-latest`, `develop`, `buildtools-exe`
- **Outputs**: `cmpkg-path`, `cmpkg-name`
- **Dependências**: gerar-instalador → empacotar → publicar-artefatos
- **Características**: Geração de instalador opcional, empacotamento e publicação automatizada

#### release-dir

- **Função**: Cria release de diretório
- **Inputs**: `versao`, `caminho`, `tag-prefix`, `repo-key`
- **Características**: Compactação com 7z, branches master/production

#### deploy-s3

- **Função**: Deploy para bucket S3
- **Inputs**: `aws_access_key_id`, `aws_secret_access_key`, `token`
- **Dependência Externa**: Downloads BuildTools.exe e releases do repositório

#### download-release

- **Função**: Download de artefatos de releases
- **Inputs**: `token`, `repository`, `tag-prefix`
- **Outputs**: `tag`, `files-count`
- **Características**: Filtros por prefixo, descompactação opcional

### 🧪 Testes

#### test-dotnet

- **Função**: Executa testes .NET com cobertura
- **Inputs**: `project-suffix`, `project-path`, `working-directory`, `codecov-token`, `ssh-private-key`
- **Dependências**: checkout
- **Características**: Descoberta automática de projetos, execução por caminho explícito, upload Codecov, exclusões

### ⚙️ Utilitários

#### checkout

- **Função**: Checkout de repositório principal e comum
- **Inputs**: `pasta-base`, `ssh-private-key`, `repo-key`
- **Características**: Suporte a branches production/outras, submódulos

#### versao-ini

- **Função**: Extrai versão de arquivo .ini
- **Inputs**: `caminho-versao-ini`
- **Outputs**: `versao`
- **Características**: Valores default para chaves ausentes

#### ssh

- **Função**: Configura ambiente SSH no Windows
- **Inputs**: `ssh-private-key`
- **Características**: Configuração completa SSH, known_hosts, testes de conectividade

#### notificar-slack

- **Função**: Envia notificações para Slack
- **Inputs**: `webhook`, `titulo_commit`
- **Características**: Suporte a workflow_run, formatação rica, link direto para download do artefato mais recente

#### notificar-teams

- **Função**: Envia notificações para Microsoft Teams
- **Inputs**: `webhook`, `titulo_commit`
- **Características**: Suporte a workflow_run, card resumido com status do build, links para build/commit/download e separação da implementação em relação ao Slack

#### limpar-ambiente

- **Função**: Remove pastas recursivamente com exclusões seletivas
- **Inputs**: `folders`, `excludes`, `create-if-not-exist`, `continue-on-error`, `verbose`
- **Características**: Múltiplas pastas, exclusões com wildcards, tolerância a erros, limpeza seletiva

#### limpar-com-filtro

- **Função**: Remove arquivos recursivamente com base em padrões de filtro
- **Inputs**: `patterns`, `base-path`, `continue-on-error`, `verbose`
- **Outputs**: `files-removed`, `folders-removed`, `success`
- **Características**: Suporte a wildcards (*, **), múltiplos padrões, limpeza de pastas vazias, logging detalhado

#### validar-arquivos

- **Função**: Valida a existência de uma lista de arquivos
- **Inputs**: `files`, `abort-on-error`, `base-path`
- **Outputs**: `all-files-exist`, `missing-files-count`, `existing-files-count`
- **Características**: Suporte a múltiplos separadores, controle de erro, relatórios detalhados

#### copiar-arquivos

- **Função**: Copia arquivos e pastas com base em mapeamentos source->target
- **Inputs**: `source-targets`, `validate-source`, `overwrite`, `clean-target`
- **Outputs**: `files-copied`, `folders-copied`, `mappings-processed`
- **Características**: Suporte a wildcards, múltiplos mapeamentos, validação opcional, limpeza de destino, relatórios detalhados

## Workflows Típicos

### 1. Projeto .NET Simples

```yaml
- name: Build e Release .NET
  uses: ColibriAgile/build-tools/.github/actions/build-dotnet-simples@master
  with:
    pasta-build: ./
    arquivo-csproj: ./MeuApp/MeuApp.csproj
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

### 2. Projeto Delphi Complexo

```yaml
- name: Build Delphi
  uses: ColibriAgile/build-tools/.github/actions/build-delphi@master
  with:
    arquivo-dpr: ./src/MeuApp.dpr
    pasta-base: ./
    pasta-exe: ./bin

- name: Gerar Instalador
  uses: ColibriAgile/build-tools/.github/actions/gerar-instalador@master
  with:
    pasta-saida: ./dist
    versao: ${{ steps.version.outputs.versao }}
    arquivo-iss: ./setup.iss
```

### 3. Compilação de projetos Delphi usando o MSBUILD

```yaml
- name: Compilar Biblioteca Agile
  uses: ColibriAgile/build-tools/.github/actions/build-delphi-msbuild@master
  with:
    dproj-file: ./_agile-lib/prj/agileLib.dpk
    base-folder: ./

- name: Compilar Biblioteca Colibri
  id: build-colibri
  uses: ColibriAgile/build-tools/.github/actions/build-delphi-msbuild@master
  with:
    dproj-file: ./_colibri-lib/prj/colibriLib.dpk
    base-folder: ./
    dcu-folder: ./temp/dcu
```

### 4. Deploy para S3

```yaml
- name: Deploy para S3
  uses: ColibriAgile/build-tools/.github/actions/deploy-s3@master
  with:
    aws_access_key_id: ${{ secrets.AWS_ACCESS_KEY_ID }}
    aws_secret_access_key: ${{ secrets.AWS_SECRET_ACCESS_KEY }}
    token: ${{ secrets.GITHUB_TOKEN }}
    tag-prefix: "app-"
```

### 5. Workflow com Assinatura de Arquivo

```yaml
- name: Build aplicação
  run: dotnet publish -c Release -o ./dist

- name: Assinar executável
  uses: ColibriAgile/build-tools/.github/actions/assinar@master
  with:
    file-path: ./dist/MeuApp.exe
    token: ${{ secrets.GITHUB_TOKEN }}

- name: Validar assinatura
  uses: ColibriAgile/build-tools/.github/actions/assinar@master
  with:
    file-path: ./dist/MeuApp.exe
    validate: true
    token: ${{ secrets.GITHUB_TOKEN }}
```

### 6. Publicação de Artefatos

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
    tag-prefix: "app-"
    repo-key: ${{ secrets.GITHUB_TOKEN }}
    keep-latest: 10
```

### 7. Testes com Cobertura

```yaml
- name: Executar Testes
  uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
  with:
    project-suffix: .Testes
    codecov-token: ${{ secrets.CODECOV_TOKEN }}
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

### 8. Validação de Arquivos

```yaml
- name: Validar artefatos críticos
  uses: ColibriAgile/build-tools/.github/actions/validar-arquivos@master
  with:
    files: |
      build/MeuApp.exe
      build/config.json
      docs/README.md
    abort-on-error: true
    base-path: ./

- name: Validar arquivos opcionais
  id: validar-opcionais
  uses: ColibriAgile/build-tools/.github/actions/validar-arquivos@master
  with:
    files: 'extras/manual.pdf;assets/logo.png'
    abort-on-error: false

- name: Relatório de validação
  run: |
    echo "Arquivos encontrados: ${{ steps.validar-opcionais.outputs.existing-files-count }}"
    echo "Arquivos não encontrados: ${{ steps.validar-opcionais.outputs.missing-files-count }}"
```

### 9. Limpeza com Filtros

```yaml
- name: Limpar arquivos de build .NET
  uses: ColibriAgile/build-tools/.github/actions/limpar-com-filtro@master
  with:
    patterns: |
      **/bin/*.*
      **/obj/*.*
      **/*.pdb
      **/*.xml
    base-path: ./src

- name: Limpeza completa de temporários
  id: limpeza
  uses: ColibriAgile/build-tools/.github/actions/limpar-com-filtro@master
  with:
    patterns: |
      *.tmp
      *.log
      **/temp/**
      **/cache/**
    continue-on-error: true
    verbose: true

- name: Relatório de limpeza
  run: |
    echo "Arquivos removidos: ${{ steps.limpeza.outputs.files-removed }}"
    echo "Pastas removidas: ${{ steps.limpeza.outputs.folders-removed }}"
    echo "Sucesso: ${{ steps.limpeza.outputs.success }}"
```

### 10. Cópia de Arquivos com Mapeamentos

```yaml
- name: Preparar distribuição
  id: copiar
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

- name: Relatório de cópia
  run: |
    echo "Arquivos copiados: ${{ steps.copiar.outputs.files-copied }}"
    echo "Pastas copiadas: ${{ steps.copiar.outputs.folders-copied }}"
    echo "Mapeamentos processados: ${{ steps.copiar.outputs.mappings-processed }}"

- name: Copiar configurações por ambiente
  uses: ColibriAgile/build-tools/.github/actions/copiar-arquivos@master
  with:
    source-targets: |
      config/production.json->deploy/config/app.json
      scripts/*.sql->deploy/database/
      assets/->deploy/wwwroot/
    clean-target: true
```

### 11. Android assinado (APK + AAB para a Play)

```yaml
- name: Obter versão
  id: obter-versao
  uses: ColibriAgile/build-tools/.github/actions/versao-ini@master
  with:
    ini-version-path: repo/.build/versao.ini

# npm ci, npm run build e npx cap sync android ficam aqui, no workflow do projeto.

- name: Build Android
  id: android
  uses: ColibriAgile/build-tools/.github/actions/build-android@master
  with:
    project-dir: repo/App.Frontend/android
    version: ${{ steps.obter-versao.outputs.version }}
    tasks: assembleLocalRelease bundlePlayRelease
    keystore-base64: ${{ secrets.APP_KEYSTORE_BASE64 }}
    keystore-password: ${{ secrets.APP_KEYSTORE_PASSWORD }}
    key-alias: ${{ secrets.APP_KEY_ALIAS }}
    key-password: ${{ secrets.APP_KEY_PASSWORD }}
    artifact-name: App-${{ steps.obter-versao.outputs.version }}
    artifact-filter: '*.aab'
```

## Dependências Externas

### GitHub Actions Utilizados

- `actions/checkout@v5` - Checkout de repositórios
- `actions/setup-python@v5` - Configuração Python
- `actions/upload-artifact@v4` - Upload de artefatos
- `actions/setup-java@v6` - JDK para o Gradle (build-android)
- `actions/upload-artifact@v7` - Upload de artefatos (build-android)
- `robinraju/release-downloader@v1` - Download de releases
- `softprops/action-gh-release@v2` - Criação de releases
- `dev-drprasad/delete-older-releases@v0.3.4` - Limpeza de releases
- `codecov/codecov-action@v5` - Upload de cobertura
- `dorny/test-reporter@v2` - Relatórios de teste

### Ferramentas e Executáveis

- **BuildTools.exe** - Ferramenta principal de empacotamento (ColibriAgile/build-tools)
- **7z** - Compactação de arquivos
- **PyInstaller** - Geração de executáveis Python
- **Inno Setup (ISCC.exe)** - Geração de instaladores
- **Delphi XE2** - Compilador Delphi
- **.NET SDK** - Compilação e publicação .NET
- **Android SDK** - Build Android (`build-android`; o runner define `ANDROID_HOME` ou `ANDROID_SDK_ROOT`)

### Repositórios Dependentes

- `ColibriAgile/build-tools` - Source do BuildTools.exe
- `ColibriAgile/comum` - Repositório comum compartilhado

---

## Notas de Versionamento

- Actions de **produção estável**: `@production`
- Actions em **desenvolvimento**: `@master`
- Para mudanças críticas, sempre teste em branch antes de fazer merge

## Contribuição

Ao modificar actions:

1. Teste em repositório de exemplo primeiro
2. Mantenha compatibilidade com versões anteriores quando possível
3. Atualize este README.md com as mudanças
4. Use tags semânticas para releases importantes

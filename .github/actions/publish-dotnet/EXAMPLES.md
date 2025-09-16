# Exemplos de Uso - Publish .NET Application Action

Este documento contém exemplos práticos de como usar a action `publish-dotnet` com diferentes cenários.

## 📋 Índice

1. [Publicação de um único projeto](#publicação-de-um-único-projeto)
2. [Publicação de múltiplos projetos](#publicação-de-múltiplos-projetos)
3. [Usando variáveis para lista de projetos](#usando-variáveis-para-lista-de-projetos)
4. [Com argumentos de publicação customizados](#com-argumentos-de-publicação-customizados)
5. [Integração com matrix strategy](#integração-com-matrix-strategy)

## Publicação de um único projeto

### Exemplo básico

```yaml
name: Publicar Aplicação Simples
on: [push]

jobs:
  publish:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      
      - name: Publicar aplicação
        uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
        with:
          csproj-file: './MeuApp/MeuApp.csproj'
          target-folder: './publish'
          version: '1.0.0'
```

### Com argumentos customizados

```yaml
- name: Publicar aplicação otimizada
  uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
  with:
    csproj-file: './MeuApp/MeuApp.csproj'
    target-folder: './publish'
    version: '1.2.3'
    additional-publish-args: |
      --property:PublishSingleFile=true
      --property:SelfContained=false
      --property:PublishTrimmed=true
```

## Publicação de múltiplos projetos

### Projetos em pastas diferentes

```yaml
- name: Publicar múltiplas aplicações
  uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
  with:
    csproj-file: |
      ./WebAPI/WebAPI.csproj
      ./ConsoleApp/ConsoleApp.csproj
      ./WorkerService/WorkerService.csproj
    target-folder: './dist'
    version: '2.1.0'
```

### Todos os projetos de uma solution

```yaml
- name: Descobrir e publicar todos os projetos
  run: |
    # Encontra todos os arquivos .csproj na solution
    $projects = Get-ChildItem -Recurse -Filter "*.csproj" | Where-Object { 
      $_.Directory.Name -notlike "*Test*" -and $_.Directory.Name -notlike "*Tests*" 
    } | ForEach-Object { $_.FullName }
    
    # Cria lista separada por quebra de linha
    $projectList = $projects -join "`n"
    echo "PROJECTS_LIST=$projectList" >> $env:GITHUB_ENV
  shell: pwsh

- name: Publicar todos os projetos descobertos
  uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
  with:
    csproj-file: ${{ env.PROJECTS_LIST }}
    target-folder: './publish-all'
    version: ${{ github.run_number }}
```

## Usando variáveis para lista de projetos

### Com variáveis de ambiente

```yaml
env:
  MAIN_PROJECTS: |
    ./Core/MyApp.Core.csproj
    ./API/MyApp.API.csproj
    ./Worker/MyApp.Worker.csproj

jobs:
  publish:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      
      - name: Publicar projetos principais
        uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
        with:
          csproj-file: ${{ env.MAIN_PROJECTS }}
          target-folder: './releases'
          version: '3.0.0'
```

### Com step anterior

```yaml
- name: Determinar projetos para publicar
  id: projects
  run: |
    if ($env:PUBLISH_ALL -eq "true") {
      $projects = @(
        "./Project1/Project1.csproj",
        "./Project2/Project2.csproj", 
        "./Project3/Project3.csproj"
      ) -join "`n"
    } else {
      $projects = "./MainProject/MainProject.csproj"
    }
    echo "list=$projects" >> $env:GITHUB_OUTPUT
  shell: pwsh

- name: Publicar projetos selecionados
  uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
  with:
    csproj-file: ${{ steps.projects.outputs.list }}
    target-folder: './output'
    version: '1.0.0'
```

## Com argumentos de publicação customizados

### Diferentes configurações por ambiente

```yaml
- name: Publicar para produção
  if: github.ref == 'refs/heads/main'
  uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
  with:
    csproj-file: |
      ./WebApp/WebApp.csproj
      ./API/API.csproj
    target-folder: './production'
    version: ${{ github.ref_name }}
    additional-publish-args: |
      --property:PublishSingleFile=true
      --property:SelfContained=true
      --property:PublishTrimmed=true
      --property:EnableCompressionInSingleFile=true

- name: Publicar para desenvolvimento
  if: github.ref != 'refs/heads/main'
  uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
  with:
    csproj-file: |
      ./WebApp/WebApp.csproj
      ./API/API.csproj
    target-folder: './development'
    version: 'dev-${{ github.sha }}'
    additional-publish-args: |
      --property:SelfContained=false
      --property:PublishSingleFile=false
```

## Integração com matrix strategy

### Múltiplos runtime targets

```yaml
strategy:
  matrix:
    runtime: [win-x64, linux-x64, osx-x64]
    project:
      - name: "WebAPI"
        path: "./WebAPI/WebAPI.csproj"
      - name: "ConsoleApp" 
        path: "./ConsoleApp/ConsoleApp.csproj"

steps:
  - uses: actions/checkout@v4
  
  - name: Publicar ${{ matrix.project.name }} para ${{ matrix.runtime }}
    uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
    with:
      csproj-file: ${{ matrix.project.path }}
      target-folder: './dist/${{ matrix.project.name }}-${{ matrix.runtime }}'
      version: '1.0.0'
      additional-publish-args: |
        --runtime ${{ matrix.runtime }}
        --property:PublishSingleFile=true
        --property:SelfContained=true
```

### Múltiplos grupos de projetos

```yaml
strategy:
  matrix:
    group:
      - name: "core"
        projects: |
          ./Core/Core.csproj
          ./Shared/Shared.csproj
      - name: "apps"
        projects: |
          ./WebApp/WebApp.csproj
          ./API/API.csproj
          ./Worker/Worker.csproj
      - name: "tools"
        projects: |
          ./CLI/CLI.csproj
          ./Migration/Migration.csproj

steps:
  - uses: actions/checkout@v4
  
  - name: Publicar grupo ${{ matrix.group.name }}
    uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
    with:
      csproj-file: ${{ matrix.group.projects }}
      target-folder: './dist/${{ matrix.group.name }}'
      version: '1.0.0'
```

## 💡 Dicas e Boas Práticas

### Organizando logs

Para workflows com muitos projetos, habilite debug para ver logs mais detalhados:

```yaml
env:
  ACTIONS_STEP_DEBUG: true
```

### Tratamento de falhas

A action continua processando outros projetos mesmo se um falhar. Para comportamento diferente:

```yaml
- name: Publicar com falha rápida
  uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
  with:
    csproj-file: |
      ./Project1/Project1.csproj
      ./Project2/Project2.csproj
    target-folder: './output'
  continue-on-error: false  # Para o workflow na primeira falha
```

### Paths relativos vs absolutos

Sempre use paths relativos à raiz do repositório:

```yaml
# ✅ Correto
csproj-file: './src/MyApp/MyApp.csproj'

# ❌ Evitar paths absolutos
csproj-file: '/home/runner/work/repo/src/MyApp/MyApp.csproj'
```

### Versionamento semântico

Use tags Git ou números de build para versionamento:

```yaml
# Com tag Git
version: ${{ github.ref_name }}

# Com run number
version: '1.0.${{ github.run_number }}'

# Com SHA curto
version: '1.0.0-${{ github.sha }}' | head -c 15
```

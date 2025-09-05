# Exemplo de Workflow usando build-sln

Este é um exemplo de como usar a action `build-sln` em um workflow do GitHub Actions.

## Workflow Básico

```yaml
name: Build Solution

on:
  push:
    branches: [ main, develop ]
  pull_request:
    branches: [ main ]

jobs:
  build:
    runs-on: ubuntu-latest
    
    steps:
    - name: Checkout do código
      uses: actions/checkout@v4
      
    - name: Setup .NET
      uses: actions/setup-dotnet@v4
      with:
        dotnet-version: '8.0.x'
        
    - name: Construir solução
      uses: ColibriAgile/build-tools/.github/actions/build-sln@master
      with:
        sln-file: './src/MinhaSolucao.sln'
        configuration: 'Release'
        version: '1.0.0'
```

## Workflow Avançado com Matrix

```yaml
name: Build Multi-Framework

on:
  push:
    branches: [ main ]

jobs:
  build:
    runs-on: ${{ matrix.os }}
    strategy:
      matrix:
        os: [ubuntu-latest, windows-latest]
        framework: [net6.0, net8.0]
        configuration: [Debug, Release]
        
    steps:
    - name: Checkout do código
      uses: actions/checkout@v4
      
    - name: Setup .NET
      uses: actions/setup-dotnet@v4
      with:
        dotnet-version: |
          6.0.x
          8.0.x
        
    - name: Construir solução - ${{ matrix.framework }} (${{ matrix.configuration }})
      uses: ColibriAgile/build-tools/.github/actions/build-sln@master
      with:
        sln-file: './MinhaSolucao.sln'
        configuration: ${{ matrix.configuration }}
        target-framework: ${{ matrix.framework }}
        output-path: './artifacts/${{ matrix.os }}-${{ matrix.framework }}-${{ matrix.configuration }}'
        additional-build-args: '--verbosity minimal --no-logo'
```

## Workflow com Publicação de Artefatos

```yaml
name: Build e Publicar Artefatos

on:
  push:
    tags: ['v*']

jobs:
  build-and-publish:
    runs-on: windows-latest
    
    steps:
    - name: Checkout do código
      uses: actions/checkout@v4
      
    - name: Setup .NET
      uses: actions/setup-dotnet@v4
      with:
        dotnet-version: '8.0.x'
        
    - name: Extrair versão da tag
      id: get-version
      shell: pwsh
      run: |
        $version = "${{ github.ref_name }}" -replace '^v', ''
        Write-Output "version=$version" | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
        
    - name: Construir solução
      id: build
      uses: ColibriAgile/build-tools/.github/actions/build-sln@master
      with:
        sln-file: './MinhaSolucao.sln'
        configuration: 'Release'
        version: ${{ steps.get-version.outputs.version }}
        output-path: './dist'
        restore-packages: 'true'
        additional-build-args: '--no-logo --verbosity minimal'
        
    - name: Publicar artefatos
      uses: actions/upload-artifact@v4
      with:
        name: build-artifacts-${{ steps.get-version.outputs.version }}
        path: ${{ steps.build.outputs.build-path }}
        retention-days: 30
```

## Integração com Outras Actions

```yaml
name: Build Completo com Testes

on:
  push:
    branches: [ main ]

jobs:
  build-and-test:
    runs-on: ubuntu-latest
    
    steps:
    - name: Checkout
      uses: actions/checkout@v4
      
    - name: Setup .NET
      uses: actions/setup-dotnet@v4
      with:
        dotnet-version: '8.0.x'
        
    # Build da solução
    - name: Build da solução
      id: build
      uses: ColibriAgile/build-tools/.github/actions/build-sln@master
      with:
        sln-file: './MySolution.sln'
        configuration: 'Release'
        output-path: './build-output'
        
    # Executar testes
    - name: Executar testes
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        test-projects: './tests/**/*.csproj'
        
    # Usar outras actions do build-tools se necessário
    - name: Validar arquivos gerados
      uses: ColibriAgile/build-tools/.github/actions/validar-arquivos@master
      with:
        pasta-verificacao: ${{ steps.build.outputs.build-path }}
```

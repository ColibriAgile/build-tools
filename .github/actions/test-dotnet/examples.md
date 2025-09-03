# Exemplos de Uso da Action Test .NET Projects

## Exemplo 1: Uso Simples (Padrão)

```yaml
name: CI

on: [push, pull_request]

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@v5
    - uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
```

**O que faz:**

- Procura por projetos `*.Testes.csproj`
- Executa restore e test com cobertura
- Publica resultados como artefatos

## Exemplo 2: Múltiplos Tipos de Teste

```yaml
name: Complete Test Suite

on: [push, pull_request]

jobs:
  unit-tests:
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@v5
    - name: Unit Tests
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        project-suffix: '.UnitTests'

  integration-tests:
    runs-on: ubuntu-latest
    needs: unit-tests
    steps:
    - uses: actions/checkout@v5
    - name: Integration Tests
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        project-suffix: '.IntegrationTests'

  end-to-end-tests:
    runs-on: ubuntu-latest
    needs: [unit-tests, integration-tests]
    steps:
    - uses: actions/checkout@v5
    - name: E2E Tests
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        project-suffix: '.E2ETests'
```

## Exemplo 3: Matrix Strategy

```yaml
name: Cross-Platform Tests

on: [push, pull_request]

jobs:
  test:
    runs-on: ${{ matrix.os }}
    strategy:
      matrix:
        os: [ubuntu-latest, windows-latest, macos-latest]
        dotnet-version: ['6.0.x', '7.0.x', '8.0.x']
    
    steps:
    - uses: actions/checkout@v5
    - uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        dotnet-version: ${{ matrix.dotnet-version }}
        upload-codecov: ${{ matrix.os == 'ubuntu-latest' && matrix.dotnet-version == '8.0.x' }}
        codecov-token: ${{ secrets.CODECOV_TOKEN }}
        repository-slug: ${{ github.repository }}
```

## Exemplo 4: Monorepo com Múltiplos Projetos

```yaml
name: Monorepo Tests

on: [push, pull_request]

jobs:
  test-api:
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@v5
    - name: API Tests
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        working-directory: './src/api'
        project-suffix: '.Tests'

  test-web:
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@v5
    - name: Web Tests
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        working-directory: './src/web'
        project-suffix: '.Tests'

  test-shared:
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@v5
    - name: Shared Library Tests
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        working-directory: './src/shared'
        project-suffix: '.Tests'
```

## Exemplo 5: Com Setup Customizado

```yaml
name: Custom Setup Tests

on: [push, pull_request]

jobs:
  test:
    runs-on: ubuntu-latest
    
    services:
      postgres:
        image: postgres:13
        env:
          POSTGRES_PASSWORD: password
        options: >-
          --health-cmd pg_isready
          --health-interval 10s
          --health-timeout 5s
          --health-retries 5
    
    steps:
    - uses: actions/checkout@v5
    
    - name: Setup Database
      run: |
        echo "DATABASE_CONNECTION_STRING=Host=localhost;Database=testdb;Username=postgres;Password=password" >> $GITHUB_ENV
    
    - name: Run Tests
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        project-suffix: '.IntegrationTests'
        verbosity: 'detailed'
        upload-codecov: 'true'
        codecov-token: ${{ secrets.CODECOV_TOKEN }}
        repository-slug: ${{ github.repository }}
```

## Exemplo 6: Conditional Codecov Upload

```yaml
name: Smart Coverage Upload

on: 
  push:
    branches: [main]
  pull_request:
    branches: [main]

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@v5
    
    - name: Run Tests
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        upload-codecov: ${{ github.event_name == 'push' && github.ref == 'refs/heads/main' }}
        codecov-token: ${{ secrets.CODECOV_TOKEN }}
        repository-slug: ${{ github.repository }}
```

## Exemplo 7: Self-Hosted Runner com Cache

```yaml
name: Self-Hosted with Cache

on: [push, pull_request]

jobs:
  test:
    runs-on: [self-hosted, linux]
    
    steps:
    - uses: actions/checkout@v5
    
    - name: Cache NuGet packages
      uses: actions/cache@v3
      with:
        path: ~/.nuget/packages
        key: ${{ runner.os }}-nuget-${{ hashFiles('**/*.csproj') }}
        restore-keys: |
          ${{ runner.os }}-nuget-
    
    - name: Run Tests
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        verbosity: 'minimal'
        upload-codecov: 'true'
        codecov-token: ${{ secrets.CODECOV_TOKEN }}
        repository-slug: ${{ github.repository }}
```

## Exemplo 8: Workflow Completo com Deploy

```yaml
name: CI/CD Pipeline

on:
  push:
    branches: [main]
  pull_request:
    branches: [main]

jobs:
  test:
    runs-on: ubuntu-latest
    outputs:
      test-success: ${{ steps.tests.outcome == 'success' }}
    
    steps:
    - uses: actions/checkout@v5
    
    - name: Run Tests
      id: tests
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        upload-codecov: 'true'
        codecov-token: ${{ secrets.CODECOV_TOKEN }}
        repository-slug: ${{ github.repository }}
  
  deploy:
    runs-on: ubuntu-latest
    needs: test
    if: github.ref == 'refs/heads/main' && needs.test.outputs.test-success == 'true'
    
    steps:
    - uses: actions/checkout@v5
    - name: Deploy
      run: echo "Deploying application..."
```

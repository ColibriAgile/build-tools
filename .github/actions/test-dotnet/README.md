# Test .NET Projects with Coverage Action

Esta action genérica automaticamente descobre e executa testes em projetos .NET com cobertura de código.

## Funcionalidades

- 🔍 **Descoberta automática**: Encontra projetos de teste baseado em padrão de nome
- 📦 **Restore automático**: Executa `dotnet restore` em todos os projetos descobertos
- 🧪 **Execução de testes**: Roda `dotnet test` com cobertura de código
- 📊 **Publicação de resultados**: Upload de resultados de teste e cobertura
- 🚀 **Upload para Codecov**: Integração opcional com Codecov
- 📋 **Relatórios no GitHub**: Publicação de resultados diretamente no GitHub

## Parâmetros

| Parâmetro | Descrição | Obrigatório | Padrão |
|-----------|-----------|-------------|---------|
| `project-suffix` | Sufixo dos projetos de teste a serem descobertos | ❌ | `.Testes` |
| `working-directory` | Diretório de trabalho onde procurar pelos projetos | ❌ | `.` |
| `upload-codecov` | Se deve fazer upload dos resultados para o Codecov | ❌ | `true` |
| `codecov-token` | Token do Codecov para upload dos resultados | ❌ | `''` |
| `repository-slug` | Slug do repositório para o Codecov (ex: owner/repo) | ❌ | `''` |
| `verbosity` | Nível de verbosidade do dotnet test | ❌ | `normal` |
| `exclude-paths` | Caminhos ou padrões a serem excluídos da descoberta (separados por vírgula) | ❌ | `''` |
| `additional-test-args` | Argumentos adicionais para o comando de teste (ex: --property:RuntimeIdentifier=win-x64 --property:PlatformTarget=x64) | ❌ | `''` |
| `ssh-private-key` | Chave SSH para autenticação com repositórios (secrets.SSH_PRIVATE_KEY) | ✅ | |
| `repo-key` | Token para operações no repositório durante empacotamento (secrets.REPO_KEY) | ✅ | |
| `additional-repos` | Lista de repositórios adicionais para checkout no formato Owner/repo, um por linha. Cada repo será clonado em uma pasta com o nome do repositório. | ❌ | `''` |

## Exemplo de Uso

### Uso Básico

```yaml
name: Testes

on:
  push:
    branches: [ main ]
  pull_request:
    branches: [ main ]

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
    - name: Run .NET Tests
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
        repo-key: ${{ secrets.REPO_KEY }}
```

### Uso com Repositórios Adicionais

```yaml
name: Testes

on:
  push:
    branches: [ main ]
  pull_request:
    branches: [ main ]

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
    - name: Run .NET Tests with Additional Repos
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
        repo-key: ${{ secrets.REPO_KEY }}
        additional-repos: |
          ColibriAgile/shared-library
          ColibriAgile/test-utils
```

### Uso Completo

```yaml
name: Testes

on:
  push:
    branches: [ main ]
  pull_request:
    branches: [ main ]

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
    - name: Run .NET Tests with Coverage
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        project-suffix: '.Testes'
        working-directory: './src'
        upload-codecov: 'true'
        codecov-token: ${{ secrets.CODECOV_TOKEN }}
        repository-slug: 'owner/repo'
        ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
        repo-key: ${{ secrets.REPO_KEY }}
        additional-repos: |
          ColibriAgile/shared-components
          ColibriAgile/test-utilities
```

## Repositórios Adicionais

Esta action agora suporta o checkout de repositórios adicionais que podem ser necessários para os testes. Os repositórios são clonados em pastas separadas e ficam disponíveis durante toda a execução dos testes.

### Estrutura de Arquivos com Repositórios Adicionais

Quando repositórios adicionais são especificados, a estrutura de arquivos no workspace será:

```text
workspace/
├── repo/                    # Repositório principal (onde estão os testes)
├── comum/                   # Repositório comum (ColibriAgile/comum)
├── shared-components/       # Repositório adicional 1
└── test-utilities/          # Repositório adicional 2
```

### Exemplo de Uso com Repositórios Adicionais

```yaml
- name: Run Tests with Shared Components
  uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
  with:
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
    additional-repos: |
      ColibriAgile/shared-library
      ColibriAgile/common-utils
      MyOrg/test-helpers
```

### Diferentes Padrões de Projeto

```yaml
# Para projetos terminados em .Tests
- name: Run Unit Tests
  uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
  with:
    project-suffix: '.Tests'
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}

# Para projetos terminados em .IntegrationTests
- name: Run Integration Tests
  uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
  with:
    project-suffix: '.IntegrationTests'
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

### Excluindo Submódulos e Pastas Específicas

```yaml
# Excluir uma pasta específica
- name: Run Tests (excluindo submódulos)
  uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
  with:
    exclude-paths: 'submodules'
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}

# Excluir múltiplas pastas
- name: Run Tests (excluindo várias pastas)
  uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
  with:
    exclude-paths: 'submodules, vendors, third-party'
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}

# Excluir padrões específicos
- name: Run Tests (excluindo padrões)
  uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
  with:
    exclude-paths: 'external/, *submodule*, legacy'
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}

# Combinando com outros parâmetros
- name: Run Tests Completo
  uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
  with:
    project-suffix: '.Testes'
    exclude-paths: 'submodules, legacy, external'
    upload-codecov: 'true'
    codecov-token: ${{ secrets.CODECOV_TOKEN }}
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

### Testes com Argumentos Personalizados

```yaml
# Testar para Windows x64
- name: Run Tests (Windows x64)
  uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
  with:
    additional-test-args: '--property:RuntimeIdentifier=win-x64 --property:PlatformTarget=x64'
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}

# Testar para Linux x64
- name: Run Tests (Linux x64)
  uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
  with:
    additional-test-args: '--property:RuntimeIdentifier=linux-x64 --property:PlatformTarget=x64'
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}

# Argumentos múltiplos com quebra de linha (YAML)
- name: Run Tests (argumentos complexos)
  uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
  with:
    additional-test-args: >
      --property:RuntimeIdentifier=win-x64
      --property:PlatformTarget=x64
      --property:PublishSingleFile=true
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}

# Matrix strategy para múltiplas plataformas
jobs:
  test:
    strategy:
      matrix:
        include:
          - os: ubuntu-latest
            runtime: linux-x64
            platform: x64
          - os: windows-latest
            runtime: win-x64
            platform: x64
          - os: macos-latest
            runtime: osx-x64
            platform: x64
    
    runs-on: ${{ matrix.os }}
    steps:
    - uses: actions/checkout@v5
    
    - name: Run Tests for ${{ matrix.runtime }}
      uses: ColibriAgile/build-tools/.github/actions/test-dotnet@master
      with:
        additional-test-args: '--property:RuntimeIdentifier=${{ matrix.runtime }} --property:PlatformTarget=${{ matrix.platform }}'
        ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
        repo-key: ${{ secrets.REPO_KEY }}
```

## Como Funciona

1. **Descoberta**: A action procura recursivamente por arquivos `.csproj` que terminem com o sufixo especificado
2. **Filtragem**: Aplica exclusões baseadas nos padrões especificados em `exclude-paths`
3. **Restore**: Executa `dotnet restore` em cada projeto encontrado (a partir do diretório do projeto)
4. **Testes**: Executa `dotnet test` com cobertura de código para cada projeto
   - Argumentos adicionais podem ser especificados via `additional-test-args`
5. **Coleta**: Coleta resultados `.trx` e arquivos de cobertura `.xml`
6. **Publicação**: Faz upload dos artefatos e publica resultados no GitHub
7. **Codecov**: Opcionalmente envia cobertura para o Codecov

## Argumentos Adicionais (`additional-test-args`)

O parâmetro `additional-test-args` permite especificar argumentos personalizados para o comando `dotnet test`, seguindo o mesmo padrão da action de build.

### Formato
Os argumentos podem ser passados de diferentes formas:

**Formato simples (uma linha):**
```yaml
additional-test-args: '--property:RuntimeIdentifier=win-x64 --property:PlatformTarget=x64'
```

**Formato com quebra de linha (YAML):**
```yaml
additional-test-args: >
  --property:RuntimeIdentifier=win-x64
  --property:PlatformTarget=x64
  --property:PublishSingleFile=true
```

### Argumentos Comuns

- **Runtime Identifier**: `--property:RuntimeIdentifier=win-x64`
- **Platform Target**: `--property:PlatformTarget=x64`
- **Configuration**: `--configuration Release`
- **Framework**: `--framework net8.0`
- **Verbosity**: `--verbosity detailed`

### Exemplo de Comando Gerado
```bash
# Sem argumentos adicionais
dotnet test MyProject.Tests.csproj --verbosity normal --collect:"XPlat Code Coverage" --logger trx

# Com argumentos adicionais
dotnet test MyProject.Tests.csproj --verbosity normal --collect:"XPlat Code Coverage" --logger trx --property:RuntimeIdentifier=win-x64 --property:PlatformTarget=x64
```

## Exclusão de Pastas (`exclude-paths`)

O parâmetro `exclude-paths` permite excluir projetos de teste específicos da descoberta automática:

### Formatos Suportados:
- **Nome da pasta**: `submodules` - exclui qualquer projeto que contenha "submodules" no caminho
- **Caminho parcial**: `external/` - exclui projetos em pastas que comecem com "external/"
- **Wildcards**: `*legacy*` - exclui projetos que contenham "legacy" em qualquer parte do caminho
- **Múltiplas exclusões**: `submodules, vendors, third-party` - separadas por vírgula

### Exemplos de Exclusão:
```text
Estrutura:
├── src/MainProject.Testes/           # ✅ Incluído
├── submodules/SubProject.Testes/     # 🚫 Excluído (exclude-paths: 'submodules')
├── external/ThirdParty.Testes/       # 🚫 Excluído (exclude-paths: 'external')
├── legacy/OldProject.Testes/         # 🚫 Excluído (exclude-paths: 'legacy')
└── vendors/VendorLib.Testes/         # 🚫 Excluído (exclude-paths: 'vendors')
```

## Estrutura de Projeto Suportada

A action funciona com qualquer estrutura de projeto, desde que os projetos de teste sigam o padrão de nomenclatura:

```text
├── src/
│   ├── MeuProjeto/
│   │   └── MeuProjeto.csproj
│   └── MeuProjeto.Testes/
│       └── MeuProjeto.Testes.csproj
├── tests/
│   ├── UnitTests/
│   │   └── UnitTests.csproj (não será descoberto)
│   └── IntegrationTests.Testes/
│       └── IntegrationTests.Testes.csproj (será descoberto)
└── MyProject.Tests/
    └── MyProject.Tests.csproj (não será descoberto com sufixo padrão)
```

## Saídas (Outputs)

A action não produz outputs diretos, mas gera os seguintes artefatos:

- **test-results-[run-id]**: Arquivos `.trx` com resultados dos testes
- **code-coverage-[run-id]**: Arquivos de cobertura em formato Cobertura XML

## Requisitos

- Projetos .NET com suporte ao `dotnet test`
- Projetos de teste configurados para gerar cobertura de código
- (Opcional) Token do Codecov para upload de cobertura

## Troubleshooting

### Nenhum projeto encontrado

```text
❌ Nenhum projeto de teste encontrado com o sufixo '.Testes'
```

**Solução**: Verifique se os nomes dos projetos terminam exatamente com o sufixo especificado.

### Falha no restore

```text
❌ Falha ao restaurar dependências para projeto.csproj
```

**Solução**: Verifique se todos os pacotes NuGet estão disponíveis e as referências estão corretas.

### Testes não passam

```text
❌ Testes falharam para projeto.csproj
```

**Solução**: A action continuará executando outros projetos, mas marcará o job como falhado no final.

### Erro no Codecov - "Got unexpected extra argument"

```text
Error: Got unexpected extra argument (./TestResults\...\coverage.cobertura.xml)
```

**Causa**: A CLI do Codecov v5+ não aceita mais o parâmetro `files` com wildcards no formato Windows.

**Solução**: A action foi atualizada para remover o parâmetro `files` específico, permitindo que o Codecov descubra automaticamente os arquivos de cobertura no diretório especificado.

### Upload do Codecov não funciona

**Verificações:**

1. ✅ Token configurado corretamente: `codecov-token: ${{ secrets.CODECOV_TOKEN }}`
2. ✅ Repository slug correto: `repository-slug: 'owner/repo'`
3. ✅ Upload habilitado: `upload-codecov: 'true'`
4. ✅ Arquivos de cobertura gerados (verifique os logs de debug)

### Codecov não encontra arquivos de cobertura

**Solução**: Verifique se seus projetos de teste estão configurados para gerar cobertura:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  
  <ItemGroup>
    <PackageReference Include="coverlet.collector" Version="6.0.0">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers</IncludeAssets>
    </PackageReference>
  </ItemGroup>
</Project>
```

### Erro de dependências relativas - "was not found"

```text
error MSB4019: The imported project "..\_lib\CoLib.Cache\Cache.projitems" was not found
```

**Causa**: O projeto de teste tem dependências com caminhos relativos que só funcionam quando executados do diretório correto do projeto.

**Solução**: A action foi atualizada para executar `dotnet restore` e `dotnet test` a partir do diretório onde está localizado cada projeto, garantindo que as dependências relativas sejam resolvidas corretamente.

**Como funciona agora:**

1. A action muda para o diretório do projeto de teste (`Push-Location`)
2. Executa o comando usando apenas o nome do arquivo `.csproj`
3. Retorna ao diretório original (`Pop-Location`)

**Estrutura suportada:**

```text
├── ProjectA/
│   ├── ProjectA.csproj
│   └── ProjectA.Testes/
│       └── ProjectA.Testes.csproj  # ✅ Executado de dentro do diretório
├── _lib/
│   └── SharedLib/
│       └── SharedLib.projitems     # ✅ Dependência relativa funciona
└── ProjectB.Testes/
    └── ProjectB.Testes.csproj
```

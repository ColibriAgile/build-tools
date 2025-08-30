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
| `dotnet-version` | Versão do .NET SDK a ser usada | ❌ | `''` |
| `upload-codecov` | Se deve fazer upload dos resultados para o Codecov | ❌ | `true` |
| `codecov-token` | Token do Codecov para upload dos resultados | ❌ | `''` |
| `repository-slug` | Slug do repositório para o Codecov (ex: owner/repo) | ❌ | `''` |
| `verbosity` | Nível de verbosidade do dotnet test | ❌ | `normal` |
| `exclude-paths` | Caminhos ou padrões a serem excluídos da descoberta (separados por vírgula) | ❌ | `''` |
| `runtime-identifier` | Runtime Identifier para dotnet test (ex: win-x64, linux-x64, osx-x64) | ❌ | `''` |
| `platform-target` | Platform Target para dotnet test (ex: x86, x64, AnyCPU, arm64) | ❌ | `''` |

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
    - uses: actions/checkout@v5
    
    - name: Run .NET Tests
      uses: ./.github/actions/test-dotnet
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
    - uses: actions/checkout@v5
    
    - name: Run .NET Tests with Coverage
      uses: ./.github/actions/test-dotnet
      with:
        project-suffix: '.Testes'
        working-directory: './src'
        dotnet-version: '8.0.x'
        upload-codecov: 'true'
        codecov-token: ${{ secrets.CODECOV_TOKEN }}
        repository-slug: 'owner/repo'
        verbosity: 'detailed'
```

### Diferentes Padrões de Projeto

```yaml
# Para projetos terminados em .Tests
- name: Run Unit Tests
  uses: ./.github/actions/test-dotnet
  with:
    project-suffix: '.Tests'

# Para projetos terminados em .IntegrationTests
- name: Run Integration Tests
  uses: ./.github/actions/test-dotnet
  with:
    project-suffix: '.IntegrationTests'
```

### Excluindo Submódulos e Pastas Específicas

```yaml
# Excluir uma pasta específica
- name: Run Tests (excluindo submódulos)
  uses: ./.github/actions/test-dotnet
  with:
    exclude-paths: 'submodules'

# Excluir múltiplas pastas
- name: Run Tests (excluindo várias pastas)
  uses: ./.github/actions/test-dotnet
  with:
    exclude-paths: 'submodules, vendors, third-party'

# Excluir padrões específicos
- name: Run Tests (excluindo padrões)
  uses: ./.github/actions/test-dotnet
  with:
    exclude-paths: 'external/, *submodule*, legacy'

# Combinando com outros parâmetros
- name: Run Tests Completo
  uses: ./.github/actions/test-dotnet
  with:
    project-suffix: '.Testes'
    exclude-paths: 'submodules, legacy, external'
    upload-codecov: 'true'
    codecov-token: ${{ secrets.CODECOV_TOKEN }}
```

### Testes para Runtime Específico

```yaml
# Testar para Windows x64
- name: Run Tests (Windows x64)
  uses: ./.github/actions/test-dotnet
  with:
    runtime-identifier: 'win-x64'
    platform-target: 'x64'

# Testar para Windows x86 (32-bit)
- name: Run Tests (Windows x86)
  uses: ./.github/actions/test-dotnet
  with:
    runtime-identifier: 'win-x86'
    platform-target: 'x86'

# Testar para Linux x64
- name: Run Tests (Linux x64)
  uses: ./.github/actions/test-dotnet
  with:
    runtime-identifier: 'linux-x64'
    platform-target: 'x64'

# Resolver erro de compatibilidade
- name: Run Tests (compatibilidade corrigida)
  uses: ./.github/actions/test-dotnet
  with:
    runtime-identifier: 'win-x64'
    platform-target: 'AnyCPU'  # AnyCPU é compatível com qualquer runtime
    runtime-identifier: 'linux-x64'

# Testar para macOS x64
- name: Run Tests (macOS x64)
  uses: ./.github/actions/test-dotnet
  with:
    runtime-identifier: 'osx-x64'

# Matrix strategy para múltiplas plataformas
jobs:
  test:
    strategy:
      matrix:
        os: [ubuntu-latest, windows-latest, macos-latest]
        runtime: [linux-x64, win-x64, osx-x64]
        exclude:
          - os: ubuntu-latest
            runtime: win-x64
          - os: ubuntu-latest
            runtime: osx-x64
          - os: windows-latest
            runtime: linux-x64
          - os: windows-latest
            runtime: osx-x64
          - os: macos-latest
            runtime: linux-x64
          - os: macos-latest
            runtime: win-x64
    
    runs-on: ${{ matrix.os }}
    steps:
    - uses: actions/checkout@v5
    
    - name: Run Tests for ${{ matrix.runtime }}
      uses: ./.github/actions/test-dotnet
      with:
        runtime-identifier: ${{ matrix.runtime }}
```

## Como Funciona

1. **Descoberta**: A action procura recursivamente por arquivos `.csproj` que terminem com o sufixo especificado
2. **Filtragem**: Aplica exclusões baseadas nos padrões especificados em `exclude-paths`
3. **Restore**: Executa `dotnet restore` em cada projeto encontrado (a partir do diretório do projeto)
4. **Testes**: Executa `dotnet test` com cobertura de código para cada projeto
   - Se `runtime-identifier` for especificado, adiciona o parâmetro `-r <runtime-id>` ao comando
5. **Coleta**: Coleta resultados `.trx` e arquivos de cobertura `.xml`
6. **Publicação**: Faz upload dos artefatos e publica resultados no GitHub
7. **Codecov**: Opcionalmente envia cobertura para o Codecov

## Runtime Identifier (`runtime-identifier`)

O parâmetro `runtime-identifier` permite especificar a plataforma de destino para os testes:

### Runtime Identifiers Comuns:
- **Windows**: `win-x64`, `win-x86`, `win-arm64`
- **Linux**: `linux-x64`, `linux-arm64`, `linux-musl-x64`
- **macOS**: `osx-x64`, `osx-arm64`

### Exemplo de Comando Gerado:
```bash
# Sem runtime identifier
dotnet test MyProject.Tests.csproj --verbosity normal --collect:"XPlat Code Coverage"

# Com runtime identifier
dotnet test MyProject.Tests.csproj --verbosity normal --collect:"XPlat Code Coverage" -r win-x64
```

### Quando Usar:
- **Testes específicos de plataforma**: Quando você tem código que precisa ser testado em runtime específico
- **Aplicações nativas**: Para aplicações que usam bibliotecas nativas específicas da plataforma
- **CI/CD multi-plataforma**: Para garantir compatibilidade em diferentes sistemas operacionais

## Platform Target (`platform-target`)

O parâmetro `platform-target` especifica a arquitetura de destino para a compilação dos testes:

### Platform Targets Comuns:
- **x86**: Arquitetura 32-bit Intel/AMD
- **x64**: Arquitetura 64-bit Intel/AMD  
- **AnyCPU**: Qualquer arquitetura (padrão)
- **arm64**: Arquitetura ARM 64-bit

### Compatibilidade Runtime Identifier × Platform Target:

| Platform Target | Runtime Identifier Compatível |
|-----------------|-------------------------------|
| `x86` | `win-x86`, `linux-x86` |
| `x64` | `win-x64`, `linux-x64`, `osx-x64` |
| `arm64` | `win-arm64`, `linux-arm64`, `osx-arm64` |
| `AnyCPU` | Qualquer runtime identifier |

### Exemplo de Comando Gerado:
```bash
# Sem platform target
dotnet test MyProject.Tests.csproj -r win-x64

# Com platform target
dotnet test MyProject.Tests.csproj -r win-x86 --platform x86
```

### Resolvendo Erro de Compatibilidade:

**Erro comum:**
```
error NETSDK1032: The RuntimeIdentifier platform 'win-x64' and the PlatformTarget 'x86' must be compatible.
```

**Soluções:**
```yaml
# Opção 1: Corrigir a combinação
runtime-identifier: 'win-x86'  # Muda de win-x64 para win-x86
platform-target: 'x86'         # Mantém x86

# Opção 2: Usar AnyCPU
runtime-identifier: 'win-x64'
platform-target: 'AnyCPU'      # Muda de x86 para AnyCPU

# Opção 3: Combinar corretamente
runtime-identifier: 'win-x64'  # x64
platform-target: 'x64'         # x64 (compatível)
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

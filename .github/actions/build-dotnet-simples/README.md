# Build .NET Simples

GitHub Action para build simplificado de projetos .NET com apenas **1 arquivo .csproj**. Esta é uma versão mais limpa e direta, ideal para a maioria dos casos de uso.

## Quando usar esta action

- ✅ Você tem apenas **1 projeto** .csproj para fazer build
- ✅ Quer um workflow **simples e direto** sem complexidade desnecessária
- ✅ Não precisa de **múltiplos projetos** com argumentos diferentes por projeto
- ✅ Quer **facilidade de configuração** sem parâmetros extras

## Diferenças da action principal

| **build-dotnet-simples** | **build.dotnet** |
|---------------------------|-------------------|
| ✅ 1 projeto apenas | ⚙️ Múltiplos projetos |
| ✅ Configuração simples | ⚙️ Configuração complexa |
| ✅ Argumentos únicos | ⚙️ Argumentos por projeto |
| ✅ Sem separação de pastas | ⚙️ Pastas isoladas por projeto |

## Parâmetros

### 📋 Obrigatórios

| Parâmetro | Descrição |
|-----------|-----------|
| `csproj-file` | Caminho do arquivo `.csproj` a ser construído |
| `ssh-private-key` | Chave SSH para autenticação (use `secrets.SSH_PRIVATE_KEY`) |
| `repo-key` | Token para operações no repositório (use `secrets.REPO_KEY`) |

### ⚙️ Opcionais

| Parâmetro | Padrão | Descrição |
|-----------|--------|-----------|
| `base-folder` | `''` | Pasta base onde o repositório principal será clonado |
| `build-folder` | `repo/_build` | Pasta onde os arquivos `.iss` e `versao.ini` estão localizados |
| `temp-folder-name` | `''` | Nome da pasta dentro de temp (deixe vazio para usar temp) |
| `scripts-folder` | `''` | Pasta onde os scripts de build estão localizados |
| `additional-publish-args` | `''` | Argumentos extras para `dotnet publish` |
| `tag-prefix` | `''` | Prefixo da tag no release (ex: `dconnect`) |

## Exemplos de uso

### ✅ Exemplo básico (mais comum)

```yaml
- name: Build aplicação
  uses: ColibriAgile/build-tools/.github/actions/build-dotnet-simples@production
  with:
    csproj-file: MeuProjeto/MeuProjeto.csproj
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

### ⚙️ Exemplo com pasta de build personalizada

```yaml
- name: Build aplicação
  uses: ColibriAgile/build-tools/.github/actions/build-dotnet-simples@production
  with:
    build-folder: MeuProjeto/_build
    csproj-file: MeuProjeto/MeuProjeto.csproj
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

### ⚙️ Exemplo com argumentos personalizados

```yaml
- name: Build aplicação com arquivo único
  uses: ColibriAgile/build-tools/.github/actions/build-dotnet-simples@production
  with:
    csproj-file: MeuProjeto/MeuProjeto.csproj
    additional-publish-args: --property:PublishSingleFile=true --property:SelfContained=true
    tag-prefix: myapp
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

### 🗂️ Exemplo com pastas personalizadas

```yaml
- name: Build aplicação em pastas específicas
  uses: ColibriAgile/build-tools/.github/actions/build-dotnet-simples@production
  with:
    base-folder: projeto
    build-folder: projeto/MeuProjeto
    temp-folder-name: build-release
    csproj-file: projeto/MeuProjeto/MeuProjeto.csproj
    scripts-folder: projeto/MeuProjeto/_scripts
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

## Outputs

| Output | Descrição |
|--------|-----------|
| `version` | Versão obtida do arquivo `versao.ini` |
| `cmpkg-path` | Caminho completo do arquivo `.cmpkg` gerado |
| `cmpkg-name` | Nome do arquivo `.cmpkg` gerado |

## Estrutura de pastas esperada

A action espera a seguinte estrutura de pastas (padrão com `build-folder: repo/_build`):

```text
repo/
└── _build/
    ├── versao.ini          # ← Arquivo de versão obrigatório
    ├── MeuProjeto.iss      # ← Script do Inno Setup obrigatório
    ├── pacote/             # ← Pasta criada automaticamente para artefatos
    ├── saida/              # ← Pasta criada automaticamente para output
    └── temp/               # ← Pasta criada automaticamente para build
        └── [temp-folder-name]/  # ← Pasta personalizada (opcional)

MeuProjeto/
├── MeuProjeto.csproj   # ← Seu projeto .NET
└── ...                 # ← Outros arquivos do projeto
```

### 📝 Estrutura personalizada

Se você usar `build-folder: MeuProjeto`, a estrutura ficará:

```text
MeuProjeto/
├── versao.ini          # ← Arquivo de versão obrigatório
├── MeuProjeto.iss      # ← Script do Inno Setup obrigatório
├── MeuProjeto.csproj   # ← Seu projeto .NET
├── pacote/             # ← Pasta criada automaticamente
├── saida/              # ← Pasta criada automaticamente
├── temp/               # ← Pasta criada automaticamente
└── ...                 # ← Outros arquivos do projeto
```

## Workflow completo

Esta action executa as seguintes etapas:

1. **📂 Checkout**: Faz checkout do código e dependências usando a action `checkout`
2. **⚙️ Configuração**: Define caminhos e variáveis de ambiente necessárias
3. **📋 Versão**: Obtém versão do arquivo `versao.ini` usando a action `versao-ini`
4. **� Preparação**: Cria estrutura de pastas (`pacote`, `saida`, `temp`)
5. **�🔨 Build**: Executa `dotnet publish` usando a action `publish-dotnet`
6. **📦 Release**: Gera instalador, empacotamento e publica usando a action `release-github`

### � Fluxo por branch

- **Branch `master`**: Upload de artefatos para análise (develop = true)
- **Branch `production`**: Criação de release no GitHub (develop = false)

### 📋 Actions internas utilizadas

Esta action orquestra o seguinte pipeline:

```mermaid
graph LR
    A[checkout] --> B[versao-ini]
    B --> C[publish-dotnet]
    C --> D[release-github]
```

1. **`checkout`**: Clona repositório principal e dependências
2. **`versao-ini`**: Extrai versão do arquivo `versao.ini`
3. **`publish-dotnet`**: Compila e publica a aplicação .NET
4. **`release-github`**: Gera instalador, empacota e publica release

## Argumentos de publicação comuns

```yaml
# Arquivo único executável
additional-publish-args: --property:PublishSingleFile=true --property:SelfContained=true

# Aplicação framework-dependent
additional-publish-args: --property:SelfContained=false

# Aplicação trimmed (reduz tamanho)
additional-publish-args: --property:PublishTrimmed=true --property:SelfContained=true

# Configurações personalizadas
additional-publish-args: --property:UseAppHost=true --property:RuntimeIdentifier=win-x64
```

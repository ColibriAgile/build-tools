# Build .NET Simples

GitHub Action para build simplificado de projetos .NET com apenas **1 arquivo .csproj**. Esta é uma versão mais limpa e direta da action `build.dotnet`, ideal para a maioria dos casos de uso.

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
| `pasta-build` | Pasta onde os arquivos `.iss` e `versao.ini` estão localizados |
| `arquivo-csproj` | Caminho do arquivo `.csproj` a ser construído |
| `ssh-private-key` | Chave SSH para autenticação (use `secrets.SSH_PRIVATE_KEY`) |
| `repo-key` | Token para operações no repositório (use `secrets.REPO_KEY`) |

### ⚙️ Opcionais

| Parâmetro | Padrão | Descrição |
|-----------|--------|-----------|
| `nome-pasta-temp` | `''` | Nome da pasta dentro de temp (deixe vazio para usar temp) |
| `additional-publish-args` | `''` | Argumentos extras para `dotnet publish` |
| `tag-prefix` | `''` | Prefixo da tag no release (ex: `dconnect`) |

## Exemplos de uso

### ✅ Exemplo básico (mais comum)

```yaml
- name: Build aplicação
  uses: ColibriAgile/build-tools/.github/actions/build-dotnet-simples@production
  with:
    pasta-build: MeuProjeto
    arquivo-csproj: MeuProjeto/MeuProjeto.csproj
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

### ⚙️ Exemplo com argumentos personalizados

```yaml
- name: Build aplicação com arquivo único
  uses: ColibriAgile/build-tools/.github/actions/build-dotnet-simples@production
  with:
    pasta-build: MeuProjeto
    arquivo-csproj: MeuProjeto/MeuProjeto.csproj
    additional-publish-args: --property:PublishSingleFile=true --property:SelfContained=true
    tag-prefix: myapp
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

### 🗂️ Exemplo com pasta temp personalizada

```yaml
- name: Build aplicação em pasta específica
  uses: ColibriAgile/build-tools/.github/actions/build-dotnet-simples@production
  with:
    pasta-build: MeuProjeto
    nome-pasta-temp: build-release
    arquivo-csproj: MeuProjeto/MeuProjeto.csproj
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

## Outputs

| Output | Descrição |
|--------|-----------|
| `versao` | Versão obtida do arquivo `versao.ini` |
| `caminho-cmpkg` | Caminho completo do arquivo `.cmpkg` gerado |
| `nome-cmpkg` | Nome do arquivo `.cmpkg` gerado |

## Estrutura de pastas esperada

```text
MeuProjeto/
├── versao.ini          # ← Arquivo de versão obrigatório
├── MeuProjeto.iss      # ← Script do Inno Setup obrigatório
├── MeuProjeto.csproj   # ← Seu projeto .NET
└── ...                 # ← Outros arquivos do projeto
```

## Workflow completo

Esta action executa as seguintes etapas:

1. **📂 Configuração**: Cria estrutura de pastas necessárias
2. **📥 Checkout**: Faz checkout do código e dependências
3. **📋 Versão**: Obtém versão do arquivo `versao.ini`
4. **🔨 Build**: Executa `dotnet publish` com argumentos configurados
5. **📦 Instalador**: Gera instalador com Inno Setup
6. **📁 Empacotamento**: Cria arquivo `.cmpkg`
7. **📤 Upload**: Faz upload de artefatos (branch master)
8. **🏷️ Release**: Cria release no GitHub (branch production)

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

## Quando usar a action principal (build.dotnet)

Use a action principal `build.dotnet` quando você precisar de:

- ❌ **Múltiplos projetos** .csproj diferentes
- ❌ **Argumentos diferentes** por projeto  
- ❌ **Pastas isoladas** para evitar conflitos
- ❌ **Controle avançado** de empacotamento

---

💡 **Dica**: Para 90% dos casos, esta action simples é suficiente e mais fácil de manter!

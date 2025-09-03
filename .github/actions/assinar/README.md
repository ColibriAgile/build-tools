# Assinar Arquivo Action

GitHub Action para assinar ou validar assinatura de arquivos `.exe` utilizando o BuildTools.

## Descrição

Esta action baixa automaticamente a versão mais recente do BuildTools.exe do repositório ColibriAgile/build-tools e executa a assinatura ou validação do arquivo especificado. É ideal para automatizar a assinatura de arquivos executáveis em pipelines CI/CD.

## Inputs

| Input | Descrição | Obrigatório | Padrão |
|-------|-----------|-------------|---------|
| `file-path` | Caminho completo do arquivo .exe para assinar ou validar | ✅ | - |
| `validate` | Indica se deve validar a assinatura ao invés de assinar (true/false) | ❌ | `false` |
| `force` | Força a re-assinatura mesmo se o arquivo já estiver assinado (true/false) | ❌ | `false` |
| `extras` | Parâmetros extras para o BuildTools | ❌ | - |
| `token` | PAT para acessar o repositório | ✅ | - |

## Outputs

| Output | Descrição |
|--------|-----------|
| `success` | Indica se a operação foi executada com sucesso (true/false) |
| `message` | Mensagem de resultado da operação |
| `file-size` | Tamanho do arquivo em bytes |
| `execution-time` | Tempo de execução da operação em milissegundos |

## Exemplos de Uso

### Assinar um arquivo .exe

```yaml
- name: Assinar executável
  uses: ./.github/actions/assinar
  with:
    file-path: './dist/MeuApp.exe'
    token: ${{ secrets.GITHUB_TOKEN }}
```

### Validar assinatura de um arquivo

```yaml
- name: Validar assinatura
  uses: ./.github/actions/assinar
  with:
    file-path: './dist/MeuApp.exe'
    validate: true
    token: ${{ secrets.GITHUB_TOKEN }}
```

### Forçar re-assinatura

```yaml
- name: Re-assinar arquivo
  uses: ./.github/actions/assinar
  with:
    file-path: './dist/MeuApp.exe'
    force: true
    token: ${{ secrets.GITHUB_TOKEN }}
```

### Uso completo com verificação de resultado

```yaml
- name: Assinar executável
  id: sign-exe
  uses: ./.github/actions/assinar
  with:
    file-path: './dist/MeuApp.exe'
    token: ${{ secrets.GITHUB_TOKEN }}

- name: Verificar resultado da assinatura
  run: |
    echo "Sucesso: ${{ steps.sign-exe.outputs.success }}"
    echo "Mensagem: ${{ steps.sign-exe.outputs.message }}"
    echo "Tamanho do arquivo: ${{ steps.sign-exe.outputs.file-size }} bytes"
    echo "Tempo de execução: ${{ steps.sign-exe.outputs.execution-time }}ms"
```

### Workflow completo de build e assinatura

```yaml
name: Build e Assinatura

on:
  push:
    branches: [ main ]
  pull_request:
    branches: [ main ]

jobs:
  build-and-sign:
    runs-on: windows-latest
    
    steps:
    - uses: actions/checkout@v4
    
    - name: Setup .NET
      uses: actions/setup-dotnet@v4
      with:
        dotnet-version: '8.0'
    
    - name: Build
      run: dotnet publish -c Release -o ./dist
    
    - name: Assinar executável
      id: sign
      uses: ./.github/actions/assinar
      with:
        file-path: './dist/MeuApp.exe'
        token: ${{ secrets.GITHUB_TOKEN }}
    
    - name: Validar assinatura
      if: steps.sign.outputs.success == 'true'
      uses: ./.github/actions/assinar
      with:
        file-path: './dist/MeuApp.exe'
        validate: true
        token: ${{ secrets.GITHUB_TOKEN }}
    
    - name: Upload artifacts
      uses: actions/upload-artifact@v4
      with:
        name: signed-executable
        path: './dist/MeuApp.exe'
```

## Requisitos

- O arquivo deve ter extensão `.exe`
- O arquivo deve ter pelo menos 1024 bytes para ser assinado
- É necessário um token PAT válido para acessar o repositório ColibriAgile/build-tools

## Tratamento de Erros

A action falhará (exit code != 0) nas seguintes situações:

- Arquivo não encontrado
- Arquivo não possui extensão `.exe`
- Arquivo muito pequeno para assinatura (< 1024 bytes)
- Erro na execução do BuildTools
- Falha na validação ou assinatura

## Logging

A action fornece logs detalhados incluindo:

- ✅/❌ Status de cada operação
- 📁 Diretório de trabalho atual
- 🔧 Tipo de operação (assinatura/validação)
- 🚀 Comando executado
- 📋 Saída completa do BuildTools
- ⏱️ Tempo de execução

## Notas

- A action sempre baixa a versão mais recente do BuildTools.exe
- Os outputs são sempre definidos, mesmo em caso de erro
- A validação não requer que o arquivo já esteja assinado
- A re-assinatura só ocorre se `force: true` for especificado

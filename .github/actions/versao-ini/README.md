# Obter Versão do Arquivo .INI

Esta action extrai informações de versão de um arquivo `.ini` e gera uma string de versão no formato semântico, usando valores padrão quando as chaves não estiverem presentes.

## Funcionalidades

- ✅ Lê arquivos `.ini` com formato de chave-valor
- ✅ Ignora linhas vazias e comentários (que começam com `;` ou `#`)
- ✅ Usa valores padrão `0` para chaves ausentes ou vazias
- ✅ Gera versão no formato `MAJOR.MINOR.RELEASE.BUILD`
- ✅ Usa automaticamente o número da execução do GitHub (`github.run_number`) como BUILD

## Inputs

### `caminho-versao-ini`

**Obrigatório** Caminho para o arquivo `versao.ini` que contém as informações de versão.

## Outputs

### `versao`

String de versão gerada no formato `MAJOR.MINOR.RELEASE.BUILD`.

## Formato do Arquivo .INI

O arquivo `.ini` deve conter as seguintes chaves opcionais:

```ini
MajorVersion=1
MinorVersion=2
Release=3
```

### Regras de Parsing

- Linhas vazias são ignoradas
- Comentários que começam com `;` ou `#` são ignorados
- Chaves ausentes ou com valores vazios assumem o valor padrão `0`
- O valor `BUILD` é sempre derivado do `github.run_number`

## Exemplo de Uso

```yaml
name: Build e Deploy

on:
  push:
    branches: [ main ]

jobs:
  build:
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@v4
    
    - name: Obter versão
      id: versao
      uses: ColibriAgile/build-tools/.github/actions/versao-ini@master
      with:
        caminho-versao-ini: './versao.ini'
    
    - name: Usar versão
      run: |
        echo "Versão gerada: ${{ steps.versao.outputs.versao }}"
```

## Exemplo de Arquivo versao.ini

```ini
# Informações de versão do projeto
MajorVersion=2
MinorVersion=1
Release=0

# Este comentário será ignorado
; Este também será ignorado
```

Com o arquivo acima e `github.run_number = 42`, a versão gerada seria: `2.1.0.42`

## Tratamento de Erros

- A action falhará se o arquivo especificado em `caminho-versao-ini` não existir
- Valores ausentes ou vazios nas chaves são tratados como `0`
- A action usa `Set-StrictMode -Version Latest` e `$ErrorActionPreference = "Stop"` para garantir falha rápida em caso de erro

## Compatibilidade

- ✅ Windows (PowerShell)
- ✅ Linux/macOS (PowerShell Core)
- Testado com GitHub Actions runners padrão

## Desenvolvimento

Esta action é implementada como uma **composite action** usando PowerShell, garantindo compatibilidade multiplataforma e facilidade de manutenção.

# Checkout Action

Esta action personalizada realiza o checkout do repositório principal, do repositório comum (`ColibriAgile/comum`) e de repositórios adicionais opcionais para fornecer acesso aos arquivos necessários durante o processo de build e empacotamento.

## Funcionalidades

- **Checkout Condicional**: Faz checkout da branch `production` quando executado na branch production, ou da branch atual para outras branches
- **Suporte a Submódulos**: Inclui submódulos no checkout do repositório principal
- **Checkout do Repositório Comum**: Sempre faz checkout do repositório `ColibriAgile/comum` na branch `master`
- **Repositórios Adicionais**: Permite checkout de múltiplos repositórios adicionais especificados pelo usuário
- **Configuração Automática de Caminhos**: Extrai automaticamente a pasta base do caminho fornecido

## Inputs

| Nome | Descrição | Obrigatório | Tipo |
|------|-----------|-------------|------|
| `base-folder` | Pasta onde o repositório será clonado. Se omitido, será usado o diretório atual. | Não | string |
| `ssh-private-key` | Chave SSH para autenticação com repositórios (geralmente `secrets.SSH_PRIVATE_KEY`) | Sim | string |
| `repo-key` | Token para operações no repositório durante empacotamento (geralmente `secrets.REPO_KEY`) | Sim | string |
| `additional-repos` | Lista de repositórios adicionais para checkout no formato `Owner/repo`, um por linha. Cada repo será clonado em uma pasta com o nome do repositório. | Não | string |

## Outputs

| Nome | Descrição | Tipo |
|------|-----------|------|
| `BASE_FOLDER` | Pasta onde o repositório foi clonado. Calculado com base no `base-folder` informado. | string |

## Uso

### Uso Básico

```yaml
- name: Fazer checkout dos repositórios
  uses: ColibriAgile/build-tools/.github/actions/checkout@master
  with:
    base-folder: 'MeuProjeto'
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

### Uso com Repositórios Adicionais

```yaml
- name: Fazer checkout dos repositórios
  uses: ColibriAgile/build-tools/.github/actions/checkout@master
  with:
    base-folder: 'MeuProjeto'
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
    additional-repos: |
      ColibriAgile/shared-library
      ColibriAgile/common-utils
      MyOrg/another-repo
```

## Exemplo Completo

```yaml
name: Build e Deploy

on:
  push:
    branches: [ master, production ]

jobs:
  build:
    runs-on: ubuntu-latest
    
    steps:
    - name: Fazer checkout dos repositórios
      uses: ColibriAgile/build-tools/.github/actions/checkout@master
      with:
        base-folder: 'MeuApp'
        ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
        repo-key: ${{ secrets.REPO_KEY }}
        additional-repos: |
          ColibriAgile/shared-components
          ColibriAgile/test-utils
    
    - name: Usar pasta base e repositórios adicionais
      run: |
        echo "Pasta base configurada: ${{ env.BASE_FOLDER }}"
        ls -la ${{ env.BASE_FOLDER }}
        echo "Repositórios disponíveis:"
        ls -la ./
```

## Comportamento

### Checkout do Repositório Principal

- **Branch Production**: Quando executado na branch `production`, faz checkout desta branch específica com histórico completo (`fetch-depth: 0`)
- **Outras Branches**: Para qualquer outra branch, faz checkout da branch atual (`github.ref_name`)
- **Submódulos**: Sempre inclui submódulos no checkout
- **Autenticação**: Usa tanto o token do repositório quanto a chave SSH para máxima compatibilidade

### Checkout do Repositório Comum

- Sempre faz checkout do repositório `ColibriAgile/comum`
- Usa a branch `master` como referência
- Coloca os arquivos na pasta `comum` no workspace
- Usa autenticação SSH

### Checkout de Repositórios Adicionais

- Processa lista de repositórios no formato `Owner/repo`
- Cada repositório é clonado em uma pasta com o nome do repositório
- Valida formato de entrada e exibe avisos para formatos inválidos
- Usa autenticação SSH para o clone
- Logs detalhados com emojis para melhor visibilidade
- Tolera falhas individuais (se um repo falhar, os outros continuam)

### Configuração de Caminhos

1. Usa a `base-folder` informada ou define a `BASE_FOLDER` como o diretório atual.
2. Define a variável de ambiente `BASE_FOLDER` com o valor de `base-folder` ou com o diretório atual.
3. Essa variável fica disponível para uso em steps subsequentes

## Requisitos

- Secrets configurados no repositório:
  - `SSH_PRIVATE_KEY`: Chave SSH privada com acesso aos repositórios
  - `REPO_KEY`: Token do GitHub com permissões adequadas
- Acesso aos repositórios:
  - Repositório principal (onde a action está sendo executada)
  - Repositório `ColibriAgile/comum`

## Estrutura de Arquivos Resultante

Após a execução da action, o workspace terá a seguinte estrutura:

```text
workspace/
├── repo/                  # Arquivos do repositório principal
│   ├── .git/
│   ├── [submódulos]/
│   └── [arquivos do projeto]
├── comum/                 # Arquivos do repositório comum
│   ├── .git/
│   └── [arquivos compartilhados]
├── [repo1-name]/          # Repositório adicional 1 (se especificado)
│   ├── .git/
│   └── [arquivos do repo]
└── [repo2-name]/          # Repositório adicional 2 (se especificado)
    ├── .git/
    └── [arquivos do repo]
```

### Exemplo com Repositórios Adicionais

Se `additional-repos` contém:

```yaml
ColibriAgile/shared-library
ColibriAgile/common-utils
```

A estrutura resultante será:

```text
workspace/
├── repo/                  # Repositório principal
├── comum/                 # Repositório comum
├── shared-library/        # ColibriAgile/shared-library
└── common-utils/          # ColibriAgile/common-utils
```

## Troubleshooting

### Erro de Autenticação SSH

Se você encontrar erros de autenticação SSH:

1. Verifique se a chave SSH está corretamente configurada nos secrets
2. Confirme se a chave tem acesso aos repositórios necessários
3. Verifique se o formato da chave está correto (incluindo quebras de linha)

### Erro de Token

Se você encontrar erros relacionados ao token:

1. Verifique se o token tem as permissões necessárias (`repo` scope)
2. Confirme se o token não expirou
3. Verifique se o repositório de destino permite acesso via token

### Problemas com Caminhos

Se a variável `BASE_FOLDER` não estiver sendo configurada corretamente:

1. Verifique o formato do input `base-folder`
2. Certifique-se de que está usando barras (`/`) como separador de caminho
3. Confirme se o primeiro segmento do caminho é uma pasta válida

### Problemas com Repositórios Adicionais

Se você encontrar problemas com repositórios adicionais:

1. **Formato Inválido**: Certifique-se de usar o formato `Owner/repo`, um por linha
2. **Erro de Acesso**: Verifique se a chave SSH tem acesso aos repositórios especificados
3. **Repositório Não Encontrado**: Confirme se os nomes dos repositórios estão corretos
4. **Logs Detalhados**: Verifique os logs da action para mensagens específicas de erro

Exemplo de formato correto para `additional-repos`:

```yaml
additional-repos: |
  ColibriAgile/repo1
  MyOrg/repo2
  AnotherOrg/repo3
```

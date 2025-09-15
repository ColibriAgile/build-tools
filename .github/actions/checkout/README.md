# Checkout Action

Esta action personalizada realiza o checkout do repositório principal e do repositório comum (`ColibriAgile/comum`) para fornecer acesso aos arquivos necessários durante o processo de build e empacotamento.

## Funcionalidades

- **Checkout Condicional**: Faz checkout da branch `production` quando executado na branch production, ou da branch atual para outras branches
- **Suporte a Submódulos**: Inclui submódulos no checkout do repositório principal
- **Checkout do Repositório Comum**: Sempre faz checkout do repositório `ColibriAgile/comum` na branch `master`
- **Configuração Automática de Caminhos**: Extrai automaticamente a pasta base do caminho fornecido

## Inputs

| Nome | Descrição | Obrigatório | Tipo |
|------|-----------|-------------|------|
| `pasta-base` | Pasta onde o repositório será clonado. Se omitido, será usado o diretório atual. | Não | string |
| `ssh-private-key` | Chave SSH para autenticação com repositórios (geralmente `secrets.SSH_PRIVATE_KEY`) | Sim | string |
| `repo-key` | Token para operações no repositório durante empacotamento (geralmente `secrets.REPO_KEY`) | Sim | string |
| `additional-repo` | Um repositório adicional para checkout do branch master(formato: owner/repo). Se vazio, não faz checkout adicional | Não | string |

## Outputs

| Nome | Descrição | Tipo |
|------|-----------|------|
| `PASTA_BASE` | Pasta onde o repositório foi clonado. Calculado com base no `pasta-base` informado. | string |

## Uso

```yaml
- name: Fazer checkout dos repositórios
  uses: ColibriAgile/build-tools/.github/actions/checkout@master
  with:
    pasta-base: 'MeuProjeto'
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}
```

## Exemplo Completo

```yaml
name: Build e Deploy

on:
  push:
    branches: [ master, production ]

jobs:
  build:
    runs-on: [self-hosted, colibri]
    
    steps:
    - name: Fazer checkout dos repositórios
      uses: ColibriAgile/build-tools/.github/actions/checkout@master
      with:
        pasta-base: 'MeuApp'
        ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
        repo-key: ${{ secrets.REPO_KEY }}
        additional-repo: ColibriAgile/binarios
    
    - name: Usar pasta base
      run: |
        echo "Pasta base configurada: ${{ env.PASTA_BASE }}"
        ls -la ${{ env.PASTA_BASE }}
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

### Configuração de Caminhos

1. Usa a `pasta-base` informada ou define a `PASTA_BASE` como o diretório atual.
2. Define a variável de ambiente `PASTA_BASE` com o valor de `pasta-base` ou com o diretório atual.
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
├── {PASTA_BASE}/          # Arquivos do repositório principal
│   ├── .git/
│   ├── [submódulos]/
│   └── [arquivos do projeto]
└── comum/                 # Arquivos do repositório comum
    ├── .git/
    └── [arquivos compartilhados]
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

Se a variável `PASTA_BASE` não estiver sendo configurada corretamente:

1. Verifique o formato do input `pasta-base`
2. Certifique-se de que está usando barras (`/`) como separador de caminho
3. Confirme se o primeiro segmento do caminho é uma pasta válida

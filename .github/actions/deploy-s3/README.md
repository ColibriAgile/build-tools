# Deploy para S3 Action

Esta action realiza o deploy de arquivos `.cmpkg` para um bucket S3 da AWS. Ela baixa automaticamente o último release (ou um release específico baseado em prefixo de tag) do repositório atual e faz o upload para o S3 utilizando o BuildTools.

## Funcionalidades

- 🔄 Baixa automaticamente releases do repositório atual
- 🏷️ Suporte a filtros por prefixo de tag (opcional)
- 📦 Gera e faz upload do artefato `versao-build` contendo a tag implantada
- ☁️ Upload automático para bucket S3
- 🔧 Utiliza o BuildTools para realizar o deploy
- 📝 Listagem dos arquivos baixados para conferência

## Uso

### Básico (último release)

```yaml
- name: Deploy para S3
  uses: ColibriAgile/build-tools/.github/actions/deploy-s3@master
  with:
    aws_access_key_id: ${{ secrets.AWS_ACCESS_KEY_ID }}
    aws_secret_access_key: ${{ secrets.AWS_SECRET_ACCESS_KEY }}
    token: ${{ secrets.GITHUB_TOKEN }}
```

### Com filtro de tag

```yaml
- name: Deploy para S3
  uses: ColibriAgile/build-tools/.github/actions/deploy-s3@master
  with:
    aws_access_key_id: ${{ secrets.AWS_ACCESS_KEY_ID }}
    aws_secret_access_key: ${{ secrets.AWS_SECRET_ACCESS_KEY }}
    token: ${{ secrets.GITHUB_TOKEN }}
    tag-prefix: "v1."
```

## Inputs

| Nome | Descrição | Obrigatório | Padrão |
|------|-----------|-------------|--------|
| `aws_access_key_id` | AWS Access Key ID | ✅ | - |
| `aws_secret_access_key` | AWS Secret Access Key | ✅ | - |
| `token` | Token de autenticação do GitHub | ✅ | - |
| `tag-prefix` | Prefixo da tag do release | ❌ | - |

## Como funciona

1. **Busca de Release**:
   - Se `tag-prefix` for fornecido, busca o release mais recente com esse prefixo
   - Caso contrário, baixa o último release publicado

2. **Download dos Arquivos**:
   - Baixa todos os arquivos do release selecionado para `./pacote`
   - Lista os arquivos baixados para conferência

3. **Geração de Artefato**:
   - Cria um arquivo `versao.txt` contendo a tag do release (ex: `v1.0.0`)
   - Faz upload deste arquivo como um artefato chamado `versao-build`
   - Isso permite que outras actions (como notificação) saibam qual versão foi implantada

4. **Download do BuildTools**:
   - Baixa automaticamente a versão mais recente do `BuildTools.exe` do repositório `ColibriAgile/build-tools`

5. **Deploy para S3**:
   - Executa o comando de deploy usando o BuildTools
   - Configura o ambiente como "producao"
   - Utiliza a região `us-east-1`
   - Exibe o resumo no console

## Pré-requisitos

- O repositório deve ter releases com arquivos `.cmpkg`
- Credenciais AWS válidas configuradas nos secrets
- Token do GitHub com permissões para acessar releases

## Variáveis de Ambiente

A action configura automaticamente:

- `GH_TOKEN`: Token do GitHub para acesso à API
- Região AWS: `us-east-1` (hardcoded)
- Ambiente: `producao`

## Exemplo Completo

```yaml
name: Deploy Release para S3

on:
  workflow_dispatch:
    inputs:
      tag_prefix:
        description: 'Prefixo da tag (opcional)'
        required: false
        type: string

jobs:
  deploy:
    runs-on: ubuntu-latest
    steps:
      - name: Checkout
        uses: actions/checkout@v4

      - name: Deploy para S3
        uses: ColibriAgile/build-tools/.github/actions/deploy-s3@master
        with:
          aws_access_key_id: ${{ secrets.AWS_ACCESS_KEY_ID }}
          aws_secret_access_key: ${{ secrets.AWS_SECRET_ACCESS_KEY }}
          token: ${{ secrets.GITHUB_TOKEN }}
          tag-prefix: ${{ github.event.inputs.tag_prefix }}
```

## Notas

- A action utiliza PowerShell como shell padrão
- Todos os arquivos são baixados, não apenas `.cmpkg`
- O BuildTools é sempre baixado da versão mais recente
- Em caso de erro na busca por prefixo, o workflow falhará
- Os logs mostram claramente quais arquivos foram processados

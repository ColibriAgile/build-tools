# Empacotar Arquivos Action

Esta action empacota arquivos utilizando o BuildTools, gerando arquivos `.cmpkg` prontos para deploy. Ela baixa automaticamente a versão mais recente do BuildTools e executa o empacotamento com base nos parâmetros fornecidos.

## Funcionalidades

- 📦 Empacotamento automático de arquivos usando BuildTools
- ⬇️ Download automático da versão mais recente do BuildTools
- 🏷️ Suporte a versionamento personalizado
- 🔧 Ambiente de desenvolvimento configurável
- 📜 Suporte a scripts customizados
- ⚙️ Parâmetros extras flexíveis
- 📤 Outputs com caminho e nome do arquivo gerado

## Uso

### Básico

```yaml
- name: Empacotar arquivos
  uses: ColibriAgile/build-tools/.github/actions/empacotar@master
  with:
    pasta-origem: "./src"
    pasta-destino: "./dist"
    versao: "1.0.0"
    develop: "false"
    token: ${{ secrets.GITHUB_TOKEN }}
```

### Com scripts e parâmetros extras

```yaml
- name: Empacotar arquivos com scripts
  uses: ColibriAgile/build-tools/.github/actions/empacotar@master
  with:
    pasta-origem: "./src"
    pasta-destino: "./dist"
    versao: "1.0.0"
    develop: "false"
    pasta-scripts: "./scripts"
    extras: "--verbose --compress"
    token: ${{ secrets.GITHUB_TOKEN }}
```

### Usando outputs

```yaml
- name: Empacotar arquivos
  id: empacotar
  uses: ColibriAgile/build-tools/.github/actions/empacotar@master
  with:
    pasta-origem: "./src"
    pasta-destino: "./dist"
    versao: "1.0.0"
    develop: "false"
    token: ${{ secrets.GITHUB_TOKEN }}

- name: Usar arquivo gerado
  run: |
    echo "Arquivo gerado: ${{ steps.empacotar.outputs.nome-cmpkg }}"
    echo "Caminho completo: ${{ steps.empacotar.outputs.caminho-cmpkg }}"
```

## Inputs

| Nome | Descrição | Obrigatório | Padrão |
|------|-----------|-------------|--------|
| `pasta-origem` | Caminho da pasta de origem dos arquivos a serem empacotados | ✅ | - |
| `pasta-destino` | Caminho da pasta de destino dos arquivos empacotados | ✅ | - |
| `versao` | Versão do pacote a ser empacotado | ✅ | - |
| `develop` | Indica se é ambiente de desenvolvimento (`true`/`false`) | ✅ | - |
| `pasta-scripts` | Pasta contendo arquivos de scripts no padrão `*scripts*.zip` | ❌ | - |
| `extras` | Parâmetros extras para o BuildTools | ❌ | - |
| `token` | Token de autenticação do GitHub (PAT) | ✅ | - |

## Outputs

| Nome | Descrição |
|------|-----------|
| `caminho-cmpkg` | Caminho completo do arquivo `.cmpkg` gerado |
| `nome-cmpkg` | Nome do arquivo `.cmpkg` gerado |

## Como funciona

1. **Download do BuildTools**:
   - Baixa automaticamente a versão mais recente do `BuildTools.exe` do repositório `ColibriAgile/build-tools`

2. **Configuração de Parâmetros**:
   - Monta os argumentos base: pasta origem, destino, versão, ambiente e resumo
   - Adiciona pasta de scripts se fornecida
   - Inclui parâmetros extras se especificados

3. **Execução do Empacotamento**:
   - Executa o BuildTools com todos os parâmetros configurados
   - Exibe o resumo no console
   - Trata erros durante a execução

4. **Localização do Arquivo Gerado**:
   - Procura por arquivos `.cmpkg` na pasta de destino
   - Seleciona o mais recente (por data de modificação)
   - Exporta caminho completo e nome como outputs

## Padrões e Convenções

### Scripts

- A pasta de scripts deve conter arquivos no padrão `*scripts*.zip`
- Exemplo: `database-scripts.zip`, `migration-scripts.zip`

### Parâmetros Extras

- Podem ser múltiplos parâmetros separados por espaço
- Exemplo: `"--verbose --compress --exclude *.log"`

### Versionamento

- Suporte a qualquer formato de versão
- Exemplos: `1.0.0`, `v2.1.3`, `2024.08.31`

## Exemplo Completo

```yaml
name: Build e Empacotamento

on:
  push:
    tags:
      - 'v*'

jobs:
  empacotar:
    runs-on: ubuntu-latest
    steps:
      - name: Checkout
        uses: actions/checkout@v4

      - name: Extrair versão da tag
        id: versao
        run: echo "versao=${GITHUB_REF#refs/tags/v}" >> $GITHUB_OUTPUT

      - name: Build da aplicação
        run: |
          # Seus comandos de build aqui
          npm install
          npm run build

      - name: Empacotar arquivos
        id: empacotar
        uses: ColibriAgile/build-tools/.github/actions/empacotar@master
        with:
          pasta-origem: "./dist"
          pasta-destino: "./packages"
          versao: ${{ steps.versao.outputs.versao }}
          develop: "false"
          pasta-scripts: "./database-scripts"
          token: ${{ secrets.GITHUB_TOKEN }}

      - name: Upload do pacote como artifact
        uses: actions/upload-artifact@v4
        with:
          name: pacote-${{ steps.versao.outputs.versao }}
          path: ${{ steps.empacotar.outputs.caminho-cmpkg }}

      - name: Criar release
        uses: softprops/action-gh-release@v1
        with:
          files: ${{ steps.empacotar.outputs.caminho-cmpkg }}
          token: ${{ secrets.GITHUB_TOKEN }}
```

## Tratamento de Erros

A action inclui tratamento robusto de erros:

- ✅ Validação de execução do BuildTools
- ✅ Verificação de existência do arquivo gerado
- ✅ Mensagens de erro detalhadas
- ✅ Códigos de saída apropriados

## Notas

- A action utiliza PowerShell como shell padrão
- O BuildTools é sempre baixado da versão mais recente
- O arquivo `.cmpkg` mais recente é selecionado automaticamente
- Parâmetros extras são divididos por espaços (usar aspas para valores com espaços)
- O resumo é sempre exibido no console para acompanhamento

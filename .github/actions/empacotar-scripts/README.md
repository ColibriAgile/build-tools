# Empacotar Scripts Action

Esta action empacota scripts utilizando o BuildTools, criando arquivos `.zip` otimizados para deploy de scripts de banco de dados, migração ou outros scripts customizados. Ela baixa automaticamente a versão mais recente do BuildTools e executa o empacotamento especializado para scripts.

## Funcionalidades

- 📜 Empacotamento especializado de scripts usando BuildTools
- ⬇️ Download automático da versão mais recente do BuildTools
- 🎨 Saída sem cores para melhor integração com CI/CD
- ⚙️ Suporte a parâmetros extras personalizados
- 🔧 Tratamento de erros robusto
- 📋 Resumo detalhado no console

## Uso

### Básico

```yaml
- name: Empacotar scripts
  uses: ColibriAgile/build-tools/.github/actions/empacotar-scripts@master
  with:
    pasta-scripts: "./database/scripts"
    pasta-saida: "./dist/scripts"
    token: ${{ secrets.GITHUB_TOKEN }}
```

### Com parâmetros extras

```yaml
- name: Empacotar scripts com opções
  uses: ColibriAgile/build-tools/.github/actions/empacotar-scripts@master
  with:
    pasta-scripts: "./database/migration"
    pasta-saida: "./dist/migration"
    extras: "--verbose --exclude *.backup"
    token: ${{ secrets.GITHUB_TOKEN }}
```

## Inputs

| Nome | Descrição | Obrigatório | Tipo |
|------|-----------|-------------|------|
| `pasta-scripts` | Caminho da pasta contendo os scripts a serem empacotados | ✅ | `string` |
| `pasta-saida` | Caminho da pasta onde os scripts empacotados serão salvos | ✅ | `string` |
| `extras` | Parâmetros extras para o BuildTools | ❌ | `string` |
| `token` | Token de autenticação do GitHub (PAT) | ✅ | `string` |

## Como funciona

1. **Download do BuildTools**:
   - Baixa automaticamente a versão mais recente do `BuildTools.exe` do repositório `ColibriAgile/build-tools`

2. **Execução do Empacotamento**:
   - Executa o comando `empacotar_scripts` do BuildTools
   - Aplica configurações otimizadas para scripts (sem cores, resumo console)
   - Inclui parâmetros extras se fornecidos

3. **Tratamento de Erros**:
   - Captura e reporta erros durante a execução
   - Termina o workflow com código de erro apropriado

## Configurações Padrão

A action aplica automaticamente as seguintes configurações:

- `--resumo console`: Exibe resumo detalhado no console
- `--sem-cor`: Remove cores da saída para melhor integração com logs de CI/CD

## Tipos de Scripts Suportados

Esta action é ideal para empacotar diferentes tipos de scripts:

- **Scripts de Banco de Dados**: Scripts SQL, procedures, triggers
- **Scripts de Migração**: Scripts de atualização de schema
- **Scripts de Deploy**: Scripts de configuração e deployment
- **Scripts Customizados**: Qualquer tipo de script organizado em pastas

## Exemplos Práticos

### Empacotamento de Scripts SQL

```yaml
- name: Empacotar scripts de banco
  uses: ColibriAgile/build-tools/.github/actions/empacotar-scripts@master
  with:
    pasta-scripts: "./sql/procedures"
    pasta-saida: "./dist/database"
    token: ${{ secrets.GITHUB_TOKEN }}
```

### Pipeline Completo com Múltiplos Scripts

```yaml
name: Empacotamento de Scripts

on:
  push:
    paths:
      - 'scripts/**'
      - 'database/**'

jobs:
  empacotar-scripts:
    runs-on: ubuntu-latest
    strategy:
      matrix:
        script-type:
          - { pasta: "./database/migration", saida: "./dist/migration", nome: "migration" }
          - { pasta: "./scripts/deploy", saida: "./dist/deploy", nome: "deploy" }
          - { pasta: "./sql/procedures", saida: "./dist/procedures", nome: "procedures" }
    
    steps:
      - name: Checkout
        uses: actions/checkout@v4

      - name: Empacotar scripts - ${{ matrix.script-type.nome }}
        uses: ColibriAgile/build-tools/.github/actions/empacotar-scripts@master
        with:
          pasta-scripts: ${{ matrix.script-type.pasta }}
          pasta-saida: ${{ matrix.script-type.saida }}
          extras: "--verbose"
          token: ${{ secrets.GITHUB_TOKEN }}

      - name: Upload artifacts
        uses: actions/upload-artifact@v4
        with:
          name: scripts-${{ matrix.script-type.nome }}
          path: ${{ matrix.script-type.saida }}
```

### Integração com Release

```yaml
- name: Empacotar scripts para release
  uses: ColibriAgile/build-tools/.github/actions/empacotar-scripts@master
  with:
    pasta-scripts: "./database/release-scripts"
    pasta-saida: "./release/scripts"
    token: ${{ secrets.GITHUB_TOKEN }}

- name: Adicionar ao release
  uses: softprops/action-gh-release@v1
  with:
    files: ./release/scripts/*
    token: ${{ secrets.GITHUB_TOKEN }}
```

## Estrutura de Pastas Recomendada

### Entrada (pasta-scripts)

```text
database/
├── migration/
│   ├── 001_initial_schema.sql
│   ├── 002_add_users_table.sql
│   └── 003_update_indexes.sql
├── procedures/
│   ├── sp_get_user.sql
│   ├── sp_update_user.sql
│   └── sp_delete_user.sql
└── triggers/
    ├── tr_audit_users.sql
    └── tr_validate_data.sql
```

### Saída (pasta-saida)

```text
dist/
├── migration-scripts.zip
├── procedures-scripts.zip
└── triggers-scripts.zip
```

## Parâmetros Extras Úteis

| Parâmetro | Descrição |
|-----------|-----------|
| `--verbose` | Saída detalhada durante o processo |
| `--exclude *.backup` | Exclui arquivos de backup |
| `--include-subfolders` | Inclui subpastas recursivamente |
| `--compress-level high` | Define nível de compressão |

## Tratamento de Erros

A action inclui tratamento robusto de erros:

- ✅ Validação de execução do BuildTools
- ✅ Captura de exceções durante o empacotamento
- ✅ Mensagens de erro detalhadas
- ✅ Códigos de saída apropriados para CI/CD

## Notas Importantes

- A action utiliza PowerShell como shell padrão
- O BuildTools é sempre baixado da versão mais recente
- A saída é configurada sem cores para melhor integração com logs de CI/CD
- Parâmetros extras devem ser fornecidos como uma única string
- Ideal para uso em pipelines automatizados de deploy de scripts

## Diferenças da Action `empacotar`

| Característica | `empacotar` | `empacotar-scripts` |
|----------------|-------------|---------------------|
| **Propósito** | Empacotamento geral de aplicações | Empacotamento especializado de scripts |
| **Formato de saída** | `.cmpkg` | `.zip` |
| **Comando** | `empacotar` | `empacotar_scripts` |
| **Uso típico** | Deploy de aplicações | Deploy de scripts de banco/migração |
| **Outputs** | Caminho e nome do arquivo | Sem outputs específicos |

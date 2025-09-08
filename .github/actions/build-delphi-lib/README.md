# Build Delphi Library

Action customizado para compilar bibliotecas Delphi (.dpk) com suporte a diferentes diretórios de saída.

## 📋 Descrição

Esta action compila bibliotecas Delphi (arquivos .dpk) e copia os arquivos gerados (.dcp e .bpl) para um diretório de saída especificado. Foi criada baseando-se na lógica existente da action `build-delphi`, mas focada especificamente em bibliotecas.

## 📥 Inputs

| Input | Descrição | Obrigatório | Padrão |
|-------|-----------|-------------|---------|
| `dpk-file` | Caminho completo para o arquivo .dpk da biblioteca | ✅ | - |
| `base-folder` | Pasta raiz do repositório | ✅ | - |
| `output-folder` | Pasta onde os arquivos gerados (.dcp, .bpl) serão copiados | ✅ | - |
| `dcu-folder` | Pasta para arquivos .dcu temporários | ❌ | `{base-folder}/dcu` |

## 📤 Outputs

| Output | Descrição |
|--------|-----------|
| `dcp-file` | Caminho completo do arquivo .dcp gerado |
| `bpl-file` | Caminho completo do arquivo .bpl gerado (se existir) |

## 🔧 Pré-requisitos

- Ambiente Windows com Delphi XE2 instalado
- Variáveis de ambiente configuradas:
  - `DELPHI_PATH`: Caminhos das bibliotecas Delphi
  - `DELPHI_SCOPE_NAMES`: Namespaces do Delphi
  - `DELPHI_EXE`: Caminho do executável do compilador Delphi

## 📝 Exemplo de Uso

### Uso Básico

```yaml
- name: Compilar biblioteca Agile
  uses: ./.github/actions/build-delphi-lib
  with:
    dpk-file: ./_agile-lib/prj/agileLib.dpk
    base-folder: ./
    output-folder: ./build/libs
```

### Uso com Pasta DCU Customizada

```yaml
- name: Compilar biblioteca Colibri
  uses: ./.github/actions/build-delphi-lib
  with:
    dpk-file: ./_colibri-lib/prj/colibriLib.dpk
    base-folder: ./
    output-folder: ./dist/libraries
    dcu-folder: ./temp/dcu
```

### Uso com Outputs

```yaml
- name: Compilar biblioteca
  id: build-lib
  uses: ./.github/actions/build-delphi-lib
  with:
    dpk-file: ./MyLib/MyLib.dpk
    base-folder: ./
    output-folder: ./output

- name: Verificar arquivos gerados
  shell: pwsh
  run: |
    Write-Host "DCP gerado: ${{ steps.build-lib.outputs.dcp-file }}"
    Write-Host "BPL gerado: ${{ steps.build-lib.outputs.bpl-file }}"
```

## 🔍 Funcionamento

1. **Configuração do Ambiente**: Executa o script `rsvars.bat` do Delphi para configurar as variáveis de ambiente
2. **Importação do Módulo**: Importa o módulo `DelphiUtils.psm1` usando `github.action_path` para localizar o script corretamente
3. **Preparação dos Caminhos**: Converte caminhos relativos para absolutos e configura os diretórios necessários
4. **Configuração do PATH**: Usa a função `Set-DelphiEnvironment` para configurar o ambiente Delphi
5. **Criação de Diretórios**: Força a criação das pastas DCU e de saída
6. **Compilação**: Executa o compilador Delphi usando a função `Invoke-DelphiCompiler`
7. **Cópia de Arquivos**: Copia os arquivos .dcp e .bpl (se existir) para a pasta de saída
8. **Outputs**: Define os caminhos dos arquivos gerados como outputs para uso em outros steps

## 🔧 Módulo Compartilhado

Esta action utiliza o módulo PowerShell `DelphiUtils.psm1` localizado em `.github/scripts/`, que contém funções reutilizáveis para compilação Delphi:

- `Split-CommandLineArgs`: Divide argumentos de linha de comando respeitando aspas
- `Invoke-DelphiCompiler`: Executa o compilador Delphi com controle de argumentos e validações
- `Set-DelphiEnvironment`: Configura o ambiente Delphi (PATH, bibliotecas)
- `Get-DelphiCompileOptions`: Gera opções padrão de compilação

**Nota**: O módulo é importado usando `${{ github.action_path }}` que aponta para o diretório da action, permitindo uso correto em repositórios externos.

## ⚠️ Observações

- A action sempre força a criação das pastas necessárias
- O arquivo .bpl pode não ser gerado para todas as bibliotecas (isso é normal)
- A compilação é feita no diretório onde está localizado o arquivo .dpk
- Os caminhos das bibliotecas UI (\_agile-lib e \_colibri-lib) são automaticamente adicionados ao PATH

## 🐛 Troubleshooting

### Erro: "Arquivo DPK não encontrado"

- Verifique se o caminho do arquivo .dpk está correto
- Certifique-se de que o arquivo existe no repositório

### Erro: "Falha na compilação"

- Verifique as dependências da biblioteca
- Confirme se as variáveis de ambiente do Delphi estão configuradas
- Verifique se todas as bibliotecas necessárias estão disponíveis no PATH

### Arquivos não copiados

- Verifique se a pasta de saída tem permissões de escrita
- Confirme se os arquivos foram realmente gerados durante a compilação

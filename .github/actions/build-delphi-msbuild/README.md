# Build Delphi MSBUILD

Action customizado para compilar projetos Delphi (.dproj) com suporte a diferentes diretórios de saída.

## 📋 Descrição

Esta action compila projetos Delphi (arquivos .dproj). Foi criada baseando-se na lógica existente da action `build-delphi`, mas usando o MSBUILD no lugar de usar diretamente o compilador do Delphi.

## 📥 Inputs

| Input | Descrição | Obrigatório | Padrão |
|-------|-----------|-------------|---------|
| `dproj-file` | Caminho completo para o arquivo .dproj da biblioteca ou lista de arquivos (separados por nova linha) | ✅ | - |
| `base-folder` | Pasta raiz do repositório | ✅ | - |
| `dcu-folder` | Pasta para arquivos .dcu temporários | ❌ | `{base-folder}/dcu` |
| `exe-output-folder` | Pasta onde o exe será gerado | ❌ | `temp` |
| `additional-unit-paths` | Caminhos adicionais para busca de units e forms (separados por nova linha) | ❌ | - |
| `include-debug-info` | Se deve incluir informações de debug no executável (padrão é false para executável menor) | ❌ | `false` |
| `copy-dfms` | Se deve copiar todos os arquivos .dfm encontrados recursivamente para a pasta DCU | ❌ | `false` |


## 📝 Exemplo de Uso

### Uso Básico

```yaml
- name: Compilar biblioteca Agile
  uses: ColibriAgile/build-tools/.github/actions/build-delphi-msbuild@master
  with:
    dproj-file: ./_agile-lib/prj/agileLib.dproj
    base-folder: ./
    dcu-folder: ./dcu
```

### Uso com Múltiplos Arquivos .dproj

```yaml
- name: Compilar múltiplas bibliotecas
  uses: ColibriAgile/build-tools/.github/actions/build-delphi-msbuild@master
  with:
    dproj-file: |
      ./lib1/lib1.dproj
      ./lib2/lib2.dproj
      ./lib3/lib3.dproj
    base-folder: ./
    dcu-folder: ./dcu
```

### Uso com Pasta DCU Customizada

```yaml
- name: Compilar biblioteca Colibri
  uses: ColibriAgile/build-tools/.github/actions/build-delphi-msbuild@master
  with:
    dproj-file: ./_colibri-lib/prj/colibriLib.dproj
    base-folder: ./
    dcu-folder: ./temp/dcu
```

### Uso com Múltiplos Arquivos e Caminhos Adicionais

```yaml
- name: Compilar bibliotecas com dependências
  uses: ColibriAgile/build-tools/.github/actions/build-delphi-msbuild@master
  with:
    dproj-file: |
      ./MyLib1/MyLib1.dproj
      ./MyLib2/MyLib2.dproj
    base-folder: ./
    additional-unit-paths: |
      ./external-libs/components
      ./shared-units
      ./third-party/vcl
```

### Uso com Caminhos Adicionais

```yaml
- name: Compilar biblioteca com dependências
  uses: ColibriAgile/build-tools/.github/actions/build-delphi-msbuild@master
  with:
    dproj-file: ./MyLib/MyLib.dproj
    base-folder: ./
    additional-unit-paths: |
      ./external-libs/components
      ./shared-units
      ./third-party/vcl
```

### Uso com Informações de Debug (para desenvolvimento)

```yaml
- name: Compilar biblioteca com debug
  uses: ColibriAgile/build-tools/.github/actions/build-delphi-msbuild@master
  with:
    dproj-file: ./MyLib/MyLib.dproj
    base-folder: ./
    include-debug-info: 'true'
```

### Uso com Cópia de Arquivos DFM

```yaml
- name: Compilar biblioteca e copiar DFMs
  uses: ColibriAgile/build-tools/.github/actions/build-delphi-msbuild@master
  with:
    dproj-file: ./MyLib/prj/MyLib.dproj
    base-folder: ./
    copy-dfms: 'true'
```

### Uso Completo com Todos os Parâmetros

```yaml
- name: Compilar biblioteca completa
  uses: ColibriAgile/build-tools/.github/actions/build-delphi-msbuild@master
  with:
    dproj-file: ./MyLib/MyLib.dproj
    base-folder: ./
    dcu-folder: ./build/dcu
    exe-output-folder: ./build/exe
    include-debug-info: 'false'
    copy-dfms: 'true'
    additional-unit-paths: |
      ./external-libs/components
      ./shared-units
```

### Uso com Outputs

```yaml
- name: Compilar biblioteca
  id: build-lib
  uses: ColibriAgile/build-tools/.github/actions/build-delphi-msbuild@master
  with:
    dproj-file: ./MyLib/MyLib.dproj
    base-folder: ./
```

## 🔍 Funcionamento

1. **Validação**: Verifica se todos os arquivos .dproj existem e são válidos
2. **Configuração do Ambiente**: Executa o script `rsvars.bat` do Delphi para configurar as variáveis de ambiente
3. **Importação do Módulo**: Importa o módulo `DelphiUtils.psm1` usando `github.action_path` para localizar o script corretamente
4. **Preparação dos Caminhos**: Converte caminhos relativos para absolutos e configura os diretórios necessários
5. **Processamento de Caminhos Adicionais**: Converte os caminhos adicionais (separados por nova linha) para formato adequado (separados por ponto e vírgula)
6. **Configuração de Debug**: Define se informações de debug devem ser incluídas no executável
7. **Criação de Diretórios**: Força a criação das pastas DCU e de saída
8. **Compilação**: Executa o compilador Delphi para cada arquivo .dproj usando a função `Invoke-XE2MSBuild` com controle de debug
9. **Cópia de DFMs** (opcional): Se `copy-dfms` for `true`, busca recursivamente por arquivos .dfm na pasta um nível acima do diretório de cada .dproj e os copia para a pasta DCU

## 🔧 Módulo Compartilhado

Esta action utiliza o módulo PowerShell `DelphiUtils.psm1` localizado em `.github/scripts/`, que contém funções reutilizáveis para compilação Delphi:

- `Invoke-XE2MSBuild`: Executa o compilador Delphi com controle de argumentos, validações e opções de debug

### 🎯 Recursos do Módulo

- **Controle de Debug**: Suporte para compilação com ou sem informações de debug
- **Otimização de Tamanho**: Por padrão, gera executáveis menores sem informações de debug
- **Caminhos Flexíveis**: Suporte a caminhos adicionais para units e componentes
- **Validação Robusta**: Verificação de arquivos e diretórios antes da compilação

**Nota**: O módulo é importado usando `${{ github.action_path }}` que aponta para o diretório da action, permitindo uso correto em repositórios externos.

## 🔄 Suporte a Múltiplos Arquivos

A action suporta compilar múltiplos arquivos .dproj em uma única execução. Para isso:

### Como Usar

1. **Arquivo Único** (compatibilidade total mantida):

   ```yaml
   dproj-file: ./MyLib/MyLib.dproj
   ```

2. **Múltiplos Arquivos** (nova funcionalidade):

   ```yaml
   dproj-file: |
     ./MyLib1/MyLib1.dproj
     ./MyLib2/MyLib2.dproj
     ./MyLib3/MyLib3.dproj
   ```

### Comportamento

- **Parâmetros Compartilhados**: Todos os arquivos .dproj usarão os mesmos parâmetros (`base-folder`, `dcu-folder`, `exe-output-folder`, `additional-unit-paths`, `include-debug-info`)
- **Validação Individual**: Cada arquivo .dproj é validado antes da compilação
- **Compilação Sequencial**: Os arquivos são compilados um por vez, na ordem especificada
- **Falha Rápida**: Se um arquivo falhar na compilação, o processo é interrompido
- **Logs Organizados**: Cada compilação é agrupada nos logs para facilitar a visualização

## 📁 Cópia de Arquivos DFM

A action suporta copiar automaticamente arquivos `.dfm` para a pasta DCU quando o parâmetro `copy-dfms` for definido como `true`.

### Como Funciona

1. **Busca Inteligente**: Para cada arquivo `.dproj`, a action identifica a pasta um nível acima do diretório do arquivo
   - Exemplo: Se o `.dproj` estiver em `repo/source/prj/colibriPos.dproj`, busca a partir de `repo/source`

2. **Busca Recursiva**: Procura por todos os arquivos `*.dfm` recursivamente a partir da pasta identificada

3. **Cópia para DCU**: Copia todos os arquivos `.dfm` encontrados para a pasta especificada em `dcu-folder`

4. **Evita Duplicações**: Se múltiplos arquivos `.dproj` apontam para a mesma pasta de busca, ela é processada apenas uma vez

### Exemplo de Estrutura

```text
repo/
├── source/
│   ├── forms/
│   │   ├── MainForm.dfm     ← Será copiado
│   │   └── LoginForm.dfm    ← Será copiado
│   ├── units/
│   │   └── Utils.pas
│   └── prj/
│       └── MyApp.dproj      ← Busca a partir de 'source/'
└── dcu/
    ├── MainForm.dfm         ← Copiado aqui
    └── LoginForm.dfm        ← Copiado aqui
```

### Logs

- Logs organizados em grupos para cada arquivo `.dproj`
- Contador de arquivos `.dfm` encontrados e copiados
- Warnings para pastas não encontradas ou erros de cópia
- Total final de arquivos copiados

## ⚠️ Observações

- **Tamanho do Executável**: Por padrão, a action gera executáveis otimizados sem informações de debug para reduzir o tamanho
- **Debug durante Desenvolvimento**: Use `include-debug-info: 'true'` apenas durante desenvolvimento ou quando precisar fazer debug
- **Caminhos Adicionais**: Os caminhos em `additional-unit-paths` devem ser separados por nova linha no YAML
- **Criação Automática**: A action sempre força a criação das pastas necessárias
- **Arquivos BPL**: O arquivo .bpl pode não ser gerado para todas as bibliotecas (isso é normal)
- **Diretório de Trabalho**: A compilação é feita no diretório onde está localizado o arquivo .dproj
- **PATH Automático**: Os caminhos da vcl (xe2lib e xe2bpl) são automaticamente adicionados ao PATH

## 🐛 Troubleshooting

### Erro: "Arquivo DPROJ não encontrado"

- Verifique se o caminho do arquivo .dproj está correto
- Certifique-se de que o arquivo existe no repositório

### Erro: "Falha na compilação"

- Verifique as dependências da biblioteca
- Confirme se as variáveis de ambiente do Delphi estão configuradas
- Verifique se todas as bibliotecas necessárias estão disponíveis no PATH
- Se usando `additional-unit-paths`, confirme se os caminhos estão corretos

### Executável muito grande

- Verifique se `include-debug-info` está definido como `false` (padrão)
- As informações de debug podem aumentar significativamente o tamanho do executável

### Erro: "Unit não encontrada"

- Adicione os caminhos necessários no parâmetro `additional-unit-paths`
- Certifique-se de que as dependências estão no repositório ou PATH

### Arquivos não copiados

- Verifique se a pasta de saída tem permissões de escrita
- Confirme se os arquivos foram realmente gerados durante a compilação

### Problemas com Cópia de DFMs

- Verifique se `copy-dfms` está definido como `'true'` (com aspas)
- Confirme se existem arquivos `.dfm` na pasta de busca
- Verifique se a pasta DCU tem permissões de escrita
- Se múltiplos `.dproj` apontam para a mesma pasta, ela será processada apenas uma vez

# Build Delphi MSBUILD

Action customizado para compilar projetos Delphi (.dproj) com suporte a diferentes diretórios de saída.

## 📋 Descrição

Esta action compila projetos Delphi (arquivos .dproj). Foi criada baseando-se na lógica existente da action `build-delphi`, mas usando o MSBUILD no lugar de usar diretamente o compilador do Delphi.

## 📥 Inputs

| Input | Descrição | Obrigatório | Padrão |
|-------|-----------|-------------|---------|
| `dproj-file` | Caminho completo para o arquivo .dproj da biblioteca | ✅ | - |
| `base-folder` | Pasta raiz do repositório | ✅ | - |
| `dcu-folder` | Pasta para arquivos .dcu temporários | ❌ | `{base-folder}/dcu` |
| `exe-output-folder` | Pasta onde o exe será gerado | ❌ | `temp` |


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

### Uso com Pasta DCU Customizada

```yaml
- name: Compilar biblioteca Colibri
  uses: ColibriAgile/build-tools/.github/actions/build-delphi-msbuild@master
  with:
    dproj-file: ./_colibri-lib/prj/colibriLib.dproj
    base-folder: ./
    dcu-folder: ./temp/dcu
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

1. **Configuração do Ambiente**: Executa o script `rsvars.bat` do Delphi para configurar as variáveis de ambiente
2. **Importação do Módulo**: Importa o módulo `DelphiUtils.psm1` usando `github.action_path` para localizar o script corretamente
3. **Preparação dos Caminhos**: Converte caminhos relativos para absolutos e configura os diretórios necessários
4. **Criação de Diretórios**: Força a criação das pastas DCU e de saída
5. **Compilação**: Executa o compilador Delphi usando a função `Invoke-XE2MSBuild`

## 🔧 Módulo Compartilhado

Esta action utiliza o módulo PowerShell `DelphiUtils.psm1` localizado em `.github/scripts/`, que contém funções reutilizáveis para compilação Delphi:

- `Invoke-XE2MSBuild`: Executa o compilador Delphi com controle de argumentos e validações

**Nota**: O módulo é importado usando `${{ github.action_path }}` que aponta para o diretório da action, permitindo uso correto em repositórios externos.

## ⚠️ Observações

- A action sempre força a criação das pastas necessárias
- O arquivo .bpl pode não ser gerado para todas as bibliotecas (isso é normal)
- A compilação é feita no diretório onde está localizado o arquivo .dproj
- Os caminhos da vcl (xe2lib e xe2bpl) são automaticamente adicionados ao PATH

## 🐛 Troubleshooting

### Erro: "Arquivo DPROJ não encontrado"

- Verifique se o caminho do arquivo .dproj está correto
- Certifique-se de que o arquivo existe no repositório

### Erro: "Falha na compilação"

- Verifique as dependências da biblioteca
- Confirme se as variáveis de ambiente do Delphi estão configuradas
- Verifique se todas as bibliotecas necessárias estão disponíveis no PATH

### Arquivos não copiados

- Verifique se a pasta de saída tem permissões de escrita
- Confirme se os arquivos foram realmente gerados durante a compilação

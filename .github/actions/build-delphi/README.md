# Build Delphi XE2

Esta action executa o build de um projeto Delphi XE2, incluindo o suporte para bibliotecas Agile e Colibri, compilação de recursos e configuração automática do ambiente.

## Funcionalidades

- ✅ Configuração automática do ambiente Delphi XE2
- ✅ Compilação de bibliotecas dependentes (agileLib.dpk, colibriLib.dpk)
- ✅ Compilação de arquivos de recursos (.Resources.rc)
- ✅ Build do projeto principal (.dpr)
- ✅ Gerenciamento automático de paths e dependências
- ✅ Cópia automática de arquivos .dcp e configurações de log
- ✅ Definição automática de versão do executável (opcional)
- ✅ Validação da versão do executável gerado (quando versão especificada)
- ✅ Tratamento de erros com falha rápida
- ✅ Log detalhado do processo de compilação

## Pré-requisitos

### Software Necessário

- **Embarcadero RAD Studio 9.0** (Delphi XE2) instalado em `C:\Program Files (x86)\Embarcadero\RAD Studio\9.0\`
- **Windows Runner** (esta action é específica para Windows)

### Variáveis de Ambiente Necessárias

- `DELPHI_PATH`: Caminhos de bibliotecas do Delphi
- `DELPHI_SCOPE_NAMES`: Nomes de escopo para namespaces
- `DELPHI_EXE`: Caminho para o executável do compilador Delphi (dcc32.exe)

## Inputs

### `arquivo-dpr`

**Obrigatório** Caminho completo para o arquivo `.dpr` do projeto principal.

### `pasta-base`

**Obrigatório** Pasta raiz do repositório onde estão localizadas as bibliotecas.

### `pasta-exe`

**Obrigatório** Pasta onde o executável será gerado.

### `version`

**Opcional** String de versão no formato `MAJOR.MINOR.RELEASE.BUILD` (ex: `2.1.0.42`) para definir a versão do executável. Se fornecida, gera automaticamente um arquivo de recurso de versão e valida que o executável gerado possui a versão especificada.

## Estrutura de Projeto Esperada

```text
repositório/
├── projeto.dpr                    # Arquivo principal do projeto
├── projeto.Resources.rc           # Arquivo de recursos (opcional)
├── projeto.log.config            # Configuração de log (opcional)
├── _agile-lib/
│   ├── src/ui/                   # Componentes UI da Agile Lib
│   └── prj/agileLib.dpk         # Package da Agile Lib
├── _colibri-lib/
│   ├── src/ui/                   # Componentes UI da Colibri Lib
│   └── prj/colibriLib.dpk       # Package da Colibri Lib
├── dcu/                          # Pasta para arquivos .dcu (criada automaticamente)
└── bin/                          # Pasta de saída (exemplo)
```

## Exemplo de Uso

```yaml
name: Build Projeto Delphi

on:
  push:
    branches: [ main ]
  pull_request:
    branches: [ main ]

jobs:
  build:
    runs-on: windows-latest
    
    steps:
    - uses: actions/checkout@v4
      with:
        submodules: recursive  # Para incluir bibliotecas como submodules
    
    - name: Configurar variáveis de ambiente Delphi
      shell: pwsh
      run: |
        echo "DELPHI_PATH=C:\Program Files (x86)\Embarcadero\RAD Studio\9.0\lib\Win32\release" | Out-File -FilePath $env:GITHUB_ENV -Append
        echo "DELPHI_SCOPE_NAMES=System;Xml;Data;Datasnap;Web;Soap;Vcl;Vcl.Imaging;Vcl.Touch;Vcl.Samples;Vcl.Shell" | Out-File -FilePath $env:GITHUB_ENV -Append
        echo "DELPHI_EXE=C:\Program Files (x86)\Embarcadero\RAD Studio\9.0\bin\dcc32.exe" | Out-File -FilePath $env:GITHUB_ENV -Append
    
    - name: Build projeto Delphi
      uses: ColibriAgile/build-tools/.github/actions/build-delphi@master
      with:
        arquivo-dpr: './src/MeuProjeto.dpr'
        pasta-base: './'
        pasta-exe: './bin'
        version: '2.1.0.42'  # Opcional: define a versão do executável
    
    - name: Upload artefatos
      uses: actions/upload-artifact@v4
      with:
        name: executavel-delphi
        path: |
          ./bin/*.exe
          ./bin/*.dcp
          ./bin/*.log.config
```

## Processo de Compilação

A action executa os seguintes passos:

### 1. **Configuração do Ambiente**

- Executa o `rsvars.bat` para configurar variáveis do Delphi
- Configura paths incluindo bibliotecas UI das libs Agile e Colibri

### 2. **Compilação de Bibliotecas** (se existirem)

- Compila `_agile-lib\prj\agileLib.dpk`
- Compila `_colibri-lib\prj\colibriLib.dpk`
- Copia arquivos `.dcp` para a pasta de saída

### 3. **Compilação de Recursos** (se existir)

- Compila arquivos `.Resources.rc` usando `brcc32.exe`

### 4. **Compilação do Projeto Principal**

- Compila o arquivo `.dpr` especificado
- Copia arquivo de configuração de log (se existir)

### 5. **Definição de Versão do Executável** (opcional)

Se o parâmetro `version` for fornecido:

- Gera automaticamente um arquivo `.Version.rc` com informações de versão
- Compila o arquivo de recurso usando `brcc32.exe`
- Valida que o executável gerado possui a versão especificada

## Parâmetros de Compilação

A action usa as seguintes opções do compilador Delphi:

- `-H`: Gerar hints
- `-B`: Build all
- `-Q`: Quiet compile
- `-GD`: Detailed map file
- `-W-SYMBOL_PLATFORM`: Desabilitar warning de símbolos de plataforma
- `-W-UNIT_PLATFORM`: Desabilitar warning de units de plataforma

## Aliases Automáticos

A action configura automaticamente os seguintes aliases para compatibilidade:

```text
Generics.Collections=System.Generics.Collections
Generics.Defaults=System.Generics.Defaults
WinTypes=Windows
WinProcs=Windows
DbiTypes=BDE
DbiProcs=BDE
DbiErrs=BDE
```

## Tratamento de Erros

- ✅ Falha se o arquivo `.dpr` não existir
- ✅ Falha se a compilação de qualquer biblioteca falhar
- ✅ Falha se a compilação de recursos falhar
- ✅ Falha se a compilação do projeto principal falhar
- ✅ Log detalhado para diagnóstico de problemas

## Compatibilidade

- ✅ **Windows only** (depende do Delphi XE2 instalado)
- ✅ GitHub Actions com runners Windows
- ✅ Suporte para bibliotecas Agile e Colibri
- ✅ Projetos com recursos Win32

## Limitações

- Requer Delphi XE2 pré-instalado no runner
- Específico para Windows
- Estrutura de pastas fixa para bibliotecas (`_agile-lib`, `_colibri-lib`)
- Não suporta outros IDEs ou versões diferentes do Delphi

## Troubleshooting

### Erro "Arquivo não encontrado"

- Verifique se o Delphi XE2 está instalado no caminho esperado
- Confirme se as variáveis de ambiente estão configuradas corretamente

### Erro de compilação de bibliotecas

- Verifique se os submodules das bibliotecas foram baixados
- Confirme a estrutura de pastas das bibliotecas

### Problemas de dependências

- Verifique o `DELPHI_PATH` nas variáveis de ambiente
- Confirme se todos os componentes necessários estão instalados

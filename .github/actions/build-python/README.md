# Build Python Action

Uma GitHub Action personalizada para compilar aplicações Python em executáveis usando PyInstaller.

## 🚀 Funcionalidades

- **Compilação automática** de scripts Python em executáveis
- **Compatibilidade multiplataforma** (Windows, Linux, macOS)
- **Virtual environment** isolado para dependências
- **Versionamento automático** com build number do GitHub
- **Configuração flexível** do PyInstaller
- **Suporte a arquivos extras** e imports ocultos
- **Validação de arquivos** antes da compilação
- **Logs detalhados** do processo de build

## 📋 Inputs

| Parâmetro | Descrição | Obrigatório | Padrão |
|-----------|-----------|-------------|--------|
| `exe-name` | Nome do executável gerado | ✅ Sim | - |
| `script` | Caminho para o script Python principal | ✅ Sim | - |
| `exe-version` | Versão base do executável (será combinada com build number) | ❌ Não | `1.0.0` |
| `output-folder` | Pasta onde o executável será salvo | ❌ Não | `dist` |
| `virtual-env` | Nome do virtual environment | ❌ Não | `venv` |
| `python-version` | Versão do Python a ser utilizada | ❌ Não | `3.x` |
| `icon` | Caminho para o ícone do aplicativo (.ico) | ❌ Não | - |
| `onefile` | Gerar um único arquivo executável | ❌ Não | `false` |
| `extra-files` | Arquivos extras (um por linha) | ❌ Não | - |
| `hidden-imports` | Imports ocultos (um por linha) | ❌ Não | - |
| `disable-version-info` | Desabilitar geração do arquivo de versão | ❌ Não | `false` |
| `company-name` | Nome da empresa nas informações do executável | ❌ Não | `Colibri Sistemas` |

## ✨ Versionamento Automático

A action inclui automaticamente informações de versão no executável gerado:

- **Formato da versão**: `{exe-version}.{GITHUB_RUN_NUMBER}`
- **Exemplo**: Se `exe-version` for `1.0.0` e o build number for `66`, a versão final será `1.0.0.66`
- **Arquivo de versão**: Gerado automaticamente seguindo o padrão do PyInstaller
- **Informações incluídas**:
  - Versão do arquivo e produto
  - Nome original do executável
  - Descrição e copyright
  - Informações da empresa (configurável via `company-name`)

### Visualizando a versão

No Windows, você pode visualizar as informações de versão:

1. Clique com botão direito no executável → Propriedades
2. Vá para a aba "Detalhes"
3. Veja a versão do arquivo, produto e outras informações

## 🔧 Como usar

### Exemplo básico

```yaml
name: Build Python App
on:
  push:
    branches: [ main ]

jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      
      - name: Build Python executable
        uses: ./github/actions/build-python
        with:
          exe-name: minha-aplicacao
          script: src/main.py
          exe-version: '2.1.0'  # Será combinado com build number (ex: 2.1.0.123)
```

### Exemplo avançado

```yaml
name: Build Python App
on:
  push:
    branches: [ main ]

jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      
      - name: Build Python executable
        uses: ./github/actions/build-python
        with:
          exe-name: minha-aplicacao
          script: src/main.py
          exe-version: '1.5.2'  # Resultado: 1.5.2.{build_number}
          company-name: 'Minha Empresa'
          python-version: '3.11'
          output-folder: build/dist
          virtual-env: myenv
          icon: assets/icon.ico
          onefile: true
          extra-files: |
            config/settings.json:config/settings.json
            assets/logo.png:.
            templates/*.html:templates/
          hidden-imports: |
            requests
            pandas
            numpy
```

### Build multiplataforma

```yaml
name: Build for Multiple Platforms
on:
  release:
    types: [published]

jobs:
  build:
    strategy:
      matrix:
        os: [ubuntu-latest, windows-latest, macos-latest]
        include:
          - os: ubuntu-latest
            exe-suffix: ''
          - os: windows-latest
            exe-suffix: '.exe'
          - os: macos-latest
            exe-suffix: ''
    
    runs-on: ${{ matrix.os }}
    steps:
      - uses: actions/checkout@v4
      
      - name: Build Python executable
        uses: ./github/actions/build-python
        with:
          exe-name: minha-app${{ matrix.exe-suffix }}
          script: main.py
          onefile: true
          
      - name: Upload artifacts
        uses: actions/upload-artifact@v3
        with:
          name: executable-${{ matrix.os }}
          path: dist/
```

## 📁 Estrutura de arquivos necessária

Sua estrutura de projeto deve incluir:

```text
projeto/
├── main.py                 # Script principal
├── requirements.txt        # Dependências Python (opcional)
├── assets/
│   └── icon.ico           # Ícone da aplicação (opcional)
└── .github/
    └── workflows/
        └── build.yml      # Workflow do GitHub Actions
```

## ⚙️ Detalhes técnicos

### Processo de build

1. **Setup do Python** - Configura a versão especificada
2. **Validação** - Verifica se o script existe
3. **Virtual Environment** - Cria ambiente isolado
4. **Dependências** - Instala PyInstaller e requirements.txt
5. **Versionamento** - Gera versão completa e arquivo de informações
6. **Configuração** - Prepara argumentos do PyInstaller
7. **Compilação** - Executa PyInstaller com as configurações
8. **Verificação** - Valida se o build foi bem-sucedido

### Sistema de versionamento

A action implementa versionamento automático usando:

- **Versão base**: Fornecida via input `exe-version` (ex: `1.0.0`)
- **Build number**: Obtido automaticamente do `GITHUB_RUN_NUMBER`
- **Versão final**: Combinação no formato `{exe-version}.{build-number}` (ex: `1.0.0.66`)
- **Arquivo de versão**: Gerado dinamicamente seguindo padrão do Windows
- **Metadados incluídos**:
  - Nome do produto e arquivo
  - Versões de arquivo e produto
  - Copyright com ano atual
  - Informações da empresa (configurável via `company-name`)

### Virtual Environment

A action cria automaticamente um virtual environment para isolar as dependências, evitando conflitos com outras aplicações.

**Compatibilidade multiplataforma**: A action detecta automaticamente o sistema operacional e usa a estrutura correta do virtual environment:

- **Windows**: `venv/Scripts/activate`
- **Linux/macOS**: `venv/bin/activate`

### Arquivos extras

Para incluir arquivos adicionais no executável, use o parâmetro `extra-files`.

**Formato**: `ORIGEM:DESTINO` ou apenas `ORIGEM` (será colocado na raiz)

```yaml
extra-files: |
  config/settings.json:config/settings.json
  assets/logo.png:.
  data/database.db:data/database.db
  templates/
```

**Observações importantes**:

- Use `:` como separador entre origem e destino
- A action converte automaticamente para `;` no Windows
- Se não especificar destino, o arquivo vai para a raiz do executável
- Wildcards (`*`) podem funcionar dependendo do shell

### Imports ocultos

Alguns módulos podem não ser detectados automaticamente pelo PyInstaller. Use `hidden-imports`:

```yaml
hidden-imports: |
  requests
  pandas
  custommodule
```

## 🐛 Troubleshooting

### Erro: "Script Python não encontrado"

- Verifique se o caminho do `script` está correto
- Certifique-se de que o arquivo existe no repositório

### Erro durante instalação de dependências

- Verifique se o `requirements.txt` está na raiz do projeto
- Confirme se todas as dependências estão listadas corretamente

### Executável não funciona

- Teste localmente com PyInstaller
- Adicione imports ocultos se necessário
- Inclua arquivos de configuração em `extra-files`

### Erro: "Wrong syntax, should be --add-data=SOURCE:DEST"

Este erro indica problema na sintaxe dos arquivos extras:

- **Formato correto**: Use `ORIGEM:DESTINO` no input `extra-files`
- **Exemplo**: `config/app.json:config/app.json`
- **Para raiz**: Use `arquivo.txt:.` para colocar na raiz do executável
- **A action converte automaticamente** `:` para `;` no Windows

### Problemas de permissão (Linux/macOS)

```yaml
- name: Make executable
  run: chmod +x dist/minha-aplicacao
```

## Logs e debugging

A action fornece logs detalhados:

- **SUCESSO**: Operações concluídas com êxito
- **AVISO**: Situações não críticas que merecem atenção
- **ERRO**: Problemas que impedem a compilação
- **INFO**: Listagem dos arquivos gerados

## Contribuindo

Para contribuir com melhorias nesta action:

1. Fork o repositório
2. Crie uma branch para sua feature
3. Teste suas alterações
4. Envie um Pull Request

## Licença

Esta action é distribuída sob a mesma licença do projeto build-tools.

---

**Dica**: Para builds mais rápidos, considere usar cache do pip em seu workflow principal.

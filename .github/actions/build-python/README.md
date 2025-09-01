# Build Python Action

Uma GitHub Action personalizada para compilar aplicações Python em executáveis usando PyInstaller.

## 🚀 Funcionalidades

- **Compilação automática** de scripts Python em executáveis
- **Virtual environment** isolado para dependências
- **Configuração flexível** do PyInstaller
- **Suporte a arquivos extras** e imports ocultos
- **Validação de arquivos** antes da compilação
- **Logs detalhados** do processo de build

## 📋 Inputs

| Parâmetro | Descrição | Obrigatório | Padrão |
|-----------|-----------|-------------|--------|
| `exe-name` | Nome do executável gerado | ✅ Sim | - |
| `script` | Caminho para o script Python principal | ✅ Sim | - |
| `output-folder` | Pasta onde o executável será salvo | ❌ Não | `dist` |
| `virtual-env` | Nome do virtual environment | ❌ Não | `venv` |
| `python-version` | Versão do Python a ser utilizada | ❌ Não | `3.x` |
| `icon` | Caminho para o ícone do aplicativo (.ico) | ❌ Não | - |
| `onefile` | Gerar um único arquivo executável | ❌ Não | `false` |
| `extra-files` | Arquivos extras (um por linha) | ❌ Não | - |
| `hidden-imports` | Imports ocultos (um por linha) | ❌ Não | - |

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
          python-version: '3.11'
          output-folder: build/dist
          virtual-env: myenv
          icon: assets/icon.ico
          onefile: true
          extra-files: |
            config/settings.json
            assets/logo.png
            templates/*.html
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
5. **Configuração** - Prepara argumentos do PyInstaller
6. **Compilação** - Executa PyInstaller com as configurações
7. **Verificação** - Valida se o build foi bem-sucedido

### Virtual Environment

A action cria automaticamente um virtual environment para isolar as dependências, evitando conflitos com outras aplicações.

### Arquivos extras

Para incluir arquivos adicionais no executável, use o parâmetro `extra-files`:

```yaml
extra-files: |
  config/app.json
  assets/*.png
  data/database.db
```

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

### Problemas de permissão (Linux/macOS)

```yaml
- name: Make executable
  run: chmod +x dist/minha-aplicacao
```

## 🔍 Logs e debugging

A action fornece logs detalhados:

- ✅ Sucesso nas operações
- ⚠️ Avisos para situações não críticas  
- ❌ Erros que impedem a compilação
- 📁 Listagem dos arquivos gerados

## 🤝 Contribuindo

Para contribuir com melhorias nesta action:

1. Fork o repositório
2. Crie uma branch para sua feature
3. Teste suas alterações
4. Envie um Pull Request

## 📝 Licença

Esta action é distribuída sob a mesma licença do projeto build-tools.

---

💡 **Dica**: Para builds mais rápidos, considere usar cache do pip em seu workflow principal.

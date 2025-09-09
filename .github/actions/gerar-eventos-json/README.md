# Gerar arquivo eventos.json

Esta action gera o arquivo `eventos.json` dinamicamente a partir do source do Colibri, processando arquivos `*.eventos.pas` para extrair definições de eventos e criar um arquivo JSON estruturado.

## ⚡ Características

- 🔍 **Busca Recursiva**: Procura por arquivos `*.eventos.pas` em todas as pastas especificadas
- 📝 **Extração Automática**: Extrai automaticamente definições de eventos usando regex
- 📊 **JSON Estruturado**: Gera arquivo JSON organizado com eventos ordenados alfabeticamente
- 🛠️ **BuildTools Automático**: Baixa automaticamente a versão mais recente do BuildTools.exe
- 🎯 **Flexível**: Aceita múltiplas pastas de origem e diferentes formatos de destino
- 📈 **Relatórios**: Suporte a resumos em formato console ou markdown

## 📖 Uso

```yaml
steps:
  - name: Gerar eventos.json
    uses: ./path/to/gerar-eventos-json
    with:
      source-folders: |
        ./source/agile-lib
        ./source/colibri-lib
        ./source/main
      target-file: ./output/eventos.json
      token: ${{ secrets.GITHUB_TOKEN }}
```

## 🔧 Inputs

| Nome | Descrição | Obrigatório | Padrão |
|------|-----------|-------------|--------|
| `source-folders` | Lista de pastas onde buscar arquivos `*.eventos.pas` (uma por linha ou separadas por vírgula) | ✅ | - |
| `target-file` | Caminho completo ou nome da pasta para gravar o arquivo `eventos.json` | ✅ | - |
| `silent` | Executa o comando de forma silenciosa, exibindo apenas erros | ❌ | `false` |
| `no-color` | Desabilita cores ANSI na saída | ❌ | `false` |
| `summary` | Formato do resumo a ser exibido (`nenhum`, `console`, `markdown`) | ❌ | `console` |
| `extras` | Parâmetros extras para o BuildTools | ❌ | - |
| `token` | PAT para acessar o repositório | ✅ | - |

## 📤 Outputs

| Nome | Descrição |
|------|-----------|
| `eventos-json-file` | Caminho do arquivo `eventos.json` gerado |
| `eventos-count` | Número de tipos de eventos encontrados |
| `files-processed` | Número de arquivos `*.eventos.pas` processados |
| `folders-verified` | Número de pastas verificadas |

## 💡 Exemplos

### Exemplo Básico

```yaml
- name: Gerar eventos.json básico
  uses: ./path/to/gerar-eventos-json
  with:
    source-folders: ./source
    target-file: ./dist/eventos.json
    token: ${{ secrets.GITHUB_TOKEN }}
```

### Exemplo com Múltiplas Pastas

```yaml
- name: Gerar eventos.json de múltiplas fontes
  uses: ./path/to/gerar-eventos-json
  with:
    source-folders: |
      ./lib/agile
      ./lib/colibri
      ./src/main
      ./src/modules
    target-file: ./build/output/
    summary: markdown
    token: ${{ secrets.GITHUB_TOKEN }}
```

### Exemplo Silencioso

```yaml
- name: Gerar eventos.json silencioso
  uses: ./path/to/gerar-eventos-json
  with:
    source-folders: ./source,./lib
    target-file: ./eventos.json
    silent: true
    no-color: true
    summary: nenhum
    token: ${{ secrets.GITHUB_TOKEN }}
```

### Exemplo com Verificação de Resultado

```yaml
- name: Gerar eventos.json
  id: gerar-eventos
  uses: ./path/to/gerar-eventos-json
  with:
    source-folders: ./source
    target-file: ./dist/eventos.json
    token: ${{ secrets.GITHUB_TOKEN }}

- name: Verificar resultado
  run: |
    echo "Arquivo gerado: ${{ steps.gerar-eventos.outputs.eventos-json-file }}"
    echo "Tipos de eventos: ${{ steps.gerar-eventos.outputs.eventos-count }}"
    echo "Arquivos processados: ${{ steps.gerar-eventos.outputs.files-processed }}"
    echo "Pastas verificadas: ${{ steps.gerar-eventos.outputs.folders-verified }}"
```

## 🔍 Como Funciona

1. **Download**: Baixa automaticamente a versão mais recente do `BuildTools.exe`
2. **Busca**: Procura recursivamente por arquivos `*.eventos.pas` nas pastas especificadas
3. **Extração**: Usa regex para extrair definições de eventos do formato: `TipoDeEventoXXX = (evento1, evento2, ...)`
4. **Processamento**: Organiza os eventos em um dicionário ordenado alfabeticamente
5. **Geração**: Cria o arquivo `eventos.json` com a estrutura: `{ "eventos": { "EventoXXX": ["evento1", "evento2"] } }`
6. **Relatório**: Opcionalmente exibe um resumo detalhado da operação

## 📋 Formato do Arquivo Gerado

O arquivo `eventos.json` gerado possui a seguinte estrutura:

```json
{
  "eventos": {
    "EventoSistema": [
      "SistemaIniciado",
      "SistemaParado"
    ],
    "EventoUsuario": [
      "UsuarioLogou",
      "UsuarioDeslogou",
      "UsuarioTrocouSenha"
    ]
  }
}
```

## ⚠️ Requisitos

- O repositório deve ter acesso ao `ColibriAgile/build-tools`
- Token com permissões para baixar releases do repositório
- Arquivos fonte devem seguir o padrão: `*.eventos.pas`
- Definições de eventos devem seguir o formato: `TipoDeEventoXXX = (evento1, evento2, ...)`

## 🐛 Troubleshooting

### Action falha com "BuildTools.exe não encontrado"

- Verifique se o token tem permissões corretas
- Confirme se o repositório `ColibriAgile/build-tools` está acessível

### Nenhum evento encontrado

- Verifique se as pastas especificadas existem
- Confirme se há arquivos `*.eventos.pas` nas pastas
- Verifique se o formato das definições está correto

### Arquivo eventos.json não criado

- Verifique se a pasta de destino existe
- Confirme se há permissões de escrita no diretório
- Verifique os logs para erros específicos

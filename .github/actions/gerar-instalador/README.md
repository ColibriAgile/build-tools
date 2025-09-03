# Gerar Instalador

Action para gerar instalador da aplicação usando o Inno Setup Compiler (ISCC.exe).

## Descrição

Esta action automatiza o processo de geração de instaladores usando scripts do Inno Setup (.iss). Ela pode processar um arquivo .iss específico, todos os arquivos .iss de uma pasta específica, ou buscar automaticamente na pasta atual.

## Funcionalidades

- Suporte a arquivo .iss específico ou busca automática em pastas
- Processamento em lote de múltiplos arquivos .iss
- Criação automática da pasta de saída
- Listagem dos arquivos .iss encontrados
- Listagem dos instaladores gerados
- Tratamento de erros com códigos de saída apropriados

## Parâmetros de Entrada

### `pasta-saida` (obrigatório)

- **Descrição**: Pasta onde o instalador será gerado
- **Tipo**: string
- **Exemplo**: `"./dist/installers"`

### `versao` (obrigatório)

- **Descrição**: Versão da aplicação que será usada para `AppVersion` e `FileVersion`
- **Tipo**: string
- **Exemplo**: `"1.0.0"`

### `arquivo-iss` (opcional)

- **Descrição**: Caminho do arquivo .iss ou pasta contendo arquivos .iss
- **Tipo**: string  
- **Padrão**: `"."` (pasta atual)
- **Comportamento**:
  - Se for um caminho completo para arquivo .iss: usa esse arquivo específico
  - Se for uma pasta: busca todos os arquivos .iss na pasta (não recursivo)
  - Se omitido: busca todos os arquivos .iss na pasta atual

## Exemplo de Uso

### Uso básico (busca .iss na pasta atual)

```yaml
- name: Gerar instalador
  uses: ./caminho/para/gerar-instalador
  with:
    pasta-saida: ./dist/installers
    versao: 1.0.0
```

### Uso com arquivo .iss específico

```yaml
- name: Gerar instalador
  uses: ./caminho/para/gerar-instalador
  with:
    pasta-saida: ./dist/installers
    versao: 1.0.0
    arquivo-iss: ./setup/MeuApp.iss
```

### Uso com pasta contendo múltiplos arquivos .iss

```yaml
- name: Gerar instalador
  uses: ./caminho/para/gerar-instalador
  with:
    pasta-saida: ./dist/installers
    versao: 1.0.0
    arquivo-iss: ./setup/scripts
```

## Pré-requisitos

- **Inno Setup**: O Inno Setup Compiler (ISCC.exe) deve estar instalado e disponível no PATH do sistema
- **PowerShell**: A action utiliza PowerShell para execução

## Comportamento Detalhado

1. **Validação de Entrada**: Verifica se os parâmetros estão corretos
2. **Detecção de Arquivos**:
   - Se `arquivo-iss` é um arquivo .iss específico, usa apenas ele
   - Se é uma pasta, busca todos os .iss na pasta (não recursivo)
   - Lista todos os arquivos .iss encontrados
3. **Criação de Pasta**: Cria a pasta de saída se não existir
4. **Processamento**: Para cada arquivo .iss encontrado:
   - Executa `ISCC.exe` com os parâmetros corretos
   - Verifica o código de saída para detectar erros
   - Registra arquivos gerados
5. **Relatório Final**: Lista todos os instaladores gerados

## Tratamento de Erros

A action falha com código de saída apropriado nos seguintes casos:

- Pasta especificada não existe
- Nenhum arquivo .iss encontrado
- Erro na execução do ISCC.exe
- Arquivo .iss específico não encontrado

## Saída de Log

A action produz logs detalhados incluindo:

- Parâmetros de entrada utilizados
- Lista de arquivos .iss encontrados
- Status de processamento de cada arquivo
- Lista final de instaladores gerados
- Mensagens de erro detalhadas quando aplicável

## Notas Técnicas

- A action detecta arquivos recém-gerados verificando a data de modificação (últimos 1 minuto)
- Utiliza PowerShell nativo para máxima compatibilidade
- Suporta caminhos relativos e absolutos
- Não faz busca recursiva em subpastas por questões de performance e controle

# Colibri BuildTools

[![Build master](https://github.com/ColibriAgile/build-tools/actions/workflows/build.yml/badge.svg?branch=master)](https://github.com/ColibriAgile/build-tools/actions/workflows/build.yml)
[![Build production](https://github.com/ColibriAgile/build-tools/actions/workflows/build-production.yml/badge.svg)](https://github.com/ColibriAgile/build-tools/actions/workflows/build-production.yml)
[![Testes](https://github.com/ColibriAgile/build-tools/actions/workflows/testes.yml/badge.svg?branch=master)](https://github.com/ColibriAgile/build-tools/actions/workflows/testes.yml)
[![codecov](https://codecov.io/gh/ColibriAgile/build-tools/graph/badge.svg?token=MKMMKLHHCS)](https://codecov.io/gh/ColibriAgile/build-tools)

## Índice

- [Funcionalidades](#funcionalidades)
- [Como usar](#como-usar)
- [Parâmetros dos comandos](#parâmetros-dos-comandos)
- [GitHub Actions](#github-actions)
- [Estrutura do Projeto](#estrutura-do-projeto)
- [Requisitos](#requisitos)

O Colibri BuildTools é uma ferramenta CLI moderna em C# .NET 11 para empacotamento de arquivos baseada em manifesto, inspirada no script Python `empacotar.py`. O projeto utiliza DI, System.CommandLine, System.IO.Abstractions, Spectre.Console e recursos modernos do C# 12+, com arquitetura modular e testável.

## Funcionalidades

As actions `release-github` e `publicar-artefatos` aceitam `production-branch: production` para publicar releases somente na branch exata `production`. Sem esse input, permanece a seleção por prefixo; `force-release` em `publicar-artefatos` continua sendo uma exceção explícita. Os gatilhos automáticos devem ser definidos no workflow consumidor.

A action `publish-dotnet` aplica o input `version` às propriedades `Version`, `FileVersion` e `AssemblyVersion`. O SDK de plugins usa essa action junto de `versao-ini`, `gerar-instalador` e `release-github`, sem precisar de scripts Python.

- Empacotamento de arquivos conforme manifesto (suporte a padrões regex)
- Empacotamento de scripts SQL em pacotes zip para inclusão em .cmpkg (dedicado) ou geração automática integrada ao comando `empacotar`
- Deploy de pacotes .cmpkg para AWS S3 e notificação de marketplace
- Notificação direta do marketplace para pacotes específicos
- Geração e atualização automática do manifesto
- Compactação ZIP nativa (System.IO.Compression)
- Parâmetros avançados de linha de comando
- Opção de padronização de nomes de arquivos zip
- Resumo do empacotamento e deploy em console ou markdown
- Estrutura modular e testável
- Saída colorida e amigável via Spectre.Console
- Suporte a execução silenciosa e sem cor
- Servidor MCP (`BuildTools.exe mcp`) para agentes de IA usarem os comandos e as consultas do BuildTools (ver o [help do MCP](docs/HELP_CLI.md#8-mcp) e as [variáveis de ambiente do servidor](docs/HELP_CLI.md#variáveis-de-ambiente))

## Formato do Manifesto

O BuildTools utiliza arquivos de manifesto para definir quais arquivos devem ser incluídos no pacote. O manifesto deve estar em formato JSON com as seguintes propriedades obrigatórias:

### Exemplo de manifesto.server ou manifesto.local

```json
{
  "nome": "MeuPacote",
  "versao": "1.0.0",
  "sigla_empresa": "MINHA_EMPRESA",
  "arquivos": [
    {
      "nome": "*.dll",
      "destino": "bin"
    },
    {
      "nome": "config.xml",
      "destino": "config"
    }
  ]
}
```

### Propriedades do manifesto

- **nome** (obrigatório): Nome do pacote
- **versao** (obrigatório): Versão do pacote (pode ser sobrescrita pelo parâmetro `--versao`)
- **sigla_empresa** (opcional): Sigla da empresa responsável pelo pacote
- **arquivos** (opcional): Lista de arquivos/padrões para incluir no pacote
  - **nome**: Nome do arquivo ou padrão regex (ex: `*.dll`, `dados_*.csv`)
  - **destino** (opcional): Pasta de destino no pacote
  - **_pattern_nome** (opcional): Padrão regex para nome de arquivo (usado apenas na leitura)
- **versoes_bases** (opcional): Lista de configurações para determinação automática de versões de schemas de banco de dados
  - **schema**: Nome do schema
  - **pastas**: Array de pastas de scripts organizadas por versão (formato N.N)

### Processamento Automático de Versões Base

O BuildTools pode processar automaticamente versões de schemas de banco de dados baseado na estrutura de arquivos SQL. Quando a propriedade `versoes_bases` é definida no manifesto, o sistema:

1. **Analisa pastas versionadas**: Processa pastas no formato `N.N` (ex: `1.0`, `2.5`, `10.3`)
2. **Busca arquivos SQL numerados**: Procura arquivos `.sql` que começam com exatamente 4 dígitos (ex: `0304.sql`, `1205.sql`)
3. **Determina versões automaticamente**: Gera versões no formato `MM.mm.XX.YY` onde:
   - `MM`: Major version da pasta (2 dígitos)
   - `mm`: Minor version da pasta (2 dígitos)  
   - `XX`: Primeiros 2 dígitos do nome do arquivo
   - `YY`: Últimos 2 dígitos do nome do arquivo
4. **Adiciona ao manifesto expandido**: As versões calculadas são incluídas na chave `versoes_calculadas` do manifesto final

#### Exemplo de configuração de versões base

```json
{
  "nome": "MeuPacote",
  "versao": "1.0.0",
  "versoes_bases": [
    {
      "schema": "fiscal",
      "pastas": ["inicializacao", "1.0", "1.1", "2.0", "procedures"]
    },
    {
      "schema": "vendas", 
      "pastas": ["1.0", "1.5", "2.0"]
    }
  ],
  "arquivos": [
    {
      "nome": "*.dll",
      "destino": "bin"
    }
  ]
}
```

#### Estrutura esperada dos scripts

```text
/meu-pacote/
├── manifesto.server
├── fiscal/
│   ├── 1.0/
│   │   ├── 0205.sql
│   │   └── 0304.sql
│   ├── 1.1/
│   │   └── 0105.sql
│   └── 2.0/
│       └── 0401.sql
└── vendas/
    ├── 1.5/
    │   └── 0203.sql
    └── 2.0/
        └── 0105.sql
```

#### Resultado no manifesto expandido

O manifesto final (`manifesto.dat`) incluirá:

```json
{
  "nome": "MeuPacote",
  "versao": "1.0.0",
  "versoes_calculadas": {
    "fiscal": "02.00.04.01",
    "vendas": "02.00.01.05"
  },
  "arquivos": [...]
}
```

#### Regras de processamento

- **Ordem de processamento**: As pastas são processadas em ordem reversa (maior versão primeiro)
- **Pastas inválidas são ignoradas**: Apenas pastas no formato `N.N` são consideradas
- **Arquivos inválidos são ignorados**: Apenas arquivos `.sql` com 4 dígitos iniciais são válidos
- **Primeiro arquivo válido**: Para cada pasta, o primeiro arquivo válido (ordem alfabética reversa) define a versão
- **Schemas independentes**: Cada schema é processado independentemente

### Arquivos de manifesto suportados

1. `manifesto.server` - Primeiro arquivo procurado
2. `manifesto.local` - Arquivo alternativo se o server não existir

**Nota**: Se nenhuma propriedade obrigatória estiver presente, o BuildTools exibirá uma mensagem de erro clara indicando quais propriedades estão faltando.

## Como usar

### Empacotar arquivos conforme manifesto

```sh
BuildTools empacotar --pasta <origem> --saida <destino> [--senha <senha>] [--versao <versao>] [--develop] [--scripts <pasta_scripts>] [--resumo <tipo>] [--silencioso] [--sem-cor]
```

### Empacotar scripts SQL em pacotes zip

```sh
BuildTools empacotar_scripts --pasta <origem> --saida <destino> [--padronizar_nomes <true|false>] [--resumo <tipo>] [--silencioso] [--sem-cor]
```

### Deploy de pacotes para AWS S3 e marketplace

```sh
BuildTools deploy <pasta> --ambiente <ambiente> --mkt-url <url> [--simulado] [--forcar] [--access-key <key>] [--secret-key <secret>] [--s3-region <regiao>] [--resumo <tipo>] [--silencioso] [--sem-cor]
```

### Notificar marketplace sobre pacote específico

```sh
BuildTools notificar-market <pasta> [--ambiente <ambiente>] [--mkt-url <url>] [--silencioso] [--sem-cor]
```

## Parâmetros dos comandos

### Comando `empacotar`

- `--pasta`, `-p`: Pasta de origem dos arquivos (**obrigatório**)
- `--saida`, `-s`: Pasta de saída do pacote (**obrigatório**)
- `--senha`, `-se`: Senha do ZIP (opcional)
- `--versao`, `-v`: Versão do pacote (opcional, sobrescreve a do manifesto)
- `--develop`, `-d`: Marca o pacote como versão de desenvolvimento (gera a chave `develop` no manifesto)
- `--scripts`, `-sc`: Pasta de scripts (opcional). Aceita DUAS formas:
  1. Já contendo arquivos `*scripts*.zip` (serão apenas copiados e adicionados ao manifesto)
  2. Contendo uma estrutura de scripts fonte (`config.json` + arquivos `.sql` / `.migration` em subpastas numeradas). Nesse caso os zips são GERADOS automaticamente (equivalente a executar `empacotar_scripts` com padronização de nomes habilitada) e então adicionados ao manifesto.
  
  Se existir ao menos um `*scripts*.zip`, nenhum empacotamento automático é feito (o comportamento anterior é preservado). Se não existir zip, mas houver scripts fonte, os pacotes são criados silenciosamente e padronizados.
- `--resumo`: Exibe um resumo ao final do empacotamento. Valores possíveis: `nenhum`, `console`, `markdown` (opcional)
- `--silencioso`: Executa o comando em modo silencioso, sem mensagens de log (opcional)
- `--sem-cor`: Executa o comando sem cores (opcional)

### Comando `empacotar_scripts`

- `--pasta`, `-p`: Pasta de origem dos scripts (**obrigatório**)
- `--saida`, `-s`: Pasta de saída dos pacotes zip (**obrigatório**)
- `--padronizar_nomes`, `-pn`: Padroniza o nome dos arquivos zip gerados conforme regex (padrão: true)
- `--resumo`: Exibe um resumo ao final do empacotamento. Valores possíveis: `nenhum`, `console`, `markdown` (opcional)
- `--silencioso`: Executa o comando em modo silencioso, sem mensagens de log (opcional)
- `--sem-cor`: Executa o comando sem cores (opcional)

### Comando `deploy`

- `<pasta>`: Pasta contendo os arquivos .cmpkg e manifesto.dat para deploy (**obrigatório**)
- `--ambiente`, `-a`: Ambiente de destino: `desenvolvimento`, `producao` ou `stage` (**obrigatório**)
- `--mkt-url`, `-m`: URL do marketplace para notificação (**obrigatório**)
- `--simulado`, `-si`: Executa em modo simulação (não faz upload/notificação real) (opcional)
- `--forcar`, `-f`: Força o upload mesmo se o arquivo já existir no S3 (opcional)
- `--access-key`, `-ak`: Access Key da AWS (opcional, pode usar variável de ambiente AWS_ACCESS_KEY_ID)
- `--secret-key`, `-sk`: Secret Key da AWS (opcional, pode usar variável de ambiente AWS_SECRET_ACCESS_KEY)
- `--s3-region`, `-sr`: Região do bucket S3 (padrão: us-east-2) (opcional)
- `--resumo`: Exibe um resumo ao final do deploy. Valores possíveis: `nenhum`, `console`, `markdown` (opcional)
- `--silencioso`: Executa o comando em modo silencioso, sem mensagens de log (opcional)
- `--sem-cor`: Executa o comando sem cores (opcional)

### Comando `notificar-market`

- `<pasta>`: Pasta contendo o arquivo manifesto.dat (**obrigatório**)
- `--ambiente`, `-a`: Ambiente de destino: `desenvolvimento`, `stage` ou `producao` (padrão: desenvolvimento) (opcional)
- `--mkt-url`, `-m`: URL do marketplace para notificação (opcional, usa URL padrão do ambiente)
- `--silencioso`: Executa o comando em modo silencioso, sem mensagens de log (opcional)
- `--sem-cor`: Executa o comando sem cores (opcional)

## Detalhes do Comando Deploy

O comando `deploy` faz o upload de pacotes `.cmpkg` para AWS S3 e notifica um marketplace via API REST. Foi migrado do sistema Java s3-uploader original.

### Configuração AWS

As credenciais AWS podem ser fornecidas de duas formas:

1. **Parâmetros de linha de comando**: `--access-key` e `--secret-key`
2. **Variáveis de ambiente**: `AWS_ACCESS_KEY_ID` e `AWS_SECRET_ACCESS_KEY`

### Estrutura de Pastas no S3

- **desenvolvimento**: `packages-dev/`
- **stage**: `packages-stage/`
- **producao**: `packages/`

### Funcionamento

1. **Busca arquivos**: Localiza todos os arquivos `.cmpkg` na pasta especificada e o `manifesto.dat`
2. **Lê manifestos**: Extrai informações de cada manifesto (nome, versão, etc.)
3. **Upload S3**: Faz upload para a pasta correspondente ao ambiente
4. **Notificação**: Envia dados para o marketplace via POST com autenticação JWT
5. **Relatório**: Exibe resumo dos sucessos e falhas

### Exemplos de Uso

```sh
# Deploy básico para produção
BuildTools deploy ./pacotes --ambiente producao --mkt-url https://marketplace.exemplo.com

# Deploy em modo simulação
BuildTools deploy ./pacotes --ambiente desenvolvimento --mkt-url https://dev.marketplace.com --simulado

# Deploy forçado com credenciais AWS específicas
BuildTools deploy ./pacotes --ambiente stage --mkt-url https://stage.marketplace.com --forcar --access-key AKIA... --secret-key xyz...
```

## Detalhes do Comando Notificar-Market

O comando `notificar-market` permite notificar o marketplace sobre um pacote específico sem fazer upload para S3. É útil para re-notificar pacotes já enviados ou quando o upload foi feito separadamente.

### Funcionamento da Notificação

1. **Lê manifesto**: Localiza e lê o arquivo `manifesto.dat` na pasta especificada
2. **Determina URL**: Usa URL customizada ou URL padrão do ambiente selecionado
3. **Notificação**: Envia dados do pacote para o marketplace via POST com autenticação JWT
4. **Feedback**: Exibe resultado da operação (sucesso ou falha)

### URLs Padrão por Ambiente

- **desenvolvimento**: `https://marketplace.nonprod.colibricloud.com`
- **stage**: `https://marketplace.nonprod.colibricloud.com`
- **producao**: `https://marketplace.colibricloud.com`

### Exemplos de Notificação

```sh
# Notificação simples para desenvolvimento (padrão)
BuildTools notificar-market ./pasta-com-manifesto

# Notificação para homologação
BuildTools notificar-market ./pasta-com-manifesto --ambiente homologacao

# Notificação com URL customizada
BuildTools notificar-market ./pasta-com-manifesto --mkt-url https://custom.marketplace.com

# Notificação silenciosa para produção
BuildTools notificar-market ./pasta-com-manifesto --ambiente producao --silencioso
```

## Detalhes Técnicos do Endpoint do Marketplace

O BuildTools utiliza um endpoint específico do marketplace para notificar sobre novos pacotes. Esta seção explica os detalhes técnicos da integração.

### Endpoint de Notificação

**URL:** `/api/secure/pacote/sync/`

O endpoint completo é construído concatenando a URL base do marketplace com o path:
```
{url_marketplace}/api/secure/pacote/sync/
```

### Método HTTP e Autenticação

- **Método:** `POST`
- **Content-Type:** `application/json; charset=utf-8`
- **Autenticação:** Header customizado `TOKEN` (não utiliza `Authorization: Bearer`)

### Estrutura do Payload

```json
{
  "nome": "nome_do_pacote",
  "versao": "1.0.0",
  "manifesto": {
    // Dados completos do manifesto.dat
    "nome": "nome_do_pacote",
    "versao": "1.0.0",
    "sigla_empresa": "EMP",
    "arquivos": [...],
    // Outras propriedades do manifesto...
  }
}
```

### URLs do Marketplace por Ambiente

| Ambiente | URL Base |
|----------|----------|
| **desenvolvimento** | `https://marketplace.nonprod.colibricloud.com` |
| **stage** | `https://marketplace.nonprod.colibricloud.com` |
| **producao** | `https://marketplace.colibricloud.com` |
| **teste** | `http://localhost:8888` |

### Fluxo de Deploy Completo

1. **Upload S3**: O arquivo `.cmpkg` é enviado para o bucket AWS S3
   - Desenvolvimento: `packages-dev/`
   - Stage: `packages-stage/`
   - Produção: `packages/`

2. **Notificação Marketplace**: Após o upload bem-sucedido, o marketplace é notificado
   - Headers de autenticação são configurados
   - Payload JSON é enviado via POST
   - Response é validado (HTTP 200-299 = sucesso)

3. **Validação**: Se a notificação falhar, o processo de deploy reporta erro

### Tratamento de Erros

- **Token vazio**: Header `TOKEN` será enviado vazio
- **Erro HTTP**: Status codes 4xx/5xx resultam em falha da notificação
- **Exceções de rede**: Capturadas e reportadas como falha
- **Timeout**: Controlado pelo HttpClient padrão

### Importante: Não é Upload de Arquivo

⚠️ **O endpoint `/api/secure/pacote/sync/` NÃO faz upload de arquivos**. Ele apenas **notifica** o marketplace sobre pacotes que já foram enviados para o AWS S3. O upload real dos arquivos `.cmpkg` é feito diretamente no S3.

### Diagnóstico de Erros 500 (Internal Server Error)

Um erro 500 no endpoint de notificação pode indicar vários problemas. O BuildTools agora inclui diagnósticos avançados:

#### **🔍 Logs de Diagnóstico Disponíveis**

```log
[DEBUG] Chamando endpoint: https://marketplace.colibricloud.com/api/secure/pacote/sync/
[DEBUG] Timeout configurado: 5 minutos
[DEBUG] Tamanho do payload: 1234 bytes
[DEBUG] Token length: 267 chars
[DEBUG] Testando conectividade com marketplace.colibricloud.com...
[DEBUG] Conectividade OK - Status: 200
[ERROR] Erro ao notificar market: 500 - INTERNAL SERVER ERROR
[ERROR] Response body: {"error":"Validation failed","details":"..."}
[ERROR] URL chamada: https://marketplace.colibricloud.com/api/secure/pacote/sync/
```

#### **🚨 Possíveis Causas de Erro 500**

| Causa | Descrição | Como Identificar |
|-------|-----------|------------------|
| **Conectividade** | Requisição não chega ao marketplace | Logs não aparecem no servidor do marketplace |
| **Load Balancer** | Middleware rejeitando requisição | Teste de conectividade falha |
| **Validação de Dados** | Payload inválido no servidor | Response body contém detalhes do erro |
| **Token JWT** | Autenticação falhando | Token length muito pequeno ou grande |
| **Infraestrutura** | Recursos insuficientes no servidor | Erro genérico sem response body |
| **Timeout** | Processamento muito lento | Conexão é interrompida |

#### **🛠️ Passos para Diagnosticar**

1. **Verificar conectividade**: Se teste de conectividade falha, problema de rede/DNS
2. **Analisar response body**: Contém detalhes específicos do erro do servidor
3. **Validar tamanho do payload**: Payloads muito grandes (>1MB) podem causar problemas
4. **Verificar token JWT**: Token deve ter ~250-300 caracteres
5. **Consultar logs do marketplace**: Se disponível, verificar se requisição chegou

### Exemplo de Uso Programático

```csharp
// Configuração do cliente HTTP
httpClient.DefaultRequestHeaders.Clear();
httpClient.DefaultRequestHeaders.Add("TOKEN", jwtToken);

// Payload de notificação
var payload = new {
    nome = "MeuPacote",
    versao = "1.0.0",
    manifesto = dadosCompletosDoManifestoDat
};

// Requisição POST
var response = await httpClient.PostAsync(
    "https://marketplace.colibricloud.com/api/secure/pacote/sync/",
    new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
);
```

## Funcionalidade de Scripts

O parâmetro `--scripts` do comando `empacotar` agora suporta DOIS cenários:

1. **Modo pass-through** (antigo): a pasta já contém arquivos `*scripts*.zip` prontos. Eles são copiados (se necessário) e adicionados ao manifesto com destino `scripts`.
2. **Modo geração automática** (novo): a pasta contém estrutura de scripts fonte (ex.: subpastas `01*`, `02*`, etc., arquivos `.sql` / `.migration` + `config.json`). O BuildTools empacota estes scripts internamente usando a mesma lógica do comando `empacotar_scripts`, gera os zips (com padronização de nomes habilitada) e então adiciona os arquivos gerados ao manifesto.

### Regras de geração automática

| Condição | Ação |
|----------|------|
| Existem `*scripts*.zip` na pasta | Usa-os diretamente (não gera novos) |
| Não existem zips, mas há `config.json` + `.sql` / `.migration` | Gera zips silenciosamente e padroniza nomes |
| Apenas `config.json` sem scripts | Nenhum zip é gerado, aviso interno (não falha) |
| Pasta informada não existe | Erro: "A pasta de scripts não foi encontrada" |
| Após geração, zip com mesmo nome já existe no destino | Sobrescreve com aviso |

### Exemplos

```sh
# 1. Empacotamento simples sem scripts
BuildTools empacotar --pasta ./app --saida ./out

# 2. Scripts já empacotados previamente
BuildTools empacotar --pasta ./app --saida ./out --scripts ./scripts-prontos

# 3. Scripts fonte (SQL) serão empacotados automaticamente
BuildTools empacotar --pasta ./app --saida ./out --scripts ./scripts-fonte

# 4. Versão + develop + resumo com geração automática de scripts
BuildTools empacotar --pasta ./app --saida ./out --scripts ./scripts-fonte --versao 2.1.0 --develop --resumo console
```

### Estrutura para geração automática (exemplo)

```text
scripts-fonte/
├── config.json
├── 01Base/
│   ├── criar_tabelas.sql
│   └── ajustes.migration
└── 02Extras/
  └── carga_inicial.sql
```

Resultado típico (após empacotar):

```text
scripts-fonte/
├── config.json
├── _scripts01Base.zip
├── _scripts02Extras.zip
└── (eventualmente renomeados para) scripts01Base.zip, scripts02Extras.zip
```

Esses arquivos zip serão adicionados ao manifesto com destino `scripts`.

### Quando ainda usar `empacotar_scripts` separado?

Use o comando dedicado se você quer:

- Visualizar o resumo específico de scripts (markdown/console) antes de gerar o pacote principal
- Controlar `--padronizar_nomes` (no fluxo automático ele sempre padroniza)
- Gerar scripts para reutilizar em múltiplos empacotamentos subsequentes sem regenerar

## GitHub Actions

Este repositório fornece **GitHub Actions reutilizáveis** para automação de builds de projetos .NET:

### 🚀 [Build .NET Action](/.github/actions/build.net)

Action **simplificada** para build, empacotamento e distribuição completa de aplicações .NET:

```yaml
- uses: ColibriAgile/build-tools/.github/actions/build.net@production
  with:
    pasta-build: 'src'
    arquivo-csproj: 'src/MeuProjeto/MeuProjeto.csproj'
    additional-publish-args: '--property:PublishSingleFile=true'
    submodules-token: ${{ secrets.SUBMODULES_TOKEN }}
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
    repo-key: ${{ secrets.REPO_KEY }}    
```

**✨ Características:**

- ✅ **40% menos configuração** - apenas 9 parâmetros vs 15 da versão anterior
- ✅ **Convenções padronizadas** - uma `pasta-build` define toda a estrutura
- ✅ **Auto-descoberta** - localiza `versao.ini` e arquivos `.iss` automaticamente
- ✅ **Build + Inno Setup + .cmpkg** - processo completo automatizado
- ✅ **Upload para GitHub** (master) e **releases** (production)

### 🧪 [Test .NET Action](/.github/actions/test-dotnet)

Action para execução de testes com cobertura de código:

```yaml
- uses: ColibriAgile/build-tools/.github/actions/test-dotnet@production
  with:
    solution-path: './MinhaSolution.sln'
    codecov-token: ${{ secrets.CODECOV_TOKEN }}
```

**Documentação completa**: [README das Actions](/.github/actions)

## Estrutura do Projeto

- `Commands/` - Comandos CLI (`empacotar`, `empacotar_scripts`, `deploy`)
- `Services/` - Serviços de negócio e utilitários
- `Models/` - Modelos de dados (manifesto, arquivos, deploy, etc)
- `Constants/` - Constantes globais do empacotador
- `Resumos/` - Implementações de resumos para console e markdown
- `Program.cs` - Bootstrap e configuração DI

## Requisitos

- .NET 11 SDK
- Bibliotecas principais: System.CommandLine, System.IO.Abstractions, Spectre.Console, System.IO.Compression
- Para comando `deploy`: AWS SDK for .NET (AWSSDK.S3), System.IdentityModel.Tokens.Jwt

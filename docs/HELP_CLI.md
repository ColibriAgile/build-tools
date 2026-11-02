# BuildTools.exe - Guia de Help (CLI)

Este documento existe para terceiros utilizarem o `BuildTools.exe` pela linha de comando.

## Como consultar ajuda

```powershell
BuildTools.exe --help
BuildTools.exe <comando> --help
```

Exemplos:

```powershell
BuildTools.exe empacotar --help
BuildTools.exe deploy --help
```

## Opções globais

Estas opções podem ser usadas em qualquer comando:

| Opção | Atalho | Escopo | Valor padrão | Descrição |
|---|---|---|---|---|
| `--silencioso` | `-sl` | Global | `false` | Exibe apenas erros. |
| `--sem-cor` | `-sc` | Global | `false` | Desabilita cores ANSI na saída. |
| `--resumo` | `-r` | Global | `nenhum` | Formato de resumo final: `nenhum`, `markdown`, `console`. |

## Comandos disponíveis

| Comando | Finalidade | Entrada principal | Saída principal |
|---|---|---|---|
| `empacotar` | Gera pacote `.cmpkg` conforme manifesto | Pasta de origem + manifesto | Pacote `.cmpkg` |
| `empacotar_scripts` | Empacota scripts SQL em zip | Pasta com scripts | Arquivos `.zip` de scripts |
| `deploy` | Envia pacote para S3 e notifica marketplace | Pasta com `.cmpkg` e `manifesto.dat` | Upload + notificação |
| `notificar-market` | Notifica marketplace sem upload S3 | Pasta com `manifesto.dat` | Notificação de pacote |
| `assinar` | Assina/valida arquivo executável | Arquivo `.exe` | Assinatura/validação |
| `gerar-perm` | Gera arquivos `.perm` criptografados | Arquivo(s) `.yml` + chave | Arquivos `.perm` |
| `gerar-eventos` | Gera `eventos.json` a partir do source | Pastas com `*.eventos.pas` | Arquivo `eventos.json` |
| `mcp` | Inicia o servidor MCP (stdio) para agentes de IA | Requisições JSON-RPC no stdin | Respostas JSON-RPC no stdout |
| `mcp-instalar` | Registra o servidor MCP no Claude Code e no Codex | Clientes escolhidos | Servidor `buildtools` registrado |
| `mcp-remover` | Remove o registro do servidor MCP | Clientes escolhidos | Registro `buildtools` removido |

---

## 1) `empacotar`

Empacota arquivos de uma pasta em pacote `.cmpkg` conforme manifesto.

### Sintaxe

```powershell
BuildTools.exe empacotar --pasta <origem> --saida <destino> [--senha <senha>] [--versao <versao>] [--develop] [--scripts <pasta_scripts>] [opções globais]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `--pasta` | `-p` | Sim | - | Pasta de origem dos arquivos. |
| `--saida` | `-sa` | Sim | - | Pasta de saída. |
| `--senha` | `-se` | Não | vazio | Senha do pacote zip. |
| `--versao` | `-v` | Não | versão do manifesto | Sobrescreve a versão do manifesto. |
| `--develop` | `-d` | Não | `false` | Marca pacote como desenvolvimento. |
| `--scripts` | `-sc` | Não | vazio | Pasta com scripts para inclusão. |

### Uso de `--scripts` (2 formas aceitas)

O parâmetro `--scripts` aceita duas formas de entrada:

| Forma | O que deve existir na pasta | O que o BuildTools faz | Quando usar |
|---|---|---|---|
| Scripts já empacotados (zip pronto) | Arquivos `*scripts*.zip` | Inclui os zips no pacote final | Quando o zip já foi gerado anteriormente |
| Scripts brutos (fonte) | Estrutura de scripts SQL/migration | Gera zips automaticamente (equivalente a `empacotar_scripts`) e inclui no pacote | Quando você ainda tem apenas os scripts fonte |

### Organização esperada dos scripts brutos

Para funcionar corretamente no modo bruto, organize a pasta informada em `--scripts` com:

- Arquivo `config.json` na raiz da pasta de scripts.
- Subpastas de scripts (normalmente numeradas por ordem de execução, por exemplo `01Base`, `02Extras`, etc.).
- Dentro das subpastas, arquivos `.sql` e/ou `.migration`.

Exemplo:

```text
C:\ScriptsFonte\
├── config.json
├── 01Base\
│   ├── 0001_criar_tabelas.sql
│   └── 0002_indices.migration
└── 02Extras\
	 └── 0001_carga_inicial.sql
```

### Regras práticas

- Se existir ao menos um `*scripts*.zip`, o BuildTools usa os zips existentes.
- Se não existir zip e houver estrutura bruta válida, o BuildTools gera os zips automaticamente.
- Se a pasta de scripts estiver desorganizada (sem `config.json` e sem estrutura de scripts), o comando pode não gerar os pacotes esperados.

### Checklist rápido antes de executar

- [ ] O caminho informado em `--scripts` existe e está acessível.
- [ ] Escolhi uma das formas: **zip pronto** (`*scripts*.zip`) ou **scripts brutos**.
- [ ] Se for scripts brutos, existe `config.json` na raiz da pasta.
- [ ] Se for scripts brutos, os arquivos estão em subpastas e com extensão `.sql` e/ou `.migration`.
- [ ] Tenho permissão de escrita na pasta de saída (`--saida`) para gerar/copiar os pacotes.

### Erros comuns e como corrigir

| Erro | Causa provável | Como corrigir |
|---|---|---|
| Nenhum script foi incluído no pacote | A pasta de `--scripts` não tem `*scripts*.zip` e também não está em estrutura bruta válida | Verifique se há zip pronto **ou** organize os scripts no formato bruto esperado |
| Modo bruto não gerou zip | Ausência de `config.json` na raiz ou falta de arquivos `.sql`/`.migration` em subpastas | Confirme `config.json` na raiz e scripts dentro das subpastas |
| Erro de caminho não encontrado | Caminho inválido ou relativo ao diretório errado | Revise `--scripts` e prefira caminho absoluto |
| Falha por permissão de escrita | Usuário sem permissão no destino | Execute com permissão adequada ou ajuste `--saida` |
| Arquivos com espaço no caminho não funcionam | Caminho sem aspas | Use aspas, por exemplo: `--scripts "C:\Meus Scripts\Fonte"` |

### Exemplos

| Cenário | Comando |
|---|---|
| Empacotamento básico | `BuildTools.exe empacotar -p C:\Pacote\Origem -sa C:\Pacote\Saida` |
| Com senha e versão | `BuildTools.exe empacotar -p C:\Pacote\Origem -sa C:\Pacote\Saida -se MinhaSenha -v 2.3.1` |
| Modo develop com resumo | `BuildTools.exe empacotar -p C:\Pacote\Origem -sa C:\Pacote\Saida --develop --resumo markdown` |
| Usando scripts já prontos | `BuildTools.exe empacotar -p C:\Pacote\Origem -sa C:\Pacote\Saida --scripts C:\ScriptsProntos` |
| Usando scripts brutos | `BuildTools.exe empacotar -p C:\Pacote\Origem -sa C:\Pacote\Saida --scripts C:\ScriptsFonte` |

---

## 2) `empacotar_scripts`

Empacota scripts SQL em arquivos zip.

### Sintaxe

```powershell
BuildTools.exe empacotar_scripts --pasta <origem> --saida <destino> [--padronizar_nomes <true|false>] [opções globais]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `--pasta` | `-p` | Sim | - | Pasta de origem dos scripts. |
| `--saida` | `-sa` | Sim | - | Pasta de saída dos zips. |
| `--padronizar_nomes` | `-pn` | Não | `true` | Padroniza nomes dos arquivos zip gerados. |

### Exemplos

| Cenário | Comando |
|---|---|
| Empacotamento padrão | `BuildTools.exe empacotar_scripts -p C:\Scripts -sa C:\Saida` |
| Sem padronização de nome | `BuildTools.exe empacotar_scripts -p C:\Scripts -sa C:\Saida -pn false --resumo console` |

---

## 3) `deploy`

Faz deploy de pacotes `.cmpkg` para S3 e notifica o marketplace.

### Sintaxe

```powershell
BuildTools.exe deploy <pasta> [--ambiente <ambiente>] [--mkt-url <url>] [--simulado] [--forcar] [--bucket <nome>] [--aws-access-key <key>] [--aws-secret-key <secret>] [--aws-region <regiao>] [opções globais]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `<pasta>` | - | Sim | - | Pasta com `.cmpkg` e `manifesto.dat`. |
| `--ambiente` | `-a` | Não | `desenvolvimento` | Ambiente: `desenvolvimento`, `producao`, `stage`. |
| `--mkt-url` | `-m` | Não | URL padrão por ambiente | URL do marketplace. |
| `--simulado` | `-si` | Não | `false` | Simula sem upload real. |
| `--forcar` | `-f` | Não | `false` | Força upload mesmo se já existir no S3. |
| `--bucket` | `-bk` | Não | `ncr-colibri-prod` | Bucket S3 de destino. |
| `--aws-access-key` | - | Não | variável de ambiente | AWS Access Key. |
| `--aws-secret-key` | - | Não | variável de ambiente | AWS Secret Key. |
| `--aws-region` | - | Não | `us-east-2` | Região AWS. |

### Exemplos

| Cenário | Comando |
|---|---|
| Deploy para produção | `BuildTools.exe deploy C:\Pacotes -a producao` |
| Deploy simulado para stage | `BuildTools.exe deploy C:\Pacotes -a stage -m https://marketplace.exemplo.com --simulado` |
| Deploy forçado com credenciais AWS | `BuildTools.exe deploy C:\Pacotes -a desenvolvimento --forcar --aws-access-key ABC --aws-secret-key XYZ --aws-region us-east-2` |

---

## 4) `notificar-market`

Notifica o marketplace usando os dados de `manifesto.dat`.

### Sintaxe

```powershell
BuildTools.exe notificar-market <pasta> [--ambiente <ambiente>] [--mkt-url <url>] [opções globais]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `<pasta>` | - | Sim | - | Pasta contendo `manifesto.dat`. |
| `--ambiente` | `-a` | Não | `desenvolvimento` | Ambiente: `desenvolvimento`, `producao`, `stage`. |
| `--mkt-url` | `-m` | Não | URL padrão por ambiente | URL do marketplace. |

### Exemplos

| Cenário | Comando |
|---|---|
| Notificação padrão | `BuildTools.exe notificar-market C:\Pacotes\Saida` |
| Notificação para produção | `BuildTools.exe notificar-market C:\Pacotes\Saida -a producao` |
| Notificação stage com URL customizada | `BuildTools.exe notificar-market C:\Pacotes\Saida -a stage -m https://marketplace.exemplo.com --silencioso` |

---

## 5) `assinar`

Assina arquivo `.exe` ou valida assinatura existente.

### Sintaxe

```powershell
BuildTools.exe assinar <arquivo> [--validar] [--forcar] [opções globais]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `<arquivo>` | - | Sim | - | Caminho completo do `.exe`. |
| `--validar` | `-v` | Não | `false` | Valida assinatura em vez de assinar. |
| `--forcar` | `-f` | Não | `false` | Força re-assinatura. |

### Exemplos

| Cenário | Comando |
|---|---|
| Assinar executável | `BuildTools.exe assinar C:\BuildTools\BuildTools.exe` |
| Forçar re-assinatura | `BuildTools.exe assinar C:\BuildTools\BuildTools.exe --forcar` |
| Validar assinatura | `BuildTools.exe assinar C:\BuildTools\BuildTools.exe --validar` |

---

## 6) `gerar-perm`

Gera arquivos `.perm` criptografados a partir de `.yml`.

### Sintaxe

```powershell
BuildTools.exe gerar-perm --origem <arquivo_ou_mascara> --chave <chave> [--destino <pasta>] [opções globais]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `--origem` | `-o` | Sim | - | Arquivo `.yml` ou máscara (`pasta\*.yml`). |
| `--chave` | `-c` | Sim | - | Chave para criptografia. |
| `--destino` | `-d` | Não | diretório atual | Pasta de saída. |

### Exemplos

| Cenário | Comando |
|---|---|
| Gerar a partir de arquivo único | `BuildTools.exe gerar-perm -o C:\Permissoes\usuario.yml -c MinhaChaveSegura` |
| Gerar a partir de máscara | `BuildTools.exe gerar-perm -o C:\Permissoes\*.yml -c MinhaChaveSegura -d C:\Permissoes\Saida` |

---

## 7) `gerar-eventos`

Gera `eventos.json` a partir de arquivos `*.eventos.pas`.

### Sintaxe

```powershell
BuildTools.exe gerar-eventos --source-folders <pastas> --target-file <arquivo_ou_pasta_saida> [opções globais]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `--source-folders` | `-sf` | Sim | - | Lista de pastas de origem. |
| `--target-file` | `-tf` | Sim | - | Arquivo final `.json` ou pasta de saída. |

### Exemplos

| Cenário | Comando |
|---|---|
| Duas pastas de origem e arquivo final explícito | `BuildTools.exe gerar-eventos -sf C:\Fonte\ModuloA C:\Fonte\ModuloB -tf C:\Saida\eventos.json` |
| Pastas em lista separada por vírgula | `BuildTools.exe gerar-eventos --source-folders "C:\Fonte\ModuloA,C:\Fonte\ModuloB" --target-file C:\Saida` |
| Geração com resumo markdown | `BuildTools.exe gerar-eventos -sf C:\Fonte\ModuloA -tf C:\Saida --resumo markdown` |

---

## 8) `mcp`

Inicia o servidor MCP (Model Context Protocol) do BuildTools com transporte stdio. Um agente de IA (Claude Code, VS Code/Copilot, Codex) usa as funcionalidades do BuildTools por este servidor.

O cliente MCP inicia o processo. Não execute o comando à mão: ele espera mensagens JSON-RPC no stdin. O stdout contém só mensagens do protocolo; o diagnóstico vai para o stderr.

### Instalação automática

O instalador do BuildTools executa `mcp-instalar` e registra o servidor `buildtools` no Claude Code (escopo `user`) e no Codex. O desinstalador executa `mcp-remover`. Para registrar o servidor sem o instalador, use [`mcp-instalar`](#9-mcp-instalar). As configurações manuais abaixo continuam válidas para outros clientes e para o escopo de projeto.

### Sintaxe

```powershell
BuildTools.exe mcp [--permitir-producao]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `--permitir-producao` | `-pp` | Não | `false` | Liberação de produção: permite que `deploy` e `notificar_market` usem o ambiente `producao`. Sem a flag, as duas Tools recusam `producao`. |

### Regras de segurança

- As Tools não recebem segredos por parâmetro. O servidor lê os segredos das variáveis de ambiente do processo.
- Todo parâmetro de caminho exige caminho absoluto. Um caminho relativo causa erro.
- As Tools de ação executam uma por vez. As Tools de leitura executam em paralelo.
- Cada Tool devolve um resultado estruturado (`structuredContent`), um texto markdown e as mensagens `[INFO]`, `[WARN]` e `[ERROR]` da execução.

### Variáveis de ambiente

| Variável | Usada por | Descrição |
|---|---|---|
| `AWS_ACCESS_KEY_ID` | `deploy`, `planejar_deploy` | AWS Access Key. Sem ela, `deploy` falha e `planejar_deploy` não consulta o S3. |
| `AWS_SECRET_ACCESS_KEY` | `deploy`, `planejar_deploy` | AWS Secret Key. |
| `AWS_REGION` | `deploy`, `planejar_deploy` | Região AWS quando a Tool não recebe `awsRegion`. Padrão: `us-east-2`. |
| `BUILDTOOLS_SENHA_PACOTE` | `empacotar` | Senha do Pacote quando a Tool recebe `usarSenha: true`. |
| `BUILDTOOLS_CHAVE_PERM` | `gerar_perm` | Chave de criptografia dos arquivos `.perm`. |
| `STAGE` | `deploy`, `planejar_deploy` | Com `true`, usa o prefixo S3 de stage, igual à CLI. |
| `TEST` | `deploy`, `notificar_market`, `planejar_deploy` | Com `true`, usa o marketplace local `http://localhost:8888`, igual à CLI. |

### Tools

| Tool | Tipo | Parâmetros | Descrição |
|---|---|---|---|
| `empacotar` | Ação | `pasta`, `saida`, `versao?`, `develop?`, `scripts?`, `usarSenha?` | Gera o Pacote `.cmpkg` conforme o Manifesto de origem. |
| `empacotar_scripts` | Ação | `pasta`, `saida`, `padronizarNomes?` | Gera os zips de scripts SQL. |
| `gerar_perm` | Ação | `origem`, `destino` | Gera arquivos `.perm` a partir de `.yml`. |
| `gerar_eventos` | Ação | `pastasOrigem[]`, `arquivoDestino` | Gera o `eventos.json`. |
| `assinar` | Ação | `arquivo`, `forcar?` | Assina um `.exe`. |
| `deploy` | Ação externa | `pasta`, `ambiente?`, `mktUrl?`, `forcar?`, `bucket?`, `awsRegion?` | Envia os Pacotes ao S3 e notifica o marketplace. Não tem modo simulado: use `planejar_deploy`. |
| `notificar_market` | Ação externa | `pasta`, `ambiente?`, `mktUrl?` | Notifica o marketplace sobre o Pacote do `manifesto.dat`. |
| `validar_assinatura` | Leitura | `arquivo` | Informa se o `.exe` tem assinatura válida. |
| `planejar_deploy` | Leitura | `pasta`, `ambiente?`, `mktUrl?`, `bucket?`, `awsRegion?` | Mostra o que o `deploy` faria (Pacotes, renomeações, chaves S3, existência no S3) sem alterar nada. |
| `ler_manifesto` | Leitura | `pasta` | Lê o Manifesto de origem, o Manifesto expandido e as Dependências. |
| `validar_scripts` | Leitura | `pasta` | Analisa uma pasta de scripts antes de empacotar. |

### Configuração no Claude Code (`.mcp.json`)

```json
{
  "mcpServers": {
    "buildtools": {
      "command": "C:\\BuildTools\\BuildTools.exe",
      "args": ["mcp"],
      "env": {
        "AWS_ACCESS_KEY_ID": "<access-key>",
        "AWS_SECRET_ACCESS_KEY": "<secret-key>",
        "BUILDTOOLS_SENHA_PACOTE": "<senha>",
        "BUILDTOOLS_CHAVE_PERM": "<chave>"
      }
    }
  }
}
```

### Configuração no VS Code (`.vscode/mcp.json`)

```json
{
  "servers": {
    "buildtools": {
      "type": "stdio",
      "command": "C:\\BuildTools\\BuildTools.exe",
      "args": ["mcp"],
      "env": {
        "AWS_ACCESS_KEY_ID": "${input:aws-access-key}",
        "AWS_SECRET_ACCESS_KEY": "${input:aws-secret-key}"
      }
    }
  },
  "inputs": [
    { "id": "aws-access-key", "type": "promptString", "description": "AWS Access Key", "password": true },
    { "id": "aws-secret-key", "type": "promptString", "description": "AWS Secret Key", "password": true }
  ]
}
```

Para permitir publicação em produção, acrescente `"--permitir-producao"` em `args`. Faça isso só quando a pessoa responsável aprovar.

Não grave segredos reais em arquivos versionados. Use variáveis do sistema ou os `inputs` do cliente.

---

## 9) `mcp-instalar`

Registra o servidor MCP `buildtools` no Claude Code (escopo `user`) e no Codex. O comando usa as CLIs oficiais dos clientes (`claude mcp add` e `codex mcp add`) e registra o executável em execução com o argumento `mcp`.

Se o servidor já está registrado, o comando substitui o registro. Isso atualiza o caminho do executável depois de uma nova instalação.

O comando não grava segredos na configuração do cliente. O servidor lê os segredos das variáveis de ambiente (ver [`mcp`](#8-mcp)).

### Sintaxe

```powershell
BuildTools.exe mcp-instalar [--cliente <todos|claude|codex>] [--permitir-producao]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `--cliente` | `-c` | Não | `todos` | Cliente a registrar: `todos`, `claude` ou `codex`. |
| `--permitir-producao` | `-pp` | Não | `false` | Registra o servidor com `--permitir-producao`. Use só quando a pessoa responsável aprovar. |

### Resultado

- `[SUCCESS]` para cada cliente registrado. Reinicie o cliente para carregar o servidor.
- `[WARN]` quando o executável do cliente (`claude` ou `codex`) não está no PATH. O comando continua com o outro cliente.
- `[ERROR]` com a saída de erro da CLI quando o cliente falha.
- Código de saída `1` quando um cliente falha. Nos outros casos, `0`.

### Exemplos

```powershell
BuildTools.exe mcp-instalar
BuildTools.exe mcp-instalar --cliente claude
BuildTools.exe mcp-instalar -c codex --permitir-producao
```

Para conferir o registro: `claude mcp get buildtools` e `codex mcp get buildtools`.

---

## 10) `mcp-remover`

Remove o registro do servidor MCP `buildtools` do Claude Code (escopo `user`) e do Codex.

### Sintaxe

```powershell
BuildTools.exe mcp-remover [--cliente <todos|claude|codex>]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `--cliente` | `-c` | Não | `todos` | Cliente de onde remover: `todos`, `claude` ou `codex`. |

### Resultado

- `[SUCCESS]` para cada cliente de onde o registro foi removido.
- `[INFO]` quando o cliente não tem o servidor registrado. Isso não é erro.
- `[WARN]` quando o executável do cliente não está no PATH.
- Código de saída `1` quando um cliente falha. Nos outros casos, `0`.

### Exemplos

```powershell
BuildTools.exe mcp-remover
BuildTools.exe mcp-remover --cliente codex
```

---

## Dicas rápidas

- Para ajuda detalhada de qualquer comando, use `BuildTools.exe <comando> --help`.
- Quando houver dúvida de parsing em parâmetros com espaço, use aspas (`"C:\Minha Pasta\Origem"`).
- Para automação (CI/CD), prefira `--silencioso` e capture o código de retorno do processo.

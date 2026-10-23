# PRD — Instalação do servidor MCP no Claude Code e no Codex

## Problema e contexto

O servidor MCP do BuildTools (`BuildTools.exe mcp`) já existe. Hoje a pessoa precisa registrá-lo à mão em cada cliente: editar o `.mcp.json`/`~/.claude.json` do Claude Code e o `~/.codex/config.toml` do Codex, com o caminho correto do executável. Isso gera erro de caminho e esforço repetido em cada máquina.

Esta feature adiciona comandos que registram e removem o servidor nos 2 clientes, e o instalador do BuildTools passa a registrar o servidor sozinho. Decisões humanas em `workflow.md` (DEC-H01..DEC-H05). Termos conforme `CONTEXT.md`.

## Resultados e métricas

| ID | Resultado esperado | Métrica ou evidência |
| --- | --- | --- |
| OBJ-01 | Após instalar o BuildTools, o agente já vê o servidor MCP | `claude mcp get buildtools` e `codex mcp get buildtools` mostram o exe instalado com o argumento `mcp` |
| OBJ-02 | Registro sem segredos | Nenhum argumento passado às CLIs contém `-e`/`--env` |
| OBJ-03 | A instalação não falha por falta de cliente | Sem `claude` ou `codex` no PATH, o comando avisa e termina sem erro |

## Histórias e jornadas

| ID | Usuário | Necessidade | Benefício | Fluxo ou borda |
| --- | --- | --- | --- | --- |
| US-01 | Pessoa desenvolvedora | Instalar o BuildTools e usar o MCP sem configurar nada | Menos passos manuais | O instalador executa `BuildTools.exe mcp-instalar` |
| US-02 | Pessoa desenvolvedora | Registrar de novo após mover o exe ou instalar um cliente depois | Caminho sempre correto | Executa `BuildTools.exe mcp-instalar` à mão; o registro antigo é substituído |
| US-03 | Pessoa responsável | Permitir produção só por decisão explícita | Mantém o ADR 0002 | `mcp-instalar --permitir-producao` |
| US-04 | Pessoa desenvolvedora | Remover o registro | Limpeza ao desinstalar | `BuildTools.exe mcp-remover`; o desinstalador o executa |

## Requisitos funcionais

| ID | Requisito | Critério de aceite |
| --- | --- | --- |
| RF-01 | O comando `mcp-instalar` registra o servidor `buildtools` no Claude Code com escopo `user` e no Codex. | O Claude recebe `mcp add buildtools -s user -- <exe> mcp`; o Codex recebe `mcp add buildtools -- <exe> mcp`. |
| RF-02 | O comando registra o executável em execução. | No exe publicado, `<exe>` é o caminho completo do `BuildTools.exe`. Quando o processo é `dotnet BuildTools.dll`, o registro usa `dotnet` com os argumentos `<caminho da dll> mcp`. |
| RF-03 | A opção `--cliente` escolhe os clientes: `claude`, `codex` ou `todos` (padrão). | Com `claude`, o Codex não é chamado, e vice-versa. Valor inválido: erro de validação da CLI. |
| RF-04 | A opção `--permitir-producao` inclui a flag no registro. | Com a opção, os argumentos terminam em `mcp --permitir-producao`. Sem ela, terminam em `mcp`. |
| RF-05 | A reinstalação substitui o registro existente. | Antes de `add`, o comando executa `mcp remove buildtools` (Claude com `-s user`); falha do `remove` por registro ausente não é erro. |
| RF-06 | Cliente ausente não é erro. | Sem o executável do cliente no PATH, o comando escreve `[WARN]` com o nome do cliente e continua com o outro. Se nenhum cliente existe, o código de saída é 0. |
| RF-07 | Falha do cliente é reportada. | `add` com código de saída diferente de 0: `[ERROR]` com o cliente e a saída de erro; código de saída do comando = 1. Sucesso: `[SUCCESS]` por cliente. |
| RF-08 | O comando `mcp-remover` remove o registro `buildtools` dos clientes escolhidos por `--cliente`. | O Claude recebe `mcp remove buildtools -s user`; o Codex recebe `mcp remove buildtools`. Registro ausente: `[INFO]`, não erro. |
| RF-09 | Nenhum segredo vai para a configuração do cliente. | Os argumentos não têm `-e`, `--env` nem valores de variáveis de ambiente. |
| RF-10 | O instalador registra o servidor e o desinstalador o remove. | `_build/build-tools.iss` executa `mcp-instalar` depois da instalação, como o usuário original e sem janela; executa `mcp-remover` na desinstalação. A falha do comando não interrompe a instalação. |
| RF-11 | A documentação descreve os comandos. | `docs/HELP_CLI.md` tem os comandos `mcp-instalar` e `mcp-remover` (opções e exemplos) e a seção `mcp` cita a instalação automática. |

## Requisitos não funcionais

| ID | Atributo | Limite ou critério |
| --- | --- | --- |
| RNF-01 | Testabilidade | A execução de processos e a busca no PATH são injetáveis; os testes não chamam as CLIs reais. |
| RNF-02 | Compatibilidade | Funciona com o cliente instalado como `.exe` ou como `.cmd` (npm). Caminho do exe com espaço (ex.: `C:\Sistema Colibri\bin\tools\BuildTools.exe`) é passado corretamente. |
| RNF-03 | Regressão | Os testes atuais passam; o comando `mcp` não muda. |
| RNF-04 | Publicação | `dotnet publish` Release (trimmed) sem avisos novos. |

## Experiência do usuário

Saída de console no padrão do BuildTools (`[INFO]`, `[WARN]`, `[ERROR]`, `[SUCCESS]`), com as opções globais `--silencioso` e `--sem-cor`. Mensagens citam o cliente e o próximo passo (ex.: "reinicie o Claude Code para carregar o servidor").

## Restrições e dependências

- Claude Code: `claude mcp add|remove` com `-s/--scope`. Codex: `codex mcp add|remove`. Sintaxe conferida nas versões instaladas (Claude Code atual, codex-cli 0.164.0).
- O instalador roda elevado; o registro precisa ir para o perfil do usuário que instala.
- Desktop/CLI .NET: sem E2E.

## Fora do escopo

- Outros clientes (VS Code, Cursor, Copilot CLI).
- Escopo `project` ou `local` do Claude.
- Gravar variáveis de ambiente ou segredos na configuração do cliente.
- Pendências M-01/M-02 da feature `servidor-mcp`.

## Premissas e fontes

- Premissa: nome do servidor `buildtools` em minúsculas, como nos exemplos de `docs/HELP_CLI.md` (AUTO-02).
- Premissa: nomes dos comandos `mcp-instalar` e `mcp-remover`, no padrão kebab-case da CLI (AUTO-02).
- Premissa: o desinstalador também remove o registro, par natural do RF-10 proposto na análise (DEC-H05, AUTO-02).
- Fonte: `claude mcp add --help`, `claude mcp remove --help`, `codex mcp add --help`, `codex mcp remove --help` nesta máquina.

## Gate de aceite do PRD

- [x] Cada requisito possui ID e critério observável.
- [x] Métricas, limites e fora de escopo estão explícitos.
- [x] Regras internas vieram do usuário ou de fonte identificada.
- [x] Detalhes de implementação permanecem para a TechSpec.

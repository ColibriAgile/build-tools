# PRD — Servidor MCP do BuildTools

## Problema e contexto

Hoje só uma pessoa usa o BuildTools, pela CLI. Um agente de IA (Claude Code, Copilot, Codex) não tem uma interface estruturada para empacotar, assinar, gerar arquivos e publicar Pacotes. O agente precisa montar linhas de comando, ler texto colorido do console e adivinhar o resultado.

Esta feature adiciona um servidor MCP ao BuildTools. Um agente usa os 7 Comandos e 4 Tools de leitura, com entrada tipada, resultado estruturado e barreiras de segurança para ações externas.

As decisões de produto vieram do humano na sessão de questionamento de 2026-10-23 e estão em `workflow.md` (DEC-H01 a DEC-H18), no `CONTEXT.md` e nos ADRs `docs/adr/0001-servidor-mcp-no-mesmo-executavel-via-stdio.md` e `docs/adr/0002-modelo-de-seguranca-do-servidor-mcp.md`. Os termos (Comando, Tool, Tool de leitura, Tool de ação, Pacote, Manifesto de origem, Manifesto expandido, Dependência, Ambiente, Liberação de produção, Planejamento de deploy) seguem o `CONTEXT.md`.

## Resultados e métricas

| ID | Resultado esperado | Métrica ou evidência |
| --- | --- | --- |
| OBJ-01 | Um agente executa cada Comando do BuildTools por uma Tool | 7 Tools de ação listadas em `tools/list` e cobertas por testes |
| OBJ-02 | Um agente inspeciona antes de agir | 4 Tools de leitura listadas em `tools/list` e cobertas por testes |
| OBJ-03 | Um agente não publica em produção sem autorização humana | Teste: `deploy` e `notificar_market` com `producao` falham sem `--permitir-producao` |
| OBJ-04 | Nenhum segredo passa por argumento de Tool | Nenhum `inputSchema` tem campo de segredo; teste por Tool |
| OBJ-05 | A CLI continua igual | Os testes atuais da CLI passam sem alteração de comportamento |

## Histórias e jornadas

| ID | Usuário | Necessidade | Benefício | Fluxo ou borda |
| --- | --- | --- | --- | --- |
| US-01 | Pessoa desenvolvedora | Configurar o BuildTools como servidor MCP no cliente | O agente da sessão passa a usar o BuildTools | Configura `BuildTools.exe mcp` e as variáveis de ambiente no `.mcp.json` ou `mcp.json` |
| US-02 | Agente | Empacotar uma solução e receber o resultado | Sabe o caminho do Pacote e os arquivos incluídos sem ler texto livre | `empacotar` com caminhos absolutos; resultado estruturado + resumo markdown |
| US-03 | Agente | Ver o que um deploy faria antes de publicar | Detecta Pacote ausente ou já publicado antes de agir | `planejar_deploy` e depois `deploy` |
| US-04 | Agente | Publicar em `desenvolvimento` ou `stage` | Fecha o ciclo de entrega sem a pessoa digitar comandos | `deploy`; avisos (ex.: `.cmpkg` ausente) voltam no resultado |
| US-05 | Pessoa responsável pela entrega | Impedir que o agente publique em produção sem autorização | Ação irreversível fica sob controle humano | Sem `--permitir-producao`, a Tool recusa `producao` com mensagem clara |
| US-06 | Agente | Ler o Manifesto de origem, o Manifesto expandido e as Dependências | Decide versões e arquivos com dados do manifesto | `ler_manifesto` numa pasta de fonte ou de saída |
| US-07 | Agente | Conferir a pasta de scripts antes de empacotar | Evita Pacote sem scripts | `validar_scripts` |
| US-08 | Agente | Conferir se um `.exe` está assinado | Não altera o arquivo para saber | `validar_assinatura` |

## Requisitos funcionais

### Servidor

| ID | Requisito | Critério de aceite |
| --- | --- | --- |
| RF-01 | O comando `BuildTools.exe mcp` inicia um servidor MCP com transporte stdio. | Um cliente MCP faz `initialize` e `tools/list` e recebe as 11 Tools: `empacotar`, `empacotar_scripts`, `deploy`, `notificar_market`, `assinar`, `gerar_perm`, `gerar_eventos`, `validar_assinatura`, `planejar_deploy`, `ler_manifesto`, `validar_scripts`. |
| RF-02 | Em modo `mcp`, o stdout contém só mensagens do protocolo MCP. | Teste: uma chamada de cada Tool de ação não escreve nada no stdout fora do protocolo. As mensagens de diagnóstico vão para o stderr. |
| RF-03 | Cada Tool declara anotações MCP coerentes com o efeito. | Tools de leitura: `readOnlyHint: true`. Tools de ação: `readOnlyHint: false` e `destructiveHint` explícito. `deploy` e `notificar_market` também têm `openWorldHint: true`. |
| RF-04 | Os nomes das Tools usam underscore. | Os 11 nomes do RF-01 aparecem exatamente assim em `tools/list`. A CLI mantém os nomes atuais. |

### Tools de ação

| ID | Requisito | Critério de aceite |
| --- | --- | --- |
| RF-05 | `empacotar` executa o empacotamento com `pasta`, `saida`, `versao` (opcional), `develop` (opcional), `scripts` (opcional) e `usarSenha` (opcional, padrão false). | O resultado tem o caminho do Pacote, o caminho do Manifesto expandido e os arquivos incluídos, iguais aos da CLI para a mesma entrada. |
| RF-06 | Com `usarSenha: true`, `empacotar` usa a senha da variável `BUILDTOOLS_SENHA_PACOTE`. | Variável presente: o Pacote tem senha. Variável ausente ou vazia: a Tool falha com mensagem que cita a variável, sem criar Pacote. |
| RF-07 | `empacotar_scripts` executa o empacotamento de scripts com `pasta`, `saida` e `padronizarNomes` (opcional, padrão true). | O resultado lista os zips gerados, igual à CLI. |
| RF-08 | `deploy` publica com `pasta`, `ambiente` (padrão `desenvolvimento`), `mktUrl`, `forcar`, `bucket` e `awsRegion` (opcionais). A Tool não tem `simulado` nem parâmetros de credencial. | O resultado é o `DeployResultado` da CLI. As credenciais vêm de `AWS_ACCESS_KEY_ID` e `AWS_SECRET_ACCESS_KEY`. |
| RF-09 | `notificar_market` notifica com `pasta`, `ambiente` e `mktUrl` (opcional). | O resultado informa sucesso ou falha da notificação de cada Pacote. |
| RF-10 | `assinar` assina um `.exe` com `arquivo` e `forcar` (opcional). A Tool não tem modo de validação. | O resultado é igual ao da CLI sem `--validar`. |
| RF-11 | `gerar_perm` gera arquivos `.perm` com `origem` e `destino`. A chave vem de `BUILDTOOLS_CHAVE_PERM`. | Variável ausente ou vazia: a Tool falha com mensagem que cita a variável, sem gerar arquivos. `destino` é obrigatório (DEC-H13 exige caminho absoluto). |
| RF-12 | `gerar_eventos` gera o `eventos.json` com `pastasOrigem` (lista) e `arquivoDestino`. | O resultado é igual ao da CLI para a mesma entrada. |

### Tools de leitura

| ID | Requisito | Critério de aceite |
| --- | --- | --- |
| RF-13 | `validar_assinatura` informa se um `.exe` tem assinatura válida, com `arquivo`. | O arquivo não muda (mesmo tamanho e mesmo hash antes e depois). |
| RF-14 | `planejar_deploy` mostra o que o `deploy` faria, com `pasta`, `ambiente`, `mktUrl`, `bucket` e `awsRegion` (opcionais). | O resultado lista, por Manifesto expandido: nome, versão, develop, `.cmpkg` local encontrado (ou ausente), renomeação que o deploy faria, chave e URL no S3, URL do marketplace e se o objeto já existe no S3. Nenhum arquivo local muda. Sem credenciais AWS, o campo "já existe no S3" fica "não verificado" e a Tool não falha. |
| RF-15 | `ler_manifesto` lê os manifestos de uma `pasta`. | O resultado tem o Manifesto de origem (se existir: arquivo usado, nome, versão, regras e arquivos que casam com cada regra), o Manifesto expandido (se existir) e as Dependências (nome → padrão de versão) de cada um. Sem nenhum manifesto, a Tool falha com mensagem clara. |
| RF-16 | `validar_scripts` analisa uma `pasta` de scripts. | O resultado informa o modo (`zip-pronto`, `bruto` ou `invalido`), os zips encontrados, a presença do `config.json`, as subpastas com contagem de `.sql`/`.migration` e a lista de problemas. A Tool não cria arquivos. |

### Regras transversais

| ID | Requisito | Critério de aceite |
| --- | --- | --- |
| RF-17 | Liberação de produção: sem `mcp --permitir-producao`, `deploy` e `notificar_market` rejeitam `ambiente: producao`. `planejar_deploy` aceita `producao` sempre. | Sem a flag: erro que cita a flag, sem chamada ao S3 nem ao marketplace. Com a flag: a Tool executa. |
| RF-18 | Nenhuma Tool tem parâmetro de segredo. | Nenhum `inputSchema` tem `senha`, `chave`, `awsAccessKey` ou `awsSecretKey`. |
| RF-19 | Todo parâmetro de caminho exige caminho absoluto. | Caminho relativo: a Tool falha com mensagem que cita o parâmetro, sem efeito. |
| RF-20 | Cada Tool devolve resultado estruturado e texto. | `structuredContent` com o resultado e `outputSchema` publicado. O conteúdo de texto tem o resumo markdown (o mesmo do `--resumo markdown` quando o Comando já tem um). |
| RF-21 | Cada Tool de ação devolve as mensagens `[INFO]`, `[WARN]` e `[ERROR]` da execução. | O resultado tem a lista de mensagens com nível e texto, sem marcação de cor. Um `[WARN]` do deploy (ex.: `.cmpkg` não encontrado) aparece na lista. |
| RF-22 | Falhas voltam como erro de Tool, não como erro de protocolo. | Exceção do serviço: resultado com `isError: true`, a mensagem da exceção e as mensagens capturadas até a falha. O servidor continua a responder. |
| RF-23 | Tools de ação executam uma por vez; Tools de leitura executam em paralelo. | Teste: 2 chamadas de ação simultâneas não se sobrepõem; uma Tool de leitura não espera uma Tool de ação terminar. |
| RF-24 | A documentação descreve o servidor. | `docs/HELP_CLI.md` tem uma seção `mcp` com a flag, as variáveis de ambiente (`AWS_*`, `BUILDTOOLS_SENHA_PACOTE`, `BUILDTOOLS_CHAVE_PERM`, `STAGE`, `TEST`), a lista de Tools e exemplos para Claude Code (`.mcp.json`) e VS Code (`mcp.json`). |

## Requisitos não funcionais

| ID | Atributo | Limite ou critério |
| --- | --- | --- |
| RNF-01 | Compatibilidade de publicação | `dotnet publish` Release com `PublishTrimmed` e `PublishSingleFile` termina sem novos avisos de trimming do código do servidor, e o exe publicado responde `initialize` e `tools/list`. |
| RNF-02 | Segurança de segredos | Nenhum resultado, mensagem capturada ou log do stderr contém o valor de `AWS_SECRET_ACCESS_KEY`, `BUILDTOOLS_CHAVE_PERM` ou `BUILDTOOLS_SENHA_PACOTE`. Valores mascarados que a CLI já mostra continuam mascarados. |
| RNF-03 | Regressão da CLI | Todos os testes atuais passam; a saída da CLI não muda. |
| RNF-04 | Testabilidade | Cada Tool tem testes no padrão do `AGENTS.md` (xUnit, Shouldly, NSubstitute, `MockFileSystem`), em pasta espelhada. |

## Experiência do usuário

Não há interface visual. A pessoa configura o servidor no cliente MCP (US-01). O agente recebe mensagens de erro em português que citam o parâmetro, a variável de ambiente ou a flag que falta.

## Restrições e dependências

- .NET 10, `LangVersion=preview`, build Release com `PublishTrimmed` e `PublishSingleFile` (`BuildTools/BuildTools.csproj`).
- SDK MCP oficial para C# (`ModelContextProtocol`), registrado sem Host genérico (ADR 0001).
- Mesmo executável e mesmo instalador da CLI (ADR 0001).
- Modelo de segurança do ADR 0002.
- Aplicação desktop/CLI .NET: sem testes E2E; testes unitários, de integração e aceite manual.

## Fora do escopo

- GitHub Actions do repositório (DEC-H01).
- Transporte HTTP (DEC-H02).
- Notificações de progresso (DEC-H16).
- Validação de Dependências contra marketplace, S3 ou pastas (DEC-H17); `ler_manifesto` só as lê.
- Recursos e prompts MCP.
- Várias senhas de Pacote ou várias chaves de `.perm` numa sessão (DEC-H10, DEC-H11).
- Mudança do `--simulado` da CLI, que continua a renomear o `.cmpkg` local.

## Premissas e fontes

- Premissa: o `awsRegion` não é segredo e fica como parâmetro opcional de `deploy` e `planejar_deploy`, com fallback para `AWS_REGION` como na CLI (AUTO-02). Se errada, o parâmetro sai do schema sem impacto no resto.
- Premissa: `gerar_perm` exige `destino`, porque o padrão da CLI (diretório atual) é um caminho relativo ao processo (AUTO-02). Se errada, o padrão vira a pasta do arquivo de origem.
- Premissa: os parâmetros das Tools usam camelCase em português (`pastasOrigem`, `arquivoDestino`), padrão dos schemas JSON do SDK (AUTO-02).
- Fonte externa: especificação MCP de tool annotations e structured output — https://modelcontextprotocol.io/specification/2025-06-18/server/tools.
- Fonte externa: SDK C# — https://github.com/modelcontextprotocol/csharp-sdk (versão 2.3.0).

## Gate de aceite do PRD

- [x] Cada requisito possui ID e critério observável.
- [x] Métricas, limites e fora de escopo estão explícitos.
- [x] Regras internas vieram do usuário ou de fonte organizacional identificada.
- [x] Detalhes de implementação permanecem para a TechSpec.

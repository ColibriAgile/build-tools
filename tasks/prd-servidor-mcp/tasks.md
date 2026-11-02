# Plano de implementação — Servidor MCP do BuildTools

## Fontes estáveis

- PRD: `tasks/prd-servidor-mcp/prd.md`
- TechSpec: `tasks/prd-servidor-mcp/techspec.md`

> Fontes comuns antes da task e do estado mutável; ordem de leitura não garante cache hit.

## Grafo de dependências

| ID | Entrega | Depende de | Desbloqueia |
| --- | --- | --- | --- |
| T01 | `BuildTools.exe mcp` inicia servidor stdio com infraestrutura (console roteado, executor, validações, segredos, guarda) e Tool provisória; exe publicado com trimming responde | — | T02, T03, T04, T05 |
| T02 | Tools `empacotar`, `empacotar_scripts`, `gerar_perm`, `gerar_eventos` | T01 | T06 |
| T03 | Serviço de assinatura extraído; Tools `assinar` e `validar_assinatura` | T01 | T06 |
| T04 | Localizador e planejador de deploy; Tools `deploy`, `notificar_market`, `planejar_deploy` | T01 | T06 |
| T05 | Serviços de leitura; Tools `ler_manifesto` e `validar_scripts`; Tool provisória removida | T01 | T06 |
| T06 | Catálogo validado, teste de integração stdio, publicação trimmed e documentação | T02, T03, T04, T05 | — |

Colisões: T02..T05 editam `BuildTools/Startup.cs` (`ConfigureMcp`) e `BuildTools/Mcp/McpJsonContext.cs`; a execução é sequencial, então cada task acrescenta linhas sem conflito.

## Matriz de rastreabilidade

| ID de origem | Seção da fonte | Obrigação | Tarefas | Evidência ou teste |
| --- | --- | --- | --- | --- |
| RF-01 | `prd.md#servidor` | Comando `mcp` stdio com 11 Tools | T01, T06 | TC-07, TC-17 |
| RF-02 | `prd.md#servidor` | stdout só com protocolo | T01, T06 | TC-01, TC-17 |
| RF-03 | `prd.md#servidor` | Anotações | T02..T05, T06 | TC-15 |
| RF-04 | `prd.md#servidor` | Nomes com underscore | T02..T05, T06 | TC-15 |
| RF-05, RF-06 | `prd.md#tools-de-ação` | `empacotar` + `usarSenha` | T02 | TC-08 |
| RF-07 | `prd.md#tools-de-ação` | `empacotar_scripts` | T02 | TC-09 |
| RF-08 | `prd.md#tools-de-ação` | `deploy` | T04 | TC-11 |
| RF-09 | `prd.md#tools-de-ação` | `notificar_market` | T04 | TC-11 |
| RF-10 | `prd.md#tools-de-ação` | `assinar` | T03 | TC-10 |
| RF-11 | `prd.md#tools-de-ação` | `gerar_perm` | T02 | TC-09 |
| RF-12 | `prd.md#tools-de-ação` | `gerar_eventos` | T02 | TC-09 |
| RF-13 | `prd.md#tools-de-leitura` | `validar_assinatura` | T03 | TC-10 |
| RF-14 | `prd.md#tools-de-leitura` | `planejar_deploy` | T04 | TC-12 |
| RF-15 | `prd.md#tools-de-leitura` | `ler_manifesto` | T05 | TC-13 |
| RF-16 | `prd.md#tools-de-leitura` | `validar_scripts` | T05 | TC-14 |
| RF-17 | `prd.md#regras-transversais` | Liberação de produção | T01, T04, T06 | TC-05, TC-07, TC-11, TC-17 |
| RF-18 | `prd.md#regras-transversais` | Sem parâmetro de segredo | T02..T05, T06 | TC-15 |
| RF-19 | `prd.md#regras-transversais` | Caminhos absolutos | T01, T02..T05 | TC-04, TC-08 |
| RF-20 | `prd.md#regras-transversais` | Resultado estruturado + markdown | T01, T02..T05 | TC-03, TC-09 |
| RF-21 | `prd.md#regras-transversais` | Mensagens capturadas | T01, T04, T06 | TC-02, TC-11, TC-17 |
| RF-22 | `prd.md#regras-transversais` | Falha como erro de Tool | T01 | TC-03 |
| RF-23 | `prd.md#regras-transversais` | Ação serial, leitura paralela | T01, T04 | TC-03 |
| RF-24 | `prd.md#regras-transversais` | Documentação | T06 | TC-19 |
| RNF-01 | `prd.md#requisitos-não-funcionais` | Publicação trimmed | T01, T06 | TC-18 |
| RNF-02 | `prd.md#requisitos-não-funcionais` | Segredos fora do resultado | T01, T02 | TC-06, TC-08 |
| RNF-03 | `prd.md#requisitos-não-funcionais` | CLI inalterada | T01..T06 | TC-16 |
| RNF-04 | `prd.md#requisitos-não-funcionais` | Testes por Tool | T01..T06 | TC-01..TC-15 |
| DEC-11 | `techspec.md#decisões-técnicas` | Extração do localizador; `IS3Service` transient | T04 | `DeployServiceTestes`, TC-12 |
| DEC-12 | `techspec.md#decisões-técnicas` | Extração da assinatura | T03 | `AssinaturaArquivoCommandTestes`, TC-10 |
| DEC-14 | `techspec.md#decisões-técnicas` | Regex de pastas `internal` | T05 | TC-14 |

## Tarefas

- [T01 — Infraestrutura do servidor MCP](done/task_01.md): `mcp` inicia o servidor stdio com console roteado, executor e validações, e o exe publicado responde.
- [T02 — Tools de geração](done/task_02.md): `empacotar`, `empacotar_scripts`, `gerar_perm` e `gerar_eventos` disponíveis ao agente.
- [T03 — Tools de assinatura](done/task_03.md): `assinar` e `validar_assinatura` sobre um serviço de assinatura compartilhado com a CLI.
- [T04 — Tools de publicação](done/task_04.md): `deploy`, `notificar_market` e `planejar_deploy` com Liberação de produção.
- [T05 — Tools de leitura de manifesto e scripts](done/task_05.md): `ler_manifesto` e `validar_scripts`.
- [T06 — Integração, publicação e documentação](done/task_06.md): teste stdio de processo, publicação trimmed verificada e `HELP_CLI.md`.

## Gate de cobertura

- Cobertura: pass — RF-01..RF-24 e RNF-01..RNF-04 têm task.
- Rastreabilidade: pass — matriz acima; TC-01..TC-19 atribuídos.
- Dependências: pass — DAG acíclico, T01 fundação, T06 fechamento.
- Atomicidade: pass — cada task entrega Tools testadas; T01 é fundação que desbloqueia 4 entregas.
- Executabilidade: pass — comandos do `AGENTS.md`; publicação para o scratchpad.
- Perfil de validação: pass — E2E omitido por política desktop .NET; unitários, integração de processo, publicação.
- Idempotência: pass — tasks reexecutáveis; testes usam pastas temporárias e `MockFileSystem`.

## Premissas e pendências

- Premissa: AUTO-02 (parâmetros), AUTO-04 (`notificar_market` singular).
- Pendente: nenhum.
- Ambiente necessário: Nenhum (sem AWS, marketplace ou cliente MCP real; substitutos e processo local).

## Estado

- [x] T01 — concluída
- [x] T02 — concluída
- [x] T03 — concluída
- [x] T04 — concluída
- [x] T05 — concluída
- [x] T06 — concluída

## Problemas e soluções

- `dotnet test` (MTP nativo) descobre 0 testes neste repositório (preexistente). Validação feita pelo runner nativo do xUnit v3: `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll` (ver `workflow.md#eventos`).
- Restaurar só o `BuildTools.csproj` após adicionar pacotes deixou os assets do projeto de testes desatualizados (CS0246); `dotnet restore BuildTools.sln` resolve.
- `NSubstitute` devolve `""` para `string`: o planejador passou a tratar variável vazia como ausente (correto também no ambiente real).

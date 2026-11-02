# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-servidor-mcp/prd.md`
2. `tasks/prd-servidor-mcp/techspec.md`
3. Este arquivo

Use as versões atuais de PRD e TechSpec já carregadas; recupere somente fontes ausentes ou alteradas. Esta ordem não garante cache hit do host.

---

# T04 — Tools de publicação

## Resultado

Um agente vê o Planejamento de deploy (`planejar_deploy`) sem alterar nada, publica (`deploy`) e notifica (`notificar_market`) em `desenvolvimento`/`stage`; `producao` exige a Liberação de produção. A CLI `deploy` mantém comportamento, inclusive a renomeação do `--simulado`.

## Dependências e limites

- Depende de: T01
- Desbloqueia: T06
- Dentro do escopo: CMP-09, `IS3Service` transient, 3 Tools, DTOs, testes.
- Fora do escopo: mudar o `--simulado` da CLI; consultar o marketplace.

## Rastreabilidade

| Origem | Seção | Obrigação coberta |
| --- | --- | --- |
| RF-08, RF-09, RF-14, RF-17, RF-21, RF-23 | `prd.md` | Publicação, planejamento, guarda, mensagens, concorrência |
| DEC-09, DEC-11, DEC-15, DEC-16 | `techspec.md#decisões-técnicas` | Desenho |
| TC-11, TC-12 | `techspec.md#abordagem-de-testes` | Testes |
| AUTO-04 | `decisoes-autonomas.md` | `notificar_market` singular |

## Contexto a recuperar sob demanda

- Skills aplicáveis: `dotnet-efficient-validation`, `csharp-tests`.
- Código existente: `BuildTools/Services/DeployService.cs` (205-258 localização, 400-414 prefixo), `BuildTools/Commands/DeployCommand.cs:13`, `BuildTools/Commands/NotificarMarketCommand.cs`, `BuildTools/Services/{S3Service,MarketplaceService,ManifestoService}.cs`, `BuildTools.Testes/Services/DeployServiceTestes.cs`, `BuildTools/Resumos/ResumoDeployMarkdown.cs`, `BuildTools/Validation/AmbienteValidator.cs`.

## Trabalho

- [x] T04.1 Extrair `LocalizadorPacotesDeploy.LocalizarAsync` (sem efeito); `DeployService` usa o localizador e mantém renomeação e mensagens; `ObterPrefixoS3` e bucket padrão `internal`. `DeployServiceTestes` verdes.
- [x] T04.2 `IPlanejadorDeployService`/`PlanejadorDeployService` (credenciais por `IVariaveisAmbiente`, existência S3 `Existe/NaoExiste/NaoVerificado/Erro`) + testes; `IS3Service` transient em `Startup`.
- [x] T04.3 `DeployTool` (guarda, `ambiente` validado, `simulado: false`, credenciais `null`, predicado de sucesso) + DTO + testes, incluindo `[WARN]` capturado.
- [x] T04.4 `NotificarMarketTool` (guarda, `LerManifestoDeployAsync` + `ObterUrlMarketplace` + `NotificarPacoteAsync`) + DTO + testes.
- [x] T04.5 `PlanejarDeployTool` (sem guarda, leitura) + DTO + testes com `.cmpkg` de nome diferente (arquivo intacto).
- [x] T04.6 Registros em `Startup` e `McpJsonContext`.

## Critérios de aceite

- `producao` sem flag: erro que cita `--permitir-producao`, nenhum serviço chamado.
- `planejar_deploy` não renomeia nem cria arquivos; sem credenciais devolve `NaoVerificado`.
- `DeployServiceTestes` e `DeployCommandTestes` passam.

## Verificação

- Unitário: TC-11, TC-12.
- Integração: `deploy` em `producao` sem flag no TC-17 (T06). Sem AWS real: S3 e marketplace por substitutos (não comprovam a semântica do serviço real; lacuna aceita, porque a CLI usa os mesmos serviços).
- E2E: omitido por política desktop .NET.
- Manual: nenhum.
- Comandos: `dotnet restore BuildTools.sln`; `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet test BuildTools.Testes/BuildTools.Testes.csproj --configuration Release --no-build --no-restore` (via skill `dotnet-efficient-validation`)
- Dependência de ambiente: nenhuma.
- Evidência esperada: testes novos e existentes aprovados.

## Arquivos afetados

- Modificar: `BuildTools/Services/DeployService.cs`, `BuildTools/Commands/DeployCommand.cs`, `BuildTools/Startup.cs`, `BuildTools/Mcp/McpJsonContext.cs`
- Criar: `BuildTools/Services/{LocalizadorPacotesDeploy,IPlanejadorDeployService,PlanejadorDeployService}.cs`, `BuildTools/Mcp/Tools/{DeployTool,NotificarMarketTool,PlanejarDeployTool}.cs`, `BuildTools/Mcp/Resultados/{DeployResultadoMcp,NotificarMarketResultadoMcp,PlanoDeployMcp}.cs`, testes correspondentes

## Observabilidade e recuperação

- Sinal operacional: mensagens do `DeployService` capturadas no resultado.
- Recuperação: reverter a extração; `IS3Service` volta a singleton.

## Handoff

> Atualizado por `sdd-executar-task` durante a implementação.

- Resultado produzido: `LocalizadorPacotesDeploy` (estático, sem efeito: `ListarManifestos` + `LocalizarPacoteAsync` por manifesto). `DeployService` usa o localizador manifesto a manifesto e mantém renomeação e mensagens (cada localização ocorre depois da renomeação anterior, como antes). `PlanejadorDeployService` (região: parâmetro → `AWS_REGION` → `us-east-2`; credenciais por `IVariaveisAmbiente`, vazio conta como ausente; `ExistenciaS3` `Existe/NaoExiste/NaoVerificado/Erro`; manifesto ilegível vira item com `detalhe`). `IS3Service` transient. Tools `deploy` (guarda, `simulado: false`, credenciais `null`, bucket padrão, `IsError` sem envio ou com falha), `notificar_market` (guarda, manifesto único — AUTO-04) e `planejar_deploy` (sem guarda). `S3Service.CriarMetadata` passou a método de instância e escreve o `[WARN]` de metadado grande no `_console` (antes `Console.WriteLine`), para a mensagem entrar no resultado da Tool.
- Divergência da TechSpec: o Planejamento de deploy é publicado pelo próprio modelo `BuildTools/Models/PlanoDeploy.cs` (`PlanoDeploy`, `PacotePlanejado`, `ExistenciaS3`), sem DTO `PlanoDeployMcp` separado: o modelo nasce para ser publicado e tem os mesmos campos do contrato.
- Arquivos alterados: `BuildTools/Services/{DeployService,S3Service}.cs`, `BuildTools/Commands/DeployCommand.cs` (`BUCKET_PADRAO` internal), `BuildTools/Startup.cs`, `BuildTools/Mcp/McpJsonContext.cs`; criados `BuildTools/Services/{LocalizadorPacotesDeploy,IPlanejadorDeployService,PlanejadorDeployService}.cs`, `BuildTools/Models/PlanoDeploy.cs`, `BuildTools/Mcp/Tools/{DeployTool,NotificarMarketTool,PlanejarDeployTool}.cs`, `BuildTools/Mcp/Resultados/{DeployResultadoMcp,NotificarMarketResultadoMcp}.cs`, `BuildTools.Testes/Services/PlanejadorDeployServiceTestes.cs`, `BuildTools.Testes/Mcp/Tools/{DeployToolTestes,NotificarMarketToolTestes,PlanejarDeployToolTestes}.cs`.
- Verificações: build Release 0 erros, 0 avisos; runner nativo xUnit → 407 testes, 0 falhas; `DeployServiceTestes`, `DeployCommandTestes` e `S3ServiceTestes` sem alteração. S3 e marketplace por substitutos (lacuna aceita no contrato: a semântica real é a mesma da CLI).
- Perfil de qualidade: bloqueantes sem hits. QA-07 `DeployService.cs:60,90` no baseline. Ressalvas QA-08 (5): `LocalizadorPacotesDeploy.cs:47,51` (`PacoteLocalizado`, 6 campos), `PlanejadorDeployService.cs:51,63,80` (`PacotePlanejado` 11 campos, `PlanoDeploy` 6 campos) — construtores de `record` de contrato publicado.
- Estado validado: worktree após T04, Release, net10.0 win-x64.
- Pendências: nenhuma.

### Candidatas a ADR

Nenhuma — implementação direta da TechSpec (DEC-09, DEC-11).

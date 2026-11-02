# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-servidor-mcp/prd.md`
2. `tasks/prd-servidor-mcp/techspec.md`
3. Este arquivo

Use as versões atuais de PRD e TechSpec já carregadas; recupere somente fontes ausentes ou alteradas. Esta ordem não garante cache hit do host.

---

# T05 — Tools de leitura de manifesto e scripts

## Resultado

Um agente lê o Manifesto de origem, o Manifesto expandido e as Dependências (`ler_manifesto`) e analisa uma pasta de scripts (`validar_scripts`), sem efeito em disco. A Tool provisória `eco_diagnostico` da T01 sai do catálogo.

## Dependências e limites

- Depende de: T01
- Desbloqueia: T06
- Dentro do escopo: CMP-10, 2 Tools, DTOs, testes; remoção de `eco_diagnostico` (o smoke passa a usar `ler_manifesto`, que tem `string[]` e `record` no resultado).
- Fora do escopo: validar Dependências contra fontes externas (DEC-H17).

## Rastreabilidade

| Origem | Seção | Obrigação coberta |
| --- | --- | --- |
| RF-15, RF-16 | `prd.md#tools-de-leitura` | `ler_manifesto`, `validar_scripts` |
| DEC-13, DEC-14, DEC-15, DEC-16 | `techspec.md#decisões-técnicas` | Desenho |
| TC-13, TC-14 | `techspec.md#abordagem-de-testes` | Testes |

## Contexto a recuperar sob demanda

- Skills aplicáveis: `dotnet-efficient-validation`, `csharp-tests`.
- Código existente: `BuildTools/Services/ManifestoService.cs` (`LerManifesto`, `LerManifestoDeployAsync`), `BuildTools/Services/ManifestoGeradorService.cs` (casamento nome/pattern), `BuildTools/Services/EmpacotadorService.cs` (`DeveGerarZipsScripts`), `BuildTools/Services/EmpacotadorScriptsService.cs` (`config.json`, `RegexPastasValidas`), `BuildTools/Models/Manifesto.cs`.

## Trabalho

- [x] T05.1 `ILeitorManifestoService`/`LeitorManifestoService` + testes TC-13 (`MockFileSystem`).
- [x] T05.2 `IAnalisadorScriptsService`/`AnalisadorScriptsService`; `RegexPastasValidas` `internal` + testes TC-14.
- [x] T05.3 `LerManifestoTool` e `ValidarScriptsTool` + DTOs + testes.
- [x] T05.4 Remover `EcoDiagnosticoTool` e seus registros; registrar as novas Tools.

## Critérios de aceite

- Uma regra sem arquivo aparece com lista vazia, sem erro; uma pasta sem manifesto falha com mensagem clara.
- `dependencias` do exemplo real (`"POS": "11.2.*"`) aparece como mapa nome → padrão.
- `validar_scripts` distingue `ZipPronto`, `Bruto` e `Invalido` e não cria arquivos.

## Verificação

- Unitário: TC-13, TC-14.
- Integração: `ler_manifesto` no TC-17 (T06).
- E2E: omitido por política desktop .NET.
- Manual: nenhum.
- Comandos: `dotnet restore BuildTools.sln`; `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet test BuildTools.Testes/BuildTools.Testes.csproj --configuration Release --no-build --no-restore` (via skill `dotnet-efficient-validation`)
- Dependência de ambiente: nenhuma.
- Evidência esperada: testes novos aprovados; suíte verde.

## Arquivos afetados

- Modificar: `BuildTools/Services/EmpacotadorScriptsService.cs` (visibilidade), `BuildTools/Startup.cs`, `BuildTools/Mcp/McpJsonContext.cs`
- Criar: `BuildTools/Services/{ILeitorManifestoService,LeitorManifestoService,IAnalisadorScriptsService,AnalisadorScriptsService}.cs`, `BuildTools/Mcp/Tools/{LerManifestoTool,ValidarScriptsTool}.cs`, `BuildTools/Mcp/Resultados/{LeituraManifestoMcp,AnaliseScriptsMcp}.cs`, testes correspondentes
- Remover: `BuildTools/Mcp/Tools/EcoDiagnosticoTool.cs` e o teste dela

## Observabilidade e recuperação

- Sinal operacional: `[WARN]` para Dependência com valor não string.
- Recuperação: remover registros.

## Handoff

> Atualizado por `sdd-executar-task` durante a implementação.

- Resultado produzido: `LeitorManifestoService` (Manifesto de origem por existência `manifesto.server` → `manifesto.local`, conteúdo por `IManifestoService.LerManifesto`; regras por nome exato ou `_pattern_nome` sem lançar quando não casam; Manifesto expandido por `LerManifestoDeployAsync`; Dependências de `Extras`/`DadosCompletos`, valor não texto ignorado com `[WARN]`). `AnalisadorScriptsService` (mesmas regras do empacotamento: zips prontos → `ZipPronto`; `config.json` na raiz → zip único; sem ele, subpastas `^\d{2}` com `config.json` válido; problemas em texto; sem escrita). `RegexPastasValidas` passou a `internal`. Tools `ler_manifesto` e `validar_scripts`. `EcoDiagnosticoTool` removida; `ExecutorToolTestes` usa `NotificarMarketResultadoMcp` como tipo de teste.
- Divergência da TechSpec: como no `PlanoDeploy`, os resultados são publicados pelos próprios modelos `BuildTools/Models/{LeituraManifesto,AnaliseScripts}.cs`, sem DTOs `LeituraManifestoMcp`/`AnaliseScriptsMcp` separados. Regra de scripts mais precisa que a DEC-14: o `EmpacotadorScriptsService` só usa subpastas quando não há `config.json` na raiz.
- Arquivos alterados: `BuildTools/Services/EmpacotadorScriptsService.cs` (visibilidade), `BuildTools/Startup.cs`, `BuildTools/Mcp/McpJsonContext.cs`, `BuildTools.Testes/Mcp/ExecutorToolTestes.cs`; criados `BuildTools/Services/{ILeitorManifestoService,LeitorManifestoService,IAnalisadorScriptsService,AnalisadorScriptsService}.cs`, `BuildTools/Models/{LeituraManifesto,AnaliseScripts}.cs`, `BuildTools/Mcp/Tools/{LerManifestoTool,ValidarScriptsTool}.cs`, `BuildTools.Testes/Services/{LeitorManifestoServiceTestes,AnalisadorScriptsServiceTestes}.cs`, `BuildTools.Testes/Mcp/Tools/{LerManifestoToolTestes,ValidarScriptsToolTestes}.cs`; removido `BuildTools/Mcp/Tools/EcoDiagnosticoTool.cs`.
- Verificações: build Release 0 erros, 0 avisos; runner nativo xUnit → 420 testes, 0 falhas. Smoke stdio (`dotnet BuildTools.dll mcp`): `tools/list` com as 11 Tools; `tools/call ler_manifesto` com caminho inválido → `isError: true`; stdout só JSON-RPC.
- Perfil de qualidade: bloqueantes sem hits. Ressalvas QA-08: construtores de `record` de contrato publicado nos novos serviços (10 chamadas `new <Record>(...)` com 4+ argumentos em `LeitorManifestoService.cs` e `AnalisadorScriptsService.cs`), mesma natureza das ressalvas da T04.
- Estado validado: worktree após T05, Release, net10.0 win-x64.
- Pendências: nenhuma.

### Candidatas a ADR

Nenhuma — implementação direta da TechSpec (DEC-13, DEC-14).

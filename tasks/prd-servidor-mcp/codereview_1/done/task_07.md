# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-servidor-mcp/codereview_1/codereview.md`
2. Este arquivo

Use a versão do relatório já carregada; recupere contratos e código pertinentes depois. Esta ordem não garante cache hit do host.

---

# T07 — Planejamento de deploy sem corrida no cliente S3

## Resultado

Duas chamadas simultâneas de `planejar_deploy` não compartilham nem descartam o cliente S3 uma da outra. Cada chamada consulta o S3 com a própria região.

## Dependências e limites

- Depende de: —
- Desbloqueia: —
- Dentro do escopo: `PlanejadorDeployService` serializa a configuração das credenciais e as consultas ao S3 de uma chamada (exclusão mútua só entre chamadas do planejador); teste com 2 chamadas simultâneas.
- Fora do escopo: `DeployService`, `S3Service`, semáforo de ação do `ExecutorTool` (Tools de leitura continuam sem esperar Tools de ação).

## Rastreabilidade

| Origem | Seção | Achado coberto |
| --- | --- | --- |
| codereview_1/CR-01 | `codereview.md#achados` | `ConfigurarCredenciais` por chamada descarta o cliente S3 em uso por outra chamada paralela |

## Requisitos

- Entre `ConfigurarCredenciais` e a última `ArquivoExisteAsync` de uma chamada, nenhuma outra chamada do planejador reconfigura o cliente.
- Sem credenciais, o planejador não usa o S3 e não espera o bloqueio.
- RF-23: o planejador continua sem depender do semáforo das Tools de ação.

## Contexto a recuperar sob demanda

- TechSpec: DEC-11, RF-23.
- Código: `BuildTools/Services/PlanejadorDeployService.cs`, `BuildTools/Services/S3Service.cs` (`ConfigurarCredenciais`), `BuildTools.Testes/Services/PlanejadorDeployServiceTestes.cs`.

## Trabalho

- [x] T07.1 `SemaphoreSlim(1,1)` no `PlanejadorDeployService` envolvendo configuração + consultas S3 quando há credenciais.
- [x] T07.2 Teste: 2 `PlanejarAsync` simultâneos com regiões diferentes; o substituto do S3 registra sobreposição entre `ConfigurarCredenciais` e `ArquivoExisteAsync` de outra chamada; nenhuma sobreposição.

## Critérios de aceite

- O teste de chamadas simultâneas passa e falharia sem a exclusão mútua.
- Testes existentes do planejador e da suíte passam.

## Verificação

- Unitário: teste de concorrência em `PlanejadorDeployServiceTestes`.
- Integração: não se aplica.
- E2E: omitido por política desktop .NET.
- Manual: nenhum.
- Dependência de ambiente: nenhuma.
- Comandos: `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll` (runner nativo xUnit)
- Evidência esperada: suíte verde; teste novo aprovado.

## Arquivos afetados

- Modificar: `BuildTools/Services/PlanejadorDeployService.cs`, `BuildTools.Testes/Services/PlanejadorDeployServiceTestes.cs`

## Observabilidade e recuperação

- Sinal operacional: não se aplica.
- Recuperação: remover o semáforo.

## Handoff

> Atualizado por `sdd-executar-correcoes` durante a implementação.

- Resultado produzido: `PlanejadorDeployService` reserva o cliente S3 por chamada (`SemaphoreSlim` próprio do planejador + `ReservaS3` descartável): a configuração das credenciais e todas as consultas de uma chamada ocorrem sem reconfiguração por outra chamada. Sem credenciais, não há reserva. O semáforo de ação do `ExecutorTool` não é usado (RF-23 preservado).
- Arquivos alterados: `BuildTools/Services/PlanejadorDeployService.cs`, `BuildTools.Testes/Services/PlanejadorDeployServiceTestes.cs` (teste `PlanejarAsync_ComDuasChamadasSimultaneas_DeveConsultarOS3SemTrocarOClienteNoMeio`).
- Verificações: build Release 0 erros, 0 avisos; teste novo 3/3 aprovado com a reserva e 3/3 reprovado com a reserva desligada (mutação temporária, revertida); suíte completa pelo runner nativo xUnit → 424 testes, 0 falhas. Perfil bloqueante sem hits no arquivo.
- Estado validado: worktree após T07, Release, net10.0 win-x64.
- Pendências: nenhuma.

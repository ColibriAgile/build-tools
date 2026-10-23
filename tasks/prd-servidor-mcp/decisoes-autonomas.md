# Decisões autônomas — servidor-mcp

## AUTO-01 — HIL 0 / sdd-triar — 2026-10-23 10:00

- Pergunta: Qual nível de processo para o servidor MCP?
- Opções: sdd-completo (recomendada) — PRD, TechSpec, tasks, revisão; sdd-enxuto — PRD curto, 1–2 tasks; pontual — fora do SDD.
- Escolha: sdd-completo
- Motivo: S1 contrato público novo (Tools e comando `mcp`), S6 com mais de 3 obrigações, S8 deploy S3/marketplace (`BuildTools/Services/DeployService.cs:353`). Linha em `tasks/triagem-log.jsonl`.
- Reversão: nenhuma necessária; o nível só acrescenta artefatos.

## AUTO-02 — sdd-criar-prd / lacunas — 2026-10-23 10:10

- Pergunta: Como tratar `awsRegion`, o `destino` padrão de `gerar_perm` e o estilo dos parâmetros?
- Opções: (A, recomendada) `awsRegion` opcional com fallback `AWS_REGION`; `destino` obrigatório; camelCase em português. (B) remover `awsRegion`; `destino` com padrão do diretório atual.
- Escolha: A
- Motivo: região não é segredo (DEC-H06 trata só segredos); diretório atual é relativo ao processo e contraria DEC-H13; camelCase é o padrão do schema do SDK.
- Reversão: mudar o schema da Tool; custo baixo, sem dados persistidos.

## AUTO-03 — HIL 1 — 2026-10-23 10:15

- Pergunta: Aprovar o PRD `prd.md`?
- Opções: aprovar (recomendada); corrigir requisitos.
- Escolha: aprovar
- Motivo: cobertura conferida contra DEC-H01..DEC-H19; cada RF tem aceite observável; nenhuma pendência bloqueante; premissas registradas em AUTO-02.
- Reversão: editar o PRD invalida a TechSpec e o plano derivados.

## AUTO-04 — sdd-criar-techspec / premissa — 2026-10-23 10:40

- Pergunta: `notificar_market` notifica um ou vários Pacotes? O RF-09 diz "cada Pacote".
- Opções: (A, recomendada) um único `manifesto.dat`, como a CLI; (B) todos os `*.dat` da pasta.
- Escolha: A
- Motivo: paridade com `NotificarMarketCommand` → `LerManifestoDeployAsync` (um `manifesto.dat`); DEC-H04 pede 1 Tool por Comando.
- Reversão: trocar o leitor da Tool; custo baixo.

## AUTO-05 — Refatoração preparatória — 2026-10-23 10:42

- Pergunta: Executar refatoração preparatória antes da feature?
- Opções: (A, recomendada) não; absorver extrações DEC-11, DEC-12, DEC-14 nas tasks; (B) refatoração prévia de `DeployService`.
- Escolha: A
- Motivo: nenhum arquivo alvo cruza limiar estrutural (baseline na TechSpec).
- Reversão: não se aplica.

## AUTO-06 — HIL 2 — 2026-10-23 10:45

- Pergunta: Aprovar TechSpec, DAG T01..T06 e tasks, e autorizar implementação e correções dentro do contrato?
- Opções: aprovar (recomendada); corrigir.
- Escolha: aprovar
- Motivo: cobertura RF/RNF → tasks completa (gate em `tasks.md`); revisão consultiva aplicada antes da aprovação (TC-17 com stdout bruto, smoke de trimming na T01, logging no stderr, composição dos resolvedores JSON, texto da DEC-11).
- Reversão: alterar a TechSpec invalida as tasks afetadas.

## AUTO-07 — HIL de ressalvas (codereview_1) — 2026-10-23 11:30

- Pergunta: Corrigir as ressalvas de `codereview_1/codereview.md` ou finalizar?
- Opções: (A, recomendada) corrigir CR-01 e CR-02, que cabem no contrato; registrar M-01 e M-02 como pendências aceitas; (B) finalizar com tudo pendente.
- Escolha: A
- Motivo: CR-01 viola o objetivo de RF-23/DEC-11 (cliente S3 compartilhado entre chamadas paralelas do planejador). CR-02: o critério de aceite do RF-16 cita os valores `zip-pronto`, `bruto`, `invalido`; o código segue a TechSpec, que divergiu do PRD — corrigir o código para o PRD preserva o contrato de produto. M-01 amplia a Liberação de produção além do `ambiente` decidido em DEC-H12 (área de segurança, decisão humana) → pendência aceita, levada ao resumo final. M-02/QA-08 (16 ressalvas, sugestão `sdd-planejar-refatoracao`) → decisão do usuário depois do aceite.
- Reversão: as correções são locais (planejador e enum); custo baixo.

## AUTO-08 — HIL 3 / aceite automático — 2026-10-23 12:00

- Pergunta: Aceitar a entrega atual?
- Opções: aceite automático (recomendada); escalar.
- Escolha: aceite automático
- Motivo: última revisão `codereview_2/codereview.md` = `APROVADO COM RESSALVAS`, sem achado novo; ressalvas M-01 e M-02 destinadas como pendências aceitas (AUTO-07); RF-01..RF-24 e RNF-01..RNF-04 com evidência; aceite manual com cliente MCP real é opcional (TechSpec), não essencial.
- Reversão: reabrir a feature com nova decisão humana sobre M-01/M-02.

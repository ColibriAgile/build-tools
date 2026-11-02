# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-servidor-mcp/prd.md`
2. `tasks/prd-servidor-mcp/techspec.md`
3. Este arquivo

Use as versões atuais de PRD e TechSpec já carregadas; recupere somente fontes ausentes ou alteradas. Esta ordem não garante cache hit do host.

---

# T06 — Integração, publicação e documentação

## Resultado

O catálogo das 11 Tools está verificado por teste. Um teste de processo prova o servidor real pelo stdio (stdout limpo, mensagens capturadas, guarda de produção). O exe publicado com trimming passa no mesmo teste. `docs/HELP_CLI.md` documenta o comando `mcp`.

## Dependências e limites

- Depende de: T02, T03, T04, T05
- Desbloqueia: —
- Dentro do escopo: TC-15, TC-17, TC-18, TC-19; `README.md` com 1 linha de funcionalidade.
- Fora do escopo: instalador (o exe é o mesmo).

## Rastreabilidade

| Origem | Seção | Obrigação coberta |
| --- | --- | --- |
| RF-01..RF-04, RF-18, RF-24 | `prd.md` | Catálogo, stdout, documentação |
| RNF-01, RNF-03 | `prd.md` | Publicação, regressão |
| DEC-17 | `techspec.md#decisões-técnicas` | Teste de integração |
| TC-15..TC-19 | `techspec.md#abordagem-de-testes` | Testes |

## Contexto a recuperar sob demanda

- Skills aplicáveis: `dotnet-efficient-validation`, `csharp-tests`.
- Código existente: `BuildTools/Mcp/Tools/*.cs`, `docs/HELP_CLI.md`, `README.md`, handoff da T01 (smoke e avisos IL).

## Trabalho

- [x] T06.1 `CatalogoToolsTestes` (reflexão nos atributos: 11 nomes, anotações da DEC-15, nenhum parâmetro com nome de segredo).
- [x] T06.2 `ServidorMcpIntegracaoTestes` conforme TC-17 (`dotnet BuildTools.dll mcp`, JSON-RPC à mão, stdout bruto, `empacotar` real numa pasta temporária, `deploy` em `producao` sem flag); `BUILDTOOLS_EXE_TESTE` troca o alvo para o exe publicado.
- [x] T06.3 Publicar Release no scratchpad; rodar o teste de integração contra o exe publicado; separar avisos IL de `BuildTools/Mcp/**` dos avisos de pacotes.
- [x] T06.4 `docs/HELP_CLI.md`: seção `mcp` (flag, variáveis, 11 Tools com parâmetros, exemplos `.mcp.json` do Claude Code e `mcp.json` do VS Code); linha na tabela de comandos; `README.md` na lista de funcionalidades.

## Critérios de aceite

- TC-15 e TC-17 verdes no build e com o exe publicado.
- Nenhum aviso IL2xxx/IL3xxx em `BuildTools/Mcp/**`.
- `HELP_CLI.md` contém tudo do RF-24.
- A suíte completa passa.

## Verificação

- Unitário: TC-15.
- Integração: TC-17 (processo local, sem rede).
- E2E: omitido por política desktop .NET.
- Manual: roteiro opcional da TechSpec (não essencial).
- Comandos: `dotnet restore BuildTools.sln`; `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet test BuildTools.Testes/BuildTools.Testes.csproj --configuration Release --no-build --no-restore` (via skill `dotnet-efficient-validation`); `dotnet publish BuildTools/BuildTools.csproj --configuration Release -o <scratchpad>/publish`; teste com `BUILDTOOLS_EXE_TESTE=<scratchpad>/publish/BuildTools.exe`
- Dependência de ambiente: nenhuma.
- Evidência esperada: contagem de testes; saída do publish filtrada por IL; diff do `HELP_CLI.md`.

## Arquivos afetados

- Modificar: `docs/HELP_CLI.md`, `README.md`
- Criar: `BuildTools.Testes/Mcp/Tools/CatalogoToolsTestes.cs`, `BuildTools.Testes/Mcp/ServidorMcpIntegracaoTestes.cs`

## Observabilidade e recuperação

- Sinal operacional: uma falha do teste de integração aponta a linha do stdout que não é JSON-RPC.
- Recuperação: não se aplica.

## Handoff

> Atualizado por `sdd-executar-task` durante a implementação.

- Resultado produzido: `CatalogoToolsTestes` (11 nomes exatos, anotações da DEC-15, `UseStructuredContent` + `OutputSchemaType` em todas, nenhum parâmetro de schema com nome de segredo: `senha`, `chave`, `awsAccessKey`, `awsSecretKey`, `secret`, `password`). `ServidorMcpIntegracaoTestes` (TC-17): processo `dotnet BuildTools.dll mcp` (ou `BUILDTOOLS_EXE_TESTE`), JSON-RPC escrito à mão; `initialize` (serverInfo `BuildTools`), `tools/list` (11), `ler_manifesto` (Dependência `POS 11.2.*` no `structuredContent`), `empacotar` real numa pasta temporária (Pacote criado; `[WARN]` de `extra.txt` nas mensagens), `deploy` em `producao` sem flag (`isError` citando `--permitir-producao`); toda linha não vazia do stdout bruto é JSON-RPC 2.0. `docs/HELP_CLI.md`: linha na tabela de comandos e seção `8) mcp` (flag, regras, variáveis `AWS_*`/`BUILDTOOLS_*`/`STAGE`/`TEST`, 11 Tools, exemplos `.mcp.json` e `.vscode/mcp.json`). `README.md`: item na lista de funcionalidades.
- Arquivos alterados: `docs/HELP_CLI.md`, `README.md`; criados `BuildTools.Testes/Mcp/Tools/CatalogoToolsTestes.cs`, `BuildTools.Testes/Mcp/ServidorMcpIntegracaoTestes.cs`.
- Verificações: build Release da solução 0 erros, 0 avisos; runner nativo xUnit → 423 testes, 0 falhas (TC-15 e TC-17 incluídos). TC-18: `dotnet publish BuildTools/BuildTools.csproj -c Release` (trimmed + single file) → exit 0, 0 avisos (nenhum IL2xxx/IL3xxx); `BUILDTOOLS_EXE_TESTE=<scratchpad>/publish/BuildTools.exe` + `ServidorMcpIntegracaoTestes` → 1/1 aprovado contra o exe publicado.
- Perfil de qualidade: arquivos da task são testes e documentação; nenhum hit bloqueante em produção.
- Estado validado: worktree após T06, Release, net10.0 win-x64, SDK 10.0.401.
- Pendências: aceite manual opcional (não essencial) com um cliente MCP real, conforme a TechSpec.

### Candidatas a ADR

Nenhuma — os ADRs 0001 e 0002 já registram as decisões duradouras.

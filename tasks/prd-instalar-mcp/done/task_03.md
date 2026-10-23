# Contexto estável de execução

Carregue nesta ordem exata:

1. `tasks/prd-instalar-mcp/prd.md`
2. `tasks/prd-instalar-mcp/techspec.md`
3. Este arquivo

Use as versões atuais de PRD e TechSpec já carregadas; recupere somente fontes ausentes ou alteradas. Esta ordem não garante cache hit do host.

---

# T03 — Instalador registra e remove o servidor MCP

## Resultado

`_build/build-tools.iss` executa `mcp-instalar` depois da instalação (usuário original, sem janela) e `mcp-remover` na desinstalação.

## Dependências e limites

- Depende de: T02
- Desbloqueia: —
- Dentro do escopo: CMP-07.
- Fora do escopo: Mudança no `_lib-inno`.

## Rastreabilidade

| Origem | Seção | Obrigação coberta |
| --- | --- | --- |
| RF-10 | `prd.md#requisitos-funcionais` | Instalador |
| DEC-07 | `techspec.md#decisões-técnicas` | `[Run]`/`[UninstallRun]` |
| TC-08 | `techspec.md#abordagem-de-testes` | Revisão + compilação |

## Contexto a recuperar sob demanda

- Skills aplicáveis: `dotnet-efficient-validation`, `csharp-tests`.
- Código: `_build/build-tools.iss`.

## Trabalho

- [x] T03.1 Seções `[Run]` e `[UninstallRun]` conforme DEC-07.
- [x] T03.2 Compilar com ISCC se disponível; senão registrar a limitação.

## Critérios de aceite

- Entradas com os parâmetros e flags da DEC-07.
- Nenhuma outra mudança no `.iss`.

## Verificação

- Unitário: não se aplica.
- Integração: compilação ISCC quando disponível.
- Manual: aceite opcional (instalar e conferir `claude mcp get buildtools`).
- E2E: omitido por política desktop .NET.
- Comandos: `dotnet build BuildTools.sln --configuration Release --no-restore`; `dotnet BuildTools.Testes/bin/Release/net10.0/BuildTools.Testes.dll` (runner nativo xUnit)
- Dependência de ambiente: nenhuma.
- Evidência esperada: testes aprovados; build sem avisos.

## Arquivos afetados

- Modificar: `_build/build-tools.iss`.

## Observabilidade e recuperação

- Sinal operacional: mensagens `[INFO]/[WARN]/[ERROR]/[SUCCESS]` do comando.
- Recuperação: `mcp-remover`; reverter o diff.

## Handoff

> Atualizado por `sdd-executar-task` durante a implementação.

- Resultado produzido: `_build/build-tools.iss` tem a seção `[Run]` (`mcp-instalar --sem-cor`, `runasoriginaluser runhidden waituntilterminated`) e a seção `[UninstallRun]` (`mcp-remover --sem-cor`, `runhidden waituntilterminated`, `RunOnceId: "RemoverMcpBuildTools"`), literais da DEC-07.
- Desvio do critério "Nenhuma outra mudança no `.iss`" (AUTO-05, DEC-A05): o `DeleteFile` do exe em `CurUninstallStepChanged` passou de `usUninstall` para `usPostUninstall`. Motivo: o Inno chama `usUninstall` antes de `PerformUninstall`, que executa o `[UninstallRun]` (`jrsoftware/issrc` `Projects/Src/Setup.Uninstall.pas:721`, `:726`; `usPostUninstall` em `:762`); sem a mudança, `mcp-remover` não encontraria o exe. A pasta `{app}\bin\tools` de um arquivo `uninsneveruninstall` não entra no log de desinstalação (`Setup.Install.pas:1040`), então a remoção de pastas não muda. A TechSpec não foi editada.
- Arquivos alterados: `_build/build-tools.iss` (+11 −1).
- Verificações: ISCC 6 (`%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe`) compilou o `.iss` com o exe publicado na T02 copiado para `_build/temp/` → "Successful compile", 0 avisos, saída em `/O` no scratchpad; a pasta `_build/temp/` foi apagada depois (TC-08). Build e suíte: o código C# não mudou desde a T02 (455 testes, 0 falhas; build 0 avisos), evidência reutilizada.
- Perfil de qualidade: não se aplica (arquivo não C#; Baseline do terreno registra o `.iss`).
- Estado validado: worktree após T03.
- Pendências: aceite manual opcional e não essencial (TechSpec): executar o instalador e conferir `claude mcp get buildtools` e `codex mcp get buildtools`; depois desinstalar e conferir a remoção. Não executado nesta sessão, porque altera o HKLM e a configuração real dos clientes.

### Candidatas a ADR

Nenhuma — implementação direta da TechSpec ou decisão local.

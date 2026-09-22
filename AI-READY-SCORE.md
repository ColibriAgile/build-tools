# AI Ready — build-tools

**Nota: 5 / 5**

O repositório atende integralmente ao tier 5: as quatro ferramentas usam uma única fonte específica (`AGENTS.md`), os caminhos alternativos são symlinks resolvíveis e o arquivo residente contém apenas comandos, arquitetura e convenções frequentes; nenhum conhecimento ocasional foi embutido nele.

## Achados

| Ferramenta | Arquivo esperado | Status | Achado | Sugestão |
|---|---|---|---|---|
| Claude Code | `CLAUDE.md` | symlink / específico-e-enxuto | `discover.py` confirmou `CLAUDE.md -> AGENTS.md (resolves)`. O conteúdo é o da fonte única de 2302 bytes. | Manter o symlink e editar somente `AGENTS.md`. |
| Copilot | `.github/copilot-instructions.md` | symlink / específico-e-enxuto | `discover.py` confirmou `.github\\copilot-instructions.md -> ..\\AGENTS.md (resolves)`. Não há instruções path-scoped adicionais. | Manter o symlink e editar somente `AGENTS.md`. |
| Codex | `AGENTS.md` | específico-e-enxuto | Arquivo real canônico na raiz, hash `170f06b28def`, com restore/build/teste, arquitetura, DI e convenções observáveis. | Preservar a fonte única; reauditar após mudanças de processo. |
| OpenCode | `AGENTS.md` | específico-e-enxuto / fonte única | OpenCode consome o mesmo `AGENTS.md` real usado pelo Codex; não existe cópia independente. | Continuar usando o arquivo canônico, sem criar outro `AGENTS.md`. |

## Conhecimento que deveria virar skill

Nenhum encontrado. O repositório não possui `SKILL.md`, e `AGENTS.md` não contém procedimentos ocasionais de release, AWS ou operação de actions; esses detalhes continuam fora do contexto residente.

## Próximos passos para subir a nota

1. Executar `python D:\Projetos\agents-instructions\SKILLS\ai-ready-score\scripts\discover.py .` após qualquer alteração e confirmar que os quatro caminhos continuam resolvendo para `AGENTS.md`.
2. Editar apenas `AGENTS.md` quando uma regra frequente de build, teste, arquitetura ou convenção mudar; nunca colar cópias nos symlinks.
3. Se surgir procedimento ocasional de release, deploy AWS ou operação de actions, criar uma skill sob demanda em vez de aumentar o arquivo residente.

# Architectural Analysis Report
**Date**: 2026-08-19 20:17
**Files Analyzed**: 96 (67 production in `BuildTools/`, 29 tests in `BuildTools.Testes/`)
**Dead Code Files**: 1
**Duplication Groups**: 6

---

## Executive Summary
- **Dead Code**: 1 file completely dead, 1 internal method dead, 1 dead JSON type registration, 1 pair of permanently-inert stub methods, 1 silently-ignored parameter
- **Duplicated Functionality**: 6 duplication groups (1 CRITICAL with a real behavioral inconsistency, 1 CRITICAL exact copy, 1 HIGH cross-cutting, 1 HIGH type duplication, 2 MEDIUM)
- **Architectural Anti-Patterns**: 2 issues (no God objects or cycles found)
- **Type Issues**: 4 findings (1 justified legacy-compat suppression, 1 dead JSON registration, 1 naming-convention violation, ~25 null-forgiving `!` usages reviewed as low risk)
- **Code Smells**: 4 long functions, 6 long-parameter-list methods, 1 duplicated magic number, 1 permanently-on debug-logging block

**Estimated Cleanup**: Remove ~45 lines of dead code outright; consolidating the two CRITICAL duplication groups removes/unifies ~65 more lines and closes a live data-inconsistency bug risk.

---

## Dead Code

### Completely Dead Files (DELETE)
| File | Reason | Confidence |
|------|--------|------------|
| `BuildTools/Commands/DeployFailedException.cs` | Custom exception type is never thrown, caught, or referenced anywhere else in the solution (prod or tests) | HIGH |

**Total Lines**: 17 lines can be deleted

### Dead Exports (REMOVE)
| File | Export | Reason |
|------|--------|--------|
| `BuildTools/Serialization/BuildToolsJsonContext.cs:33` | `[JsonSerializable(typeof(Dictionary<string, string>))]` | The only `Dictionary<string,string>` in the codebase is `S3Service.CriarMetadata`'s local variable, which is never passed to `JsonSerializer` — it's used directly as S3 request metadata. No code references `BuildToolsJsonContext.Default.DictionaryStringString`. |

### Possibly Dead (VERIFY)
| File | Export | Reason | Verification Needed |
|------|--------|--------|---------------------|
| `BuildTools/Services/S3Service.cs:241` (`TentarConfigurarAclPublicoAsync`) and `:253` (`TentarConfigurarGrantsPublicosAsync`) | Called, but bodies are permanent stubs (`return Task.FromResult(false);`) with comments saying "deve ser configurado manualmente" / "Simplificado - delegar" | Confirm whether these were meant to be implemented and were left as placeholders, or are deliberately inert; if permanent, consider collapsing `TentarConfigurarAcessoPublicoAsync` down to just `VerificarAcessoPublicoAsync` |

### Internal Dead Code
- `BuildTools/Services/S3Service.cs:177` — `private async Task<bool> VerificarConfiguracoesBucketAsync(string bucket)` is defined but never called from anywhere in the file or the rest of the codebase (~26 lines).
- `BuildTools/Services/ZipService.cs:17` and `:43` (`CompactarZip` overloads), and their contract in `BuildTools/Services/IZipService.cs` — the `senha` parameter is accepted end-to-end from the CLI (`--senha` option in `EmpacotarCommand`) through `IEmpacotadorService.Empacotar` down into `IZipService.CompactarZip`, but is **never read inside either implementation**. `System.IO.Compression.ZipFile` does not support password protection, so the parameter is silently a no-op — the `--senha` CLI flag currently does nothing.

---

## Duplicated Functionality

### CRITICAL: Exact Duplicates

#### Duplication Group 1: ManifestoDeploy parsing (with a real inconsistency)
**Instances**: 2
**Files**:
- `BuildTools/Services/ManifestoService.cs:76-106` — `LerManifestoDeployAsync(string pasta)` (public, part of `IManifestoService`, used by `NotificarMarketCommand`)
- `BuildTools/Services/DeployService.cs:181-206` — private `LerManifestoAsync(string caminhoManifesto)` (used internally by `EncontrarArquivosParaDeployAsync`)

**Analysis**: Both methods do the exact same thing: read a JSON file, deserialize it as `Dictionary<string, object>`, then manually pull `"nome"`, `"versao"`, `"develop"`, and a company-sigla field out of the raw `JsonElement`s into a new `ManifestoDeploy`. `DeployService` re-implements logic that already exists as a public method on `IManifestoService` — a service `DeployService` doesn't even inject.
**Divergence risk found while comparing them**: `ManifestoService.LerManifestoDeployAsync` reads the key `"siglaEmpresa"` (line 102), while `DeployService.LerManifestoAsync` reads `"sigla_empresa"` (line 202) — the latter matches the `JsonPropertyName("sigla_empresa")` used everywhere else in `Manifesto`/`ManifestoArquivo`. This means the two copies can silently disagree on whether `SiglaEmpresa` gets populated, depending on which code path a given command takes.
**Lines Duplicated**: ~25 lines × 2 = 50 lines
**Recommendation**:
- Keep: `ManifestoService.LerManifestoDeployAsync` (already the public interface contract)
- Remove: `DeployService.LerManifestoAsync`, inject `IManifestoService` into `DeployService` instead and adapt `EncontrarArquivosParaDeployAsync` to call it
- Fix the key mismatch as part of the consolidation (use `"sigla_empresa"`)

#### Duplication Group 2: File-size formatting
**Instances**: 3
**Files**:
- `BuildTools/Extensions/TamanhoArquivoExtensions.cs:15` — `ParaTamanhoLegivel(this long bytes)` (already an extension method, used by `ResumoCmpkgConsole`, `ResumoCmpkgMarkdown`, `ResumoGerarPermConsole`, `ResumoGerarPermMarkdown`)
- `BuildTools/Resumos/ResumoAssinaturaArquivoConsole.cs:47` — private static `FormatarTamanhoArquivo(long bytes)`
- `BuildTools/Resumos/ResumoAssinaturaArquivoMarkdown.cs:57` — private static `FormatarTamanhoArquivo(long bytes)` (byte-for-byte identical to the Console version)

**Analysis**: The two `Resumo*AssinaturaArquivo*` classes each carry their own private copy of the same 13-line unit-conversion loop instead of using the extension method that four other `Resumo*` classes already use.
**Lines Duplicated**: ~13 lines × 2 = 26 lines
**Recommendation**:
- Remove both private `FormatarTamanhoArquivo` methods
- Call `_resultado.TamanhoArquivo.ParaTamanhoLegivel()` (from `BuildTools.Extensions`) in both files instead

### HIGH: Similar Logic

#### Duplication Group 3: Command boilerplate (cross-cutting concerns)
**Instances**: 7 (all Commands)
**Files**:
- `AssinaturaArquivoCommand.cs`, `DeployCommand.cs`, `EmpacotarCommand.cs`, `EmpacotarScriptsCommand.cs`, `GerarEventosCommand.cs`, `GerarPermCommand.cs`, `NotificarMarketCommand.cs`

**Analysis**: Every command's `Handle`/`HandleAsync` repeats the same four patterns independently:
1. `if (semCor) _console.Profile.Capabilities.Ansi = false;`
2. `var sw = Stopwatch.StartNew(); ... sw.Stop();` timing
3. `try { ... } catch (Exception ex) { _console.MarkupLineInterpolated($"[red][[ERROR]] {ex.Message}[/]"); ... }` (some rethrow, some return 1 — inconsistent between commands)
4. `switch (resumo?.ToLowerInvariant()) { case "console": new Resumo*Console(...).ExibirRelatorio(); break; case "markdown": new Resumo*Markdown(...).ExibirRelatorio(); break; }`

**Recommendation**: Extract a shared base (e.g. `CommandBase` with a `Executar(Func<int> acao, bool semCor)` wrapper, or a small `IResumoExibidor` factory keyed by result type) so that adding a new global option, a third `--resumo` format, or changing the error-reporting format doesn't require touching all 7 files (this is also the project's biggest **shotgun surgery** risk — see Anti-Patterns).

### Type Duplication

#### Type Group: Package-info payload records
**Instances**: 2
**Files**:
- `BuildTools/Serialization/BuildToolsJsonContext.cs:46` — `InfoPacote { Nome, Versao, Manifesto }` (used by `S3Service` for S3 object metadata)
- `BuildTools/Serialization/BuildToolsJsonContext.cs:56` — `PayloadMarketplace { Nome, Versao, Manifesto }` (used by `MarketplaceService` for the notify-marketplace POST body)

**Analysis**: Field-for-field identical shape (`Nome`, `Versao`, `Manifesto: Dictionary<string, object>`), differing only in `[JsonPropertyName]` casing convention (already `"nome"/"versao"/"manifesto"` on both).
**Recommendation**: Collapse to one record (e.g. rename to `PacoteInfoPayload`) shared by both services, or document explicitly why they must stay separate if a future divergence is planned.

### MEDIUM: Conceptual Duplication

#### Group: Repeated `Manifesto` construction branches
**File**: `BuildTools/Services/ManifestoGeradorService.cs:44-89` (`GerarManifestoExpandido`)
**Analysis**: Three `return new Manifesto { Nome = ..., Versao = ..., Arquivos = ..., SiglaEmpresa = ..., VersoesBase = ..., Extras = ... }` blocks appear back-to-back, identical except for the `VersoesBase` value (`manifestoOriginal.VersoesBase`, `null`, or `versoes`).
**Recommendation**: Compute the final `VersoesBase` value first (a 3-way branch on the two early-exit conditions), then construct the `Manifesto` once.

#### Group: Duplicated magic number `1024` (minimum signable file size)
**Files**:
- `BuildTools/Services/AssinadorDeArquivo.cs:23` — `if (fileInfo.Length < 1024) return false;`
- `BuildTools/Commands/AssinaturaArquivoCommand.cs:173` — `else if (fileInfo.Length < 1024)`

**Analysis**: The same business rule (minimum 1024 bytes to be signable) is hard-coded independently in the command's user-facing message logic and in the service's actual check. If the threshold ever changes, one of the two copies can easily be missed.
**Recommendation**: Promote to a shared `public const int TAMANHO_MINIMO_ASSINATURA = 1024;` on `IAssinadorArquivo`/`AssinadorArquivo` and reference it from the command.

---

## Architectural Anti-Patterns

### God Objects
None found. Largest file is `BuildTools/Services/S3Service.cs` at 344 lines, well under the 500-line threshold; no class exceeds 10 public methods with unrelated responsibilities.

### Circular Dependencies
None found. `Commands → Services → (Models/Constants/Validation/Extensions/Serialization)` is a clean one-directional DI graph (verified via `Startup.ConfigureServices` and by grepping for `Services`/`Resumos` importing back into `Commands`, which returned no hits).

### Tight Coupling / Layer Violations
None found. Services do not import `Commands` or `Resumos`; `Models` do not import `Services` or `Commands`. Layering described in `CLAUDE.md` (Commands → Services → Models) is respected throughout.

### Shotgun Surgery
See Duplication Group 3 above: the 4 cross-cutting behaviors (color toggle, timing, error markup, resumo-format switch) are copy-pasted into all 7 `Commands/*.cs` files rather than centralized. Concretely, the try/catch behavior already diverged — `AssinaturaArquivoCommand`/`NotificarMarketCommand` swallow the exception and return `1`, while `DeployCommand`/`EmpacotarCommand`/`EmpacotarScriptsCommand`/`GerarEventosCommand`/`GerarPermCommand` log then `throw;` — an inconsistency that is a direct symptom of not having one shared error-handling path.

### Inert / Misleading Stub Methods
`S3Service.TentarConfigurarAclPublicoAsync` and `TentarConfigurarGrantsPublicosAsync` (lines 241-257) are named as if they attempt an action, are called from `TentarConfigurarAcessoPublicoAsync`, but their bodies are permanent `return Task.FromResult(false);` stubs. Functionally, `TentarConfigurarAcessoPublicoAsync` always falls through to `VerificarAcessoPublicoAsync` — the two "tentar" methods add two async call layers and comments but never do anything. This isn't classic dead code (they are reachable) but it is dead *behavior* wearing a live method's clothes — worth collapsing or documenting as permanently disabled.

---

## Type Issues

### `#pragma warning disable` / `[SuppressMessage]` (2 instances, both justified)
| File | Line | Context | Severity |
|------|------|---------|----------|
| `BuildTools/Services/CriptografiaService.cs` | 48 | `#pragma warning disable SYSLIB0060` around `new Rfc2898DeriveBytes(password, _salt, ITERATIONS, HashAlgorithmName.SHA1)` | LOW — documented in an XML comment as intentional for byte-for-byte compatibility with the legacy `CoLib.Comum.Criptografia` Java/legacy algorithm. Not masking an unrelated error, but worth a lint note if `CoLib.Comum` compatibility is ever dropped. |
| `BuildTools/GlobalSuppressions.cs` | 8 | `CA1822:Mark members as static` on `PathExtensions.PathIsTheSame` | LOW — justified by the C# 14 extension-member syntax requiring an instance receiver (`extension(IPath _)`); the analyzer can't see that. |

### Dead Type Registration (cross-reference Dead Code)
`BuildTools/Serialization/BuildToolsJsonContext.cs:33` — `[JsonSerializable(typeof(Dictionary<string, string>))]` has no corresponding `JsonSerializer.Serialize/Deserialize` call anywhere in the codebase.

### Null-Forgiving Operator (`!`) Usage (~25 instances reviewed)
No `dynamic`, no `as any`-equivalent unsafe casts found. All `!` usages were reviewed individually; the large majority (in `Commands/*.cs`) forgive `parseResult.GetValue(_someRequiredOption)!` immediately after adding that option with `Required = true` to the same command — a reasonable, low-risk pattern given System.CommandLine's API shape. A few in `Services/*.cs` (`DeployService.cs:241,259,262`, `ManifestoGeradorService.cs:119,122,134,204`) forgive values whose non-nullness was just checked a line or two above (e.g. `.Where(static previsto => !string.IsNullOrEmpty(previsto.PatternNome))` immediately followed by `previsto.PatternNome!`). None were found masking an actual unguarded null-reference risk, so no action item — flagged here only for completeness per catalog guidance.

### Naming/Convention Issue (C#-idiom equivalent of "missing types")
`BuildTools/Models/GerarPermResultado.cs:11-13` — the positional-record parameters `arquivosProcessados` and `pastaDestino` are lowerCamelCase, producing **public properties** `GerarPermResultado.arquivosProcessados` / `.pastaDestino` that violate the PascalCase convention used by every other public member in the codebase (including the sibling record `ArquivoPermProcessado` two lines below, which correctly uses PascalCase). `BuildTools.Testes/GlobalSuppressions.cs` already carries two `IDE1006:Naming Styles` suppressions for unrelated test classes, suggesting this class of issue has surfaced before without being fixed at the source.
**Recommendation**: Rename to `ArquivosProcessados` / `PastaDestino` (a breaking but mechanical change — check `ResumoGerarPermConsole.cs`/`ResumoGerarPermMarkdown.cs` and `GerarPermCommand.cs`, which currently read `resultado.pastaDestino` / `resultado.arquivosProcessados` in lowercase).

---

## Code Smells

### Long Functions (>50 lines)

| File | Function | Lines | Issue |
|------|----------|-------|-------|
| `BuildTools/Commands/AssinaturaArquivoCommand.cs` | `Handle(...)` | ~120 (93-212) | Validates input, dispatches sign/validate, builds result, formats 3 different failure messages, and prints output all in one method |
| `BuildTools/Services/MarketplaceService.cs` | `NotificarPacoteAsync(...)` | ~83 (25-108) | Mixes business logic (build payload, POST, interpret result) with a large block of unconditional `[DEBUG]` diagnostic logging, including a pre-flight `HEAD` connectivity probe that isn't part of the notify contract |
| `BuildTools/Commands/DeployCommand.cs` | `HandleAsync(...)` | ~80 (143-223) | Also has the 12-parameter smell below |
| `BuildTools/Services/S3Service.cs` | `FazerUploadAsync(...)` | ~63 (108-171) | Upload + ACL-fallback retry + public-access verification orchestration in one method |

**Recommendation**: Extract the message-building branches out of `AssinaturaArquivoCommand.Handle`; move `MarketplaceService`'s diagnostic logging behind a `--verbose`/debug flag or drop the connectivity pre-flight probe entirely (it doubles the number of HTTP calls per notify and isn't gated by `silencioso`, unlike every other command's output).

### Long Parameter Lists (4+ params)

| File | Method | Params | Issue |
|------|--------|--------|-------|
| `BuildTools/Commands/DeployCommand.cs` | `HandleAsync(...)` | 12 | `pasta, bucketName, ambiente, marketplaceUrl, simulado, forcar, awsAccessKey, awsSecretKey, awsRegion, silencioso, semCor, resumo` — candidate for a `DeployOptions` parameter object |
| `BuildTools/Services/IDeployService.cs` / `DeployService.cs` | `ExecutarDeployAsync(...)` | 9 | Same shape one layer down |
| `BuildTools/Commands/EmpacotarCommand.cs` | `Handle(...)` | 9 | `pasta, saida, senha, versao, develop, scripts, silencioso, semCor, resumo` |
| `BuildTools/Commands/AssinaturaArquivoCommand.cs` | `Handle(...)` | 6 | |
| `BuildTools/Commands/GerarPermCommand.cs` / `GerarEventosCommand.cs` / `EmpacotarScriptsCommand.cs` | `Handle(...)` | 5-6 each | |

**Recommendation**: Introduce a per-command options record (e.g. `DeployOpcoes(string Pasta, string BucketName, ...)`) — this also gives the 7 `Handle`/`HandleAsync` methods one obvious seam to share the boilerplate flagged in Duplication Group 3.

### Magic Numbers
Covered under Duplication (Group: `1024` minimum signable size). No other unexplained numeric/string literals of note — constants (`KEY_SIZE`, `IV_SIZE`, `ITERATIONS`, `TAMANHO_CHAVE_MINIMO`, `LIMITE_INFO`) are already named appropriately elsewhere.

### Commented-Out Code
None found. A sweep for `//` lines starting with `class|void|public|private|var|return|if(` matched only XML documentation comments.

### Poor Naming
Covered under Type Issues (`GerarPermResultado.arquivosProcessados` / `.pastaDestino`).

---

## Statistics

**Dead Code**:
- Files: 1 (`DeployFailedException.cs`)
- Exports/registrations: 1 dead JSON type registration, 1 dead private method, 1 silently-ignored parameter (`senha` in `IZipService.CompactarZip`)
- Lines: ~45 (estimated: 17 dead file + 26 dead method + minor)

**Duplication**:
- Groups: 6 (2 CRITICAL, 1 HIGH cross-cutting, 1 HIGH type, 2 MEDIUM)
- Files affected: 11
- Duplicated lines: ~95 (excluding the harder-to-quantify Command boilerplate group)

**Architectural Issues**:
- God objects: 0
- Circular dependencies: 0
- Layer violations: 0
- Shotgun surgery: 1 pattern (Command boilerplate, 7 files)
- Inert stub methods: 2 (`S3Service`)

**Type Issues**:
- `#pragma`/`[SuppressMessage]`: 2 (both justified)
- Dead JSON type registration: 1
- Naming-convention violation: 1 (`GerarPermResultado`)
- Null-forgiving `!` reviewed: ~25 (no unsafe usage found)

**Code Smells**:
- Long functions: 4
- Long parameter lists: 6
- Magic numbers duplicated: 1
- Debug logging permanently embedded in production path: 1

---

## Impact Assessment

### Code Cleanup Potential
- **Dead code removal**: ~45 lines
- **Duplication consolidation**: ~95+ lines, plus the Command-boilerplate extraction (harder to quantify in lines, but touches all 7 command files)
- **Total reduction**: ~140+ lines directly, with a structural simplification (one shared command-execution path) that would prevent the next 7-file shotgun-surgery edit

### Maintainability Improvement
- Fixing Duplication Group 1 removes a live data-inconsistency risk (`sigla_empresa` vs `siglaEmpresa`) between two manifest-reading code paths
- Centralizing the Command boilerplate (Duplication Group 3) would have caught the try/catch-behavior inconsistency across commands before it shipped
- Naming the `1024`-byte threshold and fixing `GerarPermResultado`'s casing removes two small but real inconsistency traps

### Risk Areas
- `BuildTools/Services/DeployService.cs` and `BuildTools/Services/ManifestoService.cs` — duplicated manifest-parsing logic with a demonstrated field-name divergence
- `BuildTools/Commands/*.cs` — 7 files that must be kept manually in sync for any cross-cutting CLI behavior change
- `BuildTools/Services/S3Service.cs` — largest file in the codebase, containing both real upload logic and two permanently-inert "attempt" methods that could confuse future maintainers into thinking public-ACL configuration is actually attempted
- `--senha` CLI option on `empacotar` — currently a no-op; if password-protected packages are an expected feature, this is a functional gap, not just a code-quality one

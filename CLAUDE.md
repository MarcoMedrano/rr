# CLAUDE.md — `rr` project guide

Project-specific context for AI coding assistants. The user's global `CLAUDE.md`
covers cross-project conventions (200-LOC files, `ArgumentNullException.ThrowIfNull`
guards, Windows/bash shell notes, worktree preference). This file is the project
overlay.

## What `rr` is

A `.NET 10` Native-AOT terminal command picker. Scans the cwd for project
artefacts (npm, .NET, Markdown fences, Docker, user-defined detectors), runs a
Spectre.Console fuzzy picker, emits an `EXEC\n<cmd>\n` or `PASTE\n<cmd>\n`
payload on stdout. A per-shell wrapper (bash / zsh / fish / pwsh / cmd) reads
the payload and runs the command in the user's shell.

Spec: `docs/superpowers/specs/2026-04-28-rr-tool-design.md`. Plans:
`docs/superpowers/plans/`. AOT smoke history: `tests/aot-smoke.md`.

## Layered architecture (dependency direction)

```
Rr.Cli  →  Rr.Tui ─→ Rr.Matching ─┐
       →  Rr.Detectors ──────────┤→  Rr.Core
       →  Rr.Config ─────────────┤
       →  Rr.Protocol ───────────┤
       →  Rr.Shell ──────────────┘
       →  Rr.Clipboard
```

- **`Rr.Core`** — `Command`, `FileEntry`, `WorkspaceContext`, `RrConfig`,
  `IDetector`, `CommandPriorities`. Zero deps. Adding a dep here is the wrong
  call 99% of the time.
- **`Rr.Matching`** — `FuzzyMatcher.Score(query, target) → MatchScore`. Pure leaf.
- **`Rr.Config`** — TOML loader (Tomlyn 2.3.2, syntax-tree API only). Has its own
  `IFileSystem`, distinct from `Rr.Shell.IFileSystem` (different concerns,
  intentionally not shared).
- **`Rr.Detectors`** — built-in detectors (`Builtin/`), `WorkspaceScanner`,
  `DetectorAggregator`, `DetectorFactory`, `Templating`, `GlobMatcher`,
  `UserConfigDetector`.
- **`Rr.Protocol`** — `ProtocolWriter` (writes `EXEC\n…\n` / `PASTE\n…\n` /
  empty). LF only, never platform NewLine.
- **`Rr.Shell`** — `ShellKind`, `IEnvironment`, `ShellDetector` (parent process
  + env var fallback), `ShellRcResolver`, `WrapperLoader`, `WrapperWriter`,
  embedded snippets in `Wrappers/`.
- **`Rr.Clipboard`** — `ClipboardCopier` orchestrator that runs through a
  cascade of `IClipboardBackend`s: `WindowsClipboardBackend` (User32 P/Invoke),
  `MacClipboardBackend` (`pbcopy`), `LinuxClipboardBackend` (`wl-copy` /
  `xclip` / `xsel`), `Osc52ClipboardBackend` (terminal-escape fallback).
  Centralises clipboard logic in `rr-bin` itself so the wrappers become thin
  acknowledgements (`echo "[rr] copied: $cmd"`) instead of each shell
  reimplementing clipboard. Subprocess work is gated through `IProcessRunner`
  so tests can fake without spawning real processes.
- **`Rr.Tui`** — `Theme`, `PickerState` (pure view-model), `PickerOutcome`,
  `PickerAction`, `Renderer`, `KeyMap`, `Picker` (Spectre `Live` orchestrator,
  inline — calls `.AutoClear(true)` explicitly on the `LiveDisplay` so the
  rendered region is wiped on exit; the user's terminal history stays visible
  above the picker, and the wrapper's command echo / output start on a clean
  line. Default for `LiveDisplay.AutoClear` is `false`, so it must be set).
- **`Rr.Cli`** — `Program`, `ArgParser`, `HelpCommand`, `Commands/PrintOnlyCommand`,
  `Commands/InteractiveCommand`, `Commands/InitCommand`, `Commands/AutoInstallPrompt`,
  `StderrErrorSink`. Hand-rolled DI in `Program.Main` — no DI container.

Rules: never introduce a cycle. Never reach upward (e.g., `Rr.Core` referencing
`Rr.Detectors`). When tempted to share a type across boundaries, ask whether the
boundaries are real first.

## Hard rules — AOT discipline

`Rr.Cli.csproj` has `<PublishAot>true</PublishAot>` and every project inherits
`<IsAotCompatible>true</IsAotCompatible>` + `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`
from `Directory.Build.props`. Any `IL2026` / `IL3050` / `IL2057` / `IL3053` /
`IL2087` warning fails the build.

**Allowed:**

- `[DllImport]` with primitives + sequential structs of primitives. NO `[MarshalAs]`
  on string fields — use `Marshal.PtrToStringAnsi` manually.
- `Assembly.GetManifestResourceStream(name)` for embedded resources.
- `System.Text.Json` via source-gen `JsonSerializerContext` (see
  `NpmDetector.NpmJsonContext`).
- `System.Xml.XmlReader` (NOT `XmlSerializer`).
- Tomlyn 2.3.2's syntax-tree API (`SyntaxParser.Parse` → `DocumentSyntax`). NOT
  `TomlSerializer.Deserialize` (reflection-based).
- Spectre.Console 0.55.2 — verified AOT-clean for `Markup`, `Live`, `Rows`.
  NEVER `Spectre.Console.Cli` (uses reflection).

**Forbidden:**

- `Process.MainModule.FileName` (use `ProcessName`).
- `JsonSerializer.Deserialize<T>(string)` reflection overload.
- `Activator.CreateInstance`, `typeof(...).GetProperties()`-style reflection.
- DI containers (`Microsoft.Extensions.DependencyInjection` etc.) — hand-roll.
- LINQ `OrderByDescending` for hot paths — use `List<T>.Sort` with `Comparison<T>`.

If a publish-time AOT warning surfaces from a NuGet dep, **stop and surface it**
— the fallback in the spec is to swap the dep, not suppress the warning.

## Wire protocol (binary ↔ wrapper)

Stdout from `rr-bin`:

```
EXEC<LF>command…<LF>      ← user pressed Enter
COPY<LF>command…<LF>      ← user pressed Alt+C (copy to system clipboard)
<empty>                   ← Esc / Ctrl+C / "no commands found"
```

LF only. Stdout is reserved for the payload. **Stderr** is for everything else
(picker UI, warnings, sink reports, the `» <cmd>` echo printed by wrappers).
The Spectre console is built with `Out = new AnsiConsoleOutput(Console.Error)`.

The picker renders inline (no `AlternateScreen`) and explicitly opts into
`LiveDisplay.AutoClear(true)` (the property defaults to `false`, so it must
be set). When the picker exits, the rendered region is wiped and the user is
back at their prompt with terminal history intact above. A previous version
wrapped in `AlternateScreen` — feedback was that "the whole terminal getting
replaced" felt heavy for what is usually a 2–10-row interaction.

## Wrapper snippets

Live in `src/Rr.Shell/Wrappers/` as embedded resources. **MUST stay LF-encoded**
(`.gitattributes` enforces). MUST keep the marker comments intact:

- `# >>> rr (managed — do not edit) >>>` / `# <<< rr <<<` for shell scripts.
- `rem >>> rr (managed — do not edit) >>>` / `rem <<< rr <<<` for cmd.

`WrapperWriter.Append` does idempotent block-bracketed install/replace based on
these markers. Changing the marker text breaks existing installs (they'd
double-write).

Wrappers honor `RR_BIN` env var (defaults to `rr-bin`) so dev users can point
at `dotnet path/to/rr-bin.dll` without AOT-publishing.

## Templating security

`Rr.Detectors.Templating.Apply(template, file, cwd, quoteSubstitutions = true)`
POSIX-single-quotes every substituted value (`'` becomes `'\''`). Required to
prevent RCE from maliciously named files. **Default to true.** Only pass
`quoteSubstitutions: false` for non-shell-evaluated callers (none today).

Pwsh `Invoke-Expression` doesn't fully honor the `'\''` escape for paths with
literal single-quotes — documented as a Known Limitation.

## Detector pattern (template for new detectors)

Follow `NpmDetector` exactly:

1. `sealed class XDetector : IDetector` in `src/Rr.Detectors/Builtin/`.
2. `Tag` is a literal property (`"npm"`, `"docker"`, …).
3. Constructor takes `RrConfig`, computes `Enabled` once via
   `!config.BuiltinToggles.TryGetValue(Tag, out var t) || t.Enabled`.
4. `Detect(WorkspaceContext)` returns eagerly-built `List<Command>` cast to
   `IEnumerable<Command>`. NOT `yield return` (exception timing matters).
5. Single-pass scan of `ctx.Files`; skip `IsDirectory`.
6. Top-of-method `if (!Enabled) return Array.Empty<Command>();` short-circuit.
7. Read files with `File.ReadAllText`. IO errors propagate; the aggregator
   catches them via `IDetectorErrorSink`.
8. Malformed file content (e.g., bad JSON, bad XML) handling depends on
   detector: `NpmDetector` throws (aggregator catches), `DotnetDetector` skips
   the file and continues. Pick one consciously and document.
9. Add a corresponding test in `tests/Rr.Detectors.Tests/Builtin/`. Real
   fixture under `tests/fixtures/<scenario>/` for the happy path; temp dirs
   for synthetic edge cases. Always include a disabled-toggle test.
10. Use `CommandPriorities` constants where they apply (`Script = 10`,
    `Run = 9`, `Bootstrap = 5`, `Default = 0`); inline detector-specific
    priorities as `private const int` with a comment.

## Build / test reference

```pwsh
dotnet build rr.sln                         # Debug, must be 0/0
dotnet build rr.sln -c Release              # Release, must be 0/0 (AOT analyzer)
dotnet test                                  # full suite
dotnet test tests/Rr.X.Tests --filter Y     # focused
dotnet publish src/Rr.Cli -c Release -r win-x64 -o publish-test
```

AOT publish on Windows requires `vswhere.exe` on PATH (prepend
`C:\Program Files (x86)\Microsoft Visual Studio\Installer`) plus the VC++
Build Tools and Windows SDK. See `tests/aot-smoke.md`.

`<AssemblyName>rr-bin</AssemblyName>` so the binary is `rr-bin{.exe}` regardless
of project name.

## Test patterns

- **xUnit only**, no Moq / NSubstitute / FakeItEasy. Hand-roll fakes
  (`FakeFileSystem`, `FakeEnvironment`, `FakeInputSource`, `FakeDetector`,
  `FakeErrorSink`).
- Real fixtures for happy-path detector tests
  (`tests/fixtures/<scenario>/...`). Temp-dir + try/finally for synthetic IO
  edge cases.
- Integration tests spawn `rr-bin` via `dotnet <dll-path>` (see
  `PrintOnlyTests`, `InitCommandTests`).
- Picker tests use `Spectre.Console.Testing.TestConsole.Interactive()` to
  enable `Live` against the test console.
- Test projects set `<IsAotCompatible>false</IsAotCompatible>` (xUnit uses
  reflection); production projects inherit `true`.

## Stdout / stderr discipline

| Channel | Carries |
|---|---|
| stdout | EXEC / PASTE protocol payloads, `--print-only` output, `init` snippet, `--help`, `--version` |
| stderr | Spectre picker, config warnings, detector exceptions, "no commands found", "interactive mode requires a terminal", auto-install prompts |

Tests assert this discipline holds. Don't write user-facing diagnostics to
stdout — the wrapper would try to `eval` them.

## Common pitfalls (caught in past reviews)

- Using `Path.Combine` for paths that need forward slashes regardless of host
  (`ShellRcResolver` uses string concat with `/`).
- Breaking the wrapper marker comments by reformatting (`WrapperWriter` matches
  `# >>> rr (managed` substring).
- Mutating shared singletons (`MarkdownConfig.Default`, `RrConfig.Empty`) — the
  merge logic uses `ReferenceEquals(MarkdownConfig.Default)` as a sentinel.
- Forgetting `ctx.Refresh()` before the first `ReadKey()` in Picker — without
  it the initial frame doesn't draw until the first keystroke.
- Letting `git commit -am` sweep up the user's local Renderer color tweaks —
  always stage explicitly.
- Forgetting that the shell wrappers run inside cmd.exe by default for fzf
  preview commands on Windows — use `echo`, not `Write-Output`.

## Memory locations to honor

- Specs in `docs/superpowers/specs/` and plans in `docs/superpowers/plans/` are
  kept long-term per user preference. Do not delete them.
- README `## Known Limitations` and `## Other risks` sections must list every
  unfixed risk or surprising-behavior with a workaround. When code addresses
  a risk, REMOVE the entry. (User feedback memory.)

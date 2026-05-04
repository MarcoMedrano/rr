# AOT-readiness smoke (Plan 1, Task 14)

**Date:** 2026-04-29
**Host RID:** win-x64
**Command:** `dotnet publish src/Rr.Cli -c Release -r win-x64 -p:PublishAot=true -o publish-test`
**Result:** publish succeeded, zero warnings.

**Binary:** `publish-test/rr-bin.exe` — 6.27 MB (6,572,032 bytes)

**Output verification:** ran the AOT binary against `tests/fixtures/multi` and compared its
stdout against the JIT build. `diff` produced zero differences — outputs are byte-identical.

## Captured AOT output

```
[npm]	npm run dev	package.json
[docker]	docker build -t multi .	Dockerfile
[npm]	npm install	package.json
[md]	echo hello	README.md:4
```

## Notes
- All managed compilation under `IsAotCompatible=true` and `TreatWarningsAsErrors=true` is clean.
- Native link succeeded with: Tomlyn 2.3.2 (syntax-tree API only), System.Text.Json source-gen, XmlReader. No reflection-based serialization paths.
- `<PublishAot>true</PublishAot>` is NOT yet set in `Rr.Cli.csproj` — that's Plan 3.
- Native link required the Visual Studio 2026 (v18) Build Tools + Windows SDK environment. The publish must be run from a Developer PowerShell / Command Prompt session (or with `vcvars64.bat` loaded), otherwise the link step fails because `vswhere.exe` is not on PATH.

## Plan 2 update — 2026-04-29

- **Spectre.Console AOT-clean:** yes (0 warnings of IL2026/IL2057/IL3050/IL3053/IL2087 from any source)
- **Binary size:** 7.23 MB (7,580,160 bytes) — was 6.27 MB at Plan 1; delta is +0.96 MB from Spectre.Console + Rr.Tui + Rr.Matching
- **`--print-only` smoke:** passed — output byte-identical to JIT for `tests/fixtures/multi`
- **Interactive smoke (TTY-redirected):** passed — picker correctly emits `[rr] interactive mode requires a terminal — try --print-only` on stderr and exits 0
- **Notes:** vcvars64 environment also required `%ProgramFiles(x86)%\Microsoft Visual Studio\Installer` on PATH so the ILCompiler-invoked `vswhere.exe` resolves during native link.

## Plan 3 update — 2026-04-29

- **`<PublishAot>true</PublishAot>` in csproj:** yes (added in P3 Task 7).
- **AOT publish via `dotnet publish -c Release -r win-x64`:** 0 warnings, native binary 7.35 MB (7,710,720 bytes).
- **`rr-bin.exe init bash` smoke:** prints embedded bash snippet to stdout, exit 0.
- **Embedded resources accessible:** confirmed (init subcommand reads them).
- **`--print-only` regression check:** identical to Plan 2 smoke output (diff empty).
- **Interactive without TTY:** graceful fallback message + exit 0; auto-install hook doesn't break the no-TTY path. Stderr shows `[rr] interactive mode requires a terminal — try --print-only`.
- **Notes:** none.

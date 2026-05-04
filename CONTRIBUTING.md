# Contributing

## Build from source

```bash
dotnet build rr.sln
dotnet test
dotnet publish src/Rr.Cli -c Release -r <rid>   # win-x64, linux-x64, osx-x64, osx-arm64
```

Produces a single native binary at
`src/Rr.Cli/bin/Release/net10.0/<rid>/publish/rr-bin{.exe}`. Drop it on PATH and
run `rr-bin` to trigger the auto-install prompt.

Native AOT publish requires the Visual Studio C++ Build Tools + Windows SDK on
Windows. See `tests/aot-smoke.md` for verified RIDs and publish flags.

### `Alt+C` copies to the system clipboard

`Alt+C` in the picker is a real "copy to clipboard" — the selected command
goes to the system clipboard, not into the prompt buffer. To use it, paste
manually (`Ctrl+V` / `Cmd+V` / right-click) at the next prompt.

The clipboard write happens inside `rr-bin` itself, not in the per-shell wrapper.
The cascade tries the most reliable backend for the platform first:

- **Windows** — direct User32 P/Invoke (`OpenClipboard` / `SetClipboardData`).
- **macOS** — spawns `pbcopy`.
- **Linux** — picks the first available of `wl-copy` (Wayland), `xclip`, `xsel`.
- **Universal fallback** — OSC 52 terminal escape, honored by Windows Terminal,
  iTerm2, kitty, Alacritty, WezTerm, and recent VS Code.

If every backend fails, `rr-bin` writes `[rr] clipboard copy failed: …` to
stderr listing what it tried.

## Architecture

See `CLAUDE.md` for the layered architecture, AOT discipline rules, detector
pattern, test patterns, and other conventions for contributors.

## Further reading

- [Design spec](docs/superpowers/specs/2026-04-28-rr-tool-design.md) — original design document
- [AOT smoke history](tests/aot-smoke.md) — verified publish RIDs and binary sizes

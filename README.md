# RR
For the last developers out there:
`rr` is a small command-line helper that scans the current directory, recognizes
familiar project artefacts (npm `package.json`, .NET project files, `Dockerfile`
and compose files, Markdown code fences, scripts, …) and surfaces the commands
you would typically want to run in that workspace. It is meant to replace the
**"what was the dev server command again?"** reflex with a single keystroke.

The experience is an interactive picker that runs the chosen command in your
current shell. Press a key, type a few letters to filter, hit Enter — done.

## Install

**bash / zsh**
```sh
source <(curl -fsSL https://raw.githubusercontent.com/<org>/rr/main/scripts/install.sh)
```

**fish**
```fish
source (curl -fsSL https://raw.githubusercontent.com/<org>/rr/main/scripts/install.fish | psub)
```

**Windows (PowerShell)**
```powershell
irm https://raw.githubusercontent.com/<org>/rr/main/scripts/install.ps1 | iex
```

After the command completes, `rr` is immediately available in the current session. No restart needed.

**Alternative (subshell — does NOT activate automatically; run `source ~/.bashrc` or open a new terminal after):**
```sh
curl -fsSL https://raw.githubusercontent.com/<org>/rr/main/scripts/install.sh | sh
```

The installer downloads `rr-bin` and activates the `rr` shell function in your current session. The binary is placed in `~/.local/bin` (Unix) or `%USERPROFILE%\.rr\bin` (Windows).

## Quick start

After install, in any project directory:

```bash
rr
```

You'll see a picker with every detected command, listed by source (detectors
run in priority order; commands within a source appear in document order).
Type to fuzzy-filter the list, then use the keys below:

| Key | Action |
|---|---|
| ↑ / ↓ | Navigate the command list |
| Enter | Run the selected command |
| Alt+C | Copy the selected command to the system clipboard (no run) |
| Ctrl+E | Edit the command before running |
| Ctrl+R | Re-scan the workspace |
| Esc | Quit |
| Tab | Toggle focus between filter and source preview panel |
| ↑ ↓ ← → / PageUp / PageDown | Scroll the source viewer (when preview is focused) |

The first time you run `rr-bin` directly (without the wrapper installed), it
will prompt you to install the wrapper for your shell. Decline if you prefer
to install it yourself:

```
rr-bin init bash --write    # or zsh, fish, pwsh, cmd
```

`--print-only` is still available for scripting (`rr-bin --print-only | head`).

## Documentation

| Document | Description |
|---|---|
| [Custom detectors](docs/custom-detectors.md) | Add your **own detectors**, contorl MD fence, disable built-in detectors and more... |
| [Known Limitations](docs/LIMITATIONS.md) | All known limitations and workarounds |
| [Contributing](CONTRIBUTING.md) | Build from source, architecture overview, clipboard internals |

## Security

`Templating` POSIX-quotes every substituted path so a maliciously named file
in your workspace cannot inject shell commands when the picker runs the
chosen command. A file like `; rm -rf $HOME #.tf` matched by `*.tf` against
template `terraform plan ${file}` is emitted as
`terraform plan '; rm -rf $HOME #.tf'` — a single literal argument, no
injection possible under bash, zsh, or fish.

The pwsh `Invoke-Expression` edge case for paths with literal single-quotes
is documented under Known Limitations above.

If you find a way to get past the quoting, please open an issue.

# Custom detectors via `config.toml`

`rr` reads two TOML files when it starts:

- **Global** — `%APPDATA%\rr\config.toml` (Windows) or `$XDG_CONFIG_HOME/rr/config.toml`
  / `~/.config/rr/config.toml` (Unix). Apply to every workspace.
- **Project** — `.rr.toml` in the current directory (walking up to a `.git` boundary).
  Apply only when running `rr` inside that project.

Project entries are merged on top of global. Either file is optional; missing files
are silently empty. Malformed TOML emits a `[rr]` warning to stderr and falls back
to defaults — check stderr if your customizations don't appear.

## Disable a built-in

```toml
[detectors.docker]
enabled = false
```

Recognized names: `npm`, `dotnet`, `md`, `docker`. Defaults to enabled.

## Add a custom detector

`[[detector]]` is an array-of-tables — repeat the block per detector you want.

```toml
[[detector]]
match    = "*.tf"
tag      = "tf"
commands = [
    "terraform plan",
    "terraform apply",
]
```

When `rr` finds a file matching `*.tf` in the workspace, it emits two commands
tagged `[tf]`. The shell wrapper executes them via the same flow as built-ins.

**`match` accepts:**

- `"*.<ext>"` — extension match (case-insensitive). Directories never match.
- `"filename:<exact>"` — exact filename match.
- `"<bare>"` — equivalent to `filename:<bare>` (e.g., `match = "Rakefile"`).

No path-segment wildcards (`**` etc.) in v1.

## Templating

`commands` strings can interpolate the matched file's path components:

| Placeholder | Substitutes to |
|---|---|
| `${file}` | absolute path of the matched file |
| `${dir}` | containing directory of the matched file |
| `${stem}` | filename without extension |
| `${ext}` | extension including the dot, or empty |

```toml
[[detector]]
match    = "*.py"
tag      = "py"
commands = ["python ${file}"]
```

Substituted values are **POSIX-quoted** before they reach the shell, so a file
named `; rm -rf $HOME #.py` is emitted as `python '; rm -rf $HOME #.py'` — a
single literal argument, no injection. See the [Security](../README.md#security)
section in the README.

## Override markdown fence labels

Markdown blocks are runnable when their language label matches one in
`config.markdown.fences`. The default set is
`["sh", "bash", "pwsh", "powershell", "console", "cmd"]`. Override globally or
per-project:

```toml
[markdown]
fences = ["sh", "bash"]
```

This narrows which fenced blocks `rr` considers runnable. An empty list disables
markdown command extraction entirely (without disabling the detector — the
file still triggers `md` parsing, just yields no commands).

## Tag collisions

If a user-defined detector shares a tag with a built-in (e.g., your `[[detector]]`
block sets `tag = "npm"`), built-ins are processed first and win on `(Tag, Run)`
collisions. Use distinct tags for your custom detectors to avoid silent overrides.

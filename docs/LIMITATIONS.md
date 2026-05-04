# Known Limitations

Each item lists what the limitation is, when it triggers, and the recommended
workaround.

### `cmd.exe` has no rc-file install path

`cmd.exe` has no rc-file equivalent — there is nowhere to inject a function
definition. `rr init cmd` emits a `rr.cmd` shim that you drop into a directory
on `PATH`. Auto-install on first run skips `cmd.exe` for the same reason.
The `--write` form is unsupported here (`rr init cmd --write` exits with code
64) — use the no-`--write` form and redirect: `rr init cmd > rr.cmd`.

### fish and cmd do not add chosen commands to shell history

bash, zsh, and pwsh insert the chosen command into shell history via `history -s`,
`print -s`, and `PSConsoleReadLine.AddToHistory` respectively. fish and cmd lack
a clean per-line history append API; the chosen command runs and is echoed but is
not recorded in history.

### pwsh edge case: paths with literal single-quotes

`Templating` POSIX-quotes substituted paths so a maliciously named file cannot
inject shell commands. The escape sequence `'\''` that POSIX shells parse
correctly is NOT honored by PowerShell's `Invoke-Expression`. A workspace file
with a literal `'` in its name will mis-parse when run via the pwsh wrapper.
**Workaround:** rename the file, or use the bash/zsh wrapper instead.

### Workspace scan is non-recursive

`rr` only inspects files at the top level of the current directory. Monorepos
or solutions with nested manifests are not picked up. Workaround: `cd` into
the relevant subdirectory before running `rr`.

### Markdown files larger than 1 MB are silently skipped

`MarkdownDetector` skips any `*.md` file over 1 MB to avoid memory spikes on
large generated docs. Workaround: split the file or declare a custom
`[[detector]]` block that surfaces the commands you want.

### Markdown indented code fences are not supported

Only fences at column 0 are detected. Indented fences are ignored. Workaround:
start the fence line with three backticks at the very beginning of the line,
no leading whitespace.

### Markdown line continuation uses `\` only

Even inside ` ```pwsh ` fences, `rr` only joins lines that end with a backslash.
Real PowerShell scripts that use backtick continuations will be split into one
command per line. Workaround: rewrite the command on a single line.

### `docker build -t {dirname}` does not sanitize the image tag

If the workspace directory name contains whitespace or characters Docker rejects
in image tags, the emitted command will be invalid as-is. Workaround: rename the
directory, or define a custom `[[detector]]` for `Dockerfile` with your own image
tag template.

### No recursive `.sln` project resolution

`DotnetDetector` only processes `.csproj`, `.fsproj`, and `.vbproj` files at
the top level. Projects referenced from a `.sln` in subdirectories are not
discovered. Workaround: `cd` into the project directory directly.

### Per-detector exceptions are isolated, but reported to stderr

`DetectorAggregator` catches per-detector exceptions and reports them via
`IDetectorErrorSink`. If you don't see commands you expect, check stderr —
a detector probably crashed and was reported there as
`[rr] detector '<tag>' failed: <type>: <message>`.

### Config files fall back to defaults if malformed

`config.toml` and `.rr.toml` are parsed leniently. `rr` does **not** abort on
TOML parse errors; it emits a warning to stderr (prefixed `[rr]`) and continues
with defaults. If your custom detectors don't appear, read stderr.

### Markdown IO errors abort the entire MarkdownDetector run

If a single `.md` file is locked or unreadable mid-scan, `MarkdownDetector`
aborts and emits no markdown commands at all (other detectors still run).
Workaround: make sure all `.md` files are readable.

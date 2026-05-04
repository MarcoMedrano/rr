using Rr.Shell;

namespace Rr.Cli.Commands;

/// <summary>
/// Implements <c>rr init &lt;shell&gt; [--write]</c>: prints the shell wrapper to
/// stdout, or installs/updates the managed block in the user's rc file when
/// <c>--write</c> is supplied.
/// </summary>
public sealed class InitCommand
{
    private readonly Func<ShellKind, string> _loadWrapper;
    private readonly WrapperWriter _writer;
    private readonly Func<ShellKind, IEnvironment, IReadOnlyList<string>> _rcCandidates;
    private readonly IEnvironment _env;
    private readonly IFileSystem _fs;
    private readonly TextWriter _stdout;
    private readonly TextWriter _stderr;

    public InitCommand(
        Func<ShellKind, string> loadWrapper,
        WrapperWriter writer,
        Func<ShellKind, IEnvironment, IReadOnlyList<string>> rcCandidates,
        IEnvironment env,
        IFileSystem fs,
        TextWriter stdout,
        TextWriter stderr)
    {
        ArgumentNullException.ThrowIfNull(loadWrapper);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(rcCandidates);
        ArgumentNullException.ThrowIfNull(env);
        ArgumentNullException.ThrowIfNull(fs);
        ArgumentNullException.ThrowIfNull(stdout);
        ArgumentNullException.ThrowIfNull(stderr);

        _loadWrapper = loadWrapper;
        _writer = writer;
        _rcCandidates = rcCandidates;
        _env = env;
        _fs = fs;
        _stdout = stdout;
        _stderr = stderr;
    }

    public int Execute(ShellKind shell, bool write)
    {
        if (shell == ShellKind.Unknown)
        {
            throw new ArgumentException(
                "Cannot init wrapper for ShellKind.Unknown.", nameof(shell));
        }

        var snippet = _loadWrapper(shell);

        if (!write)
        {
            _stdout.Write(snippet);
            _stderr.WriteLine(
                "[rr] append the above to your shell rc file (or run with --write to do it for you).");
            return 0;
        }

        var candidates = _rcCandidates(shell, _env);
        if (candidates.Count == 0)
        {
            _stderr.WriteLine(
                $"[rr] no rc file for {shell} (cmd has no rc — drop a `rr.cmd` shim into a directory on PATH instead)");
            return 64;
        }

        // Prefer an existing candidate; otherwise fall back to the primary (creating it).
        var rc = candidates.FirstOrDefault(_fs.FileExists) ?? candidates[0];

        var result = _writer.Append(rc, shell);
        var action = result.BlockReplaced ? "replaced" : "appended";
        _stderr.WriteLine(
            $"[rr] wrote {result.LinesWritten} lines to {rc} (block {action}). {ShellMessages.SourceHint(shell, rc)}");
        return 0;
    }
}

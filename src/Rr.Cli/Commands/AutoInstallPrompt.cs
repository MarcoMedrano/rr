using Rr.Shell;

namespace Rr.Cli.Commands;

/// <summary>
/// Prompts the user, on first interactive run of <c>rr-bin</c> without the wrapper sourced,
/// whether to auto-install the shell wrapper into their rc file.
/// </summary>
/// <remarks>
/// <para>
/// Behavior contract — invoked by <see cref="InteractiveCommand"/> when
/// <c>RR_WRAPPED</c> is unset AND stderr is a TTY. Returns <c>true</c> only when the user
/// accepted and the wrapper was actually written; the caller should then exit 0 with an
/// activation hint instead of opening the picker.
/// </para>
/// <para>
/// Null <c>readLine()</c> response (redirected stdin or EOF) is treated as a decline:
/// empty input means "default-yes", but the absence of a response means we cannot
/// confirm — so we never write to the user's rc file blindly.
/// </para>
/// </remarks>
public sealed class AutoInstallPrompt
{
    private const string ShellMarker = "# >>> rr (managed";
    private const string CmdMarker = "rem >>> rr (managed";

    private readonly ShellDetector _detector;
    private readonly Func<ShellKind, IEnvironment, IReadOnlyList<string>> _rcCandidates;
    private readonly WrapperWriter _writer;
    private readonly Func<ShellKind, string> _loadWrapper;
    private readonly IEnvironment _env;
    private readonly IFileSystem _fs;
    private readonly TextWriter _stderr;
    private readonly Func<string?> _readLine;

    public AutoInstallPrompt(
        ShellDetector detector,
        Func<ShellKind, IEnvironment, IReadOnlyList<string>> rcCandidates,
        WrapperWriter writer,
        Func<ShellKind, string> loadWrapper,
        IEnvironment env,
        IFileSystem fs,
        TextWriter stderr,
        Func<string?> readLine)
    {
        ArgumentNullException.ThrowIfNull(detector);
        ArgumentNullException.ThrowIfNull(rcCandidates);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(loadWrapper);
        ArgumentNullException.ThrowIfNull(env);
        ArgumentNullException.ThrowIfNull(fs);
        ArgumentNullException.ThrowIfNull(stderr);
        ArgumentNullException.ThrowIfNull(readLine);

        _detector = detector;
        _rcCandidates = rcCandidates;
        _writer = writer;
        _loadWrapper = loadWrapper;
        _env = env;
        _fs = fs;
        _stderr = stderr;
        _readLine = readLine;
    }

    /// <summary>
    /// Runs the auto-install flow. Returns <c>true</c> only when the wrapper was just
    /// installed and the caller should exit cleanly with an activation hint. All skip
    /// paths (opt-out env var, unknown shell, no rc, already installed, declined) return
    /// <c>false</c>.
    /// </summary>
    public bool Run()
    {
        if (!string.IsNullOrEmpty(_env.Get("RR_NO_AUTO_INSTALL")))
        {
            return false;
        }

        var shell = _detector.Detect();
        if (shell == ShellKind.Unknown)
        {
            _stderr.WriteLine(
                "[rr] couldn't detect your shell — pass --help for manual install");
            return false;
        }

        var candidates = _rcCandidates(shell, _env);
        if (candidates.Count == 0)
        {
            var snippet = _loadWrapper(shell);
            _stderr.WriteLine($"[rr] no rc file for {shell} — paste this snippet manually:");
            _stderr.Write(snippet);
            if (!snippet.EndsWith('\n'))
            {
                _stderr.WriteLine();
            }
            return false;
        }

        var marker = shell == ShellKind.Cmd ? CmdMarker : ShellMarker;

        // If ANY candidate already has the marker, treat as "already installed".
        foreach (var candidate in candidates)
        {
            if (_fs.FileExists(candidate)
                && _fs.ReadAllText(candidate).Contains(marker, StringComparison.Ordinal))
            {
                _stderr.WriteLine(
                    $"[rr] wrapper already installed in {candidate}. {ShellMessages.SourceHint(shell, candidate)}");
                return false;
            }
        }

        // Prefer an existing candidate; otherwise fall back to the primary (creating it).
        var rc = candidates.FirstOrDefault(_fs.FileExists) ?? candidates[0];

        _stderr.Write(
            $"[rr] looks like you're running {shell} and the wrapper isn't installed. Install to {rc}? [Y/n]: ");
        var response = _readLine();

        if (IsAccept(response))
        {
            var result = _writer.Append(rc, shell);
            _stderr.WriteLine(
                $"[rr] wrote {result.LinesWritten} lines to {rc}. {ShellMessages.SourceHint(shell, rc)}");
            return true;
        }

        var declinedSnippet = _loadWrapper(shell);
        _stderr.WriteLine("[rr] skipped. Snippet:");
        _stderr.Write(declinedSnippet);
        if (!declinedSnippet.EndsWith('\n'))
        {
            _stderr.WriteLine();
        }
        return false;
    }

    private static bool IsAccept(string? response)
    {
        // null = redirected/EOF stdin → decline (don't blindly write)
        // empty = default-yes
        // y / yes (case-insensitive) = yes
        if (response is null)
        {
            return false;
        }

        var trimmed = response.Trim();
        if (trimmed.Length == 0)
        {
            return true;
        }

        return trimmed.Equals("y", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("yes", StringComparison.OrdinalIgnoreCase);
    }
}

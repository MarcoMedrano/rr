namespace Rr.Shell;

public sealed class WrapperWriter
{
    private const string ShellMarkerStart = "# >>> rr (managed — do not edit) >>>";
    private const string ShellMarkerEnd = "# <<< rr <<<";
    private const string CmdMarkerStart = "rem >>> rr (managed — do not edit) >>>";
    private const string CmdMarkerEnd = "rem <<< rr <<<";

    private readonly IFileSystem _fs;

    public WrapperWriter(IFileSystem fs)
    {
        ArgumentNullException.ThrowIfNull(fs);
        _fs = fs;
    }

    public WrapperWriteResult Append(string rcPath, ShellKind shell)
    {
        ArgumentNullException.ThrowIfNull(rcPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(rcPath);
        if (shell == ShellKind.Unknown)
        {
            throw new ArgumentException(
                "Cannot install wrapper for ShellKind.Unknown.", nameof(shell));
        }

        var snippet = WrapperLoader.Load(shell);
        var (markerStart, markerEnd) = SelectMarkers(shell);

        var existing = _fs.FileExists(rcPath) ? _fs.ReadAllText(rcPath) : string.Empty;

        string updated;
        bool blockReplaced;
        var startIdx = existing.IndexOf(markerStart, StringComparison.Ordinal);
        var endMarkerIdx = startIdx >= 0
            ? existing.IndexOf(markerEnd, startIdx, StringComparison.Ordinal)
            : -1;

        if (startIdx >= 0 && endMarkerIdx >= 0)
        {
            var endIdx = endMarkerIdx + markerEnd.Length;
            if (endIdx < existing.Length && existing[endIdx] == '\n')
            {
                endIdx++;
            }

            var trailingNewline = snippet.EndsWith('\n') ? string.Empty : "\n";
            updated = existing[..startIdx] + snippet + trailingNewline + existing[endIdx..];
            blockReplaced = true;
        }
        else
        {
            var sep = existing.Length == 0 || existing.EndsWith('\n') ? string.Empty : "\n";
            var leadingBlank = existing.Length == 0 ? string.Empty : "\n";
            var trailingNewline = snippet.EndsWith('\n') ? string.Empty : "\n";
            updated = existing + sep + leadingBlank + snippet + trailingNewline;
            blockReplaced = false;
        }

        var dir = Path.GetDirectoryName(rcPath);
        if (!string.IsNullOrEmpty(dir))
        {
            _fs.CreateDirectory(dir);
        }

        _fs.WriteAllText(rcPath, updated);

        var lines = snippet.Split('\n').Length;
        return new WrapperWriteResult(lines, blockReplaced);
    }

    private static (string Start, string End) SelectMarkers(ShellKind shell) =>
        shell == ShellKind.Cmd
            ? (CmdMarkerStart, CmdMarkerEnd)
            : (ShellMarkerStart, ShellMarkerEnd);
}

public sealed record WrapperWriteResult(int LinesWritten, bool BlockReplaced);

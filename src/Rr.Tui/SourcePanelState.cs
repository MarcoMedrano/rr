using Rr.Core;

namespace Rr.Tui;

public sealed class SourcePanelState
{
    private static readonly IReadOnlyList<string> Empty = Array.Empty<string>();

    public string? FilePath { get; private set; }
    public int? HighlightLine { get; private set; }
    public int VScrollOffset { get; private set; }
    public int HScrollOffset { get; private set; }
    public string? ErrorMessage { get; private set; }
    public IReadOnlyList<string> Lines { get; private set; } = Empty;

    public void LoadCommand(Command cmd, Func<string, string[]> fileReader)
    {
        ArgumentNullException.ThrowIfNull(cmd);
        ArgumentNullException.ThrowIfNull(fileReader);

        var source = cmd.Source;

        if (string.IsNullOrWhiteSpace(source))
        {
            FilePath = null;
            ErrorMessage = null;
            Lines = Empty;
            HighlightLine = null;
            return;
        }

        if (source == FilePath)
        {
            HighlightLine = cmd.SourceLine;
            return;
        }

        try
        {
            var lines = fileReader(source);
            FilePath = source;
            Lines = lines;
            ErrorMessage = null;
            HighlightLine = cmd.SourceLine;
            VScrollOffset = 0;
            HScrollOffset = 0;
        }
        catch (Exception ex)
        {
            FilePath = null;
            ErrorMessage = ex.Message;
            Lines = Empty;
            HighlightLine = null;
        }
    }

    public void ScrollV(int delta)
    {
        var max = Math.Max(0, Lines.Count - 1);
        VScrollOffset = Math.Clamp(VScrollOffset + delta, 0, max);
    }

    public void ScrollH(int delta)
    {
        var maxLength = 0;
        for (var i = 0; i < Lines.Count; i++)
        {
            if (Lines[i].Length > maxLength)
                maxLength = Lines[i].Length;
        }
        var max = Math.Max(0, maxLength - 1);
        HScrollOffset = Math.Clamp(HScrollOffset + delta, 0, max);
    }

    public void SyncToHighlight(int visibleRows)
    {
        if (HighlightLine is null)
        {
            VScrollOffset = 0;
            return;
        }

        var max = Math.Max(0, Lines.Count - 1);
        var centred = HighlightLine.Value - 1 - visibleRows / 2;
        VScrollOffset = Math.Clamp(centred, 0, max);
    }
}

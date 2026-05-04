using Rr.Core;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace Rr.Tui;

/// <summary>
/// Renders <see cref="PickerState"/> into a Spectre <see cref="IRenderable"/> tree
/// suitable for a Live region. Pure: no console I/O, no key reading.
/// </summary>
public sealed class Renderer
{
    private const int NarrowThreshold = 120;
    internal const string DefaultTagColor = "grey78";
    internal const string EditPrefixColor = "yellow";

    private readonly Theme _theme;

    public Renderer(Theme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _theme = theme;
    }

    /// <summary>Backward-compatible single-column render (existing tests).</summary>
    /// <remarks>
    /// <paramref name="cwd"/> is accepted for back-compat but no longer rendered;
    /// the panel-1 header was removed in favor of a cleaner prompt-only top row.
    /// </remarks>
    public IRenderable Render(PickerState state, string cwd)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(cwd);

        return SourceColumnRenderer.BuildListColumn(
            state, int.MaxValue, _theme.ColorEnabled,
            _theme.TagColors, DefaultTagColor, EditPrefixColor, _theme.FocusAccent);
    }

    /// <summary>Primary overload for production use with source panel.</summary>
    /// <param name="viewportHeight">
    /// Number of body rows the picker owns between the prompt at the top and the
    /// source-strip/help chrome at the bottom. The body is always padded to
    /// exactly this many rows so the help bar anchors at the bottom of the
    /// rendered block regardless of how many commands match the filter.
    /// </param>
    /// <remarks>
    /// <paramref name="cwd"/> is accepted for back-compat but no longer rendered.
    /// </remarks>
    public IRenderable Render(
        PickerState state,
        SourcePanelState source,
        string cwd,
        int consoleWidth,
        int viewportHeight = SourceColumnRenderer.VisibleRows)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(cwd);
        var height = Math.Max(1, viewportHeight);

        return consoleWidth >= NarrowThreshold
            ? RenderWide(state, source, consoleWidth, height)
            : RenderNarrow(state, source, consoleWidth, height);
    }

    /// <summary>Clips text to maxWidth columns, appending '…' if truncated.</summary>
    internal static string TruncateWithEllipsis(string text, int maxWidth)
    {
        if (text.Length <= maxWidth) return text;
        return string.Concat(text.AsSpan(0, maxWidth - 1), "…");
    }

    private IRenderable RenderWide(PickerState state, SourcePanelState source, int consoleWidth, int viewportHeight)
    {
        var leftWidth = (int)(consoleWidth * 0.3);
        var rightWidth = consoleWidth - leftWidth - 1;
        var sourceFocused = IsSourceFocused(state.Mode);

        var leftRows = SourceColumnRenderer.BuildListColumnRows(
            state, leftWidth, viewportHeight, _theme.ColorEnabled,
            _theme.TagColors, DefaultTagColor, EditPrefixColor,
            _theme.FocusAccent, listFocused: !sourceFocused);

        // Match the left column's row count (prompt+body) so the right column
        // fills the same height. Source-strip + help are appended below as
        // full-width centered rows so they are not constrained to leftWidth.
        var rightRows = SourceColumnRenderer.BuildSourceColumnRows(
            source, rightWidth, leftRows.Count, _theme.ColorEnabled,
            _theme.FocusAccent, sourceFocused);

        var bottomRows = SourceColumnRenderer.BuildBottomRows(state, consoleWidth, _theme.ColorEnabled);
        var dividerColor = _theme.ColorEnabled
            ? (sourceFocused ? _theme.FocusAccent : _theme.FocusMuted)
            : null;
        return ZipColumns(leftRows, rightRows, leftWidth, bottomRows, dividerColor);
    }

    private IRenderable RenderNarrow(PickerState state, SourcePanelState source, int consoleWidth, int viewportHeight)
    {
        var bottomRows = SourceColumnRenderer.BuildBottomRows(state, consoleWidth, _theme.ColorEnabled);
        var sourceFocused = IsSourceFocused(state.Mode);

        if (sourceFocused)
        {
            // Picker sets SourceFocus only when consoleWidth >= NarrowThreshold;
            // in this narrow path, SourceOverlay is the expected runtime mode.
            // Source body fills (body + 1 prompt row) so the bottom chrome
            // anchors at the same row as the filter-mode layout.
            var sourceRows = SourceColumnRenderer.BuildSourceColumnRows(
                source, consoleWidth, viewportHeight + 1, _theme.ColorEnabled,
                _theme.FocusAccent, isFocused: true);
            sourceRows.AddRange(bottomRows);
            return ToRenderable(sourceRows);
        }

        var listRows = SourceColumnRenderer.BuildListColumnRows(
            state, consoleWidth, viewportHeight, _theme.ColorEnabled,
            _theme.TagColors, DefaultTagColor, EditPrefixColor,
            _theme.FocusAccent, listFocused: true);
        listRows.AddRange(bottomRows);
        return ToRenderable(listRows);
    }

    private static bool IsSourceFocused(PickerMode mode) =>
        mode == PickerMode.SourceFocus || mode == PickerMode.SourceOverlay;

    private static IRenderable ToRenderable(List<string> rows) =>
        new Rows(rows.ConvertAll(r => (IRenderable)new Markup(r)));

    // leftRows and rightRows are already padded markup strings — combine directly without escaping.
    private static IRenderable ZipColumns(List<string> leftRows, List<string> rightRows, int leftWidth, List<string> bottomRows, string? dividerColor)
    {
        var emptyLeft = new string(' ', leftWidth);
        var rowCount = Math.Max(leftRows.Count, rightRows.Count);
        var combined = new List<IRenderable>(rowCount + bottomRows.Count);
        var divider = dividerColor is null ? "│" : $"[{dividerColor}]│[/]";
        for (var i = 0; i < rowCount; i++)
        {
            var l = i < leftRows.Count ? leftRows[i] : emptyLeft;
            var r = i < rightRows.Count ? rightRows[i] : string.Empty;
            combined.Add(new Markup($"{l}{divider}{r}"));
        }
        foreach (var row in bottomRows) combined.Add(new Markup(row));
        return new Rows(combined);
    }
}

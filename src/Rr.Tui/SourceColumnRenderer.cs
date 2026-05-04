using Rr.Core;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace Rr.Tui;

/// <summary>
/// Builds the two columns for the split-panel layout as markup strings.
/// Each string is padded to exactly <c>width</c> display columns so that
/// <see cref="Renderer.ZipColumns"/> can concatenate rows directly without
/// a strip-and-re-render pass (which would lose all color markup).
/// </summary>
internal static class SourceColumnRenderer
{
    /// <summary>
    /// Default body-row count when the caller has no terminal-height information
    /// (single-column tests, narrow-overlay path with placeholder source).
    /// </summary>
    internal const int VisibleRows = 10;
    private const string MutedStyle = "grey70";

    // ── IRenderable wrappers (single-column path + existing tests) ────────────

    internal static IRenderable BuildListColumn(
        PickerState state, int width, bool colorEnabled,
        IReadOnlyDictionary<string, string> tagColors, string defaultTagColor,
        string editPrefixColor, string focusAccent)
    {
        // Clamp int.MaxValue (single-column path) so padding math doesn't overflow.
        var w = Math.Min(width, 500);
        // Single-column path: list always has focus (no source panel exists).
        var rows = BuildListColumnRows(state, w, VisibleRows, colorEnabled,
            tagColors, defaultTagColor, editPrefixColor, focusAccent, listFocused: true);
        rows.AddRange(BuildBottomRows(state, w, colorEnabled));
        return ToRows(rows);
    }

    internal static IRenderable BuildSourceColumn(
        SourcePanelState source, int width, int visibleRows, bool colorEnabled,
        string focusAccent, bool isFocused) =>
        ToRows(BuildSourceColumnRows(source, width, visibleRows, colorEnabled, focusAccent, isFocused));

    // ── Markup-row builders (two-column path) ─────────────────────────────────

    internal static List<string> BuildListColumnRows(
        PickerState state, int width, int viewportHeight, bool colorEnabled,
        IReadOnlyDictionary<string, string> tagColors, string defaultTagColor,
        string editPrefixColor, string focusAccent, bool listFocused)
    {
        // Body is always exactly viewportHeight rows so the body anchors below the
        // prompt at a fixed height regardless of filter results. The source-strip +
        // help rows live OUTSIDE this column (full-width footer via BuildBottomRows).
        var rows = new List<string>(viewportHeight + 1)
        {
            ListPromptRow(state, width, colorEnabled, editPrefixColor, focusAccent, listFocused),
        };
        rows.AddRange(ListBodyRows(state, width, viewportHeight, colorEnabled, tagColors, defaultTagColor));
        return rows;
    }

    internal static List<string> BuildSourceColumnRows(
        SourcePanelState source, int width, int visibleRows, bool colorEnabled,
        string focusAccent, bool isFocused)
    {
        return SourceBodyRows(source, width, visibleRows, colorEnabled, focusAccent, isFocused);
    }

    /// <summary>
    /// Returns the two bottom chrome rows (source-strip + help) as full-width,
    /// horizontally-centered markup strings. Rendered below the zipped columns
    /// so they are not truncated by the left-column width.
    /// </summary>
    internal static List<string> BuildBottomRows(PickerState state, int width, bool colorEnabled) =>
        new(2)
        {
            SourceStripRow(state, width, colorEnabled),
            HelpRow(width, colorEnabled),
        };

    // ── List column rows ──────────────────────────────────────────────────────

    private static string ListPromptRow(PickerState state, int width, bool colorEnabled, string editPrefixColor, string focusAccent, bool listFocused)
    {
        // Color the leading ">" in the focus accent when the list owns focus.
        var prompt = colorEnabled && listFocused ? $"[{focusAccent}]>[/]" : ">";

        if (state.Mode == PickerMode.EditBeforeRun)
        {
            // Layout: "> EDIT: " (8 chars) + buffer-with-caret + 1 padding char.
            var available = Math.Max(1, width - 9);
            // Window the buffer around the caret so the caret stays visible when buf > window.
            var (slice, cursorInSlice) = WindowAroundCaret(state.EditBuffer, state.EditCursor, available);
            var label = colorEnabled ? $"[{editPrefixColor}]EDIT:[/]" : "EDIT:";
            var rendered = RenderWithCaret(slice, cursorInSlice);
            // Display length: "> EDIT: " (8) + slice + caret marker (1).
            var displayLen = 8 + slice.Length + 1;
            return Pad($"{prompt} {label} {rendered}", displayLen, width);
        }
        var avail = Math.Max(0, width - 3); // "> " + "_"
        var filter = state.Filter.Length <= avail ? state.Filter : state.Filter[..avail];
        return Pad($"{prompt} {Markup.Escape(filter)}_", 3 + filter.Length, width);
    }

    /// <summary>
    /// Slices <paramref name="buffer"/> to a window of <paramref name="windowSize"/> chars
    /// that always contains <paramref name="cursor"/>. Returns the slice and the cursor's
    /// index within that slice.
    /// </summary>
    private static (string Slice, int Cursor) WindowAroundCaret(string buffer, int cursor, int windowSize)
    {
        if (buffer.Length <= windowSize) return (buffer, cursor);
        // Anchor the window so the cursor is visible. Prefer right-aligned (cursor near end)
        // because users typically edit toward the tail of the command.
        var start = Math.Max(0, cursor - windowSize + 1);
        if (start + windowSize > buffer.Length) start = buffer.Length - windowSize;
        return (buffer.Substring(start, windowSize), cursor - start);
    }

    /// <summary>
    /// Returns markup for <paramref name="slice"/> with <c>_</c> inserted between chars at
    /// <paramref name="cursor"/>. The caret never hides a character — when cursor &lt; length,
    /// the underscore sits before the char at that index.
    /// </summary>
    private static string RenderWithCaret(string slice, int cursor)
    {
        var before = Markup.Escape(slice[..cursor]);
        var after = Markup.Escape(slice[cursor..]);
        return $"{before}_{after}";
    }

    private static List<string> ListBodyRows(
        PickerState state, int width, int viewportHeight, bool colorEnabled,
        IReadOnlyDictionary<string, string> tagColors, string defaultTagColor)
    {
        var rows = new List<string>(viewportHeight);
        if (state.FilteredCommands.Count == 0)
        {
            const string noMatch = "(no matches)";
            var muted = colorEnabled ? $"[{MutedStyle}]{noMatch}[/]" : noMatch;
            rows.Add(Pad(muted, noMatch.Length, width));
        }
        else
        {
            var (start, end) = ComputeWindow(state.SelectedIndex, state.FilteredCommands.Count, viewportHeight);
            for (var i = start; i < end; i++)
                rows.Add(ListRow(state.FilteredCommands[i], i == state.SelectedIndex, width, colorEnabled, tagColors, defaultTagColor));
        }
        // Pad with blank rows so help+source-strip rows always sit at the bottom.
        var blank = Pad(string.Empty, 0, width);
        while (rows.Count < viewportHeight) rows.Add(blank);
        return rows;
    }

    private static string ListRow(
        Command cmd, bool selected, int width, bool colorEnabled,
        IReadOnlyDictionary<string, string> tagColors, string defaultTagColor)
    {
        var tagText = $"[{cmd.Tag}]";
        var tagColor = tagColors.GetValueOrDefault(cmd.Tag.ToLowerInvariant(), defaultTagColor);
        var tag = colorEnabled ? $"[{tagColor}]{Markup.Escape(tagText)}[/]" : Markup.Escape(tagText);
        // Gutter: "▌ " or "  " (2) + tagText + "  " (2)
        var gutterWidth = 2 + tagText.Length + 2;
        var runText = Renderer.TruncateWithEllipsis(cmd.Run, Math.Max(1, width - gutterWidth));
        var escapedRun = Markup.Escape(runText);
        var pad = new string(' ', Math.Max(0, width - gutterWidth - runText.Length));
        return (selected, colorEnabled) switch
        {
            (true,  true)  => $"[green]▌[/] [on grey23]{tag}  {escapedRun}{pad}[/]",
            (true,  false) => $"▌ {tag}  {escapedRun}{pad}",
            (false, _)     => $"  {tag}  {escapedRun}{pad}",
        };
    }

    private static string SourceStripRow(PickerState state, int width, bool colorEnabled)
    {
        string raw;
        if (state.FilteredCommands.Count == 0)
        {
            raw = "source:";
        }
        else
        {
            var cmd = state.FilteredCommands[state.SelectedIndex];
            raw = cmd.SourceLine.HasValue
                ? $"source: {cmd.Source}:{cmd.SourceLine}"
                : $"source: {cmd.Source}";
        }
        return CenterPad(raw, width, colorEnabled);
    }

    private static string HelpRow(int width, bool colorEnabled)
    {
        // Note: this string mixes narrow + ambiguous-width unicode glyphs only.
        // Avoid East-Asian-Width="Wide" chars like ⏎ (U+23CE) here — they render
        // as 2 cells in WSL/xterm-style terminals while .Length counts them as 1,
        // making the help row wider than `width`. The terminal then wraps it,
        // throwing off Spectre.Live's cursor-up math by one row per frame and
        // stacking duplicate frames during navigation. ↵ (U+21B5) is Neutral=1.
        const string helpText = "[↑↓]nav  [↵]run  [TAB]src  [Alt+C]copy  [^E]edit  [^R]refresh  [ESC]quit";
        return CenterPad(helpText, width, colorEnabled);
    }

    private static string CenterPad(string raw, int width, bool colorEnabled)
    {
        var escaped = Markup.Escape(raw);
        var styled = colorEnabled ? $"[{MutedStyle}]{escaped}[/]" : escaped;
        if (raw.Length >= width || width >= 10_000) return styled;
        var leftPad = (width - raw.Length) / 2;
        var rightPad = width - leftPad - raw.Length;
        return $"{new string(' ', leftPad)}{styled}{new string(' ', rightPad)}";
    }

    // ── Source column rows ────────────────────────────────────────────────────

    private static List<string> SourceBodyRows(SourcePanelState source, int width, int visibleRows, bool colorEnabled, string focusAccent, bool isFocused)
    {
        var rows = new List<string>(visibleRows);
        // EVERY row this function emits MUST be padded to exactly `width` display
        // cells. Inconsistent row widths leave residual characters from earlier
        // frames in xterm-class terminals (WSL pty in particular): Spectre.Live
        // doesn't clear-to-EOL when a new row is shorter than the prior frame's
        // row, so partial frames stack as you scroll. This is the root of the
        // "duplicate lines after reaching the end of source" symptom.
        var blank = width > 0 ? new string(' ', width) : string.Empty;
        if (source.FilePath is null)
        {
            var placeholder = source.ErrorMessage ?? "∅  no preview";
            var escaped = Markup.Escape(placeholder);
            var leftPad = Math.Max(0, (width - placeholder.Length) / 2);
            var rightPad = Math.Max(0, width - leftPad - placeholder.Length);
            var centeredRow = $"{new string(' ', leftPad)}{escaped}{new string(' ', rightPad)}";
            for (var i = 0; i < visibleRows; i++)
                rows.Add(i == visibleRows / 2 ? centeredRow : blank);
            return rows;
        }
        // Gutter separator gets the focus accent when the source panel owns focus,
        // muted otherwise — mirrors the divider tint and gives the source panel a
        // visible "active" cue when the cursor is over it.
        var gutterSep = colorEnabled
            ? (isFocused ? $"[{focusAccent}]│[/]" : $"[{MutedStyle}]│[/]")
            : "│";
        var digits = source.Lines.Count > 0 ? source.Lines.Count.ToString().Length : 1;
        for (var i = 0; i < visibleRows; i++)
        {
            var lineIndex = source.VScrollOffset + i;
            if (lineIndex >= source.Lines.Count) { rows.Add(blank); continue; }
            var lineNum = (lineIndex + 1).ToString().PadLeft(digits);
            var isHighlight = source.HighlightLine.HasValue && source.HighlightLine.Value == lineIndex + 1;
            var arrow = isHighlight ? "►" : " ";
            // Expand tabs BEFORE measuring/truncating: a literal \t in the
            // markup advances the cursor to the next tab stop in the terminal
            // (~8 cells) but counts as 1 in .Length. Without this, a tab-indented
            // line (.sln, Makefiles, Go) renders wider than `width`, the terminal
            // wraps, and Spectre.Live's cursor-up math drifts a row per wrap,
            // stacking frames as you scroll. Same applies to other control chars.
            var rawContent = ExpandTabsAndStripControl(source.Lines[lineIndex]);
            var content = source.HScrollOffset < rawContent.Length ? rawContent[source.HScrollOffset..] : string.Empty;
            var maxContent = Math.Max(0, width - (1 + digits + 3)); // arrow + lineNum + " │ "
            if (content.Length > maxContent) content = content[..maxContent];
            var pad = new string(' ', Math.Max(0, width - (1 + digits + 3) - content.Length));
            var body = $"{arrow}{lineNum} {gutterSep} {Markup.Escape(content)}{pad}";
            rows.Add(isHighlight && colorEnabled ? $"[on grey23]{body}[/]" : body);
        }
        return rows;
    }

    // ── Shared helpers ────────────────────────────────────────────────────────

    private const int TabWidth = 4;

    /// <summary>
    /// Expands tabs to spaces (4-cell tab stops) and replaces other ASCII
    /// control characters with a visible placeholder so the rendered display
    /// width matches <c>string.Length</c>. Required because the source-pane
    /// padding/truncation math assumes one char = one display cell; a literal
    /// \t advances the terminal cursor to the next tab stop and breaks that
    /// invariant, causing line wrap and Spectre.Live cursor-position drift.
    /// </summary>
    private static string ExpandTabsAndStripControl(string line)
    {
        if (string.IsNullOrEmpty(line)) return line;
        var hasSpecial = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '\t' || (c < 0x20 && c != '\n' && c != '\r') || c == 0x7F)
            {
                hasSpecial = true;
                break;
            }
        }
        if (!hasSpecial) return line;

        var sb = new System.Text.StringBuilder(line.Length + 16);
        var col = 0;
        foreach (var c in line)
        {
            if (c == '\t')
            {
                var spaces = TabWidth - (col % TabWidth);
                sb.Append(' ', spaces);
                col += spaces;
            }
            else if (c == '\n' || c == '\r')
            {
                // ReadAllLines should have stripped these, but defend anyway.
                continue;
            }
            else if (c < 0x20 || c == 0x7F)
            {
                sb.Append('·');
                col++;
            }
            else
            {
                sb.Append(c);
                col++;
            }
        }
        return sb.ToString();
    }

    private static IRenderable ToRows(List<string> markupRows) =>
        new Rows(markupRows.ConvertAll(r => (IRenderable)new Markup(r)));

    private static string Pad(string markup, int displayLen, int width)
    {
        var padCount = width - displayLen;
        // Guard: no real terminal exceeds 10 000 cols; also covers width=int.MaxValue (single-column path).
        return padCount > 0 && padCount < 10_000 ? markup + new string(' ', padCount) : markup;
    }

    internal static (int Start, int End) ComputeWindow(int selected, int count, int visibleRows)
    {
        var start = Math.Max(0, selected - visibleRows / 2);
        var end = Math.Min(count, start + visibleRows);
        start = Math.Max(0, end - visibleRows);
        return (start, end);
    }
}

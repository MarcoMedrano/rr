namespace Rr.Detectors.Builtin;

/// <summary>
/// A parsed runnable command extracted from a fenced code block.
/// </summary>
/// <param name="Run">The command text (post prompt-strip and continuation-join).</param>
/// <param name="LineNumber">1-based line number of the command's first source line.</param>
internal readonly record struct MarkdownCommandLine(string Run, int LineNumber);

/// <summary>
/// Pure, line-based parser for fenced code blocks in markdown documents.
/// Recognizes only triple-backtick fences at column 0; the closing fence may
/// have trailing whitespace. The opening fence's first whitespace-delimited
/// token is the language label. Backslash <c>\</c> at end of a line is the
/// universal continuation character (one join only — chained continuations stop
/// after the first join). Lines starting with <c>$ </c> or <c>&gt; </c> have the
/// prompt prefix stripped; lines starting with <c>#</c> after prompt-strip are
/// treated as comments and skipped; pure-whitespace lines are skipped.
/// </summary>
internal static class MarkdownFenceParser
{
    private const string FenceDelimiter = "```";

    /// <summary>
    /// Walks the document and yields a runnable command for every non-skipped
    /// line within a fenced block whose label is in <paramref name="runnableFences"/>
    /// (case-insensitive).
    /// </summary>
    public static IEnumerable<MarkdownCommandLine> Parse(
        string content,
        IReadOnlySet<string> runnableFences)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(runnableFences);

        var results = new List<MarkdownCommandLine>();
        var lines = SplitLines(content);

        var inside = false;
        var runnable = false;
        var blockLines = new List<(string Text, int LineNumber)>();

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var lineNumber = i + 1;

            if (!inside)
            {
                if (IsOpeningFence(line, out var label))
                {
                    inside = true;
                    runnable = label is not null
                        && runnableFences.Contains(label);
                    blockLines.Clear();
                }
                continue;
            }

            if (IsClosingFence(line))
            {
                if (runnable)
                {
                    EmitBlock(blockLines, results);
                }
                inside = false;
                runnable = false;
                blockLines.Clear();
                continue;
            }

            blockLines.Add((line, lineNumber));
        }

        // Unterminated block: ignore (per spec, assume well-formed markdown).
        return results;
    }

    private static bool IsOpeningFence(string line, out string? label)
    {
        label = null;
        if (!line.StartsWith(FenceDelimiter, StringComparison.Ordinal))
        {
            return false;
        }
        var rest = line.AsSpan(FenceDelimiter.Length);
        // First whitespace-delimited token is the label. No token = no label.
        var trimmed = rest.TrimStart();
        if (trimmed.IsEmpty)
        {
            return true; // opening fence with no label
        }
        var spaceIdx = 0;
        while (spaceIdx < trimmed.Length && !char.IsWhiteSpace(trimmed[spaceIdx]))
        {
            spaceIdx++;
        }
        label = trimmed.Slice(0, spaceIdx).ToString().ToLowerInvariant();
        return true;
    }

    private static bool IsClosingFence(string line)
    {
        if (!line.StartsWith(FenceDelimiter, StringComparison.Ordinal))
        {
            return false;
        }
        // After the three backticks, only whitespace allowed for a closing fence.
        for (var i = FenceDelimiter.Length; i < line.Length; i++)
        {
            if (!char.IsWhiteSpace(line[i]))
            {
                return false;
            }
        }
        return true;
    }

    private static void EmitBlock(
        IReadOnlyList<(string Text, int LineNumber)> block,
        List<MarkdownCommandLine> results)
    {
        for (var i = 0; i < block.Count; i++)
        {
            var (text, lineNumber) = block[i];
            var stripped = StripPrompt(text);

            if (string.IsNullOrWhiteSpace(stripped))
            {
                continue;
            }
            if (stripped.StartsWith('#'))
            {
                continue;
            }

            // First-level continuation join only — see class doc.
            // The trailing `\` and any whitespace immediately before it are
            // dropped from the head, then a single space is inserted, then
            // the next line is appended with its leading whitespace trimmed.
            // This matches how POSIX shells handle `\<newline>` continuation
            // and avoids multi-space artifacts from author indentation. The
            // rule is deterministic; line-number attribution stays on the
            // head's line.
            if (stripped.EndsWith('\\') && i + 1 < block.Count)
            {
                var head = stripped.Substring(0, stripped.Length - 1).TrimEnd();
                var next = block[i + 1].Text.TrimStart();
                results.Add(new MarkdownCommandLine(
                    head + " " + next,
                    lineNumber));
                i++; // consume the joined line
                continue;
            }

            results.Add(new MarkdownCommandLine(stripped, lineNumber));
        }
    }

    private static string StripPrompt(string line)
    {
        if (line.StartsWith("$ ", StringComparison.Ordinal))
        {
            return line.Substring(2);
        }
        if (line.StartsWith("> ", StringComparison.Ordinal))
        {
            return line.Substring(2);
        }
        return line;
    }

    private static IReadOnlyList<string> SplitLines(string content)
    {
        // Normalize CRLF/CR to LF, then split. File.ReadAllText preserves
        // newline conventions verbatim, so we tolerate both.
        var normalized = content.Replace("\r\n", "\n").Replace('\r', '\n');
        return normalized.Split('\n');
    }
}

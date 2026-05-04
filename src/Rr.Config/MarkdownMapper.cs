using Rr.Core;
using Tomlyn.Syntax;

namespace Rr.Config;

/// <summary>
/// Maps a <c>[markdown]</c> table block into a <see cref="MarkdownConfig"/>.
/// Presence of the block but no (valid) <c>fences</c> key yields
/// <c>fences = []</c>, per spec replacement semantics.
/// </summary>
internal static class MarkdownMapper
{
    public static MarkdownConfig Map(
        TableSyntaxBase table,
        string sourcePath,
        List<ConfigWarning> warnings)
    {
        List<string>? fences = null;
        var fencesValid = true;

        foreach (var kv in table.Items)
        {
            var key = TomlSyntaxHelpers.KeyToString(kv.Key);
            if (key == "fences")
            {
                if (TomlSyntaxHelpers.TryGetStringArray(kv.Value, out var list))
                {
                    fences = list;
                }
                else
                {
                    warnings.Add(new ConfigWarning(
                        sourcePath, "markdown.fences: expected an array of strings"));
                    fencesValid = false;
                }
            }
            else
            {
                warnings.Add(new ConfigWarning(
                    sourcePath, $"[markdown]: unknown key '{key}'"));
            }
        }

        // Invariant: must NEVER return MarkdownConfig.Default; ConfigLoader.Merge relies on reference inequality to detect "block present".
        if (fences is not null && fencesValid)
        {
            return new MarkdownConfig(fences);
        }

        // Block present without a valid fences list → empty (no-default).
        return new MarkdownConfig(Array.Empty<string>());
    }
}

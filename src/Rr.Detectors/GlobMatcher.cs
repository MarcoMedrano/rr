using Rr.Core;

namespace Rr.Detectors;

/// <summary>
/// Lightweight glob/filename matcher supporting:
/// <list type="bullet">
///   <item><description><c>*.ext</c> — extension match (case-insensitive).</description></item>
///   <item><description><c>filename:Name</c> — exact name match (case-insensitive).</description></item>
///   <item><description>Bare names — equivalent to <c>filename:Name</c>.</description></item>
/// </list>
/// Path-segment wildcards (<c>**</c>, <c>/</c>) and character classes are out of
/// scope for v1. Directory entries never match.
/// </summary>
public static class GlobMatcher
{
    private const string FilenamePrefix = "filename:";

    public static bool IsMatch(string pattern, FileEntry entry)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);

        if (entry.IsDirectory)
        {
            return false;
        }

        if (pattern.StartsWith("*.", StringComparison.Ordinal))
        {
            var ext = pattern.Substring(1); // ".tf"
            return entry.Name.EndsWith(ext, StringComparison.OrdinalIgnoreCase)
                   && entry.Name.Length > ext.Length;
        }

        var name = pattern.StartsWith(FilenamePrefix, StringComparison.Ordinal)
            ? pattern.Substring(FilenamePrefix.Length)
            : pattern;

        return string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase);
    }
}

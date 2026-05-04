using Rr.Core;
using Tomlyn.Syntax;

namespace Rr.Config;

/// <summary>
/// Maps a single <c>[[detector]]</c> table block into a
/// <see cref="UserDetectorConfig"/>. Drops invalid blocks (missing required
/// fields, wrong types) and emits a warning per drop.
/// </summary>
internal static class UserDetectorMapper
{
    public static bool TryMap(
        TableArraySyntax block,
        int index,
        string sourcePath,
        List<ConfigWarning> warnings,
        out UserDetectorConfig detector)
    {
        detector = null!;
        string? match = null;
        string? tag = null;
        List<string>? commands = null;

        foreach (var kv in block.Items)
        {
            var key = TomlSyntaxHelpers.KeyToString(kv.Key);
            switch (key)
            {
                case "match":
                    if (TomlSyntaxHelpers.TryGetString(kv.Value, out var ms))
                    {
                        match = ms;
                    }
                    else
                    {
                        warnings.Add(WrongType(sourcePath, index, "match", "string"));
                        return false;
                    }

                    break;

                case "tag":
                    if (TomlSyntaxHelpers.TryGetString(kv.Value, out var ts))
                    {
                        tag = ts;
                    }
                    else
                    {
                        warnings.Add(WrongType(sourcePath, index, "tag", "string"));
                        return false;
                    }

                    break;

                case "commands":
                    if (TomlSyntaxHelpers.TryGetStringArray(kv.Value, out var list))
                    {
                        commands = list;
                    }
                    else
                    {
                        warnings.Add(WrongType(
                            sourcePath, index, "commands", "array of strings"));
                        return false;
                    }

                    break;

                default:
                    warnings.Add(new ConfigWarning(
                        sourcePath,
                        $"detector block at index {index}: unknown key '{key}'"));
                    break;
            }
        }

        if (match is null)
        {
            warnings.Add(Missing(sourcePath, index, "match"));
            return false;
        }

        if (tag is null)
        {
            warnings.Add(Missing(sourcePath, index, "tag"));
            return false;
        }

        if (commands is null)
        {
            warnings.Add(Missing(sourcePath, index, "commands"));
            return false;
        }

        detector = new UserDetectorConfig(match, tag, commands);
        return true;
    }

    private static ConfigWarning Missing(string path, int index, string key) =>
        new(path, $"detector block at index {index} missing required key '{key}'");

    private static ConfigWarning WrongType(string path, int index, string key, string expected) =>
        new(path, $"detector block at index {index}: '{key}' must be a {expected}");
}

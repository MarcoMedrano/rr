using Tomlyn.Syntax;

namespace Rr.Config;

/// <summary>
/// Tiny helpers for walking Tomlyn's <see cref="DocumentSyntax"/> tree.
/// All methods are pure and reflection-free.
/// </summary>
internal static class TomlSyntaxHelpers
{
    /// <summary>
    /// Reads the text of a single key item (bare key or quoted string).
    /// </summary>
    public static string ItemText(BareKeyOrStringValueSyntax? item) => item switch
    {
        BareKeySyntax bare => bare.Key?.Text ?? string.Empty,
        StringValueSyntax sv => sv.Value ?? string.Empty,
        _ => string.Empty,
    };

    /// <summary>
    /// Joins all dotted segments of a <see cref="KeySyntax"/> with '.'.
    /// </summary>
    public static string KeyToString(KeySyntax? key)
    {
        if (key is null)
        {
            return string.Empty;
        }

        var head = ItemText(key.Key);
        if (key.DotKeys is null || key.DotKeys.ChildrenCount == 0)
        {
            return head;
        }

        var parts = new List<string> { head };
        foreach (var dk in key.DotKeys)
        {
            parts.Add(ItemText(dk.Key));
        }

        return string.Join('.', parts);
    }

    /// <summary>
    /// Returns the dotted segments of a <see cref="KeySyntax"/> as a list.
    /// </summary>
    public static IReadOnlyList<string> KeySegments(KeySyntax? key)
    {
        if (key is null)
        {
            return Array.Empty<string>();
        }

        var parts = new List<string> { ItemText(key.Key) };
        if (key.DotKeys is not null)
        {
            foreach (var dk in key.DotKeys)
            {
                parts.Add(ItemText(dk.Key));
            }
        }

        return parts;
    }

    /// <summary>
    /// Tries to read a <see cref="StringValueSyntax"/>'s string value.
    /// </summary>
    public static bool TryGetString(ValueSyntax? value, out string result)
    {
        if (value is StringValueSyntax sv)
        {
            result = sv.Value ?? string.Empty;
            return true;
        }

        result = string.Empty;
        return false;
    }

    /// <summary>
    /// Tries to read a flat array of strings out of an <see cref="ArraySyntax"/>.
    /// Any non-string element causes failure.
    /// </summary>
    public static bool TryGetStringArray(ValueSyntax? value, out List<string> result)
    {
        result = new List<string>();
        if (value is not ArraySyntax arr)
        {
            return false;
        }

        foreach (var item in arr.Items)
        {
            if (!TryGetString(item.Value, out var s))
            {
                return false;
            }

            result.Add(s);
        }

        return true;
    }
}

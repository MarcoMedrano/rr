using Rr.Core;
using Tomlyn.Parsing;
using Tomlyn.Syntax;

namespace Rr.Config;

/// <summary>
/// Pure mapping from TOML text to a fragment of <see cref="RrConfig"/>.
/// Walks Tomlyn's <see cref="DocumentSyntax"/> tree directly so that no
/// reflection-based serialization API is touched (AOT-friendly).
/// </summary>
public static class TomlMapper
{
    /// <summary>
    /// Parses TOML text and projects recognized top-level keys into an
    /// <see cref="RrConfig"/> fragment. Unknown keys, wrong-typed values,
    /// and invalid detector blocks are accumulated as warnings.
    /// </summary>
    public static (RrConfig Config, IReadOnlyList<ConfigWarning> Warnings) Map(
        string tomlText,
        string sourcePath)
    {
        ArgumentNullException.ThrowIfNull(tomlText);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);

        var warnings = new List<ConfigWarning>();
        DocumentSyntax doc;
        try
        {
            doc = SyntaxParser.Parse(tomlText, sourcePath, validate: true);
        }
        catch (Exception ex)
        {
            warnings.Add(new ConfigWarning(sourcePath, ex.Message));
            return (RrConfig.Empty, warnings);
        }

        if (doc.HasErrors)
        {
            for (var i = 0; i < doc.Diagnostics.Count; i++)
            {
                warnings.Add(new ConfigWarning(sourcePath, doc.Diagnostics[i].Message));
            }

            return (RrConfig.Empty, warnings);
        }

        var toggles = new Dictionary<string, DetectorToggle>(StringComparer.Ordinal);
        var detectors = new List<UserDetectorConfig>();
        MarkdownConfig markdown = MarkdownConfig.Default;

        // Top-level loose key/value pairs (anything before the first table) — flag as unknown.
        foreach (var kv in doc.KeyValues)
        {
            var name = TomlSyntaxHelpers.KeyToString(kv.Key);
            warnings.Add(new ConfigWarning(
                sourcePath, $"unknown top-level key '{name}'"));
        }

        // Table headers. We classify by the first segment of the dotted key.
        foreach (var table in doc.Tables)
        {
            DispatchTable(table, sourcePath, toggles, ref markdown, detectors, warnings);
        }

        var cfg = new RrConfig(
            toggles,
            markdown,
            detectors,
            Array.Empty<string>());
        return (cfg, warnings);
    }

    private static void DispatchTable(
        TableSyntaxBase table,
        string sourcePath,
        Dictionary<string, DetectorToggle> toggles,
        ref MarkdownConfig markdown,
        List<UserDetectorConfig> detectors,
        List<ConfigWarning> warnings)
    {
        var segments = TomlSyntaxHelpers.KeySegments(table.Name);
        if (segments.Count == 0)
        {
            return;
        }

        var head = segments[0];
        var isArray = table is TableArraySyntax;

        switch (head)
        {
            case "detectors" when !isArray:
                MapDetectorToggle(table, segments, sourcePath, toggles, warnings);
                break;
            case "markdown" when !isArray && segments.Count == 1:
                markdown = MarkdownMapper.Map(table, sourcePath, warnings);
                break;
            case "detector" when isArray && segments.Count == 1:
                if (UserDetectorMapper.TryMap(
                        (TableArraySyntax)table, detectors.Count, sourcePath, warnings, out var d))
                {
                    detectors.Add(d);
                }

                break;
            default:
                warnings.Add(new ConfigWarning(
                    sourcePath, $"unknown top-level key '{head}'"));
                break;
        }
    }

    private static void MapDetectorToggle(
        TableSyntaxBase table,
        IReadOnlyList<string> segments,
        string sourcePath,
        Dictionary<string, DetectorToggle> toggles,
        List<ConfigWarning> warnings)
    {
        if (segments.Count != 2)
        {
            warnings.Add(new ConfigWarning(
                sourcePath,
                $"expected '[detectors.<name>]', got '{string.Join('.', segments)}'"));
            return;
        }

        var name = segments[1];
        var enabled = true;
        var hadIssue = false;

        foreach (var item in table.Items)
        {
            var key = TomlSyntaxHelpers.KeyToString(item.Key);
            if (key == "enabled")
            {
                if (item.Value is BooleanValueSyntax b)
                {
                    enabled = b.Value;
                }
                else
                {
                    warnings.Add(new ConfigWarning(
                        sourcePath, $"detectors.{name}.enabled: expected boolean"));
                    hadIssue = true;
                }
            }
            else
            {
                warnings.Add(new ConfigWarning(
                    sourcePath, $"detectors.{name}: unknown key '{key}'"));
            }
        }

        if (!hadIssue)
        {
            toggles[name] = new DetectorToggle(enabled);
        }
    }
}

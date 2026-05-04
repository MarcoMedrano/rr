namespace Rr.Core;

public sealed record RrConfig(
    IReadOnlyDictionary<string, DetectorToggle> BuiltinToggles,
    MarkdownConfig Markdown,
    IReadOnlyList<UserDetectorConfig> UserDetectors,
    IReadOnlyList<string> Warnings)
{
    public static RrConfig Empty { get; } = new(
        new Dictionary<string, DetectorToggle>(),
        MarkdownConfig.Default,
        Array.Empty<UserDetectorConfig>(),
        Array.Empty<string>());
}

public sealed record DetectorToggle(bool Enabled);

public sealed record MarkdownConfig(IReadOnlyList<string> Fences)
{
    public static MarkdownConfig Default { get; } =
        new(new[] { "sh", "bash", "pwsh", "powershell", "console", "cmd" });
}

public sealed record UserDetectorConfig(
    string Match,
    string Tag,
    IReadOnlyList<string> Commands);

namespace Rr.Tui;

/// <summary>
/// Color/styling configuration for the interactive picker UI.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="TagColors"/> uses Spectre.Console color-name vocabulary (e.g. "blue",
/// "purple", "orange3", "cyan"). The renderer (Task 4) is responsible for resolving
/// names through Spectre's color table and falling back to a default for any tag
/// not present in the dictionary.
/// </para>
/// <para>
/// <see cref="ColorEnabled"/> can be disabled via the <c>NO_COLOR</c> environment
/// variable; see <see cref="FromEnvironment"/> for the spec semantics.
/// </para>
/// </remarks>
public sealed record Theme(
    bool ColorEnabled,
    IReadOnlyDictionary<string, string> TagColors)
{
    /// <summary>
    /// Accent color used to highlight the focused panel (divider, prompt symbol,
    /// source-gutter). Spectre.Console color-name vocabulary.
    /// </summary>
    public string FocusAccent { get; init; } = "deepskyblue1";

    /// <summary>
    /// Color used for the unfocused panel's divider/chrome — readable but
    /// clearly secondary to <see cref="FocusAccent"/>.
    /// </summary>
    public string FocusMuted { get; init; } = "grey50";

    /// <summary>
    /// The baseline theme: color enabled with built-in tag colors for common detectors.
    /// </summary>
    public static Theme Default { get; } = new(
        ColorEnabled: true,
        TagColors: new Dictionary<string, string>
        {
            ["npm"] = "blue",
            ["dotnet"] = "purple",
            ["md"] = "orange3",
            ["docker"] = "cyan",
        });

    /// <summary>
    /// Returns <see cref="Default"/>, overriding <see cref="ColorEnabled"/> to
    /// <c>false</c> when the <c>NO_COLOR</c> environment variable is set to a
    /// non-empty value (per the spec at https://no-color.org).
    /// </summary>
    /// <remarks>
    /// Per the spec, an empty value does NOT activate NO_COLOR — only a non-empty
    /// value disables color output.
    /// </remarks>
    public static Theme FromEnvironment()
    {
        var noColor = Environment.GetEnvironmentVariable("NO_COLOR");
        if (!string.IsNullOrEmpty(noColor))
        {
            return Default with { ColorEnabled = false };
        }
        return Default;
    }
}

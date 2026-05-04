namespace Rr.Core;

/// <summary>
/// Command priority constants. Higher = floats higher in the picker when no filter is active.
/// </summary>
public static class CommandPriorities
{
    /// <summary>Manifest-driven scripts (npm scripts, csproj targets, justfile recipes). Default for primary commands.</summary>
    public const int Script = 10;

    /// <summary>Run/launch commands (e.g. <c>dotnet run</c>). Just below <see cref="Script"/>.</summary>
    public const int Run = 9;

    /// <summary>Bootstrap operations (install, restore). Slightly below scripts; useful but not the main thing.</summary>
    public const int Bootstrap = 5;

    /// <summary>Everything else.</summary>
    public const int Default = 0;
}

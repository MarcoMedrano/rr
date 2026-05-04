namespace Rr.Clipboard.Backends;

/// <summary>
/// macOS clipboard via the system <c>pbcopy</c> binary (always present on macOS).
/// </summary>
public sealed class MacClipboardBackend : IClipboardBackend
{
    private readonly IProcessRunner _runner;

    public MacClipboardBackend(IProcessRunner runner)
    {
        ArgumentNullException.ThrowIfNull(runner);
        _runner = runner;
    }

    public string Name => "pbcopy";

    public bool IsAvailable() => OperatingSystem.IsMacOS() && _runner.IsOnPath("pbcopy");

    public bool TryCopy(string text, out string? error)
    {
        ArgumentNullException.ThrowIfNull(text);
        return _runner.Run("pbcopy", string.Empty, text, out error);
    }
}

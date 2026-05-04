namespace Rr.Clipboard.Backends;

/// <summary>
/// Linux clipboard cascade. Tries Wayland (<c>wl-copy</c>) first when <c>$WAYLAND_DISPLAY</c>
/// is set; falls back to X11 (<c>xclip</c>, then <c>xsel</c>) when <c>$DISPLAY</c> is set.
/// </summary>
public sealed class LinuxClipboardBackend : IClipboardBackend
{
    private readonly IProcessRunner _runner;
    private readonly Func<string, string?> _envReader;

    public LinuxClipboardBackend(IProcessRunner runner)
        : this(runner, Environment.GetEnvironmentVariable) { }

    // Test seam — lets tests inject a fake env reader.
    internal LinuxClipboardBackend(IProcessRunner runner, Func<string, string?> envReader)
    {
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(envReader);
        _runner = runner;
        _envReader = envReader;
    }

    public string Name => "linux-clipboard";

    public bool IsAvailable()
    {
        if (!OperatingSystem.IsLinux()) return false;
        return PickTool() is not null;
    }

    public bool TryCopy(string text, out string? error)
    {
        ArgumentNullException.ThrowIfNull(text);

        var tool = PickTool();
        if (tool is null)
        {
            error = "no clipboard tool found (install wl-clipboard, xclip, or xsel)";
            return false;
        }

        return _runner.Run(tool.Value.Executable, tool.Value.Arguments, text, out error);
    }

    private (string Executable, string Arguments)? PickTool()
    {
        var wayland = !string.IsNullOrEmpty(_envReader("WAYLAND_DISPLAY"));
        var x11 = !string.IsNullOrEmpty(_envReader("DISPLAY"));

        if (wayland && _runner.IsOnPath("wl-copy"))
            return ("wl-copy", string.Empty);
        if (x11 && _runner.IsOnPath("xclip"))
            return ("xclip", "-selection clipboard");
        if (x11 && _runner.IsOnPath("xsel"))
            return ("xsel", "--clipboard --input");
        // Last shot — try wl-copy/xclip/xsel even if env vars aren't set,
        // since tmux + ssh setups sometimes route clipboard correctly anyway.
        if (_runner.IsOnPath("wl-copy")) return ("wl-copy", string.Empty);
        if (_runner.IsOnPath("xclip")) return ("xclip", "-selection clipboard");
        if (_runner.IsOnPath("xsel")) return ("xsel", "--clipboard --input");
        return null;
    }
}

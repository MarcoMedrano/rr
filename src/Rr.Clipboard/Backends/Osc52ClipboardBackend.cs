namespace Rr.Clipboard.Backends;

/// <summary>
/// OSC 52 terminal escape backend — writes ESC ] 52 ; c ; &lt;base64&gt; BEL to a sink the
/// terminal will see. Supported by Windows Terminal, iTerm2, modern xterm, kitty,
/// Alacritty, WezTerm, recent VS Code; silently no-ops elsewhere (we have no way
/// to detect failure since the terminal just ignores unrecognised escapes).
/// </summary>
public sealed class Osc52ClipboardBackend : IClipboardBackend
{
    private const char Esc = (char)0x1B;
    private const char Bel = (char)0x07;

    private readonly TextWriter _sink;

    public Osc52ClipboardBackend(TextWriter sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        _sink = sink;
    }

    public string Name => "osc52";

    public bool IsAvailable() => true;

    public bool TryCopy(string text, out string? error)
    {
        ArgumentNullException.ThrowIfNull(text);

        var b64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(text));
        _sink.Write(Esc);
        _sink.Write("]52;c;");
        _sink.Write(b64);
        _sink.Write(Bel);
        _sink.Flush();
        error = null;
        return true;
    }
}

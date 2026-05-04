namespace Rr.Config;

/// <summary>
/// A non-fatal warning attached to a config file path — used when parsing
/// produces recoverable issues (e.g., unknown keys, deprecated options).
/// </summary>
public sealed record ConfigWarning
{
    public ConfigWarning(string Path, string Message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Path);
        ArgumentNullException.ThrowIfNull(Message);

        this.Path = Path;
        this.Message = Message;
    }

    public string Path { get; init; }

    public string Message { get; init; }

    public override string ToString() => $"[rr] {Path}: {Message}";
}

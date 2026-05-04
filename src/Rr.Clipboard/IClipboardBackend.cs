namespace Rr.Clipboard;

/// <summary>
/// One mechanism for putting text on the system clipboard. Backends are tried in order
/// by <see cref="ClipboardCopier"/>; first available + successful wins.
/// </summary>
public interface IClipboardBackend
{
    /// <summary>Stable identifier reported via <see cref="ClipboardResult.Backend"/> on success.</summary>
    string Name { get; }

    /// <summary>True when this backend can plausibly run in the current environment (right OS, required executable / env var present).</summary>
    bool IsAvailable();

    /// <summary>
    /// Attempt the copy. Implementations must not throw on expected failure
    /// (missing tool, OS denial); they should return false with a diagnostic in <paramref name="error"/>.
    /// Throwing is reserved for unexpected programmer errors.
    /// </summary>
    bool TryCopy(string text, out string? error);
}

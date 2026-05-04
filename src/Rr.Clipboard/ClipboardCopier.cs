using System.Text;
using Rr.Clipboard.Backends;

namespace Rr.Clipboard;

/// <summary>
/// Orchestrator that runs through clipboard backends in priority order, returning the
/// first one that succeeds. Always finishes with the OSC 52 fallback so terminals like
/// Windows Terminal or iTerm2 still get the copy even when a more "native" backend
/// reports failure (or doesn't exist for the platform).
/// </summary>
public sealed class ClipboardCopier
{
    private readonly IReadOnlyList<IClipboardBackend> _backends;

    /// <summary>Production constructor — composes the platform-default backend list.</summary>
    public ClipboardCopier() : this(BuildDefaultBackends(new ProcessRunner(), Console.Error)) { }

    /// <summary>Test constructor — accepts an explicit backend list.</summary>
    public ClipboardCopier(IReadOnlyList<IClipboardBackend> backends)
    {
        ArgumentNullException.ThrowIfNull(backends);
        if (backends.Count == 0) throw new ArgumentException("at least one backend required", nameof(backends));
        _backends = backends;
    }

    /// <summary>
    /// Try every available backend in order. Returns success on the first one that
    /// reports it. On total failure, <see cref="ClipboardResult.Error"/> contains the
    /// concatenated diagnostic from each attempt.
    /// </summary>
    public ClipboardResult Copy(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var errors = new StringBuilder();
        foreach (var backend in _backends)
        {
            if (!backend.IsAvailable())
            {
                errors.Append(backend.Name).Append(": unavailable; ");
                continue;
            }
            if (backend.TryCopy(text, out var error))
            {
                return new ClipboardResult(true, backend.Name, null);
            }
            errors.Append(backend.Name).Append(": ").Append(error ?? "unknown error").Append("; ");
        }
        return new ClipboardResult(false, string.Empty, errors.ToString().TrimEnd(' ', ';'));
    }

    private static IReadOnlyList<IClipboardBackend> BuildDefaultBackends(IProcessRunner runner, TextWriter osc52Sink)
    {
        var list = new List<IClipboardBackend>(2);
        if (OperatingSystem.IsWindows())
        {
            list.Add(new WindowsClipboardBackend());
        }
        else if (OperatingSystem.IsMacOS())
        {
            list.Add(new MacClipboardBackend(runner));
        }
        else if (OperatingSystem.IsLinux())
        {
            list.Add(new LinuxClipboardBackend(runner));
        }
        list.Add(new Osc52ClipboardBackend(osc52Sink));
        return list;
    }
}

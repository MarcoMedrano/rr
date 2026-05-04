using Rr.Detectors;

namespace Rr.Cli;

/// <summary>
/// <see cref="IDetectorErrorSink"/> implementation that writes a single line
/// per failure to the supplied stderr <see cref="TextWriter"/> in the format
/// <c>[rr] detector '{tag}' failed: {ExceptionType}: {Message}\n</c>.
/// </summary>
internal sealed class StderrErrorSink : IDetectorErrorSink
{
    private readonly TextWriter _stderr;

    public StderrErrorSink(TextWriter stderr)
    {
        ArgumentNullException.ThrowIfNull(stderr);
        _stderr = stderr;
    }

    public void Report(string detectorTag, Exception ex)
    {
        ArgumentNullException.ThrowIfNull(detectorTag);
        ArgumentNullException.ThrowIfNull(ex);

        _stderr.Write(
            $"[rr] detector '{detectorTag}' failed: {ex.GetType().Name}: {ex.Message}\n");
    }
}

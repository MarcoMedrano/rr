namespace Rr.Core;

public interface IDetector
{
    string Tag { get; }
    bool Enabled { get; }

    /// <summary>
    /// Inspects the given <see cref="WorkspaceContext"/> and yields the
    /// <see cref="Command"/>s this detector can produce.
    /// </summary>
    /// <remarks>
    /// May throw <see cref="System.IO.IOException"/>,
    /// <see cref="System.UnauthorizedAccessException"/>, or detector-specific
    /// parse exceptions when reading files referenced by the workspace fails.
    /// The DetectorAggregator catches and reports these via
    /// <see cref="IDetectorErrorSink"/>; callers using <see cref="IDetector"/>
    /// directly must handle them.
    /// </remarks>
    IEnumerable<Command> Detect(WorkspaceContext ctx);
}

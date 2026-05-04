using Rr.Core;

namespace Rr.Detectors;

/// <summary>
/// Reports per-detector exceptions raised during <see cref="IDetector.Detect"/>.
/// </summary>
public interface IDetectorErrorSink
{
    void Report(string detectorTag, Exception ex);
}

/// <summary>
/// Runs every enabled <see cref="IDetector"/> in parallel, isolates per-detector
/// failures via <see cref="IDetectorErrorSink"/>, and deduplicates by
/// <c>(Tag, Run)</c> using <see cref="StringComparer.OrdinalIgnoreCase"/>.
/// Output preserves detector input order + each detector's emission order.
/// First occurrence of a <c>(Tag, Run)</c> pair wins on collisions. No
/// alphabetical reorder.
/// </summary>
/// <remarks>
/// Detectors are iterated in <b>input order</b> (typically set by
/// <see cref="DetectorFactory.Build"/>). Within each detector, commands are
/// appended in the order the detector emitted them (e.g. <c>package.json</c>
/// declaration order, <c>README.md</c> line order). Dedup of <c>(Tag, Run)</c>
/// collisions keeps the <see cref="Command.Source"/> of the first detector
/// that produced the command. The final result is <em>not</em> sorted —
/// document order is the user-visible ordering contract.
/// </remarks>
public sealed class DetectorAggregator
{
    private readonly IDetector[] _detectors;
    private readonly IDetectorErrorSink _errors;

    public DetectorAggregator(IEnumerable<IDetector> detectors, IDetectorErrorSink errors)
    {
        ArgumentNullException.ThrowIfNull(detectors);
        ArgumentNullException.ThrowIfNull(errors);

        // Trust the caller's input order. Iteration order determines which
        // Source wins on (Tag, Run) collisions during dedup, and the natural
        // place to express that policy is the factory that builds the list.
        _detectors = detectors
            .Where(d => d is not null)
            .ToArray();

        _errors = errors;
    }

    public IReadOnlyList<Command> Run(WorkspaceContext ctx)
    {
        ArgumentNullException.ThrowIfNull(ctx);

        var enabled = _detectors.Where(d => d.Enabled).ToArray();
        if (enabled.Length == 0)
        {
            return Array.Empty<Command>();
        }

        var perDetector = new List<Command>[enabled.Length];

        var maxDop = Math.Max(1, Environment.ProcessorCount);
        var tasks = new Task[enabled.Length];
        using (var throttle = new SemaphoreSlim(maxDop, maxDop))
        {
            for (var i = 0; i < enabled.Length; i++)
            {
                var index = i;
                var detector = enabled[i];
                throttle.Wait();
                tasks[i] = Task.Run(() =>
                {
                    try
                    {
                        perDetector[index] = SafeDetect(detector, ctx);
                    }
                    finally
                    {
                        throttle.Release();
                    }
                });
            }

            Task.WaitAll(tasks);
        }

        return Combine(perDetector);
    }

    /// <summary>
    /// Async sibling of <see cref="Run"/>. Same semantics — runs every enabled
    /// detector in parallel, isolates per-detector failures, and returns the
    /// deduplicated, sorted command list — but awaits via
    /// <see cref="Task.WhenAll(Task[])"/> instead of blocking on
    /// <see cref="Task.WaitAll(Task[])"/>. The supplied
    /// <paramref name="cancellationToken"/> is observed before each detector
    /// is scheduled and again after they all complete; if cancellation is
    /// requested an <see cref="OperationCanceledException"/> is thrown.
    /// </summary>
    public async Task<IReadOnlyList<Command>> RunAsync(
        WorkspaceContext ctx,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ctx);

        cancellationToken.ThrowIfCancellationRequested();

        var enabled = _detectors.Where(d => d.Enabled).ToArray();
        if (enabled.Length == 0)
        {
            return Array.Empty<Command>();
        }

        var perDetector = new List<Command>[enabled.Length];

        var maxDop = Math.Max(1, Environment.ProcessorCount);
        var tasks = new Task[enabled.Length];
        using (var throttle = new SemaphoreSlim(maxDop, maxDop))
        {
            for (var i = 0; i < enabled.Length; i++)
            {
                var index = i;
                var detector = enabled[i];
                await throttle.WaitAsync(cancellationToken).ConfigureAwait(false);
                tasks[i] = Task.Run(() =>
                {
                    try
                    {
                        perDetector[index] = SafeDetect(detector, ctx);
                    }
                    finally
                    {
                        throttle.Release();
                    }
                }, cancellationToken);
            }

            await Task.WhenAll(tasks).ConfigureAwait(false);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return Combine(perDetector);
    }

    private List<Command> SafeDetect(IDetector detector, WorkspaceContext ctx)
    {
        try
        {
            var result = detector.Detect(ctx);
            return result is null ? new List<Command>() : result.ToList();
        }
        catch (Exception ex)
        {
            _errors.Report(detector.Tag, ex);
            return new List<Command>();
        }
    }

    private static IReadOnlyList<Command> Combine(List<Command>[] perDetector)
    {
        // Dedup preserving the first occurrence (and thus its Source).
        // Iteration is in detector input order — the order the caller passed
        // to the constructor (typically DetectorFactory.Build).
        var seen = new HashSet<(string Tag, string Run)>(CommandKeyComparer.Instance);
        var collected = new List<Command>();
        foreach (var bucket in perDetector)
        {
            if (bucket is null)
            {
                continue;
            }

            foreach (var cmd in bucket)
            {
                if (seen.Add((cmd.Tag, cmd.Run)))
                {
                    collected.Add(cmd);
                }
            }
        }

        return collected;
    }

    private sealed class CommandKeyComparer : IEqualityComparer<(string Tag, string Run)>
    {
        public static readonly CommandKeyComparer Instance = new();

        public bool Equals((string Tag, string Run) x, (string Tag, string Run) y) =>
            string.Equals(x.Tag, y.Tag, StringComparison.OrdinalIgnoreCase)
            && string.Equals(x.Run, y.Run, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((string Tag, string Run) obj) =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Tag),
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Run));
    }
}

using Rr.Core;
using Rr.Detectors;
using Xunit;

namespace Rr.Detectors.Tests;

public sealed class DetectorAggregatorTests
{
    private sealed class FakeDetector : IDetector
    {
        private readonly Func<WorkspaceContext, IEnumerable<Command>> _detect;

        public FakeDetector(string tag, bool enabled, IEnumerable<Command> commands)
        {
            Tag = tag;
            Enabled = enabled;
            var list = commands.ToList();
            _detect = _ => list;
        }

        public FakeDetector(string tag, bool enabled, Func<WorkspaceContext, IEnumerable<Command>> detect)
        {
            Tag = tag;
            Enabled = enabled;
            _detect = detect;
        }

        public string Tag { get; }
        public bool Enabled { get; }
        public IEnumerable<Command> Detect(WorkspaceContext ctx) => _detect(ctx);
    }

    private sealed class FakeErrorSink : IDetectorErrorSink
    {
        public List<(string Tag, Exception Ex)> Reports { get; } = new();

        public void Report(string detectorTag, Exception ex) =>
            Reports.Add((detectorTag, ex));
    }

    private static WorkspaceContext MakeCtx() =>
        new(Cwd: "/tmp", Files: Array.Empty<FileEntry>(), Config: RrConfig.Empty);

    [Fact]
    public void Run_TwoDetectorsNoOverlap_ReturnsAllCommands()
    {
        var d1 = new FakeDetector("a", true, new[]
        {
            new Command("echo 1", "build", "src1"),
        });
        var d2 = new FakeDetector("b", true, new[]
        {
            new Command("echo 2", "test", "src2"),
        });

        var sink = new FakeErrorSink();
        var agg = new DetectorAggregator(new IDetector[] { d1, d2 }, sink);

        var result = agg.Run(MakeCtx());

        Assert.Equal(2, result.Count);
        Assert.Contains(result, c => c.Run == "echo 1");
        Assert.Contains(result, c => c.Run == "echo 2");
        Assert.Empty(sink.Reports);
    }

    [Fact]
    public void Run_OneDetectorThrows_ReportsAndContinues()
    {
        var bad = new FakeDetector("bad", true, _ =>
            throw new InvalidOperationException("boom"));
        var good = new FakeDetector("good", true, new[]
        {
            new Command("echo good", "tag", "src"),
        });

        var sink = new FakeErrorSink();
        var agg = new DetectorAggregator(new IDetector[] { bad, good }, sink);

        var result = agg.Run(MakeCtx());

        Assert.Single(result);
        Assert.Equal("echo good", result[0].Run);
        Assert.Single(sink.Reports);
        Assert.Equal("bad", sink.Reports[0].Tag);
        Assert.IsType<InvalidOperationException>(sink.Reports[0].Ex);
    }

    [Fact]
    public void Run_DuplicateCommands_AreCollapsedKeepingFirstSource()
    {
        // Contract: the aggregator iterates detectors in INPUT ORDER and the
        // first detector to emit a given (Tag, Run) wins the dedup tie. Here
        // d2 is passed first, so its Source ("source-b") survives — even
        // though its Tag sorts after d1's. This is the behavior the factory
        // relies on to make built-ins win over user detectors with the same
        // tag.
        var d1 = new FakeDetector("a", true, new[]
        {
            new Command("echo dup", "tag", "source-a"),
        });
        var d2 = new FakeDetector("b", true, new[]
        {
            new Command("ECHO DUP", "TAG", "source-b"),
        });

        var sink = new FakeErrorSink();
        var agg = new DetectorAggregator(new IDetector[] { d2, d1 }, sink);

        var result = agg.Run(MakeCtx());

        Assert.Single(result);
        Assert.Equal("source-b", result[0].Source);
    }

    [Fact]
    public void Run_NoDetectorsOrAllDisabled_ReturnsEmpty()
    {
        var sink = new FakeErrorSink();

        var emptyAgg = new DetectorAggregator(Array.Empty<IDetector>(), sink);
        Assert.Empty(emptyAgg.Run(MakeCtx()));

        var disabled = new FakeDetector("x", false, _ =>
            throw new InvalidOperationException("must not be called"));
        var disabledAgg = new DetectorAggregator(new IDetector[] { disabled }, sink);
        Assert.Empty(disabledAgg.Run(MakeCtx()));
        Assert.Empty(sink.Reports);
    }

    [Fact]
    public void Run_PreservesDetectorAndEmissionOrder()
    {
        // The aggregator preserves detector input order and each detector's
        // internal emission order — no alphabetical or priority reorder.
        var d1 = new FakeDetector("d1", true, new[]
        {
            new Command("z", "d1", "src1"),
            new Command("a", "d1", "src1"),
        });
        var d2 = new FakeDetector("d2", true, new[]
        {
            new Command("m", "d2", "src2"),
        });

        var sink = new FakeErrorSink();
        var agg = new DetectorAggregator(new IDetector[] { d1, d2 }, sink);

        var result = agg.Run(MakeCtx());

        // d1's emissions in their order, then d2's. No alpha sort would
        // produce this — "a" would come before "m" before "z".
        Assert.Equal(new[] { "z", "a", "m" }, result.Select(c => c.Run).ToArray());
    }

    [Fact]
    public void Run_DoesNotReorderByPriority()
    {
        // Priority is metadata used for downstream display, not an aggregator
        // sort key. Higher-priority commands stay in their emission slot.
        var d = new FakeDetector("d", true, new[]
        {
            new Command("low", "d", "src", Priority: 1),
            new Command("high", "d", "src", Priority: 100),
        });

        var sink = new FakeErrorSink();
        var agg = new DetectorAggregator(new IDetector[] { d }, sink);

        var result = agg.Run(MakeCtx());

        Assert.Equal(new[] { "low", "high" }, result.Select(c => c.Run).ToArray());
    }

    [Fact]
    public void Constructor_NullDetectors_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new DetectorAggregator(null!, new FakeErrorSink()));
    }

    [Fact]
    public void Constructor_NullErrorSink_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new DetectorAggregator(Array.Empty<IDetector>(), null!));
    }

    [Fact]
    public void Run_NullContext_Throws()
    {
        var agg = new DetectorAggregator(Array.Empty<IDetector>(), new FakeErrorSink());
        Assert.Throws<ArgumentNullException>(() => agg.Run(null!));
    }

    [Fact]
    public async Task RunAsync_TwoDetectors_ReturnsAllCommands()
    {
        var d1 = new FakeDetector("a", true, new[]
        {
            new Command("echo 1", "build", "src1"),
        });
        var d2 = new FakeDetector("b", true, new[]
        {
            new Command("echo 2", "test", "src2"),
        });

        var sink = new FakeErrorSink();
        var agg = new DetectorAggregator(new IDetector[] { d1, d2 }, sink);

        var result = await agg.RunAsync(MakeCtx());

        Assert.Equal(2, result.Count);
        Assert.Contains(result, c => c.Run == "echo 1");
        Assert.Contains(result, c => c.Run == "echo 2");
        Assert.Empty(sink.Reports);
    }

    [Fact]
    public async Task RunAsync_Cancelled_ThrowsOperationCanceledException()
    {
        var d = new FakeDetector("a", true, new[]
        {
            new Command("echo 1", "build", "src1"),
        });

        var sink = new FakeErrorSink();
        var agg = new DetectorAggregator(new IDetector[] { d }, sink);

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => agg.RunAsync(MakeCtx(), cts.Token));
    }
}

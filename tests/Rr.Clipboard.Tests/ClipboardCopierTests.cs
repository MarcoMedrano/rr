using Xunit;

namespace Rr.Clipboard.Tests;

public class ClipboardCopierTests
{
    private sealed class StubBackend : IClipboardBackend
    {
        public StubBackend(string name, bool available, bool succeeds, string? error = null)
        {
            Name = name;
            _available = available;
            _succeeds = succeeds;
            _error = error;
        }

        private readonly bool _available;
        private readonly bool _succeeds;
        private readonly string? _error;
        public int CopyCallCount { get; private set; }
        public string Name { get; }
        public bool IsAvailable() => _available;
        public bool TryCopy(string text, out string? error)
        {
            CopyCallCount++;
            error = _succeeds ? null : _error;
            return _succeeds;
        }
    }

    [Fact]
    public void First_available_succeeding_backend_wins()
    {
        var primary = new StubBackend("primary", available: true, succeeds: true);
        var fallback = new StubBackend("fallback", available: true, succeeds: true);
        var copier = new ClipboardCopier(new IClipboardBackend[] { primary, fallback });

        var result = copier.Copy("foo");

        Assert.True(result.Success);
        Assert.Equal("primary", result.Backend);
        Assert.Equal(1, primary.CopyCallCount);
        Assert.Equal(0, fallback.CopyCallCount);
    }

    [Fact]
    public void Skips_unavailable_backends()
    {
        var skipped = new StubBackend("skipped", available: false, succeeds: true);
        var fallback = new StubBackend("fallback", available: true, succeeds: true);
        var copier = new ClipboardCopier(new IClipboardBackend[] { skipped, fallback });

        var result = copier.Copy("foo");

        Assert.True(result.Success);
        Assert.Equal("fallback", result.Backend);
        Assert.Equal(0, skipped.CopyCallCount);
        Assert.Equal(1, fallback.CopyCallCount);
    }

    [Fact]
    public void Falls_through_when_primary_reports_failure()
    {
        var failing = new StubBackend("fail", available: true, succeeds: false, error: "boom");
        var fallback = new StubBackend("ok", available: true, succeeds: true);
        var copier = new ClipboardCopier(new IClipboardBackend[] { failing, fallback });

        var result = copier.Copy("foo");

        Assert.True(result.Success);
        Assert.Equal("ok", result.Backend);
    }

    [Fact]
    public void Returns_failure_with_concatenated_diagnostics_when_all_fail()
    {
        var b1 = new StubBackend("a", available: false, succeeds: false);
        var b2 = new StubBackend("b", available: true, succeeds: false, error: "err-b");
        var copier = new ClipboardCopier(new IClipboardBackend[] { b1, b2 });

        var result = copier.Copy("foo");

        Assert.False(result.Success);
        Assert.Contains("a: unavailable", result.Error);
        Assert.Contains("b: err-b", result.Error);
    }

    [Fact]
    public void Constructor_throws_on_null_or_empty_backends()
    {
        Assert.Throws<ArgumentNullException>(() => new ClipboardCopier(null!));
        Assert.Throws<ArgumentException>(() => new ClipboardCopier(Array.Empty<IClipboardBackend>()));
    }

    [Fact]
    public void Copy_throws_on_null_text()
    {
        var copier = new ClipboardCopier(new IClipboardBackend[]
        {
            new StubBackend("x", true, true),
        });
        Assert.Throws<ArgumentNullException>(() => copier.Copy(null!));
    }

    [Fact]
    public void Default_constructor_composes_backends_for_current_platform()
    {
        // Smoke test: the default constructor should not throw and should always include
        // OSC 52 as the universal fallback.
        var copier = new ClipboardCopier();
        var result = copier.Copy("smoke");
        // We don't assert success — depends on test environment — but Copy should not throw.
        Assert.NotNull(result.Error ?? result.Backend);
    }
}

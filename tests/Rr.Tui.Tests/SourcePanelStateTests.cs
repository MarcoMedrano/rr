using Rr.Core;
using Rr.Tui;
using Xunit;

namespace Rr.Tui.Tests;

public class SourcePanelStateTests
{
    private static Command MakeCmd(string source, int? sourceLine = null) =>
        new("run", "tag", source, SourceLine: sourceLine);

    // ── LoadCommand ─────────────────────────────────────────────────────────

    [Fact]
    public void LoadCommand_ValidPath_SetsFilePathAndLines()
    {
        var state = new SourcePanelState();
        var lines = new[] { "line 1", "line 2", "line 3" };
        var cmd = MakeCmd("/some/file.txt");

        state.LoadCommand(cmd, _ => lines);

        Assert.Equal("/some/file.txt", state.FilePath);
        Assert.Equal(lines, state.Lines);
        Assert.Null(state.ErrorMessage);
    }

    [Fact]
    public void LoadCommand_ValidPath_SetsHighlightLine()
    {
        var state = new SourcePanelState();
        var cmd = MakeCmd("/some/file.txt", sourceLine: 5);

        state.LoadCommand(cmd, _ => new[] { "a", "b", "c" });

        Assert.Equal(5, state.HighlightLine);
    }

    [Fact]
    public void LoadCommand_SamePath_FileReaderCalledOnlyOnce()
    {
        var state = new SourcePanelState();
        var cmd = MakeCmd("/some/file.txt");
        var callCount = 0;

        state.LoadCommand(cmd, p => { callCount++; return new[] { "a" }; });
        state.LoadCommand(cmd, p => { callCount++; return new[] { "a" }; });

        Assert.Equal(1, callCount);
    }

    [Fact]
    public void LoadCommand_EmptySource_ClearsStateNoError()
    {
        var state = new SourcePanelState();
        var cmd = MakeCmd("");

        state.LoadCommand(cmd, _ => throw new Exception("should not be called"));

        Assert.Null(state.FilePath);
        Assert.Null(state.ErrorMessage);
        Assert.Empty(state.Lines);
    }

    [Fact]
    public void LoadCommand_WhitespaceSource_ClearsStateNoError()
    {
        var state = new SourcePanelState();
        var cmd = MakeCmd("   ");

        state.LoadCommand(cmd, _ => throw new Exception("should not be called"));

        Assert.Null(state.FilePath);
        Assert.Null(state.ErrorMessage);
        Assert.Empty(state.Lines);
    }

    [Fact]
    public void LoadCommand_ReaderThrows_SetsErrorMessage()
    {
        var state = new SourcePanelState();
        var cmd = MakeCmd("/bad/file.txt");

        state.LoadCommand(cmd, _ => throw new IOException("file not found"));

        Assert.Null(state.FilePath);
        Assert.Equal("file not found", state.ErrorMessage);
        Assert.Empty(state.Lines);
    }

    [Fact]
    public void LoadCommand_DifferentPath_ReloadsFile()
    {
        var state = new SourcePanelState();
        state.LoadCommand(MakeCmd("/file-a.txt"), _ => new[] { "a" });

        state.LoadCommand(MakeCmd("/file-b.txt"), _ => new[] { "b" });

        Assert.Equal("/file-b.txt", state.FilePath);
        Assert.Equal(new[] { "b" }, state.Lines);
    }

    [Fact]
    public void LoadCommand_DifferentPath_ResetsScrollOffsets()
    {
        var state = new SourcePanelState();
        var lines = Enumerable.Range(1, 20).Select(i => new string('x', 20)).ToArray();
        state.LoadCommand(MakeCmd("/file-a.txt"), _ => lines);

        // Scroll to non-zero offsets
        state.ScrollV(5);
        state.ScrollH(5);
        Assert.Equal(5, state.VScrollOffset);
        Assert.Equal(5, state.HScrollOffset);

        // Load a different file
        state.LoadCommand(MakeCmd("/file-b.txt"), _ => Enumerable.Range(1, 10).Select(i => new string('y', 10)).ToArray());

        // Offsets should be reset
        Assert.Equal(0, state.VScrollOffset);
        Assert.Equal(0, state.HScrollOffset);
    }

    // ── Lines never null ────────────────────────────────────────────────────

    [Fact]
    public void Lines_InitialState_IsEmptyNotNull()
    {
        var state = new SourcePanelState();

        Assert.NotNull(state.Lines);
        Assert.Empty(state.Lines);
    }

    // ── ScrollV ─────────────────────────────────────────────────────────────

    [Fact]
    public void ScrollV_PositiveDelta_IncreasesOffset()
    {
        var state = new SourcePanelState();
        state.LoadCommand(MakeCmd("/f.txt"), _ => new[] { "1", "2", "3", "4", "5" });

        state.ScrollV(2);

        Assert.Equal(2, state.VScrollOffset);
    }

    [Fact]
    public void ScrollV_PastEnd_ClampsToMaxIndex()
    {
        var state = new SourcePanelState();
        state.LoadCommand(MakeCmd("/f.txt"), _ => new[] { "1", "2", "3" });

        state.ScrollV(100);

        Assert.Equal(2, state.VScrollOffset);
    }

    [Fact]
    public void ScrollV_NegativeFromZero_ClampsToZero()
    {
        var state = new SourcePanelState();
        state.LoadCommand(MakeCmd("/f.txt"), _ => new[] { "1", "2", "3" });

        state.ScrollV(-10);

        Assert.Equal(0, state.VScrollOffset);
    }

    [Fact]
    public void ScrollV_NegativeDelta_DecreasesOffset()
    {
        var state = new SourcePanelState();
        state.LoadCommand(MakeCmd("/f.txt"), _ => new[] { "1", "2", "3", "4", "5" });
        state.ScrollV(3);

        state.ScrollV(-2);

        Assert.Equal(1, state.VScrollOffset);
    }

    [Fact]
    public void ScrollV_EmptyLines_RemainsZero()
    {
        var state = new SourcePanelState();

        state.ScrollV(5);

        Assert.Equal(0, state.VScrollOffset);
    }

    // ── ScrollH ─────────────────────────────────────────────────────────────

    [Fact]
    public void ScrollH_PositiveDelta_IncreasesOffset()
    {
        var state = new SourcePanelState();
        state.LoadCommand(MakeCmd("/f.txt"), _ => new[] { new string('x', 10) });

        state.ScrollH(3);

        Assert.Equal(3, state.HScrollOffset);
    }

    [Fact]
    public void ScrollH_PastMaxLineLength_ClampsToMax()
    {
        var state = new SourcePanelState();
        state.LoadCommand(MakeCmd("/f.txt"), _ => new[] { new string('x', 5) });

        state.ScrollH(100);

        Assert.Equal(4, state.HScrollOffset);
    }

    [Fact]
    public void ScrollH_NegativeFromZero_ClampsToZero()
    {
        var state = new SourcePanelState();
        state.LoadCommand(MakeCmd("/f.txt"), _ => new[] { "hello" });

        state.ScrollH(-10);

        Assert.Equal(0, state.HScrollOffset);
    }

    [Fact]
    public void ScrollH_EmptyLines_RemainsZero()
    {
        var state = new SourcePanelState();

        state.ScrollH(5);

        Assert.Equal(0, state.HScrollOffset);
    }

    // ── SyncToHighlight ──────────────────────────────────────────────────────

    [Fact]
    public void SyncToHighlight_CentresOnHighlightLine()
    {
        // HighlightLine=10 (1-based), visibleRows=5 → centre = line 10 → index 9
        // VScrollOffset = Clamp(9 - 5/2, 0, max) = Clamp(9 - 2, 0, ...) = 7
        var state = new SourcePanelState();
        var lines = Enumerable.Range(1, 20).Select(i => $"line {i}").ToArray();
        state.LoadCommand(MakeCmd("/f.txt", sourceLine: 10), _ => lines);

        state.SyncToHighlight(5);

        Assert.Equal(7, state.VScrollOffset);
    }

    [Fact]
    public void SyncToHighlight_HighlightLineNearTop_ClampsToZero()
    {
        var state = new SourcePanelState();
        var lines = Enumerable.Range(1, 20).Select(i => $"line {i}").ToArray();
        state.LoadCommand(MakeCmd("/f.txt", sourceLine: 1), _ => lines);

        state.SyncToHighlight(10);

        Assert.Equal(0, state.VScrollOffset);
    }

    [Fact]
    public void SyncToHighlight_HighlightLineNull_ResetsToZero()
    {
        var state = new SourcePanelState();
        var lines = Enumerable.Range(1, 20).Select(i => $"line {i}").ToArray();
        state.LoadCommand(MakeCmd("/f.txt"), _ => lines);
        state.ScrollV(5);

        state.SyncToHighlight(5);

        Assert.Equal(0, state.VScrollOffset);
    }

    [Fact]
    public void SyncToHighlight_HighlightLineNearBottom_ClampsToMax()
    {
        // 5 lines total, HighlightLine=5 (index 4), visibleRows=3
        // Clamp(4 - 1, 0, 4) = 3
        var state = new SourcePanelState();
        var lines = new[] { "a", "b", "c", "d", "e" };
        state.LoadCommand(MakeCmd("/f.txt", sourceLine: 5), _ => lines);

        state.SyncToHighlight(3);

        Assert.Equal(3, state.VScrollOffset);
    }
}

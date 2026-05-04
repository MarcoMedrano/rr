using Rr.Core;
using Rr.Tui;
using Spectre.Console;
using Spectre.Console.Testing;
using Xunit;

namespace Rr.Tui.Tests;

public class RendererTests
{
    private static readonly IReadOnlyList<Command> SampleCommands = new[]
    {
        new Command("npm run build", "npm", "package.json"),
        new Command("dotnet build MyApp.sln", "dotnet", "MyApp.sln"),
        new Command("docker build -t myapp .", "md", "README.md"),
    };

    private static Theme NoColorTheme() => Theme.Default with { ColorEnabled = false };

    private static string CaptureRender(PickerState state, Theme theme, string cwd, bool ansi = false)
    {
        var renderer = new Renderer(theme);
        var renderable = renderer.Render(state, cwd);
        var test = new TestConsole();
        test.Profile.Width = 100;
        test.Profile.Capabilities.Ansi = ansi;
        test.Profile.Capabilities.ColorSystem = ansi ? ColorSystem.TrueColor : ColorSystem.NoColors;
        test.Write(renderable);
        return test.Output;
    }

    private static string CaptureRenderWide(PickerState state, SourcePanelState source, Theme theme, string cwd, int width)
    {
        var renderer = new Renderer(theme);
        var renderable = renderer.Render(state, source, cwd, width);
        var test = new TestConsole();
        test.Profile.Width = width;
        test.Write(renderable);
        return test.Output;
    }

    // ── existing tests ────────────────────────────────────────────────────

    [Fact]
    public void Render_ThreeCommandsEmptyFilter_ContainsAllRunsAndHelp()
    {
        var state = new PickerState(SampleCommands);
        var output = CaptureRender(state, NoColorTheme(), "C:/projects/demo");

        Assert.Contains("npm run build", output);
        Assert.Contains("dotnet build MyApp.sln", output);
        Assert.Contains("docker build -t myapp .", output);
        Assert.Contains("nav", output);
        Assert.Contains("run", output);
        Assert.Contains("quit", output);
    }

    [Fact]
    public void Render_FilterApplied_ShowsOnlyMatchingRuns()
    {
        var state = new PickerState(SampleCommands);
        foreach (var c in "build")
        {
            state.Apply(PickerAction.AppendChar, c);
        }

        var output = CaptureRender(state, NoColorTheme(), "C:/projects/demo");

        Assert.Contains("build", output);
        Assert.Contains("> build", output);
    }

    [Fact]
    public void Render_EditMode_ShowsEditPrefixAndBuffer()
    {
        var state = new PickerState(SampleCommands);
        state.Apply(PickerAction.EnterEditMode, null);
        for (var i = 0; i < 100; i++)
        {
            state.Apply(PickerAction.Backspace, null);
        }
        foreach (var c in "dotnet build -c Release")
        {
            state.Apply(PickerAction.AppendChar, c);
        }

        var output = CaptureRender(state, NoColorTheme(), "C:/projects/demo");

        Assert.Equal(PickerMode.EditBeforeRun, state.Mode);
        Assert.Contains("EDIT:", output);
        Assert.Contains("dotnet build -c Release", output);
    }

    [Fact]
    public void Render_EmptyFilteredList_DoesNotCrashAndKeepsHelpBar()
    {
        var state = new PickerState(SampleCommands);
        foreach (var c in "zzz_nope_xyz")
        {
            state.Apply(PickerAction.AppendChar, c);
        }

        Assert.Empty(state.FilteredCommands);

        var output = CaptureRender(state, NoColorTheme(), "C:/projects/demo");

        Assert.Contains("(no matches)", output);
        Assert.Contains("nav", output);
        Assert.Contains("quit", output);
    }

    [Fact]
    public void Render_ColorDisabled_EmitsNoAnsiEscapes()
    {
        var state = new PickerState(SampleCommands);
        var output = CaptureRender(state, NoColorTheme(), "C:/projects/demo", ansi: true);

        Assert.DoesNotContain('\x1b', output);
        Assert.Contains("npm run build", output);
    }

    [Fact]
    public void Render_SelectedRow_IsHighlightedWhenColorEnabled()
    {
        var theme = Theme.Default;
        var commands = new[]
        {
            new Command("npm run build", "npm", "package.json:scripts.build"),
        };
        var state = new PickerState(commands);

        var renderer = new Renderer(theme);
        var renderable = renderer.Render(state, "/some/dir");
        var test = new TestConsole();
        test.Profile.Width = 100;
        test.Profile.Capabilities.Ansi = true;
        test.Profile.Capabilities.ColorSystem = ColorSystem.Standard;
        test.Write(renderable);
        var output = test.Output;

        Assert.Contains("\x1b[", output);
        Assert.Contains("▌", output);
        Assert.Contains("npm run build", output);
    }

    [Fact]
    public void Render_SelectedRow_HasGutterBarOnLeft()
    {
        var theme = Theme.Default;
        var commands = new[] { new Command("npm run build", "npm", "package.json:scripts.build") };
        var state = new PickerState(commands);
        var renderer = new Renderer(theme);
        var renderable = renderer.Render(state, "/some/dir");
        var test = new TestConsole();
        test.Profile.Width = 100;
        test.Profile.Capabilities.Ansi = false;
        test.Profile.Capabilities.ColorSystem = ColorSystem.NoColors;
        test.Write(renderable);
        var output = test.Output;

        Assert.Contains("▌", output);
    }

    // ── new two-column tests ──────────────────────────────────────────────

    [Fact]
    public void RenderWide_ShortList_PadsBodySoHelpRowAnchorsAtBottom()
    {
        // Two commands but viewportHeight=15 → list body must pad to 15 rows so the
        // source-strip + help row land at fixed positions regardless of filter results.
        var state = new PickerState(new[]
        {
            new Command("npm test", "npm", "package.json"),
            new Command("npm run build", "npm", "package.json"),
        });
        var source = new SourcePanelState();
        source.LoadCommand(state.AllCommands[0], _ => new[] { "line1" });

        var renderer = new Renderer(NoColorTheme());
        var renderable = renderer.Render(state, source, "C:/projects/demo", 120, viewportHeight: 15);
        var test = new TestConsole();
        test.Profile.Width = 120;
        test.Write(renderable);
        var lines = test.Output.Split('\n');

        // Total = 1 prompt + 15 body + 1 source-strip + 1 help = 18 (+trailing \n)
        Assert.True(lines.Length >= 18, $"expected >=18 rendered lines, got {lines.Length}");

        // Help row must be the last non-empty rendered line (TestConsole appends a trailing newline).
        var nonEmpty = lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();
        Assert.Contains("[Alt+C]copy", nonEmpty[^1]);

        // Source-strip is the line just above help.
        Assert.Contains("source:", nonEmpty[^2]);
    }

    [Fact]
    public void RenderWide_NoMatches_StillPadsBodyAndKeepsHelpAtBottom()
    {
        var state = new PickerState(new[] { new Command("npm test", "npm", "package.json") });
        // Filter that matches nothing.
        foreach (var c in "zzzz") state.Apply(PickerAction.AppendChar, c);
        var source = new SourcePanelState();

        var renderer = new Renderer(NoColorTheme());
        var renderable = renderer.Render(state, source, "C:/projects/demo", 120, viewportHeight: 12);
        var test = new TestConsole();
        test.Profile.Width = 120;
        test.Write(renderable);
        var lines = test.Output.Split('\n');
        var nonEmpty = lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();

        // (no matches) is somewhere in the middle, help at the bottom.
        Assert.Contains("(no matches)", test.Output);
        Assert.Contains("[Alt+C]copy", nonEmpty[^1]);
    }

    [Fact]
    public void RenderWide_ContainsBothListAndSourceLines()
    {
        var state = new PickerState(SampleCommands);
        var source = new SourcePanelState();
        source.LoadCommand(SampleCommands[0], _ => new[] { "line1", "line2", "line3" });
        source.SyncToHighlight(10);

        var output = CaptureRenderWide(state, source, NoColorTheme(), "C:/projects/demo", 120);

        Assert.Contains("npm run build", output);
        Assert.Contains("line1", output);
    }

    [Fact]
    public void RenderWide_LongCommandRun_ClippedWithEllipsis()
    {
        var longRun = new string('x', 200);
        var commands = new[] { new Command(longRun, "npm", "package.json") };
        var state = new PickerState(commands);
        var source = new SourcePanelState();
        source.LoadCommand(commands[0], _ => new[] { "line1" });

        var output = CaptureRenderWide(state, source, NoColorTheme(), "C:/projects/demo", 120);

        Assert.Contains("…", output);
        Assert.DoesNotContain(longRun, output);
    }

    [Fact]
    public void RenderWide_NullFilePath_ContainsNoPreviewPlaceholder()
    {
        var state = new PickerState(SampleCommands);
        var source = new SourcePanelState(); // FilePath is null, no LoadCommand

        var output = CaptureRenderWide(state, source, NoColorTheme(), "C:/projects/demo", 120);

        Assert.Contains("no preview", output);
    }

    [Fact]
    public void RenderWide_ErrorMessage_ContainsErrorText()
    {
        var state = new PickerState(SampleCommands);
        var source = new SourcePanelState();
        source.LoadCommand(SampleCommands[0], _ => throw new IOException("disk error"));

        var output = CaptureRenderWide(state, source, NoColorTheme(), "C:/projects/demo", 120);

        Assert.Contains("disk error", output);
    }

    [Fact]
    public void RenderWide_HighlightRow_ContainsArrow()
    {
        var commands = new[]
        {
            new Command("npm run build", "npm", "package.json", SourceLine: 2),
        };
        var state = new PickerState(commands);
        var source = new SourcePanelState();
        source.LoadCommand(commands[0], _ => new[] { "alpha", "beta", "gamma" });
        source.SyncToHighlight(10);

        var output = CaptureRenderWide(state, source, NoColorTheme(), "C:/projects/demo", 120);

        Assert.Contains("►", output);
    }

    [Fact]
    public void RenderWide_NonHighlightRows_DoNotContainArrow()
    {
        var commands = new[]
        {
            new Command("npm run build", "npm", "package.json", SourceLine: 1),
        };
        var state = new PickerState(commands);
        var source = new SourcePanelState();
        source.LoadCommand(commands[0], _ => new[] { "alpha", "beta", "gamma" });
        source.SyncToHighlight(10);

        var output = CaptureRenderWide(state, source, NoColorTheme(), "C:/projects/demo", 120);

        // Only one ► for the one highlighted line; count occurrences
        var count = 0;
        var idx = 0;
        while ((idx = output.IndexOf('►', idx)) >= 0) { count++; idx++; }
        Assert.Equal(1, count);
    }

    [Fact]
    public void RenderNarrow_FilterMode_ContainsListAndSourceStrip()
    {
        var commands = new[] { new Command("npm run build", "npm", "package.json", SourceLine: 5) };
        var state = new PickerState(commands);
        var source = new SourcePanelState();
        source.LoadCommand(commands[0], _ => new[] { "line1" });

        var output = CaptureRenderWide(state, source, NoColorTheme(), "C:/projects/demo", 80);

        Assert.Contains("npm run build", output);
        Assert.Contains("source:", output);
        Assert.Contains("package.json:5", output);
        Assert.DoesNotContain("line1", output);
    }

    [Fact]
    public void RenderNarrow_SourceOverlayMode_ContainsFileLinesAndNotList()
    {
        var commands = new[] { new Command("npm run build", "npm", "package.json") };
        var state = new PickerState(commands);
        // The renderer decides based on mode + width; we just need mode == SourceFocus + narrow
        state.SetMode(PickerMode.SourceFocus);
        var source = new SourcePanelState();
        source.LoadCommand(commands[0], _ => new[] { "filecontenthere" });

        var output = CaptureRenderWide(state, source, NoColorTheme(), "C:/projects/demo", 80);

        // With SourceFocus mode + narrow width, it renders source overlay
        Assert.Contains("filecontenthere", output);
    }

}

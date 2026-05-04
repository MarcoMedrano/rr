using Rr.Core;
using Rr.Detectors;
using Rr.Detectors.Builtin;
using Xunit;

namespace Rr.Detectors.Tests.Builtin;

public sealed class MarkdownDetectorTests
{
    private static string Fixture(string name)
    {
        var path = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "fixtures", name));
        Assert.True(Directory.Exists(path), $"Fixture missing: {path}");
        return path;
    }

    private static WorkspaceContext BuildContext(string fixtureDir, RrConfig? config = null)
    {
        var files = new WorkspaceScanner().Scan(fixtureDir);
        return new WorkspaceContext(fixtureDir, files, config ?? RrConfig.Empty);
    }

    // Resolves the 1-based line number of the first line whose trimmed
    // content equals `needle`. Decouples assertions from fixture layout.
    private static int LineOf(string path, string needle)
    {
        var lines = File.ReadAllLines(path);
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].Trim() == needle)
            {
                return i + 1;
            }
        }
        Assert.Fail($"Could not find line '{needle}' in {path}.");
        return -1;
    }

    // Detects against the canonical `markdown` fixture and returns
    // (commands, README.md path). Shared by five fixture-driven scenarios.
    private static (List<Command> Commands, string Readme) DetectMarkdownFixture()
    {
        var dir = Fixture("markdown");
        var ctx = BuildContext(dir);
        var detector = new MarkdownDetector(RrConfig.Empty);
        return (detector.Detect(ctx).ToList(), Path.Combine(dir, "README.md"));
    }

    [Fact]
    public void Detect_BashBlockWithTwoCommands_EmitsTwoCommands()
    {
        var (commands, readme) = DetectMarkdownFixture();
        var buildLine = LineOf(readme, "npm run build");
        var testLine = LineOf(readme, "npm run test");

        Assert.Contains(commands, c =>
            c.Run == "npm run build" && c.Tag == "md" &&
            c.Source == "README.md" &&
            c.SourceLine == buildLine &&
            c.Priority == CommandPriorities.Default);
        Assert.Contains(commands, c =>
            c.Run == "npm run test" && c.Tag == "md" &&
            c.Source == "README.md" &&
            c.SourceLine == testLine &&
            c.Priority == CommandPriorities.Default);
    }

    [Fact]
    public void Detect_PwshBlockWithBackslashContinuation_EmitsJoinedCommand()
    {
        var (commands, readme) = DetectMarkdownFixture();
        var continuationLine = LineOf(readme, "Get-ChildItem \\");

        // Continuation join rule: TrimEnd(head) + " " + TrimStart(next). The
        // next line's leading indent is dropped so the join produces a single
        // space between "Get-ChildItem" and "-Force", matching shell behavior.
        Assert.Contains(commands, c =>
            c.Run == "Get-ChildItem -Force" && c.Tag == "md" &&
            c.Source == "README.md" &&
            c.SourceLine == continuationLine &&
            c.Priority == CommandPriorities.Default);
    }

    [Fact]
    public void Detect_TextBlock_IsIgnored()
    {
        var (commands, _) = DetectMarkdownFixture();

        Assert.DoesNotContain(commands, c =>
            c.Run.Contains("ignore me", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Detect_DollarPromptStripped()
    {
        var (commands, readme) = DetectMarkdownFixture();
        var promptLine = LineOf(readme, "$ npm install");

        Assert.Contains(commands, c =>
            c.Run == "npm install" && c.Tag == "md" &&
            c.Source == "README.md" &&
            c.SourceLine == promptLine);
    }

    [Fact]
    public void Detect_CommentLine_Skipped()
    {
        var (commands, _) = DetectMarkdownFixture();

        Assert.DoesNotContain(commands, c =>
            c.Run.StartsWith("#") ||
            c.Run.Contains("comment in a runnable block", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Detect_GreaterThanPromptStripped()
    {
        var (commands, readme) = DetectMarkdownFixture();
        var promptLine = LineOf(readme, "> echo hello");

        Assert.Contains(commands, c =>
            c.Run == "echo hello" && c.Tag == "md" &&
            c.Source == "README.md" &&
            c.SourceLine == promptLine);
    }

    [Fact]
    public void Detect_MultipleMarkdownFiles_EmitsCommandsFromBoth()
    {
        var dir = Fixture("markdown-multi");
        var ctx = BuildContext(dir);
        var detector = new MarkdownDetector(RrConfig.Empty);

        var commands = detector.Detect(ctx).ToList();

        Assert.Contains(commands, c =>
            c.Run == "echo from-A" && c.Tag == "md" &&
            c.Source == "A.md" &&
            c.SourceLine != null);
        Assert.Contains(commands, c =>
            c.Run == "echo from-B" && c.Tag == "md" &&
            c.Source == "B.md" &&
            c.SourceLine != null);
    }

    [Fact]
    public void Detect_FileLargerThanOneMegabyte_Skipped()
    {
        var dir = Fixture("markdown-large");
        var bigPath = Path.Combine(dir, "big.md");

        // Build a >1 MB markdown file with a runnable bash block at the top.
        // The block's command would otherwise be emitted; we expect it skipped.
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("# Big");
        sb.AppendLine();
        sb.AppendLine("```bash");
        sb.AppendLine("echo big");
        sb.AppendLine("```");
        // Pad with prose to push past 1 MB (1.05 MB).
        var padLine = new string('x', 256) + "\n";
        var targetBytes = (1024L * 1024L) + (50L * 1024L);
        while (sb.Length < targetBytes)
        {
            sb.Append(padLine);
        }
        File.WriteAllText(bigPath, sb.ToString());

        try
        {
            var ctx = BuildContext(dir);
            var detector = new MarkdownDetector(RrConfig.Empty);

            var commands = detector.Detect(ctx).ToList();

            Assert.DoesNotContain(commands, c => c.Source == "big.md");
        }
        finally
        {
            try { File.Delete(bigPath); } catch { /* best effort */ }
        }
    }

    [Fact]
    public void Detect_DisabledViaConfig_ReturnsEmpty()
    {
        var toggles = new Dictionary<string, DetectorToggle>
        {
            ["md"] = new DetectorToggle(Enabled: false),
        };
        var config = RrConfig.Empty with { BuiltinToggles = toggles };

        var ctx = BuildContext(Fixture("markdown"), config);
        var detector = new MarkdownDetector(config);

        var commands = detector.Detect(ctx).ToList();

        Assert.False(detector.Enabled);
        Assert.Empty(commands);
    }
}

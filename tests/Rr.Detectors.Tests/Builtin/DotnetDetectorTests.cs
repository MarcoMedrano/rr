using Rr.Core;
using Rr.Detectors;
using Rr.Detectors.Builtin;
using Xunit;

namespace Rr.Detectors.Tests.Builtin;

public sealed class DotnetDetectorTests
{
    /// <summary>
    /// Resolves a fixture directory under <c>tests/fixtures/&lt;name&gt;</c>.
    /// Tests run from the test project's bin folder
    /// (<c>tests/Rr.Detectors.Tests/bin/&lt;cfg&gt;/&lt;tfm&gt;/</c>), so we walk
    /// up four levels back to <c>tests/</c> and then into <c>fixtures</c>.
    /// </summary>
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

    [Fact]
    public void Detect_SlnOnly_EmitsBuildTestRestoreForSolution()
    {
        var ctx = BuildContext(Fixture("dotnet-sln-only"));
        var detector = new DotnetDetector(RrConfig.Empty);

        var commands = detector.Detect(ctx).ToList();

        Assert.Equal(3, commands.Count);
        Assert.Contains(commands, c =>
            c.Run == "dotnet build \"MyApp.sln\"" && c.Tag == "dotnet" &&
            c.Source == "MyApp.sln" && c.Priority == 10);
        Assert.Contains(commands, c =>
            c.Run == "dotnet test \"MyApp.sln\"" && c.Tag == "dotnet" &&
            c.Source == "MyApp.sln" && c.Priority == 9);
        Assert.Contains(commands, c =>
            c.Run == "dotnet restore \"MyApp.sln\"" && c.Tag == "dotnet" &&
            c.Source == "MyApp.sln" && c.Priority == 5);
    }

    [Fact]
    public void Detect_ExeProject_EmitsBuildTestRestoreAndRun()
    {
        var ctx = BuildContext(Fixture("dotnet-app"));
        var detector = new DotnetDetector(RrConfig.Empty);

        var commands = detector.Detect(ctx).ToList();

        Assert.Equal(4, commands.Count);
        Assert.Contains(commands, c =>
            c.Run == "dotnet build \"App.csproj\"" && c.Tag == "dotnet" &&
            c.Source == "App.csproj" && c.Priority == 8);
        Assert.Contains(commands, c =>
            c.Run == "dotnet test \"App.csproj\"" && c.Tag == "dotnet" &&
            c.Source == "App.csproj" && c.Priority == 7);
        Assert.Contains(commands, c =>
            c.Run == "dotnet restore \"App.csproj\"" && c.Tag == "dotnet" &&
            c.Source == "App.csproj" && c.Priority == 4);
        Assert.Contains(commands, c =>
            c.Run == "dotnet run --project \"App.csproj\"" && c.Tag == "dotnet" &&
            c.Source == "App.csproj" && c.Priority == 9);
    }

    [Fact]
    public void Detect_LibraryProject_NoRunCommand()
    {
        var ctx = BuildContext(Fixture("dotnet-lib"));
        var detector = new DotnetDetector(RrConfig.Empty);

        var commands = detector.Detect(ctx).ToList();

        Assert.Equal(3, commands.Count);
        Assert.Contains(commands, c =>
            c.Run == "dotnet build \"Lib.csproj\"" && c.Priority == 8);
        Assert.Contains(commands, c =>
            c.Run == "dotnet test \"Lib.csproj\"" && c.Priority == 7);
        Assert.Contains(commands, c =>
            c.Run == "dotnet restore \"Lib.csproj\"" && c.Priority == 4);
        Assert.DoesNotContain(commands, c => c.Run.StartsWith("dotnet run"));
    }

    [Fact]
    public void Detect_SlnWithExeAndLibProjects_EmitsAllCommands()
    {
        var ctx = BuildContext(Fixture("dotnet-sln"));
        var detector = new DotnetDetector(RrConfig.Empty);

        var commands = detector.Detect(ctx).ToList();

        // 3 (sln) + 4 (App exe) + 3 (Lib) = 10
        Assert.Equal(10, commands.Count);

        // Solution
        Assert.Contains(commands, c => c.Run == "dotnet build \"MyApp.sln\"" && c.Priority == 10);
        Assert.Contains(commands, c => c.Run == "dotnet test \"MyApp.sln\"" && c.Priority == 9);
        Assert.Contains(commands, c => c.Run == "dotnet restore \"MyApp.sln\"" && c.Priority == 5);

        // App.csproj (exe)
        Assert.Contains(commands, c => c.Run == "dotnet build \"App.csproj\"" && c.Priority == 8);
        Assert.Contains(commands, c => c.Run == "dotnet test \"App.csproj\"" && c.Priority == 7);
        Assert.Contains(commands, c => c.Run == "dotnet restore \"App.csproj\"" && c.Priority == 4);
        Assert.Contains(commands, c => c.Run == "dotnet run --project \"App.csproj\"" && c.Priority == 9);

        // Lib.csproj (library)
        Assert.Contains(commands, c => c.Run == "dotnet build \"Lib.csproj\"" && c.Priority == 8);
        Assert.Contains(commands, c => c.Run == "dotnet test \"Lib.csproj\"" && c.Priority == 7);
        Assert.Contains(commands, c => c.Run == "dotnet restore \"Lib.csproj\"" && c.Priority == 4);
    }

    [Fact]
    public void Detect_NoProjectFiles_ReturnsEmpty()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rr-dotnet-empty-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var ctx = BuildContext(dir);
            var detector = new DotnetDetector(RrConfig.Empty);

            var commands = detector.Detect(ctx).ToList();

            Assert.Empty(commands);
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { /* best effort */ }
        }
    }

    [Fact]
    public void Detect_MalformedProjectXml_SkipsBadProjectButProcessesGood()
    {
        var ctx = BuildContext(Fixture("dotnet-malformed"));
        var detector = new DotnetDetector(RrConfig.Empty);

        var commands = detector.Detect(ctx).ToList();

        // Only Good.csproj contributes its 3 commands; Bad.csproj is skipped.
        Assert.Equal(3, commands.Count);
        Assert.All(commands, c => Assert.Equal("Good.csproj", c.Source));
        Assert.Contains(commands, c => c.Run == "dotnet build \"Good.csproj\"" && c.Priority == 8);
        Assert.Contains(commands, c => c.Run == "dotnet test \"Good.csproj\"" && c.Priority == 7);
        Assert.Contains(commands, c => c.Run == "dotnet restore \"Good.csproj\"" && c.Priority == 4);
    }

    [Fact]
    public void Detect_DisabledViaConfig_ReturnsEmpty()
    {
        var toggles = new Dictionary<string, DetectorToggle>
        {
            ["dotnet"] = new DetectorToggle(Enabled: false),
        };
        var config = RrConfig.Empty with { BuiltinToggles = toggles };

        var ctx = BuildContext(Fixture("dotnet-sln"), config);
        var detector = new DotnetDetector(config);

        var commands = detector.Detect(ctx).ToList();

        Assert.False(detector.Enabled);
        Assert.Empty(commands);
    }

    [Fact]
    public void Detect_ExeProject_RunCommandHasSourceLine()
    {
        var ctx = BuildContext(Fixture("dotnet-app"));
        var detector = new DotnetDetector(RrConfig.Empty);

        var commands = detector.Detect(ctx).ToList();

        var runCmd = commands.Single(c => c.Run == "dotnet run --project \"App.csproj\"");
        Assert.Equal(3, runCmd.SourceLine);
    }

    [Fact]
    public void Detect_ExeProject_NonRunCommandsHaveNullSourceLine()
    {
        var ctx = BuildContext(Fixture("dotnet-app"));
        var detector = new DotnetDetector(RrConfig.Empty);

        var commands = detector.Detect(ctx).ToList();

        Assert.Null(commands.Single(c => c.Run == "dotnet build \"App.csproj\"").SourceLine);
        Assert.Null(commands.Single(c => c.Run == "dotnet test \"App.csproj\"").SourceLine);
        Assert.Null(commands.Single(c => c.Run == "dotnet restore \"App.csproj\"").SourceLine);
    }

    [Fact]
    public void Detect_SlnOnly_CommandsHaveNullSourceLine()
    {
        var ctx = BuildContext(Fixture("dotnet-sln-only"));
        var detector = new DotnetDetector(RrConfig.Empty);

        var commands = detector.Detect(ctx).ToList();

        Assert.All(commands, c => Assert.Null(c.SourceLine));
    }
}

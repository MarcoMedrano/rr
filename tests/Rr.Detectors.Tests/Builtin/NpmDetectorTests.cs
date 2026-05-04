using System.Text.Json;
using Rr.Core;
using Rr.Detectors;
using Rr.Detectors.Builtin;
using Xunit;

namespace Rr.Detectors.Tests.Builtin;

public sealed class NpmDetectorTests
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
    public void Detect_NpmBasic_EmitsScriptsPlusInstallAndCi()
    {
        var ctx = BuildContext(Fixture("npm-basic"));
        var detector = new NpmDetector(RrConfig.Empty);

        var commands = detector.Detect(ctx).ToList();

        Assert.Equal(5, commands.Count);

        // Scripts (Priority 10) — order depends on insertion in the JSON parser,
        // so assert via Contains rather than positional equality.
        Assert.Contains(commands, c =>
            c.Run == "npm run dev" && c.Tag == "npm" &&
            c.Source == "package.json" && c.Priority == 10 && c.SourceLine == 5);
        Assert.Contains(commands, c =>
            c.Run == "npm run build" && c.Tag == "npm" &&
            c.Source == "package.json" && c.Priority == 10 && c.SourceLine == 6);
        Assert.Contains(commands, c =>
            c.Run == "npm run test" && c.Tag == "npm" &&
            c.Source == "package.json" && c.Priority == 10 && c.SourceLine == 7);

        // npm install (Priority 5) — no SourceLine
        Assert.Contains(commands, c =>
            c.Run == "npm install" && c.Tag == "npm" &&
            c.Source == "package.json" && c.Priority == 5 && c.SourceLine == null);

        // npm ci (Priority 5) because lockfile is present — no SourceLine
        Assert.Contains(commands, c =>
            c.Run == "npm ci" && c.Tag == "npm" &&
            c.Source == "package.json" && c.Priority == 5 && c.SourceLine == null);
    }

    [Fact]
    public void Detect_NpmNoLock_NoScripts_EmitsOnlyNpmInstall()
    {
        var ctx = BuildContext(Fixture("npm-no-lock"));
        var detector = new NpmDetector(RrConfig.Empty);

        var commands = detector.Detect(ctx).ToList();

        var only = Assert.Single(commands);
        Assert.Equal("npm install", only.Run);
        Assert.Equal("npm", only.Tag);
        Assert.Equal("package.json", only.Source);
        Assert.Equal(5, only.Priority);
        Assert.Null(only.SourceLine);
    }

    [Fact]
    public void Detect_NoPackageJson_ReturnsEmpty()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rr-npm-empty-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var ctx = BuildContext(dir);
            var detector = new NpmDetector(RrConfig.Empty);

            var commands = detector.Detect(ctx).ToList();

            Assert.Empty(commands);
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { /* best effort */ }
        }
    }

    [Fact]
    public void Detect_MalformedPackageJson_ThrowsJsonException()
    {
        var ctx = BuildContext(Fixture("npm-malformed"));
        var detector = new NpmDetector(RrConfig.Empty);

        // Force enumeration in case Detect uses deferred execution.
        Assert.Throws<JsonException>(() => detector.Detect(ctx).ToList());
    }

    [Fact]
    public void Detect_PackageJsonReadFails_PropagatesIOException()
    {
        // Construct a context whose package.json points at a path that
        // does not exist on disk. File.ReadAllText should raise
        // FileNotFoundException, which derives from IOException.
        var dir = Path.Combine(Path.GetTempPath(), "rr-npm-missing-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var missingPath = Path.Combine(dir, "package.json");
            var files = new List<FileEntry>
            {
                new FileEntry(
                    Name: "package.json",
                    FullPath: missingPath,
                    Size: 0,
                    IsDirectory: false),
            };
            var ctx = new WorkspaceContext(dir, files, RrConfig.Empty);
            var detector = new NpmDetector(RrConfig.Empty);

            var ex = Assert.Throws<FileNotFoundException>(() => detector.Detect(ctx).ToList());
            Assert.IsAssignableFrom<IOException>(ex);
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { /* best effort */ }
        }
    }

    [Fact]
    public void Detect_DisabledViaConfig_ReturnsEmpty()
    {
        var toggles = new Dictionary<string, DetectorToggle>
        {
            ["npm"] = new DetectorToggle(Enabled: false),
        };
        var config = RrConfig.Empty with { BuiltinToggles = toggles };

        var ctx = BuildContext(Fixture("npm-basic"), config);
        var detector = new NpmDetector(config);

        var commands = detector.Detect(ctx).ToList();

        Assert.False(detector.Enabled);
        Assert.Empty(commands);
    }

    [Fact]
    public void FindKeyLine_KeyOnLine1_Returns1()
    {
        var json = "\"build\": \"tsc\"";
        var line = NpmDetector.FindKeyLineForTest("build", json);
        Assert.Equal(1, line);
    }

    [Fact]
    public void FindKeyLine_KeyNotFound_ReturnsNull()
    {
        var json = "{\n  \"scripts\": {\n    \"dev\": \"node\"\n  }\n}";
        var line = NpmDetector.FindKeyLineForTest("missing", json);
        Assert.Null(line);
    }
}

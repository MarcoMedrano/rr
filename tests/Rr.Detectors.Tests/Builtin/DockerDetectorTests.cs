using Rr.Core;
using Rr.Detectors;
using Rr.Detectors.Builtin;
using Xunit;

namespace Rr.Detectors.Tests.Builtin;

public sealed class DockerDetectorTests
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

    [Fact]
    public void Detect_DockerfileAndCompose_EmitsBuildPlusFiveCompose()
    {
        var dir = Fixture("docker");
        var ctx = BuildContext(dir);
        var detector = new DockerDetector(RrConfig.Empty);

        var commands = detector.Detect(ctx).ToList();

        Assert.Equal(6, commands.Count);

        var dirNameLower = Path.GetFileName(dir).ToLowerInvariant();

        // Build command from Dockerfile
        Assert.Contains(commands, c =>
            c.Run == $"docker build -t {dirNameLower} ." &&
            c.Tag == "docker" &&
            c.Source == "Dockerfile" &&
            c.Priority == 8);

        // Compose commands sourced from compose.yml
        Assert.Contains(commands, c =>
            c.Run == "docker compose up -d" && c.Tag == "docker" &&
            c.Source == "compose.yml" && c.Priority == 11);
        Assert.Contains(commands, c =>
            c.Run == "docker compose up" && c.Tag == "docker" &&
            c.Source == "compose.yml" && c.Priority == CommandPriorities.Script);
        Assert.Contains(commands, c =>
            c.Run == "docker compose down" && c.Tag == "docker" &&
            c.Source == "compose.yml" && c.Priority == 9);
        Assert.Contains(commands, c =>
            c.Run == "docker compose logs -f" && c.Tag == "docker" &&
            c.Source == "compose.yml" && c.Priority == 8);
        Assert.Contains(commands, c =>
            c.Run == "docker compose ps" && c.Tag == "docker" &&
            c.Source == "compose.yml" && c.Priority == 7);

        // All Docker commands should have SourceLine == null (line numbers not tracked)
        Assert.All(commands, c => Assert.Null(c.SourceLine));
    }

    [Fact]
    public void Detect_LegacyDockerComposeYaml_EmitsFiveComposeCommands()
    {
        var ctx = BuildContext(Fixture("docker-legacy"));
        var detector = new DockerDetector(RrConfig.Empty);

        var commands = detector.Detect(ctx).ToList();

        Assert.Equal(5, commands.Count);
        Assert.All(commands, c =>
        {
            Assert.Equal("docker", c.Tag);
            Assert.Equal("docker-compose.yaml", c.Source);
        });
        Assert.DoesNotContain(commands, c => c.Run.StartsWith("docker build", StringComparison.Ordinal));

        Assert.Contains(commands, c => c.Run == "docker compose up -d" && c.Priority == 11);
        Assert.Contains(commands, c => c.Run == "docker compose up" && c.Priority == CommandPriorities.Script);
        Assert.Contains(commands, c => c.Run == "docker compose down" && c.Priority == 9);
        Assert.Contains(commands, c => c.Run == "docker compose logs -f" && c.Priority == 8);
        Assert.Contains(commands, c => c.Run == "docker compose ps" && c.Priority == 7);

        // All Docker commands should have SourceLine == null (line numbers not tracked)
        Assert.All(commands, c => Assert.Null(c.SourceLine));
    }

    [Fact]
    public void Detect_BothComposeFiles_PrefersComposeYml()
    {
        var ctx = BuildContext(Fixture("docker-both"));
        var detector = new DockerDetector(RrConfig.Empty);

        var commands = detector.Detect(ctx).ToList();

        Assert.Equal(5, commands.Count);
        Assert.All(commands, c =>
        {
            Assert.Equal("compose.yml", c.Source);
            Assert.Null(c.SourceLine);
        });
    }

    [Fact]
    public void Detect_NoDockerFiles_ReturnsEmpty()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rr-docker-empty-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var ctx = BuildContext(dir);
            var detector = new DockerDetector(RrConfig.Empty);

            var commands = detector.Detect(ctx).ToList();

            Assert.Empty(commands);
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
            ["docker"] = new DetectorToggle(Enabled: false),
        };
        var config = RrConfig.Empty with { BuiltinToggles = toggles };

        var ctx = BuildContext(Fixture("docker"), config);
        var detector = new DockerDetector(config);

        var commands = detector.Detect(ctx).ToList();

        Assert.False(detector.Enabled);
        Assert.Empty(commands);
    }
}

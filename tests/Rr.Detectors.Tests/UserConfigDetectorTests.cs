using Rr.Core;
using Rr.Detectors;
using Xunit;

namespace Rr.Detectors.Tests;

public sealed class UserConfigDetectorTests
{
    private static string CreateTempDir()
    {
        var dir = Path.Combine(
            Path.GetTempPath(),
            "rr-userconfig-" + Path.GetRandomFileName());
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static WorkspaceContext BuildContext(string dir)
    {
        var files = new WorkspaceScanner().Scan(dir);
        return new WorkspaceContext(dir, files, RrConfig.Empty);
    }

    [Fact]
    public void Detect_SingleFileSingleCommandNoTemplating_EmitsOneCommand()
    {
        var dir = CreateTempDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "main.tf"), "# terraform stub\n");

            var spec = new UserDetectorConfig(
                Match: "*.tf",
                Tag: "tf",
                Commands: new[] { "terraform plan" });
            var detector = new UserConfigDetector(spec);
            var ctx = BuildContext(dir);

            var commands = detector.Detect(ctx).ToList();

            Assert.Equal("tf", detector.Tag);
            Assert.True(detector.Enabled);
            var cmd = Assert.Single(commands);
            Assert.Equal("terraform plan", cmd.Run);
            Assert.Equal("tf", cmd.Tag);
            Assert.Equal("main.tf", cmd.Source);
            Assert.Null(cmd.SourceLine);
            Assert.Equal(CommandPriorities.Default, cmd.Priority);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Detect_TemplatingExpansion_SubstitutesFilePath()
    {
        var dir = CreateTempDir();
        try
        {
            var path = Path.Combine(dir, "main.tf");
            File.WriteAllText(path, "# terraform stub\n");

            var spec = new UserDetectorConfig(
                Match: "*.tf",
                Tag: "tf",
                Commands: new[] { "echo ${file}" });
            var detector = new UserConfigDetector(spec);
            var ctx = BuildContext(dir);

            var commands = detector.Detect(ctx).ToList();

            var cmd = Assert.Single(commands);
            var fullPath = Path.GetFullPath(path);
            Assert.Equal($"echo '{fullPath}'", cmd.Run);
            Assert.Equal("main.tf", cmd.Source);
            Assert.Null(cmd.SourceLine);
            Assert.Equal("tf", cmd.Tag);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Detect_NoFileMatches_ReturnsEmpty()
    {
        var dir = CreateTempDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "main.tf"), "# terraform stub\n");

            var spec = new UserDetectorConfig(
                Match: "*.unmatched",
                Tag: "x",
                Commands: new[] { "echo nope" });
            var detector = new UserConfigDetector(spec);
            var ctx = BuildContext(dir);

            var commands = detector.Detect(ctx).ToList();

            Assert.Empty(commands);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Detect_MultipleFilesMultipleTemplates_EmitsCartesianProduct()
    {
        var dir = CreateTempDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "main.tf"), "# main\n");
            File.WriteAllText(Path.Combine(dir, "secondary.tf"), "# secondary\n");

            var spec = new UserDetectorConfig(
                Match: "*.tf",
                Tag: "tf",
                Commands: new[] { "terraform plan", "terraform apply" });
            var detector = new UserConfigDetector(spec);
            var ctx = BuildContext(dir);

            var commands = detector.Detect(ctx).ToList();

            Assert.Equal(4, commands.Count);
            Assert.All(commands, c => Assert.Null(c.SourceLine));
            Assert.Contains(commands, c =>
                c.Run == "terraform plan" && c.Source == "main.tf" &&
                c.Tag == "tf" && c.Priority == CommandPriorities.Default);
            Assert.Contains(commands, c =>
                c.Run == "terraform apply" && c.Source == "main.tf" &&
                c.Tag == "tf" && c.Priority == CommandPriorities.Default);
            Assert.Contains(commands, c =>
                c.Run == "terraform plan" && c.Source == "secondary.tf" &&
                c.Tag == "tf" && c.Priority == CommandPriorities.Default);
            Assert.Contains(commands, c =>
                c.Run == "terraform apply" && c.Source == "secondary.tf" &&
                c.Tag == "tf" && c.Priority == CommandPriorities.Default);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}

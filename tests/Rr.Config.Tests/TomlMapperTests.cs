using Rr.Config;
using Rr.Core;
using Xunit;

namespace Rr.Config.Tests;

public class TomlMapperTests
{
    private const string Src = "test.toml";

    [Fact]
    public void Map_EmptyString_ReturnsEmptyConfigWithNoWarnings()
    {
        var (cfg, warnings) = TomlMapper.Map(string.Empty, Src);

        Assert.Empty(cfg.BuiltinToggles);
        Assert.Empty(cfg.UserDetectors);
        // Empty input means no [markdown] block → fall through to default fences.
        Assert.Equal(MarkdownConfig.Default.Fences, cfg.Markdown.Fences);
        Assert.Empty(warnings);
    }

    [Fact]
    public void Map_MarkdownFences_ParsedIntoMarkdownConfig()
    {
        var toml = "[markdown]\nfences = [\"sh\"]\n";

        var (cfg, warnings) = TomlMapper.Map(toml, Src);

        Assert.Empty(warnings);
        Assert.Equal(new[] { "sh" }, cfg.Markdown.Fences);
    }

    [Fact]
    public void Map_DetectorsToggle_ParsedIntoBuiltinToggles()
    {
        var toml = "[detectors.docker]\nenabled = false\n";

        var (cfg, warnings) = TomlMapper.Map(toml, Src);

        Assert.Empty(warnings);
        Assert.True(cfg.BuiltinToggles.ContainsKey("docker"));
        Assert.False(cfg.BuiltinToggles["docker"].Enabled);
    }

    [Fact]
    public void Map_ValidUserDetector_ParsedIntoUserDetectorConfig()
    {
        var toml =
            "[[detector]]\n" +
            "match = \"*.tf\"\n" +
            "tag = \"tf\"\n" +
            "commands = [\"terraform plan\", \"terraform apply\"]\n";

        var (cfg, warnings) = TomlMapper.Map(toml, Src);

        Assert.Empty(warnings);
        var d = Assert.Single(cfg.UserDetectors);
        Assert.Equal("*.tf", d.Match);
        Assert.Equal("tf", d.Tag);
        Assert.Equal(new[] { "terraform plan", "terraform apply" }, d.Commands);
    }

    [Fact]
    public void Map_DetectorMissingMatch_DroppedWithWarning()
    {
        var toml =
            "[[detector]]\n" +
            "tag = \"tf\"\n" +
            "commands = [\"terraform plan\"]\n";

        var (cfg, warnings) = TomlMapper.Map(toml, Src);

        Assert.Empty(cfg.UserDetectors);
        var w = Assert.Single(warnings);
        Assert.Contains("match", w.Message);
        Assert.Contains("0", w.Message);
        Assert.Equal(Src, w.Path);
    }

    [Fact]
    public void Map_MalformedToml_ReturnsEmptyConfigWithParseWarning()
    {
        var toml = "[[detector\nbroken";

        var (cfg, warnings) = TomlMapper.Map(toml, Src);

        Assert.Empty(cfg.BuiltinToggles);
        Assert.Empty(cfg.UserDetectors);
        Assert.NotEmpty(warnings);
        Assert.All(warnings, w => Assert.Equal(Src, w.Path));
    }

    [Fact]
    public void Map_UnknownTopLevelKey_EmitsWarningAndIgnores()
    {
        var toml = "[mystery]\nfoo = 1\n";

        var (cfg, warnings) = TomlMapper.Map(toml, Src);

        Assert.Empty(cfg.BuiltinToggles);
        Assert.Empty(cfg.UserDetectors);
        var w = Assert.Single(warnings);
        Assert.Contains("mystery", w.Message);
    }

    [Fact]
    public void Map_MarkdownBlock_NeverReturnsDefaultSingleton()
    {
        // Block present with no keys.
        var (cfg1, _) = TomlMapper.Map("[markdown]\n", Src);
        Assert.False(ReferenceEquals(cfg1.Markdown, MarkdownConfig.Default));

        // Block present with explicitly empty fences array.
        var (cfg2, _) = TomlMapper.Map("[markdown]\nfences = []", Src);
        Assert.False(ReferenceEquals(cfg2.Markdown, MarkdownConfig.Default));
    }

    [Fact]
    public void Map_DetectorToggleWrongType_DroppedWithWarning()
    {
        var toml = "[detectors.docker]\nenabled = \"yes\"\n";

        var (cfg, warnings) = TomlMapper.Map(toml, Src);

        Assert.Empty(cfg.BuiltinToggles);
        var w = Assert.Single(warnings);
        Assert.Contains("docker", w.Message);
        Assert.Contains("enabled", w.Message);
    }
}

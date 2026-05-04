using Rr.Core;
using Rr.Detectors;
using Xunit;

namespace Rr.Detectors.Tests;

public sealed class DetectorFactoryTests
{
    [Fact]
    public void Build_DefaultConfig_ReturnsAllFourBuiltinsInOrder()
    {
        var factory = new DetectorFactory();

        var detectors = factory.Build(RrConfig.Empty);

        Assert.Equal(4, detectors.Count);
        Assert.Equal("npm", detectors[0].Tag);
        Assert.Equal("dotnet", detectors[1].Tag);
        Assert.Equal("md", detectors[2].Tag);
        Assert.Equal("docker", detectors[3].Tag);
    }

    [Fact]
    public void Build_DockerDisabled_DropsDocker()
    {
        var toggles = new Dictionary<string, DetectorToggle>
        {
            ["docker"] = new DetectorToggle(false),
        };
        var config = RrConfig.Empty with { BuiltinToggles = toggles };
        var factory = new DetectorFactory();

        var detectors = factory.Build(config);

        Assert.Equal(3, detectors.Count);
        Assert.DoesNotContain(detectors, d => d.Tag == "docker");
        Assert.Equal(new[] { "npm", "dotnet", "md" }, detectors.Select(d => d.Tag));
    }

    [Fact]
    public void Build_AllBuiltinsDisabled_ReturnsEmpty()
    {
        var toggles = new Dictionary<string, DetectorToggle>
        {
            ["npm"] = new DetectorToggle(false),
            ["dotnet"] = new DetectorToggle(false),
            ["md"] = new DetectorToggle(false),
            ["docker"] = new DetectorToggle(false),
        };
        var config = RrConfig.Empty with { BuiltinToggles = toggles };
        var factory = new DetectorFactory();

        var detectors = factory.Build(config);

        Assert.Empty(detectors);
    }

    [Fact]
    public void Build_WithUserDetectors_AppendsThemAfterBuiltinsInOrder()
    {
        var userDetectors = new List<UserDetectorConfig>
        {
            new("*.tf", "tf", new[] { "terraform plan" }),
            new("*.py", "py", new[] { "python {file}" }),
        };
        var config = RrConfig.Empty with { UserDetectors = userDetectors };
        var factory = new DetectorFactory();

        var detectors = factory.Build(config);

        Assert.Equal(6, detectors.Count);
        Assert.Equal("npm", detectors[0].Tag);
        Assert.Equal("dotnet", detectors[1].Tag);
        Assert.Equal("md", detectors[2].Tag);
        Assert.Equal("docker", detectors[3].Tag);
        Assert.Equal("tf", detectors[4].Tag);
        Assert.Equal("py", detectors[5].Tag);
    }

    [Fact]
    public void Build_NullConfig_Throws()
    {
        var factory = new DetectorFactory();

        Assert.Throws<ArgumentNullException>(() => factory.Build(null!));
    }

    [Fact]
    public void Build_DisabledBuiltinPlusUserDetector_PreservesOrder()
    {
        var toggles = new Dictionary<string, DetectorToggle>
        {
            ["dotnet"] = new DetectorToggle(false),
        };
        var userDetectors = new List<UserDetectorConfig>
        {
            new("*.tf", "tf", new[] { "terraform plan" }),
        };
        var config = RrConfig.Empty with
        {
            BuiltinToggles = toggles,
            UserDetectors = userDetectors,
        };
        var factory = new DetectorFactory();

        var detectors = factory.Build(config);

        Assert.Equal(new[] { "npm", "md", "docker", "tf" }, detectors.Select(d => d.Tag));
    }
}

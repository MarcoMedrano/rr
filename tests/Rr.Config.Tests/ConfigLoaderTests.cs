using Rr.Config;
using Rr.Core;
using Xunit;

namespace Rr.Config.Tests;

public class ConfigLoaderTests
{
    private const string GlobalPath = "/home/x/.config/rr/config.toml";
    private const string ProjectPath = "/proj/.rr.toml";
    private const string Cwd = "/proj";

    private static FakeFileSystem MakeFs() => new()
    {
        IsWindows = false,
        UserHome = "/home/x",
    };

    [Fact]
    public void Load_BothMissing_ReturnsEmpty()
    {
        var fs = MakeFs();
        var loader = new ConfigLoader(fs, _ => throw new InvalidOperationException("should not be called"));

        var cfg = loader.Load(Cwd);

        Assert.Empty(cfg.BuiltinToggles);
        Assert.Empty(cfg.UserDetectors);
        Assert.Equal(MarkdownConfig.Default.Fences, cfg.Markdown.Fences);
        Assert.Empty(cfg.Warnings);
    }

    [Fact]
    public void Load_OnlyGlobal_AppliesGlobal()
    {
        var fs = MakeFs();
        fs.ExistsFiles.Add(GlobalPath);

        var contents = new Dictionary<string, string>
        {
            [GlobalPath] = "[markdown]\nfences = [\"sh\"]\n",
        };
        var loader = new ConfigLoader(fs, p => contents[p]);

        var cfg = loader.Load(Cwd);

        Assert.Equal(new[] { "sh" }, cfg.Markdown.Fences);
        Assert.Empty(cfg.Warnings);
    }

    [Fact]
    public void Load_OnlyProject_AppliesProject()
    {
        var fs = MakeFs();
        fs.ExistsFiles.Add(ProjectPath);

        var contents = new Dictionary<string, string>
        {
            [ProjectPath] = "[markdown]\nfences = [\"bash\"]\n",
        };
        var loader = new ConfigLoader(fs, p => contents[p]);

        var cfg = loader.Load(Cwd);

        Assert.Equal(new[] { "bash" }, cfg.Markdown.Fences);
        Assert.Empty(cfg.Warnings);
    }

    [Fact]
    public void Load_BothSetMarkdown_ProjectWinsByReplacement()
    {
        var fs = MakeFs();
        fs.ExistsFiles.Add(GlobalPath);
        fs.ExistsFiles.Add(ProjectPath);

        var contents = new Dictionary<string, string>
        {
            [GlobalPath] = "[markdown]\nfences = [\"sh\", \"bash\"]\n",
            [ProjectPath] = "[markdown]\nfences = [\"pwsh\"]\n",
        };
        var loader = new ConfigLoader(fs, p => contents[p]);

        var cfg = loader.Load(Cwd);

        Assert.Equal(new[] { "pwsh" }, cfg.Markdown.Fences);
    }

    [Fact]
    public void Load_GlobalSetsMarkdown_ProjectDoesNot_GlobalSurvives()
    {
        var fs = MakeFs();
        fs.ExistsFiles.Add(GlobalPath);
        fs.ExistsFiles.Add(ProjectPath);

        var contents = new Dictionary<string, string>
        {
            [GlobalPath] = "[markdown]\nfences = [\"sh\"]\n",
            [ProjectPath] =
                "[[detector]]\n" +
                "match = \"*.tf\"\ntag = \"tf\"\ncommands = [\"terraform plan\"]\n",
        };
        var loader = new ConfigLoader(fs, p => contents[p]);

        var cfg = loader.Load(Cwd);

        Assert.Equal(new[] { "sh" }, cfg.Markdown.Fences);
        Assert.Single(cfg.UserDetectors);
    }

    [Fact]
    public void Load_BothAddDetectors_GlobalFirstThenProject_AppendInOrder()
    {
        var fs = MakeFs();
        fs.ExistsFiles.Add(GlobalPath);
        fs.ExistsFiles.Add(ProjectPath);

        var contents = new Dictionary<string, string>
        {
            [GlobalPath] =
                "[[detector]]\nmatch = \"*.g\"\ntag = \"g\"\ncommands = [\"g\"]\n",
            [ProjectPath] =
                "[[detector]]\nmatch = \"*.p\"\ntag = \"p\"\ncommands = [\"p\"]\n",
        };
        var loader = new ConfigLoader(fs, p => contents[p]);

        var cfg = loader.Load(Cwd);

        Assert.Equal(2, cfg.UserDetectors.Count);
        Assert.Equal("g", cfg.UserDetectors[0].Tag);
        Assert.Equal("p", cfg.UserDetectors[1].Tag);
    }

    [Fact]
    public void Load_GlobalIoError_EmitsWarning_DoesNotCrash()
    {
        var fs = MakeFs();
        fs.ExistsFiles.Add(GlobalPath);
        fs.ExistsFiles.Add(ProjectPath);

        var contents = new Dictionary<string, string>
        {
            [ProjectPath] = "[markdown]\nfences = [\"bash\"]\n",
        };
        var loader = new ConfigLoader(fs, p =>
        {
            if (p == GlobalPath)
            {
                throw new IOException("disk on fire");
            }

            return contents[p];
        });

        var cfg = loader.Load(Cwd);

        Assert.Equal(new[] { "bash" }, cfg.Markdown.Fences);
        var w = Assert.Single(cfg.Warnings);
        Assert.Contains(GlobalPath, w);
        Assert.Contains("disk on fire", w);
    }
}

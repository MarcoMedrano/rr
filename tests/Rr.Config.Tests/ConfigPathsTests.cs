using Rr.Config;
using Xunit;

namespace Rr.Config.Tests;

public class ConfigPathsTests
{
    [Fact]
    public void GlobalPath_Windows_WithAppData_ReturnsAppDataRrConfig()
    {
        var fs = new FakeFileSystem
        {
            IsWindows = true,
            UserHome = @"C:\Users\x",
            AppData = @"C:\Users\x\AppData\Roaming",
        };
        fs.EnvVars["APPDATA"] = @"C:\Users\x\AppData\Roaming";

        var result = ConfigPaths.GlobalPath(fs);

        Assert.Equal(@"C:\Users\x\AppData\Roaming\rr\config.toml", result);
    }

    [Fact]
    public void GlobalPath_Windows_AppDataMissing_FallsBackToHomeAppDataRoaming()
    {
        var fs = new FakeFileSystem
        {
            IsWindows = true,
            UserHome = @"C:\Users\x",
            AppData = "",
        };

        var result = ConfigPaths.GlobalPath(fs);

        Assert.Equal(@"C:\Users\x\AppData\Roaming\rr\config.toml", result);
    }

    [Fact]
    public void GlobalPath_Windows_AppDataEnvUnset_FallsBackToGetAppData()
    {
        // APPDATA env var is unset, but IFileSystem.GetAppData() returns a value.
        // This is the middle branch of the three-tier fallback.
        var fs = new FakeFileSystem
        {
            IsWindows = true,
            UserHome = @"C:\Users\x",
            AppData = @"C:\Users\x\AppData\Roaming",
        };
        // Important: do NOT set APPDATA in fs.EnvVars

        var result = ConfigPaths.GlobalPath(fs);

        Assert.Equal(@"C:\Users\x\AppData\Roaming\rr\config.toml", result);
    }

    [Fact]
    public void GlobalPath_Unix_WithXdgConfigHome_UsesXdg()
    {
        var fs = new FakeFileSystem
        {
            IsWindows = false,
            UserHome = "/home/x",
        };
        fs.EnvVars["XDG_CONFIG_HOME"] = "/x";

        var result = ConfigPaths.GlobalPath(fs);

        Assert.Equal("/x/rr/config.toml", result);
    }

    [Fact]
    public void GlobalPath_Unix_NoXdg_FallsBackToHomeDotConfig()
    {
        var fs = new FakeFileSystem
        {
            IsWindows = false,
            UserHome = "/home/x",
        };

        var result = ConfigPaths.GlobalPath(fs);

        Assert.Equal("/home/x/.config/rr/config.toml", result);
    }

    [Fact]
    public void FindProjectPath_FindsInCwd()
    {
        var fs = new FakeFileSystem { IsWindows = false };
        fs.ExistsFiles.Add("/proj/.rr.toml");

        var result = ConfigPaths.FindProjectPath(fs, "/proj");

        Assert.Equal("/proj/.rr.toml", result);
    }

    [Fact]
    public void FindProjectPath_WalksUpToParent()
    {
        var fs = new FakeFileSystem { IsWindows = false };
        fs.ExistsFiles.Add("/proj/.rr.toml");
        // No .git anywhere; /proj/sub does not contain .rr.toml

        var result = ConfigPaths.FindProjectPath(fs, "/proj/sub");

        Assert.Equal("/proj/.rr.toml", result);
    }

    [Fact]
    public void FindProjectPath_StopsAtGitBoundary_ReturnsNullEvenIfHigherUpHasRrToml()
    {
        var fs = new FakeFileSystem { IsWindows = false };
        // .git boundary at the cwd
        fs.ExistsDirs.Add("/proj/sub/.git");
        // .rr.toml exists higher up but should not be found because of boundary
        fs.ExistsFiles.Add("/proj/.rr.toml");

        var result = ConfigPaths.FindProjectPath(fs, "/proj/sub");

        Assert.Null(result);
    }

    [Fact]
    public void FindProjectPath_NoMatchAnywhere_ReturnsNull()
    {
        var fs = new FakeFileSystem { IsWindows = false };

        var result = ConfigPaths.FindProjectPath(fs, "/some/where/deep");

        Assert.Null(result);
    }

    [Fact]
    public void FindProjectPath_Windows_FindsInCwd()
    {
        var fs = new FakeFileSystem { IsWindows = true };
        fs.ExistsFiles.Add(@"C:\proj\.rr.toml");

        var result = ConfigPaths.FindProjectPath(fs, @"C:\proj");

        Assert.Equal(@"C:\proj\.rr.toml", result);
    }

    [Fact]
    public void FindProjectPath_Windows_WalksUp()
    {
        var fs = new FakeFileSystem { IsWindows = true };
        fs.ExistsFiles.Add(@"C:\proj\.rr.toml");

        var result = ConfigPaths.FindProjectPath(fs, @"C:\proj\sub");

        Assert.Equal(@"C:\proj\.rr.toml", result);
    }

    [Fact]
    public void FindProjectPath_Windows_StopsAtDriveRoot_NoMatch()
    {
        var fs = new FakeFileSystem { IsWindows = true };
        // No .rr.toml anywhere; walking up from C:\proj\sub eventually hits C:\ then null.

        var result = ConfigPaths.FindProjectPath(fs, @"C:\proj\sub");

        Assert.Null(result);
    }

    [Fact]
    public void FindProjectPath_Windows_StopsAtGitBoundary()
    {
        var fs = new FakeFileSystem { IsWindows = true };
        fs.ExistsDirs.Add(@"C:\proj\.git");
        fs.ExistsFiles.Add(@"C:\.rr.toml"); // exists higher up but should be unreachable

        var result = ConfigPaths.FindProjectPath(fs, @"C:\proj");

        Assert.Null(result);
    }
}

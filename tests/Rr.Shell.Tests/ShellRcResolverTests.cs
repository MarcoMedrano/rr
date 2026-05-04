using Rr.Shell;
using Xunit;

namespace Rr.Shell.Tests;

public class ShellRcResolverTests
{
    [Fact]
    public void Bash_OnLinux_ReturnsHomeBashrc()
    {
        var env = new FakeEnvironment { UserHome = "/home/dev", IsWindows = false, IsMacOS = false };

        var result = ShellRcResolver.RcFilePath(ShellKind.Bash, env);

        Assert.Equal("/home/dev/.bashrc", result);
    }

    [Fact]
    public void Bash_OnMacOS_ReturnsHomeBashProfile()
    {
        var env = new FakeEnvironment { UserHome = "/Users/dev", IsMacOS = true };

        var result = ShellRcResolver.RcFilePath(ShellKind.Bash, env);

        Assert.Equal("/Users/dev/.bash_profile", result);
    }

    [Fact]
    public void Zsh_WithZdotdir_ReturnsZdotdirZshrc()
    {
        var env = new FakeEnvironment { UserHome = "/home/dev" };
        env.EnvVars["ZDOTDIR"] = "/etc/zsh";

        var result = ShellRcResolver.RcFilePath(ShellKind.Zsh, env);

        Assert.Equal("/etc/zsh/.zshrc", result);
    }

    [Fact]
    public void Zsh_WithoutZdotdir_ReturnsHomeZshrc()
    {
        var env = new FakeEnvironment { UserHome = "/home/dev" };

        var result = ShellRcResolver.RcFilePath(ShellKind.Zsh, env);

        Assert.Equal("/home/dev/.zshrc", result);
    }

    [Fact]
    public void Fish_WithXdgConfigHome_ReturnsXdgFishConfig()
    {
        var env = new FakeEnvironment { UserHome = "/home/dev" };
        env.EnvVars["XDG_CONFIG_HOME"] = "/home/dev/.xdg";

        var result = ShellRcResolver.RcFilePath(ShellKind.Fish, env);

        Assert.Equal("/home/dev/.xdg/fish/config.fish", result);
    }

    [Fact]
    public void Pwsh_OnWindows_ReturnsDocumentsCurrentHostProfile()
    {
        var env = new FakeEnvironment { UserHome = "C:/Users/x", IsWindows = true };

        var result = ShellRcResolver.RcFilePath(ShellKind.Pwsh, env);

        // Canonical default is now CurrentUserCurrentHost (matches pwsh's $PROFILE).
        Assert.Equal("C:/Users/x/Documents/PowerShell/Microsoft.PowerShell_profile.ps1", result);
    }

    [Fact]
    public void Cmd_ReturnsNull()
    {
        var env = new FakeEnvironment { IsWindows = true };

        var result = ShellRcResolver.RcFilePath(ShellKind.Cmd, env);

        Assert.Null(result);
    }

    [Fact]
    public void Unknown_ReturnsNull()
    {
        var env = new FakeEnvironment();

        var result = ShellRcResolver.RcFilePath(ShellKind.Unknown, env);

        Assert.Null(result);
    }

    [Fact]
    public void RcFilePath_FishWithoutXdgConfigHome_ReturnsHomeConfigFish()
    {
        var env = new FakeEnvironment { UserHome = "/home/user" };
        // Do NOT set XDG_CONFIG_HOME.
        var path = ShellRcResolver.RcFilePath(ShellKind.Fish, env);
        Assert.Equal("/home/user/.config/fish/config.fish", path);
    }

    [Fact]
    public void RcFilePath_PwshOnUnix_ReturnsXdgPowerShellCurrentHostProfile()
    {
        var env = new FakeEnvironment
        {
            UserHome = "/home/user",
            IsWindows = false,
        };
        var path = ShellRcResolver.RcFilePath(ShellKind.Pwsh, env);
        Assert.Equal("/home/user/.config/powershell/Microsoft.PowerShell_profile.ps1", path);
    }

    [Fact]
    public void RcCandidates_PwshOnWindows_ReturnsCurrentHostThenAllHosts()
    {
        var env = new FakeEnvironment { UserHome = "C:/Users/x", IsWindows = true };

        var candidates = ShellRcResolver.RcCandidates(ShellKind.Pwsh, env);

        Assert.Equal(2, candidates.Count);
        Assert.Equal("C:/Users/x/Documents/PowerShell/Microsoft.PowerShell_profile.ps1", candidates[0]);
        Assert.Equal("C:/Users/x/Documents/PowerShell/Profile.ps1", candidates[1]);
    }

    [Fact]
    public void RcCandidates_PwshOnUnix_ReturnsCurrentHostThenAllHosts()
    {
        var env = new FakeEnvironment { UserHome = "/home/user", IsWindows = false };

        var candidates = ShellRcResolver.RcCandidates(ShellKind.Pwsh, env);

        Assert.Equal(2, candidates.Count);
        Assert.Equal("/home/user/.config/powershell/Microsoft.PowerShell_profile.ps1", candidates[0]);
        Assert.Equal("/home/user/.config/powershell/Profile.ps1", candidates[1]);
    }

    [Fact]
    public void RcCandidates_Bash_ReturnsSingleElement()
    {
        var env = new FakeEnvironment { UserHome = "/home/dev", IsWindows = false, IsMacOS = false };

        var candidates = ShellRcResolver.RcCandidates(ShellKind.Bash, env);

        Assert.Single(candidates);
        Assert.Equal("/home/dev/.bashrc", candidates[0]);
    }

    [Fact]
    public void RcCandidates_Cmd_ReturnsEmpty()
    {
        var env = new FakeEnvironment { IsWindows = true };

        var candidates = ShellRcResolver.RcCandidates(ShellKind.Cmd, env);

        Assert.Empty(candidates);
    }

    [Fact]
    public void RcCandidates_Unknown_ReturnsEmpty()
    {
        var env = new FakeEnvironment();

        var candidates = ShellRcResolver.RcCandidates(ShellKind.Unknown, env);

        Assert.Empty(candidates);
    }
}

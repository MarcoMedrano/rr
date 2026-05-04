using Rr.Shell;
using Xunit;

namespace Rr.Shell.Tests;

public class EnvVarShellHintsTests
{
    [Fact]
    public void Detect_ZshVersionSet_ReturnsZsh()
    {
        var env = new FakeEnvironment();
        env.EnvVars["ZSH_VERSION"] = "5.8";

        var result = EnvVarShellHints.Detect(env);

        Assert.Equal(ShellKind.Zsh, result);
    }

    [Fact]
    public void Detect_BashVersionSet_ReturnsBash()
    {
        var env = new FakeEnvironment();
        env.EnvVars["BASH_VERSION"] = "5.1";

        var result = EnvVarShellHints.Detect(env);

        Assert.Equal(ShellKind.Bash, result);
    }

    [Fact]
    public void Detect_FishVersionSet_ReturnsFish()
    {
        var env = new FakeEnvironment();
        env.EnvVars["FISH_VERSION"] = "3.5";

        var result = EnvVarShellHints.Detect(env);

        Assert.Equal(ShellKind.Fish, result);
    }

    [Fact]
    public void Detect_OnlyPSModulePathSet_ReturnsPwsh()
    {
        var env = new FakeEnvironment();
        env.EnvVars["PSModulePath"] = "C:/Program Files/PowerShell/Modules";

        var result = EnvVarShellHints.Detect(env);

        Assert.Equal(ShellKind.Pwsh, result);
    }

    [Fact]
    public void Detect_NothingRelevantSet_ReturnsUnknown()
    {
        var env = new FakeEnvironment();

        var result = EnvVarShellHints.Detect(env);

        Assert.Equal(ShellKind.Unknown, result);
    }

    [Fact]
    public void Detect_ComSpecSetOnWindows_ReturnsCmd()
    {
        var env = new FakeEnvironment { IsWindows = true };
        env.EnvVars["ComSpec"] = @"C:\Windows\System32\cmd.exe";
        Assert.Equal(ShellKind.Cmd, EnvVarShellHints.Detect(env));
    }

    [Fact]
    public void Detect_ComSpecSetButNotWindows_ReturnsUnknown()
    {
        var env = new FakeEnvironment { IsWindows = false };
        env.EnvVars["ComSpec"] = "/usr/bin/something";
        Assert.Equal(ShellKind.Unknown, EnvVarShellHints.Detect(env));
    }

    [Fact]
    public void Detect_BothZshAndBashSet_ReturnsZshDueToPriority()
    {
        var env = new FakeEnvironment();
        env.EnvVars["ZSH_VERSION"] = "5.8";
        env.EnvVars["BASH_VERSION"] = "5.1";
        Assert.Equal(ShellKind.Zsh, EnvVarShellHints.Detect(env));
    }
}

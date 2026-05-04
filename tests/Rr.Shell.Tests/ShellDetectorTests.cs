using Rr.Shell;
using Xunit;

namespace Rr.Shell.Tests;

public class ShellDetectorTests
{
    [Fact]
    public void Detect_ProbeReturnsBash_ReturnsBashRegardlessOfEnv()
    {
        var env = new FakeEnvironment();
        env.EnvVars["ZSH_VERSION"] = "5.8"; // env hints Zsh
        var detector = new ShellDetector(env, () => ShellKind.Bash);

        Assert.Equal(ShellKind.Bash, detector.Detect());
    }

    [Fact]
    public void Detect_ProbeUnknown_EnvSaysZsh_ReturnsZsh()
    {
        var env = new FakeEnvironment();
        env.EnvVars["ZSH_VERSION"] = "5.8";
        var detector = new ShellDetector(env, () => ShellKind.Unknown);

        Assert.Equal(ShellKind.Zsh, detector.Detect());
    }

    [Fact]
    public void Detect_ProbeUnknown_EnvUnknown_ReturnsUnknown()
    {
        var env = new FakeEnvironment();
        var detector = new ShellDetector(env, () => ShellKind.Unknown);

        Assert.Equal(ShellKind.Unknown, detector.Detect());
    }

    [Fact]
    public void Constructor_NullArgs_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new ShellDetector(null!, () => ShellKind.Bash));
        Assert.Throws<ArgumentNullException>(() => new ShellDetector(new FakeEnvironment(), null!));
    }
}

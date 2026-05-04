using Rr.Shell;
using Xunit;

namespace Rr.Shell.Tests;

public class WrapperLoaderTests
{
    [Fact]
    public void Load_Bash_ContainsEvalCmd()
    {
        var text = WrapperLoader.Load(ShellKind.Bash);

        Assert.Contains("eval \"$cmd\"", text);
    }

    [Fact]
    public void Load_Zsh_ContainsCopyHandler()
    {
        var text = WrapperLoader.Load(ShellKind.Zsh);

        Assert.Contains("COPY", text);
        Assert.Contains("[rr] copied:", text);
    }

    [Fact]
    public void Load_Fish_ContainsCopyHandler()
    {
        var text = WrapperLoader.Load(ShellKind.Fish);

        Assert.Contains("case COPY", text);
        Assert.Contains("[rr] copied:", text);
    }

    [Fact]
    public void Load_Pwsh_ContainsInvokeExpression()
    {
        var text = WrapperLoader.Load(ShellKind.Pwsh);

        Assert.Contains("Invoke-Expression", text);
    }

    [Fact]
    public void Load_Unknown_Throws()
    {
        Assert.Throws<ArgumentException>(() => WrapperLoader.Load(ShellKind.Unknown));
    }

    [Theory]
    [InlineData(ShellKind.Bash, "RR_BIN")]
    [InlineData(ShellKind.Zsh, "RR_BIN")]
    [InlineData(ShellKind.Fish, "RR_BIN")]
    [InlineData(ShellKind.Pwsh, "RR_BIN")]
    [InlineData(ShellKind.Cmd, "RR_BIN")]
    public void Load_AnyShell_SupportsRrBinOverride(ShellKind shell, string token)
    {
        var snippet = WrapperLoader.Load(shell);

        Assert.Contains(token, snippet);
    }

    [Theory]
    [InlineData(ShellKind.Bash, "» ")]
    [InlineData(ShellKind.Zsh,  "» ")]
    [InlineData(ShellKind.Fish, "» ")]
    [InlineData(ShellKind.Pwsh, "» ")]
    [InlineData(ShellKind.Cmd,  "» ")]
    public void Load_AnyShell_EchoesChosenCommand(ShellKind shell, string token)
    {
        var snippet = WrapperLoader.Load(shell);

        Assert.Contains(token, snippet);
    }
}

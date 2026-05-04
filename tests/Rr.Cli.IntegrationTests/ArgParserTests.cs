using Rr.Cli;
using Rr.Shell;
using Xunit;

namespace Rr.Cli.IntegrationTests;

public class ArgParserTests
{
    [Fact]
    public void Parse_EmptyArgs_ReturnsInteractiveMode()
    {
        var result = ArgParser.Parse(Array.Empty<string>());

        Assert.Equal(Mode.Interactive, result.Mode);
        Assert.False(result.ShowHelp);
        Assert.False(result.ShowVersion);
        Assert.False(result.UsageError);
    }

    [Fact]
    public void Parse_PrintOnly_ReturnsPrintOnlyMode()
    {
        var result = ArgParser.Parse(new[] { "--print-only" });

        Assert.Equal(Mode.PrintOnly, result.Mode);
        Assert.False(result.ShowHelp);
        Assert.False(result.ShowVersion);
        Assert.False(result.UsageError);
    }

    [Fact]
    public void Parse_HelpLong_SetsShowHelp()
    {
        var result = ArgParser.Parse(new[] { "--help" });

        Assert.True(result.ShowHelp);
        Assert.False(result.UsageError);
    }

    [Fact]
    public void Parse_HelpShort_SetsShowHelp()
    {
        var result = ArgParser.Parse(new[] { "-h" });

        Assert.True(result.ShowHelp);
        Assert.False(result.UsageError);
    }

    [Fact]
    public void Parse_VersionLong_SetsShowVersion()
    {
        var result = ArgParser.Parse(new[] { "--version" });

        Assert.True(result.ShowVersion);
        Assert.False(result.ShowHelp);
        Assert.False(result.UsageError);
    }

    [Fact]
    public void Parse_VersionShort_SetsShowVersion()
    {
        var result = ArgParser.Parse(new[] { "-v" });

        Assert.True(result.ShowVersion);
        Assert.False(result.ShowHelp);
        Assert.False(result.UsageError);
    }

    [Fact]
    public void Parse_UnknownFlag_SetsShowHelpAndUsageError()
    {
        var result = ArgParser.Parse(new[] { "--bogus" });

        Assert.True(result.ShowHelp);
        Assert.True(result.UsageError);
    }

    [Fact]
    public void Parse_PrintOnlyAndHelp_HelpWins()
    {
        var result = ArgParser.Parse(new[] { "--print-only", "--help" });

        Assert.True(result.ShowHelp);
        Assert.False(result.UsageError);
    }

    [Fact]
    public void Parse_PrintOnlyWithExtraPositional_SetsUsageError()
    {
        var result = ArgParser.Parse(new[] { "--print-only", "extraarg" });

        Assert.True(result.ShowHelp);
        Assert.True(result.UsageError);
    }

    [Fact]
    public void Parse_NullArgs_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ArgParser.Parse(null!));
    }

    [Fact]
    public void Parse_InitBash_ReturnsInitMode()
    {
        var result = ArgParser.Parse(new[] { "init", "bash" });

        Assert.Equal(Mode.Init, result.Mode);
        Assert.Equal(ShellKind.Bash, result.InitShell);
        Assert.False(result.InitWrite);
        Assert.False(result.UsageError);
    }

    [Fact]
    public void Parse_InitBashWrite_SetsInitWrite()
    {
        var result = ArgParser.Parse(new[] { "init", "bash", "--write" });

        Assert.Equal(Mode.Init, result.Mode);
        Assert.Equal(ShellKind.Bash, result.InitShell);
        Assert.True(result.InitWrite);
        Assert.False(result.UsageError);
    }

    [Fact]
    public void Parse_InitNoShell_UsageError()
    {
        var result = ArgParser.Parse(new[] { "init" });

        Assert.Equal(Mode.Init, result.Mode);
        Assert.True(result.UsageError);
        Assert.True(result.ShowHelp);
    }

    [Fact]
    public void Parse_InitUnknownShell_UsageError()
    {
        var result = ArgParser.Parse(new[] { "init", "foo" });

        Assert.Equal(Mode.Init, result.Mode);
        Assert.True(result.UsageError);
        Assert.True(result.ShowHelp);
    }

    [Fact]
    public void Parse_InitPowerShellAlias_MapsToPwsh()
    {
        var result = ArgParser.Parse(new[] { "init", "PowerShell" });

        Assert.Equal(Mode.Init, result.Mode);
        Assert.Equal(ShellKind.Pwsh, result.InitShell);
        Assert.False(result.UsageError);
    }
}

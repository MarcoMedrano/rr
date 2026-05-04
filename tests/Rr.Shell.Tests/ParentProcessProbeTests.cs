using Rr.Shell;
using Xunit;

namespace Rr.Shell.Tests;

public class ParentProcessProbeTests
{
    [Theory]
    [InlineData("bash", ShellKind.Bash)]
    [InlineData("Bash.EXE", ShellKind.Bash)]
    [InlineData("BASH", ShellKind.Bash)]
    [InlineData("zsh", ShellKind.Zsh)]
    [InlineData("Zsh.exe", ShellKind.Zsh)]
    [InlineData("fish", ShellKind.Fish)]
    [InlineData("FISH.exe", ShellKind.Fish)]
    [InlineData("pwsh", ShellKind.Pwsh)]
    [InlineData("pwsh.exe", ShellKind.Pwsh)]
    [InlineData("powershell", ShellKind.Pwsh)]
    [InlineData("powershell.exe", ShellKind.Pwsh)]
    [InlineData("PowerShell.EXE", ShellKind.Pwsh)]
    [InlineData("cmd", ShellKind.Cmd)]
    [InlineData("cmd.exe", ShellKind.Cmd)]
    [InlineData("CMD.EXE", ShellKind.Cmd)]
    public void MapName_RecognizedShells_ReturnsExpectedKind(string input, ShellKind expected)
    {
        Assert.Equal(expected, ParentProcessProbe.MapName(input));
    }

    [Theory]
    [InlineData("/usr/bin/bash", ShellKind.Bash)]
    [InlineData("/bin/zsh", ShellKind.Zsh)]
    [InlineData(@"C:\Windows\System32\cmd.exe", ShellKind.Cmd)]
    [InlineData(@"C:\Program Files\PowerShell\7\pwsh.exe", ShellKind.Pwsh)]
    public void MapName_PathPrefix_StrippedAndMapped(string input, ShellKind expected)
    {
        Assert.Equal(expected, ParentProcessProbe.MapName(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("notashell")]
    [InlineData("explorer.exe")]
    [InlineData("dotnet")]
    public void MapName_UnknownOrEmpty_ReturnsUnknown(string? input)
    {
        Assert.Equal(ShellKind.Unknown, ParentProcessProbe.MapName(input));
    }

    [Fact]
    public void ProbeParent_DoesNotThrow_ReturnsValidEnum()
    {
        var result = ParentProcessProbe.ProbeParent();
        Assert.True(Enum.IsDefined(typeof(ShellKind), result));
    }
}

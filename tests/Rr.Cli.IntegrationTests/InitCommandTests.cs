using System.Diagnostics;
using Rr.Cli.Commands;
using Rr.Shell;
using Xunit;

namespace Rr.Cli.IntegrationTests;

public sealed class InitCommandTests
{
    private sealed class FakeFileSystem : IFileSystem
    {
        public Dictionary<string, string> Files { get; } = new(StringComparer.Ordinal);
        public HashSet<string> Directories { get; } = new(StringComparer.Ordinal);

        public bool FileExists(string path) => Files.ContainsKey(path);
        public string ReadAllText(string path) => Files[path];
        public void WriteAllText(string path, string content) => Files[path] = content;
        public void CreateDirectory(string path) => Directories.Add(path);
    }

    private sealed class FakeEnvironment : IEnvironment
    {
        public Dictionary<string, string> EnvVars { get; } = new(StringComparer.Ordinal);
        public string UserHome { get; set; } = "/home/user";
        public bool IsWindows { get; set; }
        public bool IsMacOS { get; set; }

        public string? Get(string name) =>
            EnvVars.TryGetValue(name, out var v) ? v : null;

        public string GetUserHome() => UserHome;
    }

    [Fact]
    public void Bash_NoWrite_PrintsSnippetToStdoutAndHintToStderr()
    {
        var fs = new FakeFileSystem();
        var env = new FakeEnvironment();
        var stdout = new StringWriter();
        var stderr = new StringWriter();

        var cmd = new InitCommand(
            WrapperLoader.Load,
            new WrapperWriter(fs),
            ShellRcResolver.RcCandidates,
            env,
            fs,
            stdout,
            stderr);

        var exit = cmd.Execute(ShellKind.Bash, write: false);

        Assert.Equal(0, exit);
        Assert.Contains("eval \"$cmd\"", stdout.ToString());
        Assert.Contains("[rr] append the above", stderr.ToString());
    }

    [Fact]
    public void Pwsh_Write_AppendsToProfileAndReportsPath()
    {
        var fs = new FakeFileSystem();
        var env = new FakeEnvironment { UserHome = "/home/u" };
        var stdout = new StringWriter();
        var stderr = new StringWriter();

        var cmd = new InitCommand(
            WrapperLoader.Load,
            new WrapperWriter(fs),
            ShellRcResolver.RcCandidates,
            env,
            fs,
            stdout,
            stderr);

        var exit = cmd.Execute(ShellKind.Pwsh, write: true);

        Assert.Equal(0, exit);
        // No profile pre-exists, so we create the primary CurrentHost path.
        var expectedPath = "/home/u/.config/powershell/Microsoft.PowerShell_profile.ps1";
        Assert.True(fs.Files.ContainsKey(expectedPath),
            $"Expected wrapper to be written to {expectedPath}. Files: {string.Join(", ", fs.Files.Keys)}");
        Assert.Contains("wrote", stderr.ToString());
        Assert.Contains("lines to", stderr.ToString());
        Assert.Contains(expectedPath, stderr.ToString());
        Assert.Contains(". /home/u/.config/powershell/Microsoft.PowerShell_profile.ps1", stderr.ToString());
        Assert.DoesNotContain("restart", stderr.ToString());
    }

    [Fact]
    public void Pwsh_Write_AllHostsPreExisting_PrefersAllHostsOverCurrentHost()
    {
        var fs = new FakeFileSystem();
        var env = new FakeEnvironment { UserHome = "/home/u" };
        // Pre-existing legacy AllHosts profile only — should be preferred over the
        // (non-existent) CurrentHost candidate.
        var allHosts = "/home/u/.config/powershell/Profile.ps1";
        fs.Files[allHosts] = "# preexisting content\n";
        var stdout = new StringWriter();
        var stderr = new StringWriter();

        var cmd = new InitCommand(
            WrapperLoader.Load,
            new WrapperWriter(fs),
            ShellRcResolver.RcCandidates,
            env,
            fs,
            stdout,
            stderr);

        var exit = cmd.Execute(ShellKind.Pwsh, write: true);

        Assert.Equal(0, exit);
        Assert.True(fs.Files.ContainsKey(allHosts));
        Assert.Contains("# preexisting content", fs.Files[allHosts]);
        Assert.Contains("# >>> rr (managed", fs.Files[allHosts]);
        var currentHost = "/home/u/.config/powershell/Microsoft.PowerShell_profile.ps1";
        Assert.False(fs.Files.ContainsKey(currentHost),
            $"Should NOT have created CurrentHost file when AllHosts already exists. Files: {string.Join(", ", fs.Files.Keys)}");
        Assert.Contains(allHosts, stderr.ToString());
        Assert.Contains(". /home/u/.config/powershell/Profile.ps1", stderr.ToString());
        Assert.DoesNotContain("restart", stderr.ToString());
    }

    [Fact]
    public void Cmd_Write_NoRcFile_ExitsSixtyFourWithMessage()
    {
        var fs = new FakeFileSystem();
        var env = new FakeEnvironment();
        var stdout = new StringWriter();
        var stderr = new StringWriter();

        var cmd = new InitCommand(
            WrapperLoader.Load,
            new WrapperWriter(fs),
            ShellRcResolver.RcCandidates,
            env,
            fs,
            stdout,
            stderr);

        var exit = cmd.Execute(ShellKind.Cmd, write: true);

        Assert.Equal(64, exit);
        Assert.Contains("no rc file for cmd", stderr.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Empty(fs.Files);
    }

    [Fact]
    public void Spawn_InitBash_PrintsBashSnippetExitsZero()
    {
        var cliDll = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..", "..", "..", "..", "..",
                "src", "Rr.Cli", "bin", "Debug", "net10.0", "rr-bin.dll"));
        Assert.True(File.Exists(cliDll), $"CLI dll missing: {cliDll}");

        var psi = new ProcessStartInfo("dotnet", $"\"{cliDll}\" init bash")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start dotnet process.");
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        if (!process.WaitForExit(30_000))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("CLI did not exit within 30s.");
        }

        Assert.Equal(0, process.ExitCode);
        Assert.Contains("eval \"$cmd\"", stdout);
        Assert.Contains("[rr] append the above", stderr);
    }
}

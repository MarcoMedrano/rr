using Rr.Cli.Commands;
using Rr.Shell;
using Xunit;

namespace Rr.Cli.IntegrationTests;

public sealed class AutoInstallTests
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

    private static AutoInstallPrompt Build(
        FakeEnvironment env,
        FakeFileSystem fs,
        StringWriter stderr,
        Func<string?> readLine,
        ShellKind probedShell = ShellKind.Bash)
    {
        var detector = new ShellDetector(env, () => probedShell);
        var writer = new WrapperWriter(fs);
        return new AutoInstallPrompt(
            detector,
            ShellRcResolver.RcCandidates,
            writer,
            WrapperLoader.Load,
            env,
            fs,
            stderr,
            readLine);
    }

    [Fact]
    public void UnknownShell_PrintsHint_ReturnsFalse()
    {
        var env = new FakeEnvironment();
        var fs = new FakeFileSystem();
        var stderr = new StringWriter();
        var readLineCalls = 0;
        var prompt = Build(env, fs, stderr, () => { readLineCalls++; return ""; },
            probedShell: ShellKind.Unknown);

        var installed = prompt.Run();

        Assert.False(installed);
        Assert.Contains("couldn't detect your shell", stderr.ToString());
        Assert.Equal(0, readLineCalls);
        Assert.Empty(fs.Files);
    }

    [Fact]
    public void AlreadyInstalled_PrintsActivationHint_ReturnsFalse()
    {
        var env = new FakeEnvironment { UserHome = "/home/u" };
        var fs = new FakeFileSystem();
        var rcPath = "/home/u/.bashrc";
        fs.Files[rcPath] = "# >>> rr (managed — do not edit) >>>\necho hi\n# <<< rr <<<\n";
        var stderr = new StringWriter();
        var readLineCalls = 0;
        var prompt = Build(env, fs, stderr, () => { readLineCalls++; return ""; },
            probedShell: ShellKind.Bash);

        var installed = prompt.Run();

        Assert.False(installed);
        Assert.Contains("wrapper already installed", stderr.ToString());
        Assert.Contains(rcPath, stderr.ToString());
        Assert.Contains("source /home/u/.bashrc", stderr.ToString());
        Assert.DoesNotContain("restart", stderr.ToString());
        Assert.Equal(0, readLineCalls);
    }

    [Fact]
    public void UserAccepts_AppendsWrapper_ReturnsTrue()
    {
        var env = new FakeEnvironment { UserHome = "/home/u" };
        var fs = new FakeFileSystem();
        var stderr = new StringWriter();
        var prompt = Build(env, fs, stderr, () => "y", probedShell: ShellKind.Bash);

        var installed = prompt.Run();

        Assert.True(installed);
        var rcPath = "/home/u/.bashrc";
        Assert.True(fs.Files.ContainsKey(rcPath),
            $"Expected wrapper written to {rcPath}. Files: {string.Join(", ", fs.Files.Keys)}");
        Assert.Contains("# >>> rr (managed", fs.Files[rcPath]);
        Assert.Contains("wrote", stderr.ToString());
        Assert.Contains("lines to", stderr.ToString());
        Assert.Contains(rcPath, stderr.ToString());
        Assert.Contains("source /home/u/.bashrc", stderr.ToString());
        Assert.DoesNotContain("restart", stderr.ToString());
    }

    [Fact]
    public void UserDeclines_PrintsSnippet_NoWrite_ReturnsFalse()
    {
        var env = new FakeEnvironment { UserHome = "/home/u" };
        var fs = new FakeFileSystem();
        var stderr = new StringWriter();
        var prompt = Build(env, fs, stderr, () => "n", probedShell: ShellKind.Bash);

        var installed = prompt.Run();

        Assert.False(installed);
        Assert.Empty(fs.Files);
        var stderrText = stderr.ToString();
        Assert.Contains("skipped", stderrText);
        // Snippet content sanity: bash wrapper contains the `eval "$cmd"` line.
        Assert.Contains("eval \"$cmd\"", stderrText);
    }

    [Fact]
    public void Run_PwshWithCurrentHostExisting_PrefersCurrentHostOverAllHosts()
    {
        var env = new FakeEnvironment { UserHome = "/home/u", IsWindows = false };
        var fs = new FakeFileSystem();
        var currentHost = "/home/u/.config/powershell/Microsoft.PowerShell_profile.ps1";
        fs.Files[currentHost] = "# preexisting pwsh content\n";
        var stderr = new StringWriter();
        var prompt = Build(env, fs, stderr, () => "y", probedShell: ShellKind.Pwsh);

        var installed = prompt.Run();

        Assert.True(installed);
        Assert.True(fs.Files.ContainsKey(currentHost));
        Assert.Contains("# preexisting pwsh content", fs.Files[currentHost]);
        Assert.Contains("# >>> rr (managed", fs.Files[currentHost]);
        var allHosts = "/home/u/.config/powershell/Profile.ps1";
        Assert.False(fs.Files.ContainsKey(allHosts),
            $"Should NOT have written to AllHosts. Files: {string.Join(", ", fs.Files.Keys)}");
        Assert.Contains(currentHost, stderr.ToString());
    }

    [Fact]
    public void Run_PwshWithAllHostsExisting_PrefersAllHosts()
    {
        var env = new FakeEnvironment { UserHome = "/home/u", IsWindows = false };
        var fs = new FakeFileSystem();
        var allHosts = "/home/u/.config/powershell/Profile.ps1";
        fs.Files[allHosts] = "# preexisting allhosts content\n";
        var stderr = new StringWriter();
        var prompt = Build(env, fs, stderr, () => "y", probedShell: ShellKind.Pwsh);

        var installed = prompt.Run();

        Assert.True(installed);
        Assert.True(fs.Files.ContainsKey(allHosts));
        Assert.Contains("# >>> rr (managed", fs.Files[allHosts]);
        var currentHost = "/home/u/.config/powershell/Microsoft.PowerShell_profile.ps1";
        Assert.False(fs.Files.ContainsKey(currentHost));
        Assert.Contains(allHosts, stderr.ToString());
    }

    [Fact]
    public void Run_PwshAlreadyInstalledInAllHosts_DetectedEvenWhenCurrentHostMissing()
    {
        var env = new FakeEnvironment { UserHome = "/home/u", IsWindows = false };
        var fs = new FakeFileSystem();
        var allHosts = "/home/u/.config/powershell/Profile.ps1";
        fs.Files[allHosts] = "# >>> rr (managed — do not edit) >>>\nSet-Alias rr foo\n# <<< rr <<<\n";
        var stderr = new StringWriter();
        var readLineCalls = 0;
        var prompt = Build(env, fs, stderr, () => { readLineCalls++; return ""; },
            probedShell: ShellKind.Pwsh);

        var installed = prompt.Run();

        Assert.False(installed);
        Assert.Contains("wrapper already installed", stderr.ToString());
        Assert.Contains(allHosts, stderr.ToString());
        Assert.Contains(". /home/u/.config/powershell/Profile.ps1", stderr.ToString());
        Assert.DoesNotContain("restart", stderr.ToString());
        Assert.Equal(0, readLineCalls);
    }

    [Fact]
    public void RrNoAutoInstallSet_SilentSkip_ReadLineNotCalled()
    {
        var env = new FakeEnvironment { UserHome = "/home/u" };
        env.EnvVars["RR_NO_AUTO_INSTALL"] = "1";
        var fs = new FakeFileSystem();
        var stderr = new StringWriter();
        var readLineCalls = 0;
        var prompt = Build(env, fs, stderr, () => { readLineCalls++; return ""; },
            probedShell: ShellKind.Bash);

        var installed = prompt.Run();

        Assert.False(installed);
        Assert.Equal(0, readLineCalls);
        Assert.Empty(fs.Files);
        Assert.Equal(string.Empty, stderr.ToString());
    }

    [Fact]
    public void Fish_AlreadyInstalled_PrintsSourceHint_NotDotHint()
    {
        var env = new FakeEnvironment { UserHome = "/home/u" };
        var fs = new FakeFileSystem();
        var rcPath = "/home/u/.config/fish/config.fish";
        fs.Files[rcPath] = "# >>> rr (managed — do not edit) >>>\necho hi\n# <<< rr <<<\n";
        var stderr = new StringWriter();
        var readLineCalls = 0;
        var prompt = Build(env, fs, stderr, () => { readLineCalls++; return ""; },
            probedShell: ShellKind.Fish);

        var installed = prompt.Run();

        Assert.False(installed);
        Assert.Contains("wrapper already installed", stderr.ToString());
        Assert.Contains("source /home/u/.config/fish/config.fish", stderr.ToString());
        Assert.DoesNotContain(". /home/u", stderr.ToString()); // fish must not use pwsh `. ` syntax
        Assert.DoesNotContain("restart", stderr.ToString());
        Assert.Equal(0, readLineCalls);
    }
}

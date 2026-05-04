using System.Diagnostics;
using Xunit;

namespace Rr.Cli.IntegrationTests;

public sealed class PrintOnlyTests
{
    private static string CliDll =>
        Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..", "..", "..", "..", "..",
                "src", "Rr.Cli", "bin", "Debug", "net10.0", "rr-bin.dll"));

    private static string FixturesRoot =>
        Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..", "..", "..", "..", "..",
                "tests", "fixtures"));

    private sealed record CliResult(int ExitCode, string Stdout, string Stderr);

    private static CliResult RunCli(string fixtureName)
    {
        var fixtureDir = Path.Combine(FixturesRoot, fixtureName);
        Assert.True(Directory.Exists(fixtureDir), $"Fixture missing: {fixtureDir}");
        Assert.True(File.Exists(CliDll), $"CLI dll missing: {CliDll}");

        var psi = new ProcessStartInfo("dotnet", $"\"{CliDll}\" --print-only")
        {
            WorkingDirectory = fixtureDir,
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

        return new CliResult(process.ExitCode, stdout, stderr);
    }

    private static IReadOnlyList<string> SplitLines(string s) =>
        string.IsNullOrEmpty(s)
            ? Array.Empty<string>()
            : s.Replace("\r\n", "\n", StringComparison.Ordinal)
                .TrimEnd('\n')
                .Split('\n');

    [Fact]
    public void Empty_NoOutputExitZero()
    {
        var result = RunCli("empty");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(string.Empty, result.Stdout);
        Assert.Equal(string.Empty, result.Stderr);
    }

    [Fact]
    public void NpmBasic_FiveNpmCommandsOnly()
    {
        var result = RunCli("npm-basic");

        Assert.Equal(0, result.ExitCode);
        var lines = SplitLines(result.Stdout);
        Assert.Equal(5, lines.Count);
        Assert.All(lines, line => Assert.StartsWith("[npm]\t", line));
        Assert.Empty(result.Stderr);
    }

    [Fact]
    public void DotnetSln_EmitsSolutionAndProjectCommands()
    {
        var result = RunCli("dotnet-sln");

        Assert.Equal(0, result.ExitCode);
        var lines = SplitLines(result.Stdout);
        Assert.All(lines, line => Assert.StartsWith("[dotnet]\t", line));
        Assert.Contains(lines, l => l.Contains("dotnet build \"MyApp.sln\""));
        Assert.Contains(lines, l => l.Contains("dotnet test \"MyApp.sln\""));
        Assert.Contains(lines, l => l.Contains("dotnet restore \"MyApp.sln\""));
        Assert.Contains(lines, l => l.Contains("dotnet build \"App.csproj\""));
        Assert.Contains(lines, l => l.Contains("dotnet build \"Lib.csproj\""));
        Assert.Contains(lines, l => l.Contains("dotnet run --project \"App.csproj\""));
    }

    [Fact]
    public void Markdown_EmitsMdCommandsWithLineNumbers()
    {
        var result = RunCli("markdown");

        Assert.Equal(0, result.ExitCode);
        var lines = SplitLines(result.Stdout);
        Assert.NotEmpty(lines);
        Assert.All(lines, line => Assert.StartsWith("[md]\t", line));
        // Sources now contain just the filename; line numbers are in SourceLine field.
        Assert.All(lines, line => Assert.Matches(@"README\.md$", line));
    }

    [Fact]
    public void Docker_EmitsDockerCommands()
    {
        var result = RunCli("docker");

        Assert.Equal(0, result.ExitCode);
        var lines = SplitLines(result.Stdout);
        Assert.NotEmpty(lines);
        Assert.All(lines, line => Assert.StartsWith("[docker]\t", line));
    }

    [Fact]
    public void UserConfig_EmitsTerraformCommands()
    {
        var result = RunCli("user-config");

        Assert.Equal(0, result.ExitCode);
        var lines = SplitLines(result.Stdout);
        Assert.NotEmpty(lines);
        Assert.All(lines, line => Assert.StartsWith("[tf]\t", line));
        Assert.Contains(lines, l => l.Contains("terraform plan"));
        Assert.Contains(lines, l => l.Contains("terraform apply"));
    }

    [Fact]
    public void Multi_EmitsNpmDockerAndMdTags()
    {
        var result = RunCli("multi");

        Assert.Equal(0, result.ExitCode);
        var lines = SplitLines(result.Stdout);
        Assert.Contains(lines, l => l.StartsWith("[npm]\t", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.StartsWith("[docker]\t", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.StartsWith("[md]\t", StringComparison.Ordinal));
    }

    [Fact]
    public void NpmMalformed_ReportsToStderrButExitsZero()
    {
        var result = RunCli("npm-malformed");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(string.Empty, result.Stdout);
        Assert.Contains("[rr] detector 'npm' failed:", result.Stderr);
    }
}

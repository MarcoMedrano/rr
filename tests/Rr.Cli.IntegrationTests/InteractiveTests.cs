using System.Diagnostics;
using Rr.Cli.Commands;
using Rr.Config;
using Rr.Detectors;
using Rr.Protocol;
using Rr.Tui;
using Spectre.Console.Testing;
using Xunit;

namespace Rr.Cli.IntegrationTests;

public sealed class InteractiveTests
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

    private static ConsoleKeyInfo Key(ConsoleKey k, bool ctrl = false, bool shift = false, char? ch = null)
        => new(ch ?? '\0', k, shift, alt: false, control: ctrl);

    private sealed class FakeInputSource : IInputSource
    {
        private readonly Queue<ConsoleKeyInfo> _keys;
        public FakeInputSource(params ConsoleKeyInfo[] keys) => _keys = new(keys);
        public ConsoleKeyInfo ReadKey() => _keys.Count > 0
            ? _keys.Dequeue()
            : throw new InvalidOperationException("ran out of scripted keys");
    }

    private static InteractiveCommand BuildCommand(
        IInputSource input,
        StringWriter stdout,
        StringWriter stderr,
        out TestConsole console)
    {
        var fs = new RealFileSystem();
        var theme = Theme.Default with { ColorEnabled = false };
        console = new TestConsole().Interactive();
        console.Profile.Width = 100;

        var testConsole = console;
        var clipboard = new Rr.Clipboard.ClipboardCopier(
            new Rr.Clipboard.IClipboardBackend[]
            {
                new Rr.Clipboard.Backends.Osc52ClipboardBackend(TextWriter.Null),
            });
        return new InteractiveCommand(
            new ConfigLoader(fs),
            new WorkspaceScanner(),
            new DetectorFactory(),
            (inp, rend, loader) => new Picker(testConsole, inp, rend, loader),
            testConsole,
            input,
            theme,
            new ProtocolWriter(stdout),
            stderr,
            clipboard,
            isStderrTty: () => true);
    }

    [Fact]
    public void EmptyWorkspace_NoCommandsMessage_NoProtocolOutput()
    {
        var temp = Path.Combine(Path.GetTempPath(), "rr-it-empty-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            var stdout = new StringWriter();
            var stderr = new StringWriter();
            var input = new FakeInputSource(); // never read
            var cmd = BuildCommand(input, stdout, stderr, out _);

            var rc = cmd.Execute(temp);

            Assert.Equal(0, rc);
            Assert.Equal(string.Empty, stdout.ToString());
            Assert.Contains("no runnable commands found", stderr.ToString());
        }
        finally
        {
            try { Directory.Delete(temp, recursive: true); } catch { /* ignore */ }
        }
    }

    [Fact]
    public void MultiFixture_EnterFirstRow_WritesExecPayload()
    {
        var fixtureDir = Path.Combine(FixturesRoot, "multi");
        Assert.True(Directory.Exists(fixtureDir), $"Fixture missing: {fixtureDir}");

        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var input = new FakeInputSource(Key(ConsoleKey.Enter));
        var cmd = BuildCommand(input, stdout, stderr, out _);

        var rc = cmd.Execute(fixtureDir);

        Assert.Equal(0, rc);
        var output = stdout.ToString();
        Assert.StartsWith("EXEC\n", output, StringComparison.Ordinal);
        Assert.EndsWith("\n", output, StringComparison.Ordinal);
        // There must be exactly one EXEC payload.
        var lines = output.TrimEnd('\n').Split('\n');
        Assert.Equal(2, lines.Length);
        Assert.Equal("EXEC", lines[0]);
        Assert.False(string.IsNullOrWhiteSpace(lines[1]));
    }

    [Fact]
    public void MultiFixture_Escape_EmptyStdout()
    {
        var fixtureDir = Path.Combine(FixturesRoot, "multi");
        Assert.True(Directory.Exists(fixtureDir), $"Fixture missing: {fixtureDir}");

        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var input = new FakeInputSource(Key(ConsoleKey.Escape));
        var cmd = BuildCommand(input, stdout, stderr, out _);

        var rc = cmd.Execute(fixtureDir);

        Assert.Equal(0, rc);
        Assert.Equal(string.Empty, stdout.ToString());
    }

    [Fact]
    public void Spawn_NoTty_PrintsMessageAndExitsZero()
    {
        var fixtureDir = Path.Combine(FixturesRoot, "multi");
        Assert.True(Directory.Exists(fixtureDir), $"Fixture missing: {fixtureDir}");
        Assert.True(File.Exists(CliDll), $"CLI dll missing: {CliDll}");

        var psi = new ProcessStartInfo("dotnet", $"\"{CliDll}\"")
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
        if (!process.WaitForExit(10_000))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("CLI did not exit within 10s.");
        }

        Assert.Equal(0, process.ExitCode);
        Assert.Equal(string.Empty, stdout);
        Assert.Contains("interactive mode requires a terminal", stderr);
    }
}

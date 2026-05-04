using Rr.Clipboard.Backends;
using Xunit;

namespace Rr.Clipboard.Tests;

public class LinuxClipboardBackendTests
{
    private static LinuxClipboardBackend Build(FakeProcessRunner runner, Func<string, string?> env)
        => new(runner, env);

    private static Func<string, string?> EnvWith(params (string Key, string Value)[] entries)
    {
        var dict = entries.ToDictionary(e => e.Key, e => (string?)e.Value, StringComparer.OrdinalIgnoreCase);
        return key => dict.TryGetValue(key, out var v) ? v : null;
    }

    [Fact]
    public void Wayland_with_wlcopy_is_picked_first()
    {
        var runner = new FakeProcessRunner();
        runner.AvailableExecutables.Add("wl-copy");
        runner.AvailableExecutables.Add("xclip");
        var env = EnvWith(("WAYLAND_DISPLAY", "wayland-0"), ("DISPLAY", ":0"));

        var backend = Build(runner, env);
        var ok = backend.TryCopy("hello", out var error);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Single(runner.Calls);
        Assert.Equal("wl-copy", runner.Calls[0].Exe);
        Assert.Equal(string.Empty, runner.Calls[0].Args);
        Assert.Equal("hello", runner.Calls[0].Stdin);
    }

    [Fact]
    public void X11_with_xclip_is_picked_when_no_wayland()
    {
        var runner = new FakeProcessRunner();
        runner.AvailableExecutables.Add("xclip");
        runner.AvailableExecutables.Add("xsel");
        var env = EnvWith(("DISPLAY", ":0"));

        var backend = Build(runner, env);
        var ok = backend.TryCopy("payload", out _);

        Assert.True(ok);
        Assert.Equal("xclip", runner.Calls[0].Exe);
        Assert.Equal("-selection clipboard", runner.Calls[0].Args);
    }

    [Fact]
    public void X11_falls_through_to_xsel_when_xclip_missing()
    {
        var runner = new FakeProcessRunner();
        runner.AvailableExecutables.Add("xsel");
        var env = EnvWith(("DISPLAY", ":0"));

        var backend = Build(runner, env);
        var ok = backend.TryCopy("payload", out _);

        Assert.True(ok);
        Assert.Equal("xsel", runner.Calls[0].Exe);
        Assert.Equal("--clipboard --input", runner.Calls[0].Args);
    }

    [Fact]
    public void NoEnvVars_still_tries_tools_when_present_on_path()
    {
        // Common in tmux-over-ssh: env vars stripped, but binaries reachable.
        var runner = new FakeProcessRunner();
        runner.AvailableExecutables.Add("xclip");
        var env = EnvWith();

        var backend = Build(runner, env);
        var ok = backend.TryCopy("x", out _);

        Assert.True(ok);
        Assert.Equal("xclip", runner.Calls[0].Exe);
    }

    [Fact]
    public void NoToolsAvailable_returns_false_with_diagnostic()
    {
        var runner = new FakeProcessRunner();
        var env = EnvWith(("DISPLAY", ":0"));

        var backend = Build(runner, env);
        var ok = backend.TryCopy("x", out var error);

        Assert.False(ok);
        Assert.NotNull(error);
        Assert.Contains("install", error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TryCopy_propagates_runner_failure()
    {
        var runner = new FakeProcessRunner();
        runner.AvailableExecutables.Add("xclip");
        runner.Results["xclip"] = (false, "exit 1");
        var env = EnvWith(("DISPLAY", ":0"));

        var backend = Build(runner, env);
        var ok = backend.TryCopy("x", out var error);

        Assert.False(ok);
        Assert.Equal("exit 1", error);
    }
}

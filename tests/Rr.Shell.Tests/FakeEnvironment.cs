using Rr.Shell;

namespace Rr.Shell.Tests;

internal sealed class FakeEnvironment : IEnvironment
{
    public Dictionary<string, string> EnvVars { get; } = new(StringComparer.Ordinal);
    public string UserHome { get; set; } = "/home/user";
    public bool IsWindows { get; set; }
    public bool IsMacOS { get; set; }

    public string? Get(string name) =>
        EnvVars.TryGetValue(name, out var v) ? v : null;

    public string GetUserHome() => UserHome;
}

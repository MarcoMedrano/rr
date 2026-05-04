namespace Rr.Clipboard.Tests;

/// <summary>
/// Hand-rolled <see cref="IProcessRunner"/> stub. xUnit-only project rule — no Moq.
/// </summary>
public sealed class FakeProcessRunner : IProcessRunner
{
    public HashSet<string> AvailableExecutables { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<(string Exe, string Args, string Stdin)> Calls { get; } = new();
    public Dictionary<string, (bool Success, string? Error)> Results { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool IsOnPath(string executable) => AvailableExecutables.Contains(executable);

    public bool Run(string executable, string arguments, string stdin, out string? error)
    {
        Calls.Add((executable, arguments, stdin));
        if (Results.TryGetValue(executable, out var result))
        {
            error = result.Error;
            return result.Success;
        }
        error = null;
        return true;
    }
}

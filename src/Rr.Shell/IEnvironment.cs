namespace Rr.Shell;

public interface IEnvironment
{
    /// <summary>Looks up an environment variable. Returns null when unset.</summary>
    string? Get(string name);

    /// <summary>Returns the user's home directory (USERPROFILE on Windows, HOME on Unix).</summary>
    string GetUserHome();

    bool IsWindows { get; }
    bool IsMacOS { get; }
}

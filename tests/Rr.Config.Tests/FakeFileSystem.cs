using Rr.Config;

namespace Rr.Config.Tests;

internal sealed class FakeFileSystem : IFileSystem
{
    public HashSet<string> ExistsFiles { get; } = new(StringComparer.Ordinal);
    public HashSet<string> ExistsDirs { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> EnvVars { get; } = new(StringComparer.Ordinal);
    public string UserHome { get; set; } = "";
    public string AppData { get; set; } = "";
    public bool IsWindows { get; set; }

    bool IFileSystem.IsWindows => IsWindows;

    public bool FileExists(string path) => ExistsFiles.Contains(path);

    public bool DirectoryExists(string path) => ExistsDirs.Contains(path);

    public string? GetEnvVar(string name) =>
        EnvVars.TryGetValue(name, out var value) ? value : null;

    public string GetUserHome() => UserHome;

    public string GetAppData() => AppData;
}

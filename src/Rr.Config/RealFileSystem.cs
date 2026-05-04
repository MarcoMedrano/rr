namespace Rr.Config;

/// <summary>
/// Production <see cref="IFileSystem"/> backed by <see cref="System.IO"/>
/// and <see cref="Environment"/>. The only place that touches real OS state.
/// </summary>
public sealed class RealFileSystem : IFileSystem
{
    public bool IsWindows => OperatingSystem.IsWindows();

    public bool FileExists(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        return File.Exists(path);
    }

    public bool DirectoryExists(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        return Directory.Exists(path);
    }

    public string? GetEnvVar(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        return Environment.GetEnvironmentVariable(name);
    }

    public string GetUserHome() =>
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    public string GetAppData() =>
        OperatingSystem.IsWindows()
            ? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)
            : "";
}

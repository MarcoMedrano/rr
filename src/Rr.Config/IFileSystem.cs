namespace Rr.Config;

/// <summary>
/// Abstraction over file system, environment, and OS-platform queries
/// so that <see cref="ConfigPaths"/> can be tested without touching disk
/// or the real environment.
/// </summary>
public interface IFileSystem
{
    bool IsWindows { get; }

    bool FileExists(string path);

    bool DirectoryExists(string path);

    string? GetEnvVar(string name);

    /// <summary>
    /// %USERPROFILE% on Windows, ~ on Unix.
    /// </summary>
    string GetUserHome();

    /// <summary>
    /// %APPDATA% on Windows, "" on Unix.
    /// </summary>
    string GetAppData();
}

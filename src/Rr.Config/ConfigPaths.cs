namespace Rr.Config;

/// <summary>
/// Cross-platform config-file path resolution for the rr tool.
/// Pure path logic — does not parse, read, or write files.
/// </summary>
public static class ConfigPaths
{
    private const string GlobalConfigFileName = "config.toml";
    private const string ProjectConfigFileName = ".rr.toml";
    private const string AppDirName = "rr";

    /// <summary>
    /// Returns the canonical global config-file path for the current OS.
    /// The file is not guaranteed to exist; this is a pure path computation.
    /// </summary>
    /// <remarks>
    /// Windows: <c>%APPDATA%\rr\config.toml</c>, falling back to
    /// <c>&lt;home&gt;\AppData\Roaming\rr\config.toml</c> when APPDATA is missing.
    /// Unix: <c>$XDG_CONFIG_HOME/rr/config.toml</c>, falling back to
    /// <c>&lt;home&gt;/.config/rr/config.toml</c>.
    /// </remarks>
    public static string GlobalPath(IFileSystem fs)
    {
        ArgumentNullException.ThrowIfNull(fs);

        if (fs.IsWindows)
        {
            return WindowsGlobalPath(fs);
        }

        return UnixGlobalPath(fs);
    }

    private static string Combine(bool isWindows, params string[] parts)
    {
        var sep = isWindows ? '\\' : '/';
        var nonEmpty = parts.Where(static p => !string.IsNullOrEmpty(p)).ToArray();
        if (nonEmpty.Length == 0)
        {
            return string.Empty;
        }

        var head = nonEmpty[0].TrimEnd('\\', '/');
        var rest = nonEmpty.Skip(1).Select(p => p.Trim('\\', '/'));
        return string.Join(sep, new[] { head }.Concat(rest));
    }

    /// <summary>
    /// Walks upward from <paramref name="startDir"/> looking for a project
    /// config (<c>.rr.toml</c>). Stops at the first <c>.git</c> directory or
    /// at the filesystem root.
    /// </summary>
    /// <returns>
    /// Absolute path to the first <c>.rr.toml</c> found, or <c>null</c> if
    /// none is found before hitting a boundary.
    /// </returns>
    public static string? FindProjectPath(IFileSystem fs, string startDir)
    {
        ArgumentNullException.ThrowIfNull(fs);
        ArgumentException.ThrowIfNullOrWhiteSpace(startDir);

        var current = startDir;
        while (!string.IsNullOrEmpty(current))
        {
            var candidate = Combine(fs.IsWindows, current, ProjectConfigFileName);
            if (fs.FileExists(candidate))
            {
                return candidate;
            }

            var gitDir = Combine(fs.IsWindows, current, ".git");
            if (fs.DirectoryExists(gitDir))
            {
                return null;
            }

            var parent = GetParentDir(current, fs.IsWindows);
            if (string.IsNullOrEmpty(parent) || string.Equals(parent, current, StringComparison.Ordinal))
            {
                return null;
            }

            current = parent;
        }

        return null;
    }

    private static string? GetParentDir(string path, bool isWindows)
    {
        var sep = isWindows ? '\\' : '/';
        var trimmed = path.TrimEnd(sep);
        var idx = trimmed.LastIndexOf(sep);
        if (idx < 0)
        {
            return null;
        }

        if (idx == 0)
        {
            // Unix root "/" or Windows-rooted "\foo" -> root is "/" or "\"
            return sep.ToString();
        }

        // Windows drive root like "C:\foo" -> parent of "C:" is null at drive root
        if (isWindows && idx == 2 && trimmed.Length >= 3 && trimmed[1] == ':')
        {
            // e.g. "C:\foo" -> parent "C:\"
            return trimmed.Substring(0, 3);
        }

        return trimmed.Substring(0, idx);
    }

    private static string WindowsGlobalPath(IFileSystem fs)
    {
        var appData = fs.GetEnvVar("APPDATA");
        if (string.IsNullOrEmpty(appData))
        {
            appData = fs.GetAppData();
        }

        if (string.IsNullOrEmpty(appData))
        {
            var home = fs.GetUserHome();
            appData = Combine(true, home, "AppData", "Roaming");
        }

        return Combine(true, appData, AppDirName, GlobalConfigFileName);
    }

    private static string UnixGlobalPath(IFileSystem fs)
    {
        var xdg = fs.GetEnvVar("XDG_CONFIG_HOME");
        if (!string.IsNullOrEmpty(xdg))
        {
            return Combine(false, xdg, AppDirName, GlobalConfigFileName);
        }

        var home = fs.GetUserHome();
        return Combine(false, home, ".config", AppDirName, GlobalConfigFileName);
    }
}

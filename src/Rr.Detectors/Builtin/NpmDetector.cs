using System.Text.Json;
using System.Text.Json.Serialization;
using Rr.Core;

namespace Rr.Detectors.Builtin;

/// <summary>
/// Detects an npm workspace by reading <c>package.json</c> in the workspace
/// top level. Emits one <see cref="Command"/> per script in <c>scripts</c>,
/// always emits <c>npm install</c>, and additionally <c>npm ci</c> if a
/// <c>package-lock.json</c> sits beside it.
/// </summary>
public sealed class NpmDetector : IDetector
{
    private const string PackageJsonName = "package.json";
    private const string PackageLockName = "package-lock.json";

    public string Tag => "npm";

    public bool Enabled { get; }

    public NpmDetector(RrConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        Enabled = !config.BuiltinToggles.TryGetValue(Tag, out var toggle)
            || toggle.Enabled;
    }

    /// <summary>
    /// Inspects <paramref name="ctx"/> for an npm workspace and yields commands.
    /// </summary>
    /// <remarks>
    /// May throw <see cref="System.IO.IOException"/>,
    /// <see cref="System.UnauthorizedAccessException"/>, or
    /// <see cref="System.Text.Json.JsonException"/> when <c>package.json</c>
    /// is unreadable or malformed. The DetectorAggregator catches and reports
    /// these via <see cref="IDetectorErrorSink"/>; callers using
    /// <see cref="IDetector"/> directly must handle them.
    /// </remarks>
    public IEnumerable<Command> Detect(WorkspaceContext ctx)
    {
        ArgumentNullException.ThrowIfNull(ctx);

        if (!Enabled)
        {
            return Array.Empty<Command>();
        }

        FileEntry? packageJson = null;
        var hasLockfile = false;
        foreach (var f in ctx.Files)
        {
            if (f.IsDirectory)
            {
                continue;
            }

            if (packageJson is null && IsPackageJson(f))
            {
                packageJson = f;
            }
            else if (!hasLockfile && IsPackageLock(f))
            {
                hasLockfile = true;
            }

            if (packageJson is not null && hasLockfile)
            {
                break;
            }
        }

        if (packageJson is null)
        {
            return Array.Empty<Command>();
        }

        var json = File.ReadAllText(packageJson.FullPath);
        var parsed = JsonSerializer.Deserialize(
            json,
            NpmJsonContext.Default.PackageJson);

        var commands = new List<Command>();

        if (parsed?.scripts is { Count: > 0 } scripts)
        {
            foreach (var key in scripts.Keys)
            {
                commands.Add(new Command(
                    Run: $"npm run {key}",
                    Tag: Tag,
                    Source: "package.json",
                    Priority: CommandPriorities.Script,
                    SourceLine: FindKeyLine(json, key)));
            }
        }

        commands.Add(new Command(
            Run: "npm install",
            Tag: Tag,
            Source: "package.json",
            Priority: CommandPriorities.Bootstrap,
            SourceLine: null));

        if (hasLockfile)
        {
            commands.Add(new Command(
                Run: "npm ci",
                Tag: Tag,
                Source: "package.json",
                Priority: CommandPriorities.Bootstrap,
                SourceLine: null));
        }

        return commands;
    }

    private static bool IsPackageJson(FileEntry f) =>
        string.Equals(f.Name, PackageJsonName, StringComparison.OrdinalIgnoreCase);

    private static bool IsPackageLock(FileEntry f) =>
        string.Equals(f.Name, PackageLockName, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Scans <paramref name="rawJson"/> for the literal string <c>"<paramref name="key"/>"</c>
    /// (with surrounding double-quotes) and returns the 1-based line number where it is found,
    /// or null if not found. Counts newlines before the match position.
    /// </summary>
    /// <remarks>
    /// This is AOT-safe: uses plain string.IndexOf + newline counting, no regex, no reflection.
    /// </remarks>
    private static int? FindKeyLine(string rawJson, string key)
    {
        ArgumentNullException.ThrowIfNull(rawJson);
        ArgumentNullException.ThrowIfNull(key);

        // Search for "key": to distinguish keys from values that might contain the same quoted text.
        var target = $"\"{key}\":";
        var idx = rawJson.IndexOf(target, StringComparison.Ordinal);
        if (idx < 0)
        {
            return null;
        }

        var line = 1;
        for (var i = 0; i < idx; i++)
        {
            if (rawJson[i] == '\n')
            {
                line++;
            }
        }

        return line;
    }

    /// <summary>
    /// Test-only wrapper to expose FindKeyLine for unit testing.
    /// </summary>
    internal static int? FindKeyLineForTest(string key, string rawJson) =>
        FindKeyLine(rawJson, key);
}

internal sealed class PackageJson
{
#pragma warning disable IDE1006 // Naming Styles - lowercase matches package.json keys for AOT JSON
    public Dictionary<string, string>? scripts { get; init; }
#pragma warning restore IDE1006
}

[JsonSerializable(typeof(PackageJson))]
internal sealed partial class NpmJsonContext : JsonSerializerContext
{
}

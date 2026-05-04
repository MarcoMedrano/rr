using Rr.Core;

namespace Rr.Config;

/// <summary>
/// Composes <see cref="ConfigPaths"/> and <see cref="TomlMapper"/> to produce
/// a frozen <see cref="RrConfig"/> from the global + project TOML files.
/// </summary>
public sealed class ConfigLoader
{
    private readonly IFileSystem _fs;
    private readonly Func<string, string> _readAllText;

    public ConfigLoader(IFileSystem fs)
        : this(fs, File.ReadAllText)
    {
    }

    /// <summary>
    /// Test-only constructor that lets tests inject a fake reader so they can
    /// simulate IO failures without touching disk.
    /// </summary>
    internal ConfigLoader(IFileSystem fs, Func<string, string> readAllText)
    {
        ArgumentNullException.ThrowIfNull(fs);
        ArgumentNullException.ThrowIfNull(readAllText);
        _fs = fs;
        _readAllText = readAllText;
    }

    /// <summary>
    /// Reads the global config (if present) and the project config found by
    /// walking up from <paramref name="cwd"/>, then merges them per the rules
    /// documented in the spec.
    /// </summary>
    public RrConfig Load(string cwd)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cwd);

        var warnings = new List<ConfigWarning>();
        var globalPath = ConfigPaths.GlobalPath(_fs);
        var projectPath = ConfigPaths.FindProjectPath(_fs, cwd);

        var (globalCfg, hasGlobal) = LoadOne(globalPath, warnings);
        var (projectCfg, hasProject) = projectPath is null
            ? (RrConfig.Empty, false)
            : LoadOne(projectPath, warnings);

        var merged = Merge(globalCfg, hasGlobal, projectCfg, hasProject);

        return merged with
        {
            Warnings = warnings.Select(w => w.ToString()).ToArray(),
        };
    }

    private (RrConfig Cfg, bool HasFile) LoadOne(
        string path,
        List<ConfigWarning> warnings)
    {
        if (!_fs.FileExists(path))
        {
            return (RrConfig.Empty, false);
        }

        string text;
        try
        {
            text = _readAllText(path);
        }
        catch (IOException ex)
        {
            warnings.Add(new ConfigWarning(path, ex.Message));
            return (RrConfig.Empty, false);
        }
        catch (UnauthorizedAccessException ex)
        {
            warnings.Add(new ConfigWarning(path, ex.Message));
            return (RrConfig.Empty, false);
        }

        var (cfg, fileWarnings) = TomlMapper.Map(text, path);
        warnings.AddRange(fileWarnings);
        return (cfg, true);
    }

    /// <summary>
    /// Top-level keys: project replaces global (no deep merge), except
    /// <c>[[detector]]</c> arrays which append (global first, then project).
    /// </summary>
    private static RrConfig Merge(
        RrConfig global,
        bool hasGlobal,
        RrConfig project,
        bool hasProject)
    {
        if (!hasGlobal && !hasProject)
        {
            return RrConfig.Empty;
        }

        // BuiltinToggles: project replaces if project file has any; else global.
        var toggles = project.BuiltinToggles.Count > 0
            ? project.BuiltinToggles
            : global.BuiltinToggles;

        // Markdown: project replaces if project file is present and parsed a
        // [markdown] block (signaled by project.Markdown != Default reference).
        // Empty project file maps to RrConfig.Empty whose Markdown is Default,
        // so identity check is sufficient here.
        var markdown = hasProject && !ReferenceEquals(project.Markdown, MarkdownConfig.Default)
            ? project.Markdown
            : (hasGlobal && !ReferenceEquals(global.Markdown, MarkdownConfig.Default)
                ? global.Markdown
                : MarkdownConfig.Default);

        // Detectors: append, global first.
        var detectors = new List<UserDetectorConfig>(
            global.UserDetectors.Count + project.UserDetectors.Count);
        detectors.AddRange(global.UserDetectors);
        detectors.AddRange(project.UserDetectors);

        return new RrConfig(
            toggles,
            markdown,
            detectors,
            Array.Empty<string>());
    }
}

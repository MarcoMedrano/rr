using Rr.Core;

namespace Rr.Detectors.Builtin;

/// <summary>
/// Detects .NET solutions and projects in the workspace top level
/// (<c>*.sln</c>, <c>*.csproj</c>, <c>*.fsproj</c>, <c>*.vbproj</c>) and
/// emits standard <c>dotnet</c> commands per artifact.
/// </summary>
/// <remarks>
/// Priority layout (higher floats higher in the picker):
///   sln build    = 10 (Script)
///   sln test     =  9
///   proj run     =  9 (Run, conditional on Exe OutputType)
///   proj build   =  8
///   proj test    =  7
///   sln restore  =  5 (Bootstrap)
///   proj restore =  4
///
/// IO errors reading project XML propagate to the caller. Malformed XML on a project
/// causes that project to be skipped, not propagated. The DetectorAggregator handles
/// any propagated exception and continues with other detectors.
/// </remarks>
public sealed class DotnetDetector : IDetector
{
    // Per-project priorities (sub-Script). Solutions use Script/Bootstrap.
    private const int ProjectBuildPriority = 8;
    // Solution-level test sits at the same numeric priority as project-level run (CommandPriorities.Run).
    // The collision is coincidental: solution test is "do the action" for a multi-project workspace,
    // while Run is the equivalent for an executable project.
    private const int SolutionTestPriority = 9;
    private const int ProjectTestPriority = 7;
    private const int ProjectRestorePriority = 4;

    public string Tag => "dotnet";

    public bool Enabled { get; }

    public DotnetDetector(RrConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        Enabled = !config.BuiltinToggles.TryGetValue(Tag, out var toggle)
            || toggle.Enabled;
    }

    /// <summary>
    /// Inspects <paramref name="ctx"/> for .NET artifacts and yields commands.
    /// </summary>
    /// <remarks>
    /// May throw <see cref="System.IO.IOException"/> or
    /// <see cref="System.UnauthorizedAccessException"/> if a project XML file
    /// becomes unreadable mid-scan. Malformed XML (<see cref="System.Xml.XmlException"/>)
    /// is caught internally and causes the offending project to be skipped — no
    /// commands are emitted for it, but sibling projects continue to be processed.
    /// The DetectorAggregator catches IO exceptions and reports them via
    /// <see cref="IDetectorErrorSink"/>; callers using <see cref="IDetector"/>
    /// directly must handle them.
    /// </remarks>
    public IEnumerable<Command> Detect(WorkspaceContext ctx)
    {
        ArgumentNullException.ThrowIfNull(ctx);

        if (!Enabled)
        {
            return Array.Empty<Command>();
        }

        var commands = new List<Command>();
        foreach (var f in ctx.Files)
        {
            if (f.IsDirectory)
            {
                continue;
            }

            if (HasExtension(f.Name, ".sln"))
            {
                EmitSolutionCommands(commands, f.Name);
                continue;
            }

            if (IsProjectFile(f.Name))
            {
                EmitProjectCommands(commands, f);
            }
        }

        return commands;
    }

    private void EmitSolutionCommands(List<Command> commands, string fileName)
    {
        // SourceLine is null — no specific line in the .sln maps to these commands —
        // but Source is the .sln itself so the picker's source-strip can show its origin.
        commands.Add(new Command(
            Run: $"dotnet build \"{fileName}\"",
            Tag: Tag,
            Source: fileName,
            Priority: CommandPriorities.Script));
        commands.Add(new Command(
            Run: $"dotnet test \"{fileName}\"",
            Tag: Tag,
            Source: fileName,
            Priority: SolutionTestPriority));
        commands.Add(new Command(
            Run: $"dotnet restore \"{fileName}\"",
            Tag: Tag,
            Source: fileName,
            Priority: CommandPriorities.Bootstrap));
    }

    private void EmitProjectCommands(List<Command> commands, FileEntry file)
    {
        var inspection = DotnetProjectXmlReader.Inspect(file.FullPath);
        if (!inspection.Parsed)
        {
            // Malformed XML — skip this project entirely.
            return;
        }

        // SourceLine is null for build/test/restore — no specific line in the project
        // file maps to them — but Source is the project file itself so the picker's
        // source-strip shows where the command came from.
        commands.Add(new Command(
            Run: $"dotnet build \"{file.Name}\"",
            Tag: Tag,
            Source: file.Name,
            Priority: ProjectBuildPriority));
        commands.Add(new Command(
            Run: $"dotnet test \"{file.Name}\"",
            Tag: Tag,
            Source: file.Name,
            Priority: ProjectTestPriority));
        commands.Add(new Command(
            Run: $"dotnet restore \"{file.Name}\"",
            Tag: Tag,
            Source: file.Name,
            Priority: ProjectRestorePriority));

        if (inspection.IsExecutable)
        {
            // dotnet run maps to the <OutputType>Exe</OutputType> line.
            commands.Add(new Command(
                Run: $"dotnet run --project \"{file.Name}\"",
                Tag: Tag,
                Source: file.Name,
                Priority: CommandPriorities.Run,
                SourceLine: inspection.OutputTypeLine));
        }
    }

    private static bool IsProjectFile(string name) =>
        HasExtension(name, ".csproj")
        || HasExtension(name, ".fsproj")
        || HasExtension(name, ".vbproj");

    private static bool HasExtension(string name, string extension) =>
        name.EndsWith(extension, StringComparison.OrdinalIgnoreCase);
}

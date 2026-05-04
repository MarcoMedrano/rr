using Rr.Core;

namespace Rr.Detectors.Builtin;

/// <summary>
/// Detects Docker artifacts at the workspace top level: <c>Dockerfile</c> and
/// the four canonical compose filenames (<c>compose.yml</c>,
/// <c>compose.yaml</c>, <c>docker-compose.yml</c>, <c>docker-compose.yaml</c>).
/// Emits a <c>docker build</c> command when a Dockerfile is present and the
/// standard compose lifecycle commands when any compose file is present.
/// </summary>
/// <remarks>
/// File matching is case-insensitive. The detector reads no file content;
/// only filenames matter, so no IO error policy is documented here.
/// </remarks>
public sealed class DockerDetector : IDetector
{
    private const string DockerfileName = "Dockerfile";
    private const string FallbackImageTag = "image";

    // Priority 11: above Script=10 because `docker compose up -d` is the
    // most common compose action. Kept inline (rather than in
    // CommandPriorities) since it's specific to this detector.
    private const int ComposeUpDetachedPriority = 11;
    private const int ComposeDownPriority = 9;
    private const int ComposeLogsPriority = 8;
    private const int ComposePsPriority = 7;
    private const int DockerBuildPriority = 8;

    // Compose filename preference order. First match wins.
    private static readonly string[] ComposeNames =
    {
        "compose.yml",
        "compose.yaml",
        "docker-compose.yml",
        "docker-compose.yaml",
    };

    public string Tag => "docker";

    public bool Enabled { get; }

    public DockerDetector(RrConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        Enabled = !config.BuiltinToggles.TryGetValue(Tag, out var toggle)
            || toggle.Enabled;
    }

    public IEnumerable<Command> Detect(WorkspaceContext ctx)
    {
        ArgumentNullException.ThrowIfNull(ctx);

        if (!Enabled)
        {
            return Array.Empty<Command>();
        }

        var hasDockerfile = false;
        // composeIndex tracks the highest-preference compose filename
        // encountered so far. Lower index = higher preference.
        var composeIndex = ComposeNames.Length;

        foreach (var f in ctx.Files)
        {
            if (f.IsDirectory)
            {
                continue;
            }

            if (!hasDockerfile && IsDockerfile(f.Name))
            {
                hasDockerfile = true;
                continue;
            }

            var idx = ComposeIndex(f.Name);
            if (idx >= 0 && idx < composeIndex)
            {
                composeIndex = idx;
            }
        }

        if (!hasDockerfile && composeIndex == ComposeNames.Length)
        {
            return Array.Empty<Command>();
        }

        var commands = new List<Command>();

        if (hasDockerfile)
        {
            commands.Add(BuildDockerfileCommand(ctx.Cwd));
        }

        if (composeIndex < ComposeNames.Length)
        {
            AddComposeCommands(commands, ComposeNames[composeIndex]);
        }

        return commands;
    }

    private static Command BuildDockerfileCommand(string cwd)
    {
        var name = Path.GetFileName(cwd);
        var imageTag = string.IsNullOrEmpty(name)
            ? FallbackImageTag
            : name.ToLowerInvariant();

        return new Command(
            Run: $"docker build -t {imageTag} .",
            Tag: "docker",
            Source: DockerfileName,
            Priority: DockerBuildPriority);
    }

    private static void AddComposeCommands(List<Command> commands, string source)
    {
        commands.Add(new Command(
            Run: "docker compose up -d",
            Tag: "docker",
            Source: source,
            Priority: ComposeUpDetachedPriority));

        commands.Add(new Command(
            Run: "docker compose up",
            Tag: "docker",
            Source: source,
            Priority: CommandPriorities.Script));

        commands.Add(new Command(
            Run: "docker compose down",
            Tag: "docker",
            Source: source,
            Priority: ComposeDownPriority));

        commands.Add(new Command(
            Run: "docker compose logs -f",
            Tag: "docker",
            Source: source,
            Priority: ComposeLogsPriority));

        commands.Add(new Command(
            Run: "docker compose ps",
            Tag: "docker",
            Source: source,
            Priority: ComposePsPriority));
    }

    private static bool IsDockerfile(string name) =>
        string.Equals(name, DockerfileName, StringComparison.OrdinalIgnoreCase);

    private static int ComposeIndex(string name)
    {
        for (var i = 0; i < ComposeNames.Length; i++)
        {
            if (string.Equals(name, ComposeNames[i], StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return -1;
    }
}

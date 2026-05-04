using Rr.Core;

namespace Rr.Detectors;

/// <summary>
/// User-extensibility detector. One instance corresponds to one
/// <c>[[detector]]</c> block in the user's TOML config. For each file in
/// <see cref="WorkspaceContext.Files"/> matching the spec's
/// <see cref="UserDetectorConfig.Match"/> glob, emits one
/// <see cref="Command"/> per entry in
/// <see cref="UserDetectorConfig.Commands"/> after applying
/// <see cref="Templating"/>.
/// </summary>
/// <remarks>
/// Reads no file contents — templating only consumes path metadata.
/// User-defined detectors are always enabled when present; the user opts
/// out by removing the <c>[[detector]]</c> block.
/// </remarks>
public sealed class UserConfigDetector : IDetector
{
    private readonly UserDetectorConfig _spec;

    public string Tag => _spec.Tag;

    public bool Enabled => true;

    public UserConfigDetector(UserDetectorConfig spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        _spec = spec;
    }

    public IEnumerable<Command> Detect(WorkspaceContext ctx)
    {
        ArgumentNullException.ThrowIfNull(ctx);

        var commands = new List<Command>();
        foreach (var file in ctx.Files)
        {
            if (file.IsDirectory)
            {
                continue;
            }
            if (!GlobMatcher.IsMatch(_spec.Match, file))
            {
                continue;
            }

            foreach (var template in _spec.Commands)
            {
                var run = Templating.Apply(template, file, ctx.Cwd);
                commands.Add(new Command(
                    Run: run,
                    Tag: _spec.Tag,
                    Source: file.Name,
                    Priority: CommandPriorities.Default));
            }
        }

        return commands;
    }
}

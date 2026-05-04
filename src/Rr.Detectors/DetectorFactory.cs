using Rr.Core;
using Rr.Detectors.Builtin;

namespace Rr.Detectors;

/// <summary>
/// Builds the ordered list of <see cref="IDetector"/>s the
/// <see cref="DetectorAggregator"/> should run for a given
/// <see cref="RrConfig"/>.
/// </summary>
/// <remarks>
/// All four built-in detectors are instantiated unconditionally — their
/// constructors only consult <see cref="RrConfig.BuiltinToggles"/> and are
/// cheap. Disabled built-ins are then filtered out of the result list. One
/// <see cref="UserConfigDetector"/> is appended per
/// <see cref="UserDetectorConfig"/> in TOML order.
/// Order: built-ins first (npm, dotnet, md, docker), then user detectors.
/// </remarks>
public sealed class DetectorFactory
{
    /// <summary>
    /// Returns the ordered list of detectors to run. The returned order is
    /// <b>observable</b>: <see cref="DetectorAggregator"/> iterates detectors
    /// in input order, and the first detector to emit a given
    /// <c>(Tag, Run)</c> command wins the dedup tie — its
    /// <see cref="Command.Source"/> is the one that survives.
    /// </summary>
    /// <remarks>
    /// Built-ins (<c>npm</c>, <c>dotnet</c>, <c>md</c>, <c>docker</c>) are
    /// emitted first, then user detectors in TOML order. As a consequence,
    /// when a user detector shares a tag with a built-in (e.g. a user
    /// <c>[[detector]] tag = "npm"</c>) and produces a command with the same
    /// <c>Run</c>, the <b>built-in wins</b> because it appears first in the
    /// list.
    /// </remarks>
    public IReadOnlyList<IDetector> Build(RrConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        var detectors = new List<IDetector>();

        var builtins = new IDetector[]
        {
            new NpmDetector(config),
            new DotnetDetector(config),
            new MarkdownDetector(config),
            new DockerDetector(config),
        };

        foreach (var d in builtins)
        {
            if (d.Enabled)
            {
                detectors.Add(d);
            }
        }

        foreach (var spec in config.UserDetectors)
        {
            if (spec is null)
            {
                continue;
            }
            detectors.Add(new UserConfigDetector(spec));
        }

        return detectors;
    }
}

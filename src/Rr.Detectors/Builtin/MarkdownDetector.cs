using Rr.Core;

namespace Rr.Detectors.Builtin;

/// <summary>
/// Detects <c>*.md</c> files at the top level of the workspace and emits one
/// <see cref="Command"/> per runnable line found in fenced code blocks whose
/// language label appears in <see cref="MarkdownConfig.Fences"/>.
/// </summary>
/// <remarks>
/// Files larger than 1 MB are silently skipped (no commands, no exception).
/// IO errors reading a markdown file propagate to the caller, consistent with
/// <see cref="NpmDetector"/> and <see cref="DotnetDetector"/>. Parsing is
/// delegated to <see cref="MarkdownFenceParser"/>; only well-formed
/// triple-backtick fences at column 0 are recognized. The universal
/// continuation character is <c>\</c> at end of line, regardless of fence
/// label — pwsh blocks using backtick continuation will produce one command
/// per line, which is acceptable for v1.
/// </remarks>
public sealed class MarkdownDetector : IDetector
{
    private const long MaxFileSizeBytes = 1024L * 1024L; // 1 MB
    private const string MarkdownExtension = ".md";

    private readonly IReadOnlySet<string> _runnableFences;

    public string Tag => "md";

    public bool Enabled { get; }

    public MarkdownDetector(RrConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        Enabled = !config.BuiltinToggles.TryGetValue(Tag, out var toggle)
            || toggle.Enabled;

        _runnableFences = BuildFenceSet(config.Markdown.Fences);
    }

    /// <summary>
    /// Inspects <paramref name="ctx"/> for top-level <c>*.md</c> files and
    /// yields commands extracted from runnable fenced code blocks.
    /// </summary>
    /// <remarks>
    /// May throw <see cref="System.IO.IOException"/> or
    /// <see cref="System.UnauthorizedAccessException"/> when a markdown file
    /// becomes unreadable mid-scan. The DetectorAggregator catches these and
    /// reports them via <c>IDetectorErrorSink</c>; callers using
    /// <see cref="IDetector"/> directly must handle them.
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
            if (!IsMarkdown(f.Name))
            {
                continue;
            }
            if (f.Size > MaxFileSizeBytes)
            {
                continue;
            }

            EmitCommandsFromFile(commands, f);
        }

        return commands;
    }

    private void EmitCommandsFromFile(List<Command> commands, FileEntry file)
    {
        var content = File.ReadAllText(file.FullPath);
        foreach (var entry in MarkdownFenceParser.Parse(content, _runnableFences))
        {
            commands.Add(new Command(
                Run: entry.Run,
                Tag: Tag,
                Source: file.Name,
                Priority: CommandPriorities.Default,
                SourceLine: entry.LineNumber));
        }
    }

    private static bool IsMarkdown(string name) =>
        name.EndsWith(MarkdownExtension, StringComparison.OrdinalIgnoreCase);

    private static IReadOnlySet<string> BuildFenceSet(IReadOnlyList<string> fences)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var fence in fences)
        {
            if (!string.IsNullOrWhiteSpace(fence))
            {
                set.Add(fence);
            }
        }
        return set;
    }
}

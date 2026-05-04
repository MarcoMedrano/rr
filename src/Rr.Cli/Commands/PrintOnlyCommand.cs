using Rr.Config;
using Rr.Core;
using Rr.Detectors;

namespace Rr.Cli.Commands;

/// <summary>
/// Implements the <c>--print-only</c> mode: load config, scan workspace,
/// run all enabled detectors, and write each <see cref="Command"/> to stdout
/// as <c>[tag]\trun\tsource\n</c>.
/// </summary>
public sealed class PrintOnlyCommand
{
    private readonly ConfigLoader _configLoader;
    private readonly WorkspaceScanner _scanner;
    private readonly DetectorFactory _detectorFactory;
    private readonly TextWriter _stdout;
    private readonly TextWriter _stderr;

    public PrintOnlyCommand(
        ConfigLoader configLoader,
        WorkspaceScanner scanner,
        DetectorFactory detectorFactory,
        TextWriter stdout,
        TextWriter stderr)
    {
        ArgumentNullException.ThrowIfNull(configLoader);
        ArgumentNullException.ThrowIfNull(scanner);
        ArgumentNullException.ThrowIfNull(detectorFactory);
        ArgumentNullException.ThrowIfNull(stdout);
        ArgumentNullException.ThrowIfNull(stderr);

        _configLoader = configLoader;
        _scanner = scanner;
        _detectorFactory = detectorFactory;
        _stdout = stdout;
        _stderr = stderr;
    }

    public int Execute(string cwd)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cwd);

        try
        {
            var config = _configLoader.Load(cwd);

            foreach (var warning in config.Warnings)
            {
                _stderr.Write(warning + "\n");
            }

            var files = _scanner.Scan(cwd);
            var ctx = new WorkspaceContext(cwd, files, config);

            var detectors = _detectorFactory.Build(config);
            var errorSink = new StderrErrorSink(_stderr);
            var aggregator = new DetectorAggregator(detectors, errorSink);

            var commands = aggregator.Run(ctx);
            foreach (var command in commands)
            {
                _stdout.Write($"[{command.Tag}]\t{command.Run}\t{command.Source}\n");
            }

            return 0;
        }
        catch (Exception ex)
        {
            _stderr.Write($"[rr] error: {ex.GetType().Name}: {ex.Message}\n");
            return 1;
        }
    }
}

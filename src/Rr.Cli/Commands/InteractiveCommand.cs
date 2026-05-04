using Rr.Clipboard;
using Rr.Config;
using Rr.Core;
using Rr.Detectors;
using Rr.Protocol;
using Rr.Shell;
using Rr.Tui;
using Spectre.Console;

namespace Rr.Cli.Commands;

/// <summary>
/// Implements the default interactive mode: detects TTY availability, runs the
/// Plan 1 pipeline (config + scan + detect + aggregate), drives the Spectre
/// picker, and routes the resulting <see cref="PickerOutcome"/> through the
/// <see cref="ProtocolWriter"/> so the wrapper can act on it.
/// </summary>
public sealed class InteractiveCommand
{
    private readonly ConfigLoader _configLoader;
    private readonly WorkspaceScanner _scanner;
    private readonly DetectorFactory _detectorFactory;
    private readonly Func<IInputSource, Renderer, Func<IReadOnlyList<Command>>, Picker> _pickerFactory;
    private readonly IAnsiConsole _stderrConsole;
    private readonly IInputSource _input;
    private readonly Theme _theme;
    private readonly ProtocolWriter _protocolWriter;
    private readonly TextWriter _rawStderr;
    private readonly Func<bool> _isStderrTty;
    private readonly IEnvironment _env;
    private readonly AutoInstallPrompt? _autoInstall;
    private readonly ClipboardCopier _clipboard;

    public InteractiveCommand(
        ConfigLoader configLoader,
        WorkspaceScanner scanner,
        DetectorFactory detectorFactory,
        Func<IInputSource, Renderer, Func<IReadOnlyList<Command>>, Picker> pickerFactory,
        IAnsiConsole stderrConsole,
        IInputSource input,
        Theme theme,
        ProtocolWriter protocolWriter,
        TextWriter rawStderr,
        ClipboardCopier clipboard,
        Func<bool>? isStderrTty = null,
        IEnvironment? env = null,
        AutoInstallPrompt? autoInstall = null)
    {
        ArgumentNullException.ThrowIfNull(configLoader);
        ArgumentNullException.ThrowIfNull(scanner);
        ArgumentNullException.ThrowIfNull(detectorFactory);
        ArgumentNullException.ThrowIfNull(pickerFactory);
        ArgumentNullException.ThrowIfNull(stderrConsole);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(protocolWriter);
        ArgumentNullException.ThrowIfNull(rawStderr);
        ArgumentNullException.ThrowIfNull(clipboard);

        _configLoader = configLoader;
        _scanner = scanner;
        _detectorFactory = detectorFactory;
        _pickerFactory = pickerFactory;
        _stderrConsole = stderrConsole;
        _input = input;
        _theme = theme;
        _protocolWriter = protocolWriter;
        _rawStderr = rawStderr;
        _clipboard = clipboard;
        _isStderrTty = isStderrTty ?? DefaultIsStderrTty;
        _env = env ?? new RealEnvironment();
        _autoInstall = autoInstall;
    }

    public int Execute(string cwd)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cwd);

        // Auto-install hook: fires when not already wrapped and stderr is a TTY.
        if (string.IsNullOrEmpty(_env.Get("RR_WRAPPED")) && _isStderrTty())
        {
            if (_autoInstall is not null && _autoInstall.Run())
            {
                // Wrapper just got installed. The user has to source the rc file before
                // EXEC payloads will be picked up — opening the picker now would write
                // EXEC to stdout with no consumer. Exit cleanly; the prompt already told
                // the user how to activate.
                return 0;
            }
            // Otherwise fall through: existing TTY check + interactive flow runs as before.
        }

        if (!_isStderrTty())
        {
            _rawStderr.Write("[rr] interactive mode requires a terminal — try --print-only\n");
            return 0;
        }

        try
        {
            var commands = LoadCommands(cwd);

            if (commands.Count == 0)
            {
                _rawStderr.Write($"[rr] no runnable commands found in {cwd}\n");
                return 0;
            }

            var renderer = new Renderer(_theme);
            var picker = _pickerFactory(_input, renderer, () => LoadCommands(cwd));
            var state = new PickerState(commands);

            var outcome = picker.Run(state, cwd);

            switch (outcome)
            {
                case PickerOutcome.Exec exec:
                    _protocolWriter.WriteExec(exec.Command);
                    return 0;
                case PickerOutcome.Copy copy:
                    var clipResult = _clipboard.Copy(copy.Command);
                    if (!clipResult.Success)
                    {
                        _rawStderr.Write($"[rr] clipboard copy failed: {clipResult.Error}\n");
                    }
                    _protocolWriter.WriteCopy(copy.Command);
                    return 0;
                case PickerOutcome.Cancelled:
                    _protocolWriter.WriteCancelled();
                    return 0;
                default:
                    return 0;
            }
        }
        catch (Exception ex)
        {
            _rawStderr.Write($"[rr] error: {ex.GetType().Name}: {ex.Message}\n");
            return 1;
        }
    }

    private IReadOnlyList<Command> LoadCommands(string cwd)
    {
        var config = _configLoader.Load(cwd);

        foreach (var warning in config.Warnings)
        {
            _rawStderr.Write(warning + "\n");
        }

        var files = _scanner.Scan(cwd);
        var ctx = new WorkspaceContext(cwd, files, config);

        var detectors = _detectorFactory.Build(config);
        var errorSink = new StderrErrorSink(_rawStderr);
        var aggregator = new DetectorAggregator(detectors, errorSink);

        return aggregator.Run(ctx);
    }

    private static bool DefaultIsStderrTty()
        => Environment.UserInteractive && !Console.IsErrorRedirected;
}

using System.Text;
using Rr.Cli.Commands;
using Rr.Config;
using Rr.Detectors;
using Rr.Protocol;
using Rr.Tui;
using Spectre.Console;
using ShellFs = Rr.Shell.RealFileSystem;
using ShellEnv = Rr.Shell.RealEnvironment;

namespace Rr.Cli;

public static class Program
{
    private const string VersionString = "rr 0.1.0";

    public static int Main(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var parsed = ArgParser.Parse(args);

        if (parsed.ShowHelp)
        {
            HelpCommand.Print(Console.Out);
            return parsed.UsageError ? 64 : 0;
        }

        if (parsed.ShowVersion)
        {
            Console.Out.WriteLine(VersionString);
            return 0;
        }

        switch (parsed.Mode)
        {
            case Mode.Init:
            {
                Console.OutputEncoding = new UTF8Encoding(false);
                var shellFs = new ShellFs();
                var shellEnv = new ShellEnv();
                var cmd = new InitCommand(
                    Rr.Shell.WrapperLoader.Load,
                    new Rr.Shell.WrapperWriter(shellFs),
                    Rr.Shell.ShellRcResolver.RcCandidates,
                    shellEnv,
                    shellFs,
                    Console.Out,
                    Console.Error);
                return cmd.Execute(parsed.InitShell!.Value, parsed.InitWrite);
            }
            case Mode.PrintOnly:
            {
                Console.OutputEncoding = new UTF8Encoding(false);
                var fs = new RealFileSystem();
                var cmd = new PrintOnlyCommand(
                    new ConfigLoader(fs),
                    new WorkspaceScanner(),
                    new DetectorFactory(),
                    Console.Out,
                    Console.Error);
                return cmd.Execute(Environment.CurrentDirectory);
            }
            case Mode.Interactive:
            default:
            {
                Console.OutputEncoding = new UTF8Encoding(false);
                var fs = new RealFileSystem();
                var shellFs = new ShellFs();
                var shellEnv = new ShellEnv();
                var stderrConsole = AnsiConsole.Create(new AnsiConsoleSettings
                {
                    Out = new AnsiConsoleOutput(Console.Error),
                    Ansi = AnsiSupport.Detect,
                    ColorSystem = ColorSystemSupport.Detect,
                });
                var theme = Theme.FromEnvironment();
                var autoInstall = new AutoInstallPrompt(
                    new Rr.Shell.ShellDetector(shellEnv, Rr.Shell.ParentProcessProbe.ProbeParent),
                    Rr.Shell.ShellRcResolver.RcCandidates,
                    new Rr.Shell.WrapperWriter(shellFs),
                    Rr.Shell.WrapperLoader.Load,
                    shellEnv,
                    shellFs,
                    Console.Error,
                    Console.ReadLine);
                var cmd = new InteractiveCommand(
                    new ConfigLoader(fs),
                    new WorkspaceScanner(),
                    new DetectorFactory(),
                    (inp, rend, loader) => new Picker(stderrConsole, inp, rend, loader),
                    stderrConsole,
                    new ConsoleInputSource(),
                    theme,
                    new ProtocolWriter(Console.Out),
                    Console.Error,
                    new Rr.Clipboard.ClipboardCopier(),
                    env: shellEnv,
                    autoInstall: autoInstall);
                return cmd.Execute(Environment.CurrentDirectory);
            }
        }
    }
}

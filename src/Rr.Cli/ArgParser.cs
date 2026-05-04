using Rr.Shell;

namespace Rr.Cli;

public sealed record ParsedArgs(
    Mode Mode,
    bool ShowHelp,
    bool ShowVersion,
    bool UsageError,
    ShellKind? InitShell = null,
    bool InitWrite = false);

public enum Mode
{
    Interactive,
    PrintOnly,
    Init,
}

public static class ArgParser
{
    public static ParsedArgs Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        if (args.Length > 0 && string.Equals(args[0], "init", StringComparison.Ordinal))
        {
            return ParseInit(args);
        }

        var mode = Mode.Interactive;
        var showHelp = false;
        var showVersion = false;
        var usageError = false;

        foreach (var arg in args)
        {
            switch (arg)
            {
                case "--print-only":
                    mode = Mode.PrintOnly;
                    break;
                case "--help":
                case "-h":
                    showHelp = true;
                    break;
                case "--version":
                case "-v":
                    showVersion = true;
                    break;
                default:
                    showHelp = true;
                    usageError = true;
                    break;
            }
        }

        return new ParsedArgs(mode, showHelp, showVersion, usageError);
    }

    private static ParsedArgs ParseInit(string[] args)
    {
        // args[0] == "init"
        if (args.Length < 2)
        {
            return new ParsedArgs(Mode.Init, ShowHelp: true, ShowVersion: false, UsageError: true);
        }

        var shell = MapShell(args[1]);
        if (shell is null)
        {
            return new ParsedArgs(Mode.Init, ShowHelp: true, ShowVersion: false, UsageError: true);
        }

        var write = false;
        var showHelp = false;
        var showVersion = false;
        var usageError = false;

        for (var i = 2; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--write":
                    write = true;
                    break;
                case "--help":
                case "-h":
                    showHelp = true;
                    break;
                case "--version":
                case "-v":
                    showVersion = true;
                    break;
                default:
                    showHelp = true;
                    usageError = true;
                    break;
            }
        }

        return new ParsedArgs(
            Mode.Init,
            ShowHelp: showHelp,
            ShowVersion: showVersion,
            UsageError: usageError,
            InitShell: shell,
            InitWrite: write);
    }

    private static ShellKind? MapShell(string token)
    {
        if (string.Equals(token, "bash", StringComparison.OrdinalIgnoreCase)) return ShellKind.Bash;
        if (string.Equals(token, "zsh", StringComparison.OrdinalIgnoreCase)) return ShellKind.Zsh;
        if (string.Equals(token, "fish", StringComparison.OrdinalIgnoreCase)) return ShellKind.Fish;
        if (string.Equals(token, "pwsh", StringComparison.OrdinalIgnoreCase)) return ShellKind.Pwsh;
        if (string.Equals(token, "powershell", StringComparison.OrdinalIgnoreCase)) return ShellKind.Pwsh;
        if (string.Equals(token, "cmd", StringComparison.OrdinalIgnoreCase)) return ShellKind.Cmd;
        return null;
    }
}

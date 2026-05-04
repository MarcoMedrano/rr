namespace Rr.Cli.Commands;

public static class HelpCommand
{
    public static void Print(TextWriter @out)
    {
        ArgumentNullException.ThrowIfNull(@out);

        @out.WriteLine("Usage: rr [OPTIONS]");
        @out.WriteLine("       rr init <shell> [--write]");
        @out.WriteLine();
        @out.WriteLine("Options:");
        @out.WriteLine("  --print-only   Print discovered commands to stdout and exit (no interactive picker)");
        @out.WriteLine("  --help, -h     Show this help and exit");
        @out.WriteLine("  --version, -v  Show version and exit");
        @out.WriteLine();
        @out.WriteLine("Subcommands:");
        @out.WriteLine("  init <shell> [--write]   Print (or install with --write) the rr shell wrapper.");
        @out.WriteLine("                           Shells: bash, zsh, fish, pwsh, cmd.");
        @out.WriteLine();
        @out.WriteLine("Without options, rr enters the interactive picker.");
    }
}

using System.Reflection;
using System.Text;

namespace Rr.Shell;

public static class WrapperLoader
{
    public static string Load(ShellKind shell)
    {
        var filename = MapFilename(shell);
        var resourceName = $"Rr.Shell.Wrappers.{filename}";
        var asm = typeof(WrapperLoader).Assembly;
        using var stream = asm.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"Wrapper resource '{resourceName}' not found. Assembly resources: " +
                string.Join(", ", asm.GetManifestResourceNames()));
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static string MapFilename(ShellKind shell) => shell switch
    {
        ShellKind.Bash => "bash.sh",
        ShellKind.Zsh => "zsh.sh",
        ShellKind.Fish => "fish.fish",
        ShellKind.Pwsh => "pwsh.ps1",
        ShellKind.Cmd => "cmd.cmd",
        ShellKind.Unknown => throw new ArgumentException(
            "No wrapper exists for ShellKind.Unknown.", nameof(shell)),
        _ => throw new ArgumentException(
            $"Unrecognized ShellKind value: {shell}", nameof(shell)),
    };
}

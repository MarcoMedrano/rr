using Rr.Shell;

namespace Rr.Cli;

/// <summary>
/// Shell-specific message formatting helper.
/// </summary>
internal static class ShellMessages
{
    /// <summary>
    /// Returns a shell-specific hint for sourcing/activating an rc file.
    /// </summary>
    /// <param name="shell">The target shell kind.</param>
    /// <param name="rc">The path to the rc file (used verbatim).</param>
    /// <returns>
    /// For PowerShell: "To activate now: . {rc}"
    /// For all other shells: "To activate now: source {rc}"
    /// </returns>
    // Cmd has no rc-file sourcing concept — callers must not pass ShellKind.Cmd here.
    internal static string SourceHint(ShellKind shell, string rc) =>
        shell == ShellKind.Pwsh
            ? $"To activate now: . {rc}"
            : $"To activate now: source {rc}";
}

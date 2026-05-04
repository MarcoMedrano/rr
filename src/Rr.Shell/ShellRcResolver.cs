namespace Rr.Shell;

/// <summary>
/// Resolves the path to the rc/profile file for a given shell.
/// </summary>
/// <remarks>
/// Path-separator policy: this resolver always builds paths with forward slashes ('/').
/// On Linux/macOS this is the natural form. On Windows both <see cref="System.IO.File"/>
/// and <see cref="System.IO.Directory"/> APIs accept forward slashes, and tests stay stable
/// across hosts. Forward slashes are also the expected form when bash/zsh/fish run under
/// Git Bash or WSL on Windows. We avoid <see cref="System.IO.Path.Combine(string, string)"/>
/// here because it would emit backslashes on Windows.
/// </remarks>
public static class ShellRcResolver
{
    /// <summary>
    /// Returns the canonical (default) rc-file path for the given shell, or null when there
    /// is no rc file (Cmd, Unknown, or anything unrecognized). For shells with multiple
    /// candidate paths this returns the first/preferred candidate from
    /// <see cref="RcCandidates(ShellKind, IEnvironment)"/>.
    /// </summary>
    public static string? RcFilePath(ShellKind shell, IEnvironment env)
    {
        ArgumentNullException.ThrowIfNull(env);

        var candidates = RcCandidates(shell, env);
        return candidates.Count == 0 ? null : candidates[0];
    }

    /// <summary>
    /// Returns rc-file path candidates in priority order for the given shell.
    /// </summary>
    /// <remarks>
    /// For Bash/Zsh/Fish: a single-element list with the canonical path.
    /// For Pwsh: <c>[CurrentUserCurrentHost, CurrentUserAllHosts]</c> — the first matches
    /// pwsh's <c>$PROFILE</c> default; the second is the legacy AllHosts location.
    /// For Cmd/Unknown: an empty list.
    /// </remarks>
    public static IReadOnlyList<string> RcCandidates(ShellKind shell, IEnvironment env)
    {
        ArgumentNullException.ThrowIfNull(env);

        return shell switch
        {
            ShellKind.Bash => new[] { BashRc(env) },
            ShellKind.Zsh => new[] { ZshRc(env) },
            ShellKind.Fish => new[] { FishRc(env) },
            ShellKind.Pwsh => PwshCandidates(env),
            ShellKind.Cmd => Array.Empty<string>(),
            ShellKind.Unknown => Array.Empty<string>(),
            _ => Array.Empty<string>(),
        };
    }

    private static string BashRc(IEnvironment env)
    {
        var home = env.GetUserHome();
        // macOS conventionally sources ~/.bash_profile for login shells; Linux uses ~/.bashrc.
        if (env.IsMacOS)
        {
            return home + "/.bash_profile";
        }

        return home + "/.bashrc";
    }

    private static string ZshRc(IEnvironment env)
    {
        var zdotdir = env.Get("ZDOTDIR");
        if (!string.IsNullOrEmpty(zdotdir))
        {
            return zdotdir + "/.zshrc";
        }

        return env.GetUserHome() + "/.zshrc";
    }

    private static string FishRc(IEnvironment env)
    {
        var xdg = env.Get("XDG_CONFIG_HOME");
        if (!string.IsNullOrEmpty(xdg))
        {
            return xdg + "/fish/config.fish";
        }

        return env.GetUserHome() + "/.config/fish/config.fish";
    }

    private static string[] PwshCandidates(IEnvironment env)
    {
        var home = env.GetUserHome();
        var dir = env.IsWindows
            ? home + "/Documents/PowerShell"
            : home + "/.config/powershell";

        // CurrentUserCurrentHost (matches pwsh's default $PROFILE) is preferred.
        // CurrentUserAllHosts is the legacy fallback.
        return new[]
        {
            dir + "/Microsoft.PowerShell_profile.ps1",
            dir + "/Profile.ps1",
        };
    }
}

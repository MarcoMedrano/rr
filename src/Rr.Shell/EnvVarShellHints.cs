namespace Rr.Shell;

/// <summary>
/// Fallback shell detection based on environment-variable hints. The parent-process probe
/// is more reliable; this is a last-resort heuristic.
/// </summary>
public static class EnvVarShellHints
{
    /// <summary>
    /// Detect the running shell from environment variables. Priority order (first match wins):
    /// <list type="number">
    ///   <item>ZSH_VERSION → Zsh</item>
    ///   <item>BASH_VERSION → Bash</item>
    ///   <item>FISH_VERSION → Fish</item>
    ///   <item>PSModulePath → Pwsh</item>
    ///   <item>ComSpec set AND IsWindows → Cmd</item>
    ///   <item>otherwise → Unknown</item>
    /// </list>
    /// </summary>
    public static ShellKind Detect(IEnvironment env)
    {
        ArgumentNullException.ThrowIfNull(env);

        if (!string.IsNullOrEmpty(env.Get("ZSH_VERSION")))
        {
            return ShellKind.Zsh;
        }

        if (!string.IsNullOrEmpty(env.Get("BASH_VERSION")))
        {
            return ShellKind.Bash;
        }

        if (!string.IsNullOrEmpty(env.Get("FISH_VERSION")))
        {
            return ShellKind.Fish;
        }

        if (!string.IsNullOrEmpty(env.Get("PSModulePath")))
        {
            return ShellKind.Pwsh;
        }

        if (env.IsWindows && !string.IsNullOrEmpty(env.Get("ComSpec")))
        {
            return ShellKind.Cmd;
        }

        return ShellKind.Unknown;
    }
}

namespace Rr.Shell;

/// <summary>
/// Composes parent-process probing with environment-variable hints to detect the running shell.
/// Priority: probe first, then env-var hints, else <see cref="ShellKind.Unknown"/>.
/// </summary>
/// <remarks>
/// The probe is supplied as a delegate so tests can fake it without invoking platform-native code.
/// Production wiring passes <see cref="ParentProcessProbe.ProbeParent"/>.
/// </remarks>
public sealed class ShellDetector
{
    private readonly IEnvironment _env;
    private readonly Func<ShellKind> _parentProbe;

    public ShellDetector(IEnvironment env, Func<ShellKind> parentProbe)
    {
        ArgumentNullException.ThrowIfNull(env);
        ArgumentNullException.ThrowIfNull(parentProbe);

        _env = env;
        _parentProbe = parentProbe;
    }

    /// <summary>
    /// Returns the detected <see cref="ShellKind"/>. Probe wins; otherwise falls back to env hints.
    /// </summary>
    public ShellKind Detect()
    {
        var probed = _parentProbe();
        if (probed != ShellKind.Unknown)
        {
            return probed;
        }

        return EnvVarShellHints.Detect(_env);
    }
}

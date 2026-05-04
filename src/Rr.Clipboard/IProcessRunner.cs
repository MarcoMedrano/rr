namespace Rr.Clipboard;

/// <summary>
/// Boundary that the subprocess-based backends (Mac, Linux) call into.
/// Abstracted so tests can inject a fake without spawning real processes.
/// </summary>
public interface IProcessRunner
{
    /// <summary>True if <paramref name="executable"/> resolves on PATH.</summary>
    bool IsOnPath(string executable);

    /// <summary>
    /// Run <paramref name="executable"/> with <paramref name="arguments"/>, write
    /// <paramref name="stdin"/> to its standard input, wait for exit. Returns true
    /// when the process exits with code 0; otherwise false with diagnostic detail
    /// in <paramref name="error"/>.
    /// </summary>
    bool Run(string executable, string arguments, string stdin, out string? error);
}

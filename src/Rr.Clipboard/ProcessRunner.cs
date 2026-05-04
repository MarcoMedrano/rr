using System.Diagnostics;

namespace Rr.Clipboard;

/// <summary>
/// Default <see cref="IProcessRunner"/> implementation. Uses <see cref="Process"/>
/// directly. AOT-clean: no reflection, no generic factories.
/// </summary>
public sealed class ProcessRunner : IProcessRunner
{
    public bool IsOnPath(string executable)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executable);

        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrEmpty(path)) return false;

        var pathExt = OperatingSystem.IsWindows()
            ? (Environment.GetEnvironmentVariable("PATHEXT") ?? ".EXE;.CMD;.BAT;.COM").Split(';', StringSplitOptions.RemoveEmptyEntries)
            : new[] { string.Empty };

        foreach (var dir in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            foreach (var ext in pathExt)
            {
                var candidate = Path.Combine(dir, executable + ext);
                if (File.Exists(candidate)) return true;
            }
        }
        return false;
    }

    public bool Run(string executable, string arguments, string stdin, out string? error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executable);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(stdin);

        var psi = new ProcessStartInfo
        {
            FileName = executable,
            Arguments = arguments,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        try
        {
            using var proc = Process.Start(psi);
            if (proc is null)
            {
                error = $"Process.Start returned null for '{executable}'";
                return false;
            }
            proc.StandardInput.Write(stdin);
            proc.StandardInput.Close();
            proc.WaitForExit();
            if (proc.ExitCode != 0)
            {
                var stderr = proc.StandardError.ReadToEnd();
                error = $"{executable} exited {proc.ExitCode}: {stderr.Trim()}";
                return false;
            }
            error = null;
            return true;
        }
        catch (Exception ex)
        {
            error = $"{executable}: {ex.GetType().Name}: {ex.Message}";
            return false;
        }
    }
}

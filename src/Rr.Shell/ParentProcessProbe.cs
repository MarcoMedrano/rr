using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Rr.Shell;

/// <summary>
/// Detects the immediate parent process and maps its executable name to a <see cref="ShellKind"/>.
/// Uses platform-native APIs via <c>[DllImport]</c> (P/Invoke) to stay AOT-safe — no reflection-heavy
/// <c>Process.MainModule</c>.
/// </summary>
public static class ParentProcessProbe
{
    /// <summary>
    /// Returns the <see cref="ShellKind"/> of the immediate parent process, or
    /// <see cref="ShellKind.Unknown"/> if detection fails for any reason. Never throws.
    /// </summary>
    public static ShellKind ProbeParent()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                return ProbeParentWindows();
            }

            if (OperatingSystem.IsLinux())
            {
                return ProbeParentLinux();
            }

            if (OperatingSystem.IsMacOS())
            {
                return ProbeParentMacOS();
            }

            return ShellKind.Unknown;
        }
        catch
        {
            return ShellKind.Unknown;
        }
    }

    /// <summary>
    /// Maps a process name (with optional path prefix and <c>.exe</c> suffix) to a
    /// <see cref="ShellKind"/>. Case-insensitive. Null/empty/whitespace → Unknown.
    /// </summary>
    internal static ShellKind MapName(string? processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            return ShellKind.Unknown;
        }

        var name = Path.GetFileName(processName.Trim());
        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^4];
        }

        return name.ToLowerInvariant() switch
        {
            "bash" => ShellKind.Bash,
            "zsh" => ShellKind.Zsh,
            "fish" => ShellKind.Fish,
            "pwsh" or "powershell" => ShellKind.Pwsh,
            "cmd" => ShellKind.Cmd,
            _ => ShellKind.Unknown,
        };
    }

    // --- Windows ---------------------------------------------------------

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESS_BASIC_INFORMATION
    {
        public IntPtr Reserved1;
        public IntPtr PebBaseAddress;
        public IntPtr Reserved2_0;
        public IntPtr Reserved2_1;
        public IntPtr UniqueProcessId;
        public IntPtr InheritedFromUniqueProcessId;
    }

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(
        IntPtr processHandle,
        int processInformationClass,
        ref PROCESS_BASIC_INFORMATION processInformation,
        int processInformationLength,
        out int returnLength);

    private static ShellKind ProbeParentWindows()
    {
        var info = default(PROCESS_BASIC_INFORMATION);
        using var current = Process.GetCurrentProcess();
        var status = NtQueryInformationProcess(
            current.Handle, 0, ref info, Marshal.SizeOf<PROCESS_BASIC_INFORMATION>(), out _);
        if (status != 0)
        {
            return ShellKind.Unknown;
        }

        var ppid = info.InheritedFromUniqueProcessId.ToInt32();
        if (ppid <= 0)
        {
            return ShellKind.Unknown;
        }

        try
        {
            using var parent = Process.GetProcessById(ppid);
            // ProcessName is AOT-safe (returns basename without .exe).
            return MapName(parent.ProcessName);
        }
        catch
        {
            return ShellKind.Unknown;
        }
    }

    // --- Linux -----------------------------------------------------------

    private static ShellKind ProbeParentLinux()
    {
        var status = File.ReadAllText("/proc/self/status");
        var ppid = ParsePpidFromStatus(status);
        if (ppid <= 0)
        {
            return ShellKind.Unknown;
        }

        var comm = File.ReadAllText($"/proc/{ppid}/comm").Trim();
        return MapName(comm);
    }

    private static int ParsePpidFromStatus(string status)
    {
        foreach (var line in status.Split('\n'))
        {
            if (line.StartsWith("PPid:", StringComparison.Ordinal))
            {
                var rest = line[5..].Trim();
                if (int.TryParse(rest, out var ppid))
                {
                    return ppid;
                }
            }
        }
        return -1;
    }

    // --- macOS -----------------------------------------------------------

    [DllImport("libc")]
    private static extern int getppid();

    // "libproc" (unsuffixed): documented form; lets the dylib resolver alias to libSystem
    // across macOS versions. "libproc.dylib" has been observed to fail on some configurations.
    [DllImport("libproc")]
    private static extern int proc_pidpath(int pid, IntPtr buffer, uint bufferSize);

    private static ShellKind ProbeParentMacOS()
    {
        var ppid = getppid();
        if (ppid <= 0)
        {
            return ShellKind.Unknown;
        }

        const int bufferSize = 4096;
        var buffer = Marshal.AllocHGlobal(bufferSize);
        try
        {
            var written = proc_pidpath(ppid, buffer, bufferSize);
            if (written <= 0)
            {
                return ShellKind.Unknown;
            }

            var path = Marshal.PtrToStringAnsi(buffer, written);
            return MapName(path);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }
}

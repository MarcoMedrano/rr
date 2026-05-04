using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace Rr.Clipboard.Backends;

/// <summary>
/// Win32 clipboard backend via User32 + Kernel32 P/Invoke. AOT-clean: primitives only,
/// no <c>[MarshalAs]</c> on string fields, no generic interop helpers.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsClipboardBackend : IClipboardBackend
{
    private const uint CF_UNICODETEXT = 13;
    private const uint GMEM_MOVEABLE = 0x0002;
    private const uint GMEM_ZEROINIT = 0x0040;

    public string Name => "win32";

    public bool IsAvailable() => OperatingSystem.IsWindows();

    public bool TryCopy(string text, out string? error)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!OperatingSystem.IsWindows())
        {
            error = "not running on Windows";
            return false;
        }

        if (OpenClipboard(IntPtr.Zero) == 0)
        {
            error = $"OpenClipboard failed (err {Marshal.GetLastWin32Error()})";
            return false;
        }

        var hGlobal = IntPtr.Zero;
        try
        {
            EmptyClipboard();

            // UTF-16 LE + null terminator (chars * 2 bytes + 2-byte null).
            var bytes = (uint)((text.Length + 1) * 2);
            hGlobal = GlobalAlloc(GMEM_MOVEABLE | GMEM_ZEROINIT, (UIntPtr)bytes);
            if (hGlobal == IntPtr.Zero)
            {
                error = $"GlobalAlloc failed (err {Marshal.GetLastWin32Error()})";
                return false;
            }

            var locked = GlobalLock(hGlobal);
            if (locked == IntPtr.Zero)
            {
                error = $"GlobalLock failed (err {Marshal.GetLastWin32Error()})";
                return false;
            }

            var encoded = Encoding.Unicode.GetBytes(text);
            Marshal.Copy(encoded, 0, locked, encoded.Length);
            // GMEM_ZEROINIT zeroed the trailing 2 null-terminator bytes already.
            GlobalUnlock(hGlobal);

            if (SetClipboardData(CF_UNICODETEXT, hGlobal) == IntPtr.Zero)
            {
                error = $"SetClipboardData failed (err {Marshal.GetLastWin32Error()})";
                return false;
            }

            // System now owns hGlobal — must NOT free it.
            hGlobal = IntPtr.Zero;
            error = null;
            return true;
        }
        finally
        {
            if (hGlobal != IntPtr.Zero) GlobalFree(hGlobal);
            CloseClipboard();
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int OpenClipboard(IntPtr hWndNewOwner);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int CloseClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int EmptyClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalLock(IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern int GlobalUnlock(IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalFree(IntPtr hMem);
}

using System; using System.Runtime.InteropServices; using System.Text;
namespace NOTCHBOOK;
public static class Native {
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] public struct POWER { public byte Ac, Flag, Percent, Saver; public int Life, Full; }
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetLong(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetLong(IntPtr h, int i, IntPtr v);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] public static extern bool AddClipboardFormatListener(IntPtr h);
    [DllImport("user32.dll")] public static extern bool RemoveClipboardFormatListener(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr h, uint a);
    [DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out POWER p);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("ntdll.dll")] static extern int NtQueryInformationProcess(IntPtr p, int c, IntPtr[] info, int size, out int got);
    /// <summary>Brings a window to the front, out of the taskbar if it was minimised.</summary>
    public static void Front(IntPtr h) { if (IsIconic(h)) ShowWindow(h, 9); SetForegroundWindow(h); }
    /// <summary>The program that started this one, or 0.</summary>
    public static int Parent(int pid) { try { using var p = System.Diagnostics.Process.GetProcessById(pid); var b = new IntPtr[6]; if (NtQueryInformationProcess(p.Handle, 0, b, IntPtr.Size * 6, out _) != 0) return 0; int up = b[5].ToInt32(); using var q = System.Diagnostics.Process.GetProcessById(up); return q.StartTime <= p.StartTime ? up : 0; } catch (Exception) { return 0; } }
    public const int Transparent = 0x20, ToolWindow = 0x80, NoActivate = 0x08000000;
    public static void Ex(IntPtr h, int flag, bool on) { long v = GetLong(h, -20).ToInt64(), n = on ? v | (uint)flag : v & ~(long)flag; if (n != v) SetLong(h, -20, new IntPtr(n)); }
    /// <summary>True for games and full-screen video, false for ordinary maximised windows.</summary>
    public static bool FullScreenApp() {
        var h = GetForegroundWindow(); if (h == IntPtr.Zero || IsZoomed(h) || !GetWindowRect(h, out var r)) return false;
        if (r.L > 0 || r.T > 0 || r.R < GetSystemMetrics(0) || r.B < GetSystemMetrics(1)) return false;
        var s = new StringBuilder(64); GetClassName(h, s, 64); var c = s.ToString();
        return c is not ("Progman" or "WorkerW" or "Shell_TrayWnd" or "XamlExplorerHostIslandWindow" or "Windows.UI.Core.CoreWindow" or "ForegroundStaging" or "MultitaskingViewFrame");
    }
}

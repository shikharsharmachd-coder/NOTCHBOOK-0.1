using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Text;
namespace NOTCHBOOK;
/// <summary>The windows on the desktop, front to back, and small facts about them.</summary>
public static class Wins {
    public class Win { public IntPtr H; public string Title, Exe, App; public int Pid; public bool Min, Frame; }
    delegate bool Each(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(Each f, IntPtr l); [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr p, Each f, IntPtr l);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h); [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h); [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h); [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out Native.RECT r); [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, int c); [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetLong(IntPtr h, int i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out int pid); [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int a, bool i, int pid); [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h); [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr p, int f, StringBuilder s, ref int n);
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IStore { int A(out int n); int B(int i, out Key k); [PreserveSig] int Get(ref Key k, out Var v); }
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Key { public Guid F; public int I; } [StructLayout(LayoutKind.Sequential)] struct Var { public ushort T; public ushort a, b, c; public IntPtr P, Q; }
    [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, [MarshalAs(UnmanagedType.LPStruct)] Guid i, out IStore s); [DllImport("ole32.dll")] static extern int PropVariantClear(ref Var v);
    static readonly Dictionary<int, (string Exe, DateTime At)> exes = new(); static readonly int me = Environment.ProcessId;
    public static string Class(IntPtr h) { var s = new StringBuilder(80); GetClassName(h, s, 80); return s.ToString(); }
    public static string Title(IntPtr h) { var s = new StringBuilder(300); GetWindowText(h, s, 300); return s.ToString(); }
    /// <summary>The first window of a class inside another one.</summary>
    public static IntPtr Child(IntPtr p, string cls) { IntPtr r = IntPtr.Zero; if (p != IntPtr.Zero) EnumChildWindows(p, (h, _) => { if (Class(h) != cls) return true; r = h; return false; }, IntPtr.Zero); return r; }
    /// <summary>The family name of a Store app, from where it is installed. Empty for others.</summary>
    public static string Family(string exe) { int i = exe.IndexOf(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase); if (i < 0) return ""; var d = exe[(i + 13)..].Split('\\')[0]; int a = d.IndexOf('_'), b = d.LastIndexOf('_'); return a < 0 ? "" : d[..a] + d[b..]; }
    public static long Ex(IntPtr h) => GetLong(h, -20).ToInt64();
    public static bool Cloaked(IntPtr h) => DwmGetWindowAttribute(h, 14, out var v, 4) == 0 && v != 0;
    public static string Exe(int pid) { if (exes.TryGetValue(pid, out var e) && (DateTime.UtcNow - e.At).TotalSeconds < 60) return e.Exe; string r = ""; var p = OpenProcess(0x1000, false, pid); if (p != IntPtr.Zero) { var s = new StringBuilder(1024); int n = 1024; if (QueryFullProcessImageName(p, 0, s, ref n)) r = s.ToString(); CloseHandle(p); } if (exes.Count > 300) exes.Clear(); exes[pid] = (r, DateTime.UtcNow); return r; }
    public static int Owner(IntPtr h) { GetWindowThreadProcessId(h, out var pid); if (Class(h) == "ApplicationFrameWindow") { int q = pid; EnumChildWindows(h, (c, _) => { if (Class(c) == "Windows.UI.Core.CoreWindow") { GetWindowThreadProcessId(c, out var k); if (k != pid) { q = k; return false; } } return true; }, IntPtr.Zero); return q; } return pid; }
    /// <summary>The name Windows groups a window by. Empty when it has none of its own.</summary>
    static string AppId(IntPtr h) { try { if (SHGetPropertyStoreForWindow(h, typeof(IStore).GUID, out var s) != 0) return ""; var k = new Key { F = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), I = 5 }; var r = s.Get(ref k, out var v) == 0 && v.T == 31 ? Marshal.PtrToStringUni(v.P) : ""; PropVariantClear(ref v); Marshal.ReleaseComObject(s); return r ?? ""; } catch (Exception) { return ""; } }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr p, ref int n, StringBuilder s); static readonly Dictionary<int, (string Exe, string Id)> ids = new();
    /// <summary>The identity of a Store app, old kind or new. WhatsApp and many others are ordinary programs inside a package, and only the package knows their logo. Empty for all others.</summary>
    static string Known(IntPtr h, int pid, bool frame) {
        if (frame && AppId(h) is { Length: > 0 } a) return a; var exe = Exe(pid); if (exe.IndexOf(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase) < 0) return ""; lock (ids) if (ids.TryGetValue(pid, out var k) && k.Exe == exe) return k.Id; string id = ""; var p = OpenProcess(0x1000, false, pid); if (p != IntPtr.Zero) { var s = new StringBuilder(300); int n = 300; if (GetApplicationUserModelId(p, ref n, s) == 0) id = s.ToString(); CloseHandle(p); } lock (ids) { if (ids.Count > 200) ids.Clear(); ids[pid] = (exe, id); } return id;
    }
    /// <summary>What Alt+Tab would list, most recent first.</summary>
    public static List<Win> List(bool own = true) {
        var l = new List<Win>(); EnumWindows((h, _) => {
            if (!IsWindowVisible(h)) return true; long x = Ex(h); bool app = (x & 0x40000) != 0; if (!app && ((x & (0x80 | 0x08000000)) != 0 || GetWindow(h, 4) != IntPtr.Zero)) return true; if (Cloaked(h)) return true; var c = Class(h); if (c is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Windows.UI.Core.CoreWindow") return true;
            var t = Title(h); if (t == "") return true; int pid = Owner(h); if (pid == me && !own) return true; if (!GetWindowRect(h, out var r) || r.R - r.L < 2 && !IsIconic(h)) return true; l.Add(new() { H = h, Title = t, Pid = pid, Exe = Exe(pid), App = Known(h, pid, c == "ApplicationFrameWindow"), Frame = c == "ApplicationFrameWindow", Min = IsIconic(h) }); return true; }, IntPtr.Zero); return l;
    }
    /// <summary>The front window that lies under a point of the screen, leaving out this app and see-through overlays.</summary>
    public static IntPtr At(int x, int y) { IntPtr f = IntPtr.Zero; EnumWindows((h, _) => { if (!IsWindowVisible(h) || IsIconic(h)) return true; GetWindowThreadProcessId(h, out var pid); if (pid == me || (Ex(h) & (0x20 | 0x80)) != 0 || Cloaked(h) || !GetWindowRect(h, out var r) || x < r.L || x >= r.R || y < r.T || y >= r.B) return true; f = h; return false; }, IntPtr.Zero); return f; }
    /// <summary>Whether an app's window reaches into a strip of the screen, in pixels. The desktop, this app and see-through overlays don't count.</summary>
    public static bool Under(int l, int r, int y) { bool f = false; EnumWindows((h, _) => { if (!IsWindowVisible(h) || IsIconic(h) || (Ex(h) & (0x20 | 0x80 | 0x08000000)) != 0 || !GetWindowRect(h, out var q) || q.R <= l || q.L >= r || q.T > y || q.B <= y || Cloaked(h)) return true; GetWindowThreadProcessId(h, out var pid); if (pid == me || Title(h) == "" || Class(h) is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "Windows.UI.Core.CoreWindow") return true; f = true; return false; }, IntPtr.Zero); return f; }
    /// <summary>Icon of a window's app.</summary>
    public static System.Windows.Media.ImageSource Icon(Win w) => (w.App != "" ? Shell.Thumb("shell:AppsFolder\\" + w.App, true) : null) ?? (HasIcon(w.Exe) ? Shell.Thumb(w.Exe, true) : null) ?? Shown(w) ?? (w.Exe != "" ? Shell.Thumb(w.Exe, true) : null);
    /// <summary>The logo of a program that may be open right now.</summary>
    public static System.Windows.Media.ImageSource IconOf(string exe) => HasIcon(exe) && Family(exe) == "" ? Shell.Thumb(exe, true) : List(false).FirstOrDefault(w => w.Exe == exe) is { } o ? Icon(o) : Shell.Thumb(exe, true);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int ExtractIconExW(string f, int i, IntPtr a, IntPtr b, int n); [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] static extern IntPtr Send(IntPtr h, int m, IntPtr w, IntPtr l, int f, int ms, out IntPtr r); [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")] static extern IntPtr GetClassLong(IntPtr h, int i);
    static readonly Dictionary<string, bool> has = new(); static readonly Dictionary<string, System.Windows.Media.ImageSource> drawn = new();
    /// <summary>Whether a program file has an icon in it. Without one, Windows would hand out its plain white window.</summary>
    public static bool HasIcon(string exe) { if (string.IsNullOrEmpty(exe)) return false; if (has.TryGetValue(exe, out var b)) return b; return has[exe] = ExtractIconExW(exe, -1, IntPtr.Zero, IntPtr.Zero, 0) > 0; }
    /// <summary>The icon a window shows in its own title bar.</summary>
    static System.Windows.Media.ImageSource Shown(Win w) { if (w.H == IntPtr.Zero) return null; if (w.Exe != "" && drawn.TryGetValue(w.Exe, out var d)) return d; try { IntPtr i = IntPtr.Zero; foreach (int k in new[] { 1, 2, 0 }) if (i == IntPtr.Zero) Send(w.H, 0x7F, new IntPtr(k), IntPtr.Zero, 2, 80, out i); if (i == IntPtr.Zero) i = GetClassLong(w.H, -14); if (i == IntPtr.Zero) i = GetClassLong(w.H, -34); if (i == IntPtr.Zero) return null; var s = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(i, System.Windows.Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions()); s.Freeze(); if (w.Exe != "") drawn[w.Exe] = s; return s; } catch (Exception) { return null; } }
    static readonly Dictionary<string, string> names = new();
    public static string Name(string exe) { if (exe == "") return "App"; if (names.TryGetValue(exe, out var n)) return n; try { n = FileVersionInfo.GetVersionInfo(exe).FileDescription; } catch (Exception) { } if (string.IsNullOrWhiteSpace(n)) n = Path.GetFileNameWithoutExtension(exe); return names[exe] = n.Trim(); }

    /* ---------- keys and the foreground ---------- */
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public int Type; public Data U; } [StructLayout(LayoutKind.Explicit)] struct Data { [FieldOffset(0)] public MOUSE M; [FieldOffset(0)] public KEY K; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSE { public int X, Y; public int D; public uint F, T; public IntPtr E; } [StructLayout(LayoutKind.Sequential)] struct KEY { public ushort V, S; public uint F, T; public IntPtr E; }
    [DllImport("user32.dll")] static extern uint SendInput(int n, INPUT[] i, int size); [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c); [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool on); [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId(); [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    /// <summary>Set by checks, so that nothing is really typed or clicked while testing.</summary>
    public static Action<string> Pretend;
    static readonly HashSet<int> far = new() { 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x2D, 0x2E, 0x5B, 0x5C };
    static INPUT K(int vk, bool up) => new() { Type = 1, U = new() { K = new() { V = (ushort)vk, F = (up ? 2u : 0) | (far.Contains(vk) || vk is >= 0xA6 and <= 0xB7 ? 1u : 0) } } };
    /// <summary>Presses keys together and lets them go.</summary>
    public static void Press(params int[] vk) { if (Pretend != null) { Pretend("key " + string.Join("+", vk.Select(k => k.ToString("x")))); return; } var l = vk.Select(k => K(k, false)).Concat(vk.Reverse().Select(k => K(k, true))).ToArray(); SendInput(l.Length, l, Marshal.SizeOf<INPUT>()); }
    public static void Type(string s) { if (Pretend != null) { Pretend("type " + s); return; } var l = s.SelectMany(c => new[] { false, true }.Select(up => new INPUT { Type = 1, U = new() { K = new() { S = c, F = 4u | (up ? 2u : 0) } } })).ToArray(); if (l.Length > 0) SendInput(l.Length, l, Marshal.SizeOf<INPUT>()); }
    public static void Mouse(uint f, int x = 0, int y = 0, int d = 0) { if (Pretend != null) { Pretend($"mouse {f:x} {x} {y} {d}"); return; } SendInput(1, new[] { new INPUT { U = new() { M = new() { X = x, Y = y, D = d, F = f } } } }, Marshal.SizeOf<INPUT>()); }
    public static void Front(IntPtr h) { if (Pretend != null) { Pretend("front " + h); return; } if (IsIconic(h)) ShowWindow(h, 9); if (SetForegroundWindow(h) && Native.GetForegroundWindow() == h) return; uint a = GetWindowThreadProcessId(Native.GetForegroundWindow(), out _), b = GetCurrentThreadId(); bool j = a != b && AttachThreadInput(b, a, true); SetForegroundWindow(h); if (j) AttachThreadInput(b, a, false); }
    public static void Minimise(IntPtr h) { if (Pretend != null) Pretend("min " + h); else ShowWindow(h, 6); } public static void Close(IntPtr h) { if (Pretend != null) Pretend("close " + h); else PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); }
    /// <summary>How far to move extra windows aside while checks run, so they never cover the screen.</summary>
    public static double Aside => Cfg.TestDir != null ? -6000 : 0;
}
/// <summary>Processor, graphics and memory use for the strip shown over games.</summary>
public static class Vital {
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long i, out long k, out long u); [StructLayout(LayoutKind.Sequential)] struct MEM { public uint N, Load; public ulong a, b, c, d, e, f, g; } [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEM m);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhOpenQueryW(string s, IntPtr u, out IntPtr q); [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhAddEnglishCounterW(IntPtr q, string p, IntPtr u, out IntPtr c); [DllImport("pdh.dll")] static extern int PdhCollectQueryData(IntPtr q); [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhGetFormattedCounterArrayW(IntPtr c, int f, ref int size, out int n, IntPtr b);
    static long li, lt; static IntPtr q, c; static bool bad; public static int Cpu, Gpu = -1, Ram; public static bool Busy;
    /// <summary>Reads everything once. Call about once a second, away from the screen thread.</summary>
    public static void Read() {
        if (GetSystemTimes(out var i, out var k, out var u)) { long t = k + u; if (lt != 0 && t > lt) Cpu = (int)Math.Round(100.0 * (1 - (double)(i - li) / (t - lt))); li = i; lt = t; } var m = new MEM { N = 64 }; if (GlobalMemoryStatusEx(ref m)) Ram = (int)m.Load; if (bad) return;
        try { if (q == IntPtr.Zero) { if (PdhOpenQueryW(null, IntPtr.Zero, out q) != 0 || PdhAddEnglishCounterW(q, @"\GPU Engine(*)\Utilization Percentage", IntPtr.Zero, out c) != 0) { bad = true; return; } } if (PdhCollectQueryData(q) != 0) return; int size = 0; if (PdhGetFormattedCounterArrayW(c, 0x200, ref size, out _, IntPtr.Zero) != unchecked((int)0x800007D2)) return; var b = Marshal.AllocHGlobal(size); try { if (PdhGetFormattedCounterArrayW(c, 0x200, ref size, out var n, b) != 0) return; var sum = new Dictionary<string, double>(); for (int x = 0; x < n; x++) { var nm = Marshal.PtrToStringUni(Marshal.ReadIntPtr(b, x * 24)); if (Marshal.ReadInt32(b, x * 24 + 8) != 0 || nm == null) continue; int at = nm.IndexOf("luid"); if (at < 0) continue; double v = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(b, x * 24 + 16)); var key = nm[at..]; sum[key] = sum.GetValueOrDefault(key) + v; } Gpu = sum.Count == 0 ? -1 : (int)Math.Clamp(Math.Round(sum.Values.Max()), 0, 100); } finally { Marshal.FreeHGlobal(b); } } catch (Exception e) { bad = true; Log.Write("gpu", e); }
    }
}

using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.Linq; using System.Runtime.InteropServices; using System.Text.RegularExpressions; using System.Threading; using System.Windows; using System.Windows.Automation; using System.Windows.Interop; using System.Windows.Media; using System.Windows.Media.Imaging;
namespace NOTCHBOOK;
/// <summary>The small icons of apps that run in the background. Apps hand these to whichever window calls itself the taskbar, so while the notch taskbar is on, that is a hidden window of ours.
/// Everything is passed on to Windows' own taskbar as well, so nothing is missing there once ours is gone.</summary>
public static class TrayIcons {
    public class Item { public IntPtr H; public uint Id, Call, Version; public Guid G; public string Tip = ""; public ImageSource Icon; public bool Hidden; }
    delegate IntPtr Proc(IntPtr h, int m, IntPtr w, IntPtr l); [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct WC { public int S; public Proc P; public int A, B; public IntPtr I, Ic, Cu, Br; public string M, N; } [StructLayout(LayoutKind.Sequential)] struct COPY { public IntPtr D; public int N; public IntPtr P; } [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr H; public uint M; public IntPtr W, L; public uint T; public int X, Y; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern ushort RegisterClass(ref WC c); [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateWindowEx(int ex, string c, string t, uint st, int x, int y, int w, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr d); [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DefWindowProc(IntPtr h, int m, IntPtr w, IntPtr l); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, IntPtr l, int f, int ms, out IntPtr r); [DllImport("user32.dll")] static extern bool SendNotifyMessage(IntPtr h, uint m, IntPtr w, IntPtr l); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string s); [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b); [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref MSG m); [DllImport("user32.dll")] static extern bool PostThreadMessage(uint t, uint m, IntPtr w, IntPtr l); [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId(); [DllImport("user32.dll")] static extern IntPtr SetTimer(IntPtr h, IntPtr id, int ms, IntPtr f); [DllImport("user32.dll")] static extern bool ChangeWindowMessageFilterEx(IntPtr h, int m, int a, IntPtr s); [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid); [DllImport("user32.dll")] static extern IntPtr CopyIcon(IntPtr h); [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    static readonly List<Item> items = new(); static Thread th; static uint tid; static Proc keep; static IntPtr mine; static bool known; public static event Action Changed; public static bool On => th != null;
    public static List<Item> All { get { lock (items) { items.RemoveAll(i => i.H != IntPtr.Zero && !Wins.IsWindow(i.H)); return items.Where(i => !i.Hidden && i.Icon != null).ToList(); } } }
    /// <summary>For checks: icons that belong to nobody.</summary>
    public static void Fake(IEnumerable<Item> l) { lock (items) { items.Clear(); items.AddRange(l); } }
    public static void Start() {
        if (th != null) return; th = new Thread(() => { tid = GetCurrentThreadId(); keep = Handle; if (!known) { var c = new WC { P = keep, N = "Shell_TrayWnd" }; if (RegisterClass(ref c) == 0) { Log.Write("tray", new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error())); return; } known = true; first = keep; }
            mine = CreateWindowEx(0x88, "Shell_TrayWnd", "", 0x80000000, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); if (mine == IntPtr.Zero) { Log.Write("tray", new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error())); return; } ChangeWindowMessageFilterEx(mine, 0x4A, 1, IntPtr.Zero); Lead(); SetTimer(mine, new IntPtr(1), 400, IntPtr.Zero); SendNotifyMessage(new IntPtr(0xffff), RegisterWindowMessage("TaskbarCreated"), IntPtr.Zero, IntPtr.Zero);
            while (GetMessage(out var m, IntPtr.Zero, 0, 0) > 0) DispatchMessage(ref m); DestroyWindow(mine); mine = IntPtr.Zero; }) { IsBackground = true, Name = "Tray icons" }; th.SetApartmentState(ApartmentState.STA); th.Start();
    }
    static Proc first; public static void Stop() { if (th == null) return; PostThreadMessage(tid, 0x12, IntPtr.Zero, IntPtr.Zero); th.Join(1500); th = null; lock (items) items.Clear(); }
    /// <summary>Apps ask for the frontmost window of that name, so ours has to stay in front of Windows' own.</summary>
    static void Lead() { if (FindWindow("Shell_TrayWnd", null) != mine) Native.SetWindowPos(mine, new IntPtr(-1), 0, 0, 0, 0, 0x13); }
    static IntPtr Pass(int m, IntPtr w, IntPtr l) { var r = Tray.Real(); if (r == IntPtr.Zero) return IntPtr.Zero; SendMessageTimeout(r, m, w, l, 2, 2500, out var o); return o; }
    static IntPtr Handle(IntPtr h, int m, IntPtr w, IntPtr l) {
        try { if (m == 0x113) { Lead(); return IntPtr.Zero; } if (m == 0x4A) { var c = Marshal.PtrToStructure<COPY>(l); bool ours = c.D == new IntPtr(1) && c.N >= 32 && Read(c.P, c.N); var r = Pass(m, w, l); return ours ? new IntPtr(1) : r; } if (m == 0x111 || m == 0x1C || m >= 0x400) return Pass(m, w, l); } catch (Exception e) { Log.Write("tray", e); } return DefWindowProc(h, m, w, l);
    }
    static readonly Guid[] Built = { new("7820ae73-23e3-4229-82c1-e41cb67d5b9c"), new("7820ae74-23e3-4229-82c1-e41cb67d5b9c"), new("7820ae75-23e3-4229-82c1-e41cb67d5b9c"), new("7820ae76-23e3-4229-82c1-e41cb67d5b9c") };
    static bool Read(IntPtr p, int size) {
        if (Marshal.ReadInt32(p) != 0x34753423) return false; int what = Marshal.ReadInt32(p, 4); var n = p + 8; int len = Math.Min(size - 8, Marshal.ReadInt32(n)); int I(int o) => o + 4 <= len ? Marshal.ReadInt32(n, o) : 0; string T(int o, int c) { if (o + c * 2 > len) return ""; var s = Marshal.PtrToStringUni(n + o, c); int z = s.IndexOf('\0'); return z < 0 ? s : s[..z]; } var hw = new IntPtr(I(4)); uint id = (uint)I(8), fl = (uint)I(12); var g = Guid.Empty; if ((fl & 32) != 0 && len >= 952) { var b = new byte[16]; Marshal.Copy(n + 936, b, 0, 16); g = new(b); if (Built.Contains(g)) return true; }
        lock (items) {
            var it = items.FirstOrDefault(i => g != Guid.Empty ? i.G == g : i.H == hw && i.Id == id && i.G == Guid.Empty); if (what == 2) { if (it != null) items.Remove(it); } else if (what == 4) { if (it != null) it.Version = (uint)I(800); return true; } else if (what is 0 or 1) {
                if (it == null) { if (what == 1) return false; items.Add(it = new() { H = hw, Id = id, G = g }); } if (g != Guid.Empty) { it.H = hw; it.Id = id; } if ((fl & 1) != 0) it.Call = (uint)I(16); if ((fl & 4) != 0) it.Tip = T(24, 128); if ((fl & 8) != 0 && (I(284) & 1) != 0) it.Hidden = (I(280) & 1) != 0;
                if ((fl & 2) != 0) { var ic = new IntPtr(I(20)); if (ic != IntPtr.Zero) { var cp = CopyIcon(ic); if (cp != IntPtr.Zero) try { var b = Imaging.CreateBitmapSourceFromHIcon(cp, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); b.Freeze(); it.Icon = b; } finally { DestroyIcon(cp); } } }
            } else return false;
        }
        Changed?.Invoke(); return true;
    }
    /// <summary>Hands a click to the app that owns the icon, the way Windows does.</summary>
    public static void Click(Item i, bool right, bool twice = false) {
        if (Wins.Pretend != null) { Wins.Pretend((right ? "tray menu " : "tray ") + i.Tip); return; } Wins.GetWindowThreadProcessId(i.H, out var pid); AllowSetForegroundWindow(pid); Native.GetCursorPos(out var q); void Say(int e) { if (i.Version == 4) Wins.PostMessage(i.H, (int)i.Call, new IntPtr((q.Y & 0xffff) << 16 | q.X & 0xffff), new IntPtr((int)(i.Id & 0xffff) << 16 | e)); else Wins.PostMessage(i.H, (int)i.Call, new IntPtr(i.Id), new IntPtr(e)); }
        if (right) { Say(0x204); Say(0x205); if (i.Version >= 3) Say(0x7B); } else { Say(0x201); Say(0x202); if (i.Version >= 3) Say(0x400); if (twice) { Say(0x203); Say(0x202); } }
    }
}
/// <summary>What Windows' own taskbar knows: the pinned apps in order, and unread counts. Read now and then, away from the drawing.</summary>
public static class Buttons {
    public class One { public string Id, Name, Badge; public bool Pinned; } public static volatile One[] All = Array.Empty<One>(); static Timer tm; static int busy; public static event Action Changed;
    public static void Start() => tm ??= new Timer(_ => Go(), null, 300, 6000); public static void Stop() { tm?.Dispose(); tm = null; }
    static void Go() { if (Interlocked.Exchange(ref busy, 1) == 1) return; try { var l = Read(); if (l != null && (l.Length > 0 || All.Length == 0) && Key(l) != Key(All)) { All = l; Changed?.Invoke(); } } catch (Exception e) when (e is ElementNotAvailableException or COMException or InvalidOperationException or TimeoutException) { } catch (Exception e) { Log.Write("taskbar buttons", e); Stop(); } finally { busy = 0; } }
    static string Key(One[] l) => string.Join("|", l.Select(o => o.Id + o.Badge + o.Pinned));
    public static One[] Read() {
        var h = Wins.Child(Tray.Real(), "Windows.UI.Composition.DesktopWindowContentBridge"); if (h == IntPtr.Zero) return null; var rq = new CacheRequest(); rq.Add(AutomationElement.NameProperty); rq.Add(AutomationElement.AutomationIdProperty); var l = new List<One>(); using (rq.Activate()) foreach (AutomationElement e in AutomationElement.FromHandle(h).FindAll(TreeScope.Descendants, System.Windows.Automation.Condition.TrueCondition)) {
            string id = e.Cached.AutomationId, n = e.Cached.Name; if (id.StartsWith("Appid: ")) l.Add(new() { Id = id[7..], Name = Regex.Replace(n, @"( - \d+ .*)?( pinned)?$", ""), Pinned = n.EndsWith(" pinned") }); else if (id == "BadgeText" && l.Count > 0 && n != "") l[^1].Badge = n; else if (id == "SystemTrayIcon") break; } return l.ToArray();
    }
}

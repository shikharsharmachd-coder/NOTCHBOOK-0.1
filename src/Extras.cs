using System; using System.Diagnostics; using System.Linq; using System.Runtime.InteropServices; using System.Threading; using System.Windows;
namespace NOTCHBOOK;
/// <summary>Starts and stops the parts that live outside the notch, following the settings.</summary>
public static class Extras {
    static bool on; public static bool Rival() { try { var p = Process.GetProcessesByName("NotchPixel"); foreach (var x in p) x.Dispose(); return p.Length > 0; } catch (Exception) { return false; } }
    public static void Start() { on = true; Apply(); Study.Begin(); Fresh.Begin(); try { Free.Begin(); } catch (Exception e) { Log.Write("widgets", e); } }
    public static void Apply() {
        if (!on) return; var S = Cfg.I; void Try(string w, Action a) { try { a(); } catch (Exception e) { Log.Write(w, e); } }
        Try("taskbar", () => { if (S.Task && TaskBar.I == null) { Tray.Take(); TrayIcons.Start(); Buttons.Start(); new TaskBar().Show(); } else if (!S.Task && TaskBar.I != null) { TaskBar.I.Close(); Buttons.Stop(); TrayIcons.Stop(); Tray.Give(); } }); Try("shortcuts", Hot.Start); Try("alt tab", () => { if (S.Alt) Switcher.Start(); else Switcher.Stop(); }); Try("wallpaper", () => Wall.Apply()); Try("phone", () => { if (S.Deck) Deck.Start(); else Deck.Stop(); });
    }
    public static void Theme() { TaskBar.I?.Restyle(); }
    public static void Stop() { if (!on) return; on = false; try { Fresh.End(); Study.Quit(); Free.End(); } catch (Exception e) { Log.Write("study", e); } Hot.Stop(); try { TaskBar.I?.Close(); } catch (Exception e) { Log.Write("stop", e); } Buttons.Stop(); TrayIcons.Stop(); Tray.Give(); Switcher.Stop(); Wall.Stop(); Deck.Stop(); }
}
/// <summary>Puts Windows' own taskbar away and brings it back. A small helper process brings it back even if the notch is ended by force.</summary>
public static class Tray {
    [StructLayout(LayoutKind.Sequential)] struct BAR { public int N; public IntPtr H; public int M, E; public Native.RECT R; public IntPtr P; }
    [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(int m, ref BAR b); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t); [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
    static System.Windows.Threading.DispatcherTimer tm; static int was; public static bool Taken => tm != null;
    static bool Explorers(IntPtr h) { Wins.GetWindowThreadProcessId(h, out var p); return p != Environment.ProcessId && Wins.Exe(p).EndsWith("\\explorer.exe", StringComparison.OrdinalIgnoreCase); }
    /// <summary>Windows' own taskbar, whoever else goes by that name.</summary>
    public static IntPtr Real() => Bars().FirstOrDefault();
    static IntPtr[] Bars() { var l = new System.Collections.Generic.List<IntPtr>(); foreach (var c in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" }) { IntPtr h = IntPtr.Zero; while ((h = FindWindowEx(IntPtr.Zero, h, c, null)) != IntPtr.Zero && l.Count < 12) if (Explorers(h)) l.Add(h); } return l.ToArray(); }
    public static int State { get { var b = new BAR { N = Marshal.SizeOf<BAR>() }; return (int)SHAppBarMessage(4, ref b); } set { var b = new BAR { N = Marshal.SizeOf<BAR>(), H = Real(), P = new IntPtr(value) }; SHAppBarMessage(10, ref b); } }
    static void Show(bool v) { foreach (var h in Bars()) if (Wins.IsWindowVisible(h) != v) ShowWindow(h, v ? 8 : 0); }
    public static void Take() { if (tm != null) return; was = State; try { Process.Start(new ProcessStartInfo(Environment.ProcessPath, $"--guard {Environment.ProcessId} {was}") { UseShellExecute = false, CreateNoWindow = true })?.Dispose(); } catch (Exception e) { Log.Write("guard", e); return; } State = was | 1; Show(false); tm = new() { Interval = TimeSpan.FromMilliseconds(700) }; tm.Tick += (_, _) => { Show(false); }; tm.Start(); }
    public static void Give() { if (tm == null) return; tm.Stop(); tm = null; Show(true); State = was; }
    /// <summary>Runs in the helper: waits for the notch to end, then repairs the taskbar if it was left hidden.</summary>
    public static void Guard(int pid, int state) { try { using var p = Process.GetProcessById(pid); p.WaitForExit(); } catch (Exception) { } Thread.Sleep(400); if (Bars().Any(h => !Wins.IsWindowVisible(h))) { Show(true); State = state; } }
}

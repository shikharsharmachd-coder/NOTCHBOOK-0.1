// The one-file installer, and the uninstaller that it leaves behind. The same code makes both:
// with the app packed inside it installs, without it uninstalls. It uses the .NET Framework that
// every Windows 10 and 11 PC already has. Everything goes into the user's own folders, so no administrator is needed.
using System; using System.Collections.Generic; using System.Diagnostics; using System.Drawing; using System.Drawing.Drawing2D; using System.IO; using System.IO.Compression; using System.Linq; using System.Reflection; using System.Runtime.InteropServices; using System.Text; using System.Threading; using System.Windows.Forms; using Microsoft.Win32;
[assembly: AssemblyTitle("NOTCHBOOK Setup")] [assembly: AssemblyProduct("NOTCHBOOK")] [assembly: AssemblyVersion("1.0.0.0")] [assembly: AssemblyFileVersion("1.0.0.0")]

static class Setup {
    const string Version = "1.3.1", RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    // Only for checks: another folder and other names, so that a check never touches a real copy.
    static readonly string Test = Environment.GetEnvironmentVariable("NOTCHBOOK_SETUP_TEST");
    static readonly string Name = Test == null ? "NOTCHBOOK" : "NOTCHBOOK Setup Test";
    static string UninstallKey { get { return @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + Name; } }
    static string Folder { get { return Test ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "NOTCHBOOK"); } }
    static string App { get { return Path.Combine(Folder, "NOTCHBOOK.exe"); } }
    static string Link { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk"); } }

    [STAThread] static int Main(string[] a) {
        Application.EnableVisualStyles(); bool first; using (var one = new Mutex(true, Name + ".Setup", out first)) {
            if (!first) return 0; bool pack = Assembly.GetExecutingAssembly().GetManifestResourceNames().Contains("app.zip");
            if (!pack && a.Length == 0) { // Windows cannot delete a program that is running, so a copy outside the folder does the work.
                one.ReleaseMutex(); one.Close(); var t = Path.Combine(Path.GetTempPath(), "NOTCHBOOK-Uninstall.exe"); File.Copy(Application.ExecutablePath, t, true); Process.Start(new ProcessStartInfo(t, "/remove") { UseShellExecute = false, WorkingDirectory = Path.GetTempPath() }); return 0;
            }
            var w = new Window(pack ? (Action<Action<double>>)Install : Remove, !pack && Test == null, pack); Application.Run(w); return w.Failed ? 1 : 0;
        }
    }

    static void Install(Action<double> tell) {
        string fresh = Folder + ".new", old = Folder + ".old"; Wipe(fresh); Wipe(old); Directory.CreateDirectory(fresh); string root = Path.GetFullPath(fresh) + "\\";
        try {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.zip")) using (var z = new ZipArchive(s)) {
                long all = Math.Max(1, z.Entries.Sum(e => e.Length)), done = 0; var b = new byte[1 << 17];
                foreach (var e in z.Entries) {
                    var f = Path.GetFullPath(Path.Combine(fresh, e.FullName)); if (!f.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new IOException("The installer is damaged."); if (e.Name == "") { Directory.CreateDirectory(f); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(f)); using (var i = e.Open()) using (var o = File.Create(f)) { int n; while ((n = i.Read(b, 0, b.Length)) > 0) { o.Write(b, 0, n); done += n; tell(.9 * done / all); } }
                }
            }
            CloseNotch(); if (Directory.Exists(Folder)) Again(() => Directory.Move(Folder, old));
            try { Again(() => Directory.Move(fresh, Folder)); } catch (Exception) { if (Directory.Exists(old)) Directory.Move(old, Folder); throw; }
        } catch (Exception) { Wipe(fresh); throw; }
        Wipe(old); tell(.95); Shortcut();
        using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey)) { var u = "\"" + Path.Combine(Folder, "Uninstall.exe") + "\""; k.SetValue("DisplayName", Name); k.SetValue("DisplayVersion", Version); k.SetValue("Publisher", "Shikhar Sharma"); k.SetValue("DisplayIcon", App); k.SetValue("InstallLocation", Folder); k.SetValue("UninstallString", u); k.SetValue("URLInfoAbout", "https://github.com/shikharsharmachd-coder/NOTCHBOOK-0.1"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); k.SetValue("EstimatedSize", (int)(Files(Folder).Sum(f => f.Length) / 1024)); }
        // Someone who had the notch start with Windows keeps that, now from the new place.
        using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true)) if (k != null && k.GetValue(Name) != null) k.SetValue(Name, "\"" + App + "\"");
        // Lets the notch notice when the same version has been published again with a newer file.
        try { using (var h = System.Security.Cryptography.SHA256.Create()) using (var i = File.OpenRead(Application.ExecutablePath)) File.WriteAllText(Path.Combine(Folder, "setup.sha256"), BitConverter.ToString(h.ComputeHash(i)).Replace("-", "")); } catch (Exception) { }
        Start(); tell(1);
    }
    static void Remove(Action<double> tell) {
        CloseNotch(); tell(.3); if (File.Exists(App)) Again(() => Directory.Delete(Folder, true)); tell(.8); if (File.Exists(Link)) File.Delete(Link);
        using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true)) if (k != null) k.DeleteValue(Name, false); Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); tell(1);
    }
    static void Start() { Process.Start(new ProcessStartInfo(App, Test == null ? "" : "--live \"" + Test + ".data\"") { UseShellExecute = true, WorkingDirectory = Folder }); }
    static IEnumerable<FileInfo> Files(string d) { return new DirectoryInfo(d).EnumerateFiles("*", SearchOption.AllDirectories); }
    static void Wipe(string d) { if (Directory.Exists(d)) Again(() => Directory.Delete(d, true)); }
    static void Again(Action a) { for (int i = 0; ; i++) try { a(); return; } catch (Exception e) { if (i >= 20 || !(e is IOException || e is UnauthorizedAccessException)) throw; Thread.Sleep(250); } }
    static void Shortcut() { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic l = sh.CreateShortcut(Link); l.TargetPath = App; l.WorkingDirectory = Folder; l.Description = "A notch for Windows"; l.Save(); }

    delegate bool Each(IntPtr h, IntPtr l); [DllImport("user32.dll")] static extern bool EnumWindows(Each e, IntPtr l); [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n); [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    static List<int> Running() { int me = Process.GetCurrentProcess().SessionId; var l = new List<int>(); foreach (var p in Process.GetProcessesByName("NOTCHBOOK")) using (p) try { if (p.SessionId == me && (Test == null || p.MainModule.FileName.StartsWith(Folder + "\\", StringComparison.OrdinalIgnoreCase))) l.Add(p.Id); } catch (Exception) { } return l; }
    /// <summary>Asks a running notch to quit the normal way, so it puts Windows' taskbar back.</summary>
    static void CloseNotch() {
        var ids = Running(); if (ids.Count == 0) return; EnumWindows((h, _) => { int p; GetWindowThreadProcessId(h, out p); if (ids.Contains(p)) { var s = new StringBuilder(64); GetWindowText(h, s, 64); if (s.ToString() == "NOTCHBOOK") PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); } return true; }, IntPtr.Zero);
        for (int i = 0; i < 60; i++) { if (Running().Count == 0) return; Thread.Sleep(200); } throw new IOException("The notch is still running. Quit it, then try again.");
    }
}

class Window : Form {
    readonly Action<Action<double>> work; readonly bool install; bool ask, busy; public bool Failed; double at, shown; string title, line; int hot = -1; readonly System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer { Interval = 15 }; readonly float k; readonly Rectangle[] spots = new Rectangle[2]; string[] names = new string[0];
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    public Window(Action<Action<double>> w, bool question, bool installing) {
        work = w; ask = question; install = installing; using (var g = Graphics.FromHwnd(IntPtr.Zero)) k = g.DpiX / 96; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(S(420), S(190)); BackColor = Color.FromArgb(16, 17, 18); DoubleBuffered = true; Text = "NOTCHBOOK Setup"; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        if (ask) { title = "Remove NOTCHBOOK?"; line = "Your settings stay, in case you come back."; names = new[] { "Remove", "Keep it" }; }
        tm.Tick += delegate { double d = at - shown; if (Math.Abs(d) > .0005) { shown += d * .22; Invalidate(); } }; tm.Start(); Shown += delegate { int r = 2; DwmSetWindowAttribute(Handle, 33, ref r, 4); Activate(); if (!ask) Go(); };
        FormClosing += (s, e) => { if (busy) e.Cancel = true; };
    }
    int S(double v) { return (int)Math.Round(v * k); }
    void Go() {
        ask = false; Failed = false; busy = true; at = shown = 0; names = new string[0]; title = install ? "Setting up NOTCHBOOK" : "Removing NOTCHBOOK"; line = install ? "The notch starts by itself in a moment." : "Putting things back."; Invalidate();
        var t = new Thread(() => { Exception bad = null; try { work(v => at = v); } catch (Exception e) { bad = e; }
            Thread.Sleep(bad == null ? 700 : 0); BeginInvoke(new Action(() => { busy = false; if (bad == null) { if (install) { Close(); return; } title = "NOTCHBOOK is removed"; line = "Thanks for trying it."; names = new[] { "Close" }; if (Environment.GetEnvironmentVariable("NOTCHBOOK_SETUP_TEST") != null) Close(); } else { Failed = true; title = install ? "That didn't work" : "It could not be removed"; line = bad.Message; names = new[] { "Try again", "Close" }; if (Environment.GetEnvironmentVariable("NOTCHBOOK_SETUP_TEST") != null) { Console.Error.WriteLine(bad); Close(); } } Invalidate(); })); }); t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    void Press(int i) { if (names[i] == "Remove" || names[i] == "Try again") Go(); else Close(); }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ClassStyle |= 0x20000; return c; } }
    int Over(Point p) { for (int i = 0; i < names.Length; i++) if (spots[i].Contains(p)) return i; return -1; }
    protected override void OnMouseMove(MouseEventArgs e) { int h = Over(e.Location); if (h != hot) { hot = h; Cursor = h < 0 ? Cursors.Default : Cursors.Hand; Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e) { int i = Over(e.Location); if (i >= 0) Press(i); }
    protected override void OnKeyDown(KeyEventArgs e) { if (names.Length == 0) return; if (e.KeyCode == Keys.Enter) Press(0); else if (e.KeyCode == Keys.Escape) Close(); }
    static GraphicsPath Round(RectangleF r, float q) { var p = new GraphicsPath(); q = Math.Min(q, Math.Min(r.Width, r.Height)); p.AddArc(r.X, r.Y, q, q, 180, 90); p.AddArc(r.Right - q, r.Y, q, q, 270, 90); p.AddArc(r.Right - q, r.Bottom - q, q, q, 0, 90); p.AddArc(r.X, r.Bottom - q, q, q, 90, 90); p.CloseFigure(); return p; }
    void Fill(Graphics g, Color c, double x, double y, double w, double h, double q) { using (var b = new SolidBrush(c)) using (var p = Round(new RectangleF((float)(x * k), (float)(y * k), (float)(w * k), (float)(h * k)), (float)(q * 2 * k))) g.FillPath(b, p); }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; var accent = Color.FromArgb(255, 154, 102);
        Fill(g, accent, 28, 30, 48, 48, 11); Fill(g, Color.FromArgb(16, 17, 18), 37, 27, 30, 24, 8); Fill(g, Color.FromArgb(16, 17, 18), 37, 27, 30, 13, 0.1);
        using (var f = new Font("Segoe UI Semibold", 17 * k, GraphicsUnit.Pixel)) TextRenderer.DrawText(g, title, f, new Rectangle(S(92), S(29), S(310), S(26)), Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        using (var f = new Font("Segoe UI", 13 * k, GraphicsUnit.Pixel)) TextRenderer.DrawText(g, line, f, new Rectangle(S(92), S(55), S(306), S(names.Length > 0 ? 54 : 24)), Color.FromArgb(178, 180, 184), TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        if (names.Length == 0) { Fill(g, Color.FromArgb(44, 46, 49), 28, 124, 364, 8, 4); if (shown > .004) Fill(g, accent, 28, 124, Math.Max(8, 364 * Math.Min(1, shown)), 8, 4); return; }
        double x = 392; for (int i = names.Length - 1; i >= 0; i--) { x -= 104; Fill(g, i == 0 ? (hot == 0 ? Color.White : Color.FromArgb(238, 236, 230)) : (hot == i ? Color.FromArgb(62, 65, 69) : Color.FromArgb(44, 46, 49)), x, 130, 104, 36, 18); spots[i] = new Rectangle(S(x), S(130), S(104), S(36)); using (var f = new Font("Segoe UI Semibold", 13 * k, GraphicsUnit.Pixel)) TextRenderer.DrawText(g, names[i], f, spots[i], i == 0 ? Color.FromArgb(20, 20, 20) : Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); x -= 10; }
    }
}

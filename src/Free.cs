using System; using System.Collections.Generic; using System.Linq; using System.Runtime.InteropServices; using System.Windows; using System.Windows.Controls; using System.Windows.Input; using System.Windows.Interop; using System.Windows.Media; using System.Windows.Shapes; using System.Windows.Threading;
using Brushes = System.Windows.Media.Brushes; using Color = System.Windows.Media.Color; using Point = System.Windows.Point; using Path = System.Windows.Shapes.Path; using Rectangle = System.Windows.Shapes.Rectangle; using Cursors = System.Windows.Input.Cursors;
namespace NOTCHBOOK;
/// <summary>A widget outside the notch: where it is, whether it stays above apps, and its size.</summary>
public class FloatAt { public string Kind { get; set; } public double X { get; set; } public double Y { get; set; } public bool Top { get; set; } public double Size { get; set; } = 1; }
/// <summary>A part of the notch that was pulled out. Dropped on the wallpaper it stays there, behind every app; dropped on an app it stays above.</summary>
public class Free : Window {
    public static readonly (string Id, string Name, string Icon, double W, double H, string About)[] Kinds = { ("leet", "LeetCode calendar", "solve", 236, 244, "The days you practised, month by month, and your streak."), ("hub", "GitHub calendar", "branch", 236, 244, "Your contributions, month by month, and your streak."), ("study", "Study timer", "book", 240, 112, "The countdown, with buttons to start, rest and end."), ("clock", "Clock", "timer", 220, 100, "The time and date."), ("todo", "To-do list", "check", 240, 214, "Your to-dos. Click one to tick it off."), ("plan", "Exams and classes", "cal", 250, 164, "What comes next."), ("music", "Music", "music", 290, 84, "The song, with its buttons."), ("weather", "Weather", "sun", 210, 96, "Now, and today's high and low.") };
    static readonly Dictionary<string, Free> open = new(); static readonly DispatcherTimer tm = new() { Interval = TimeSpan.FromMilliseconds(500) }; static bool wired, full; static int beat; static Cfg S => Cfg.I; static Notch N => Notch.I;
    readonly FloatAt f; readonly double W0, H0; readonly Canvas root = new(), c = new(); readonly Border card = new() { CornerRadius = new(22), BorderThickness = new(1) }; IntPtr h; bool moving; string sig; TextBlock big, sub; DateTime month = new(DateTime.Today.Year, DateTime.Today.Month, 1), newest = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    /* ---------- in and out ---------- */
    public static bool Shown(string kind) => S.Floats.Any(x => x.Kind == kind);
    public static void Begin() { if (Cfg.TestDir != null) return; foreach (var x in S.Floats.ToArray()) if (Kinds.Any(k => k.Id == x.Kind) && (x.Kind != "leet" || S.ShowLeet) && (x.Kind != "hub" || S.ShowHub)) Make(x); Layer(); }
    public static void End() { tm.Stop(); Unhook(); foreach (var w in open.Values.ToArray()) w.Close(); open.Clear(); }
    static Free Make(FloatAt x) { if (open.TryGetValue(x.Kind, out var w)) return w; Wire(); w = new Free(x); open[x.Kind] = w; w.Show(); return w; }
    /// <summary>Turned on in the settings: it appears on the wallpaper, near the right edge.</summary>
    public static void Put(string kind) { if (Shown(kind)) return; var k = Kinds.First(q => q.Id == kind); var x = new FloatAt { Kind = kind, X = SystemParameters.PrimaryScreenWidth - k.W - 40 - open.Count % 4 * 24, Y = 70 + open.Count * 46 }; S.Floats.Add(x); Cfg.Save(); Make(x).Keep(); Layer(); }
    public static void Shed(string kind) { S.Floats.RemoveAll(x => x.Kind == kind); Cfg.Save(); if (open.Remove(kind, out var w)) w.Close(); if (open.Count == 0) { tm.Stop(); Unhook(); } }
    /// <summary>Pulls a widget out of the notch. It follows the cursor until the button is let go.</summary>
    public static void Pull(string kind) {
        var k = Kinds.First(q => q.Id == kind); var x = S.Floats.FirstOrDefault(q => q.Kind == kind); if (x == null) S.Floats.Add(x = new FloatAt { Kind = kind }); x.Top = true; Native.GetCursorPos(out var q0); var m = PresentationSource.FromVisual(N)?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity; var p = m.Transform(new Point(q0.X, q0.Y)); x.X = p.X - k.W * x.Size / 2; x.Y = p.Y - 18; var w = Make(x); w.Left = x.X; w.Top = x.Y; Mouse.Capture(null); w.Follow(true); N.KeepUntil = default; N.Fold();
    }
    /// <summary>A small handle on a page: drag it out, or click it to have the widget appear below the notch.</summary>
    public static Card Grip(Canvas on, double x, double y, string kind) { var k = Ui.At(on, new Card(32, 32, 16, Ui.FG, .13) { Cursor = Cursors.SizeAll, ToolTip = "Drag this out of the notch" }, x, y); Ui.Ico(k.C, "out", 16, 16, 15, .95, null, 2); k.PreviewMouseLeftButtonDown += (_, e) => { e.Handled = true; Out(kind); }; return k; }
    /// <summary>Lets a card be dragged out as a whole. A plain click on it still does what it did.</summary>
    public static void Loose(Card k, string kind) { Point? from = null; k.ToolTip = "Drag it out of the notch"; k.PreviewMouseLeftButtonDown += (_, e) => from = e.GetPosition(k); k.PreviewMouseLeftButtonUp += (_, _) => from = null; k.PreviewMouseMove += (_, e) => { if (from is not Point a || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(k) - a).Length < 9) return; from = null; e.Handled = true; Out(kind); }; }
    static void Out(string kind) { try { Pull(kind); } catch (Exception e) { Log.Write("widget", e); } }

    Free(FloatAt at) {
        f = at; var k = Kinds.First(q => q.Id == at.Kind); W0 = k.W; H0 = k.H; Title = k.Name; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = null; ShowInTaskbar = false; ShowActivated = false; WindowStartupLocation = WindowStartupLocation.Manual; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal); TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale); ToolTipService.SetInitialShowDelay(this, 450);
        Content = root; card.Width = c.Width = W0; card.Height = c.Height = H0; root.Children.Add(card); root.Children.Add(c); card.Cursor = Cursors.SizeAll; Scale(); Left = f.X; Top = f.Y; SourceInitialized += (_, _) => { h = new WindowInteropHelper(this).Handle; Native.Ex(h, Native.ToolWindow | Native.NoActivate, true); }; Loaded += (_, _) => { Inside(); Fill(); };
        MouseLeftButtonDown += (_, e) => { e.Handled = true; Follow(false); }; MouseRightButtonUp += (_, e) => { e.Handled = true; Menu(); };
    }
    void Scale() { f.Size = Math.Clamp(f.Size, .8, 1.8); root.RenderTransform = new ScaleTransform(f.Size, f.Size); Width = W0 * f.Size; Height = H0 * f.Size; }
    /// <summary>Brings it back onto a screen, after a monitor was taken away for example.</summary>
    void Inside() { double l = SystemParameters.VirtualScreenLeft, t = SystemParameters.VirtualScreenTop; Left = Math.Clamp(Left, l, Math.Max(l, l + SystemParameters.VirtualScreenWidth - Width)); Top = Math.Clamp(Top, t, Math.Max(t, t + SystemParameters.VirtualScreenHeight - Height)); }
    void Keep() { Inside(); f.X = Left; f.Y = Top; Cfg.Save(); }

    /* ---------- moving: it keeps up with the cursor at the screen's own speed ---------- */
    void Follow(bool fresh) {
        if (moving) return; moving = true; if (h == IntPtr.Zero) h = new WindowInteropHelper(this).EnsureHandle(); Native.GetCursorPos(out var a); Wins.GetWindowRect(h, out var r); int dx = a.X - r.L, dy = a.Y - r.T; bool went = false; EventHandler step = null;
        step = (_, _) => {
            Native.GetCursorPos(out var p); if ((Native.GetAsyncKeyState(1) & 0x8000) != 0) { if (!went && Math.Abs(p.X - a.X) + Math.Abs(p.Y - a.Y) < 6) return; went = true; Native.SetWindowPos(h, new IntPtr(-1), p.X - dx, p.Y - dy, 0, 0, 0x11); return; }
            CompositionTarget.Rendering -= step; moving = false; if (!went && !fresh) return; if (!went) { Left = (SystemParameters.PrimaryScreenWidth - Width) / 2; Top = 110; f.Top = true; } else { Inside(); Wins.GetWindowRect(h, out var q); f.Top = !Bare((q.L + q.R) / 2, (q.T + q.B) / 2); } Keep(); Layer();
        }; CompositionTarget.Rendering += step;
    }
    /// <summary>Whether only the wallpaper is at that point.</summary>
    static bool Bare(int x, int y) { var w = Wins.At(x, y); return w == IntPtr.Zero || Desk(w); } static bool Desk(IntPtr w) => Wins.Class(w) is "Progman" or "WorkerW";

    /* ---------- above apps, or on the wallpaper ---------- */
    delegate void Ev(IntPtr k, uint e, IntPtr h, int o, int c, uint t, uint ms); [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr m, Ev f, int pid, uint tid, uint fl); [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr k); static IntPtr hook; static readonly Ev front = (_, _, _, _, _, _, _) => { try { Layer(); } catch (Exception e) { Log.Write("widget", e); } };
    static void Unhook() { if (hook != IntPtr.Zero) { UnhookWinEvent(hook); hook = IntPtr.Zero; } }
    static void Wire() { if (hook == IntPtr.Zero) hook = SetWinEventHook(3, 3, IntPtr.Zero, front, 0, 0, 2); tm.Start(); if (wired) return; wired = true; tm.Tick += (_, _) => { try { Beat(); } catch (Exception e) { Log.Write("widget", e); } }; N.Media.Changed += () => Redo("music"); N.Sky.Changed += () => Redo("weather"); Leet.Changed += () => Redo("leet"); Hub.Changed += () => Redo("hub"); Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (_, _) => N.Dispatcher.BeginInvoke(new Action(() => { foreach (var w in open.Values) w.Inside(); })); }
    static void Layer() { full = Native.FullScreenApp(); bool desk = Desk(Native.GetForegroundWindow()); foreach (var w in open.Values.ToArray()) w.Order(desk); }
    /// <summary>On the wallpaper it goes behind every window. When the desktop itself is in front, as after Win+D, it comes up so that it stays in sight.</summary>
    void Order(bool desk) {
        if (moving || h == IntPtr.Zero) return; var v = full ? Visibility.Hidden : Visibility.Visible; if (Visibility != v) Visibility = v; if (full) return; bool up = f.Top; if (!up && desk) { Wins.GetWindowRect(h, out var r); up = Bare((r.L + r.R) / 2, (r.T + r.B) / 2); }
        Native.SetWindowPos(h, new IntPtr(up ? -1 : -2), 0, 0, 0, 0, 0x13); if (!up) Native.SetWindowPos(h, new IntPtr(1), 0, 0, 0, 0, 0x13);
    }
    void Menu() {
        var o = new List<(string, string, Action)> { (f.Top ? "Keep on the wallpaper" : "Keep above apps", f.Top ? "down" : "up", () => { f.Top = !f.Top; Cfg.Save(); Layer(); }), ("Bigger", "plus", () => Grow(.15)), ("Smaller", "right", () => Grow(-.15)), ("Open in the notch", "book", () => { if (f.Kind is "leet" or "hub") S.CodeView = f.Kind == "hub" ? 1 : 0; N.Open(f.Kind switch { "leet" or "hub" => "leet", "study" or "plan" => "study", "music" => "music", _ => "widgets" }); }), ("Remove", "x", () => Shed(f.Kind)) };
        Native.GetCursorPos(out var q); var m = PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(new Point(q.X, q.Y)); var p = new Popup0(o); p.Left = Math.Max(4, Math.Min(m.X - 20, SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - p.Width - 4)); p.Top = Math.Max(4, Math.Min(m.Y - 12, SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - p.Height - 4)); p.Show();
    }
    void Grow(double by) { f.Size = Math.Round(f.Size + by, 2); Scale(); Keep(); }

    /* ---------- what is on it ---------- */
    static void Beat() { beat++; if (beat % 4 == 0 && Native.FullScreenApp() != full || beat % 60 == 0) Layer(); if (beat % 120 == 1) { if (open.ContainsKey("leet")) _ = Leet.Update(); if (open.ContainsKey("hub")) _ = Hub.Update(); if (open.ContainsKey("weather")) _ = N.Sky.Update(); } Pulse(); }
    /// <summary>Brings the running texts up to date. What is drawn is only drawn again when something else changed.</summary>
    public static void Pulse() { if (open.Count == 0) return; foreach (var w in open.Values) { if (w.moving || !w.IsLoaded) continue; if (w.Sig() != w.sig) w.Fill(); else w.Live0(); } }
    /// <summary>Draws all of them again, after a change of look.</summary>
    public static void Redo(string kind = null) { foreach (var w in open.Values.ToArray()) if (w.IsLoaded && (kind == null || w.f.Kind == kind)) w.Fill(); }
    string Sig() => f.Kind switch { "leet" or "hub" => Track.By(f.Kind).User() + Track.By(f.Kind).At().Ticks + Track.By(f.Kind).Trouble() + Track.By(f.Kind).Today().Day, "study" => Study.Now + "" + S.StudyMin, "todo" => string.Join("|", S.Todos.Select(t => t.Text + t.Done)), "plan" => S.Exams.Count + "," + S.Classes.Count + "," + DateTime.Now.ToString("ddHHmm"), _ => "" };
    static void Set(TextBlock t, string s) { if (t != null && t.Text != s) t.Text = s; }
    void Live0() { if (f.Kind == "clock") { Set(big, DateTime.Now.ToShortTimeString()); Set(sub, DateTime.Now.ToString("dddd, d MMMM")); } else if (f.Kind == "study") { Set(big, Study.On ? Study.F(Study.Left) : Study.F(S.StudyMin * 60)); Set(sub, Study.Now switch { Study.St.Focus => Study.Doing, Study.St.Break => "Break", _ => "Today " + Study.Min(Study.Today) }); } }
    Card Icon0(string ic, double x, double y, double s, Action go, string tip) { var k = Ui.At(c, new Card(s, s, s / 2, Ui.FG, .12, go) { ToolTip = tip }, x - s / 2, y - s / 2); Ui.Ico(k.C, ic, s / 2, s / 2, s * .5, 1, null, 2.2); return k; }
    void Fill() {
        sig = Sig(); c.Children.Clear(); big = sub = null; card.Background = Ui.B(Color.FromRgb(Ui.BG.R, Ui.BG.G, Ui.BG.B), .93); card.BorderBrush = Ui.B(Colors.White, .15); switch (f.Kind) { case "leet": case "hub": Month(Track.By(f.Kind)); break; case "study": Timer(); break; case "clock": big = Ui.Txt(c, "", W0 / 2, 40, 38, 700, 1, "center", W0 - 10); sub = Ui.Txt(c, "", W0 / 2, 76, 13.5, 500, .75, "center", W0 - 16); break; case "todo": Todos(); break; case "plan": Plan(); break; case "music": Song(); break; case "weather": Sky(); break; } Live0();
    }
    void Month(Track tr) {
        /* whoever was looking at this month goes along when the next one begins */ var d0 = tr.Today(); var this0 = new DateTime(d0.Year, d0.Month, 1); if (this0 != newest) { if (month == newest) month = this0; newest = this0; }
        var t = Ui.At(c, new Card(112, 32, 10, Ui.FG, 0, tr.Profile) { Fill = Brushes.Transparent, ToolTip = "Open your profile" }, 8, 6); Ui.Badge(t.C, tr.Icon, 17, 16, 24, tr.Mark).IsHitTestVisible = false; Ui.Txt(t.C, tr.Name, 35, 15.5, 14, 600); if (tr.User() == null) { Ui.Txt(c, "Open the Coding page in the", W0 / 2, 112, 13, 400, .75, "center", W0 - 16); Ui.Txt(c, "notch and add your user name", W0 / 2, 132, 13, 400, .75, "center", W0 - 16); return; } int s = tr.Streak; Ui.Txt(c, s + " day streak", W0 - 16, 22, 13, 600, 1, "right", 100, s > 0 ? tr.Tint : null);
        Ui.Txt(c, month.ToString("MMMM yyyy"), W0 / 2, 51, 13, 600, .9, "center", 140); Icon0("left", 24, 51, 24, () => { month = month.AddMonths(-1); Fill(); }, "Earlier"); if (month.AddMonths(1) <= tr.Today()) Icon0("right", W0 - 24, 51, 24, () => { month = month.AddMonths(1); Fill(); }, "Later"); const double P = 30; double x0 = (W0 - 7 * P) / 2; for (int i = 0; i < 7; i++) Ui.Txt(c, "MTWTFSS"[i].ToString(), x0 + i * P + P / 2, 76, 11, 600, .45, "center", P);
        int off = ((int)month.DayOfWeek + 6) % 7, days = DateTime.DaysInMonth(month.Year, month.Month); for (int i = 0; i < days; i++) { var day = month.AddDays(i); int q = off + i, n = tr.Of(day); bool later = day > tr.Today(); var r = Ui.At(c, new Rectangle { Width = 25, Height = 22, RadiusX = 7, RadiusY = 7, Fill = later ? Brushes.Transparent : tr.Shade(n), ToolTip = later ? null : tr.Tell(day) }, x0 + q % 7 * P + 2.5, 86 + q / 7 * 25); if (day == tr.Today()) { r.Stroke = Ui.B(Ui.FG, .85); r.StrokeThickness = 1.3; } Ui.Txt(c, (i + 1).ToString(), x0 + q % 7 * P + 15, 86 + q / 7 * 25 + 10.5, 11.5, 600, later ? .3 : n > 0 ? 1 : .7, "center", P, n > 1 ? Ui.DK : null); }
    }
    void Timer() {
        big = Ui.Txt(c, "", 18, 34, 31, 700, 1, "left", 140); sub = Ui.Txt(c, "", W0 - 18, 35, 12.5, 500, .7, "right", 100); void B(string s, double x, double w, Action a, bool main) => Ui.Btn(c, s, x, 64, w, 34, () => { a(); Redo("study"); }, main);
        if (Study.Now == Study.St.Focus) { B("5 min break", 14, 134, () => Study.Rest(5), true); B("End", 156, 70, Study.End, false); } else if (Study.Now == Study.St.Break) { B("Back to study", 14, 134, Study.Back, true); B("End", 156, 70, Study.End, false); } else B("Start studying", 14, 212, Study.Start, true);
    }
    void Todos() {
        Ui.Txt(c, "To do", 18, 24, 14.5, 600); Icon0("plus", W0 - 26, 24, 26, () => N.Open("widgets"), "Add one in the notch"); var l = S.Todos.OrderBy(t => t.Done).Take(6).ToArray(); if (l.Length == 0) Ui.Txt(c, "Nothing to do", W0 / 2, 116, 13.5, 400, .6, "center", W0);
        for (int i = 0; i < l.Length; i++) { var t = l[i]; var r = Ui.At(c, new Card(W0 - 16, 26, 9, Ui.FG, 0, () => { t.Done = !t.Done; Cfg.Save(); Fill(); if (N.IsOpen && N.Page0 == "widgets") N.Rebuild(); }) { Fill = Brushes.Transparent }, 8, 46 + i * 27); Ui.At(r.C, new Ellipse { Width = 17, Height = 17, Stroke = t.Done ? null : Ui.B(Ui.FG, .6), StrokeThickness = 1.6, Fill = t.Done ? Ui.B(Ui.AC) : Brushes.Transparent, IsHitTestVisible = false }, 10, 4.5); if (t.Done) Ui.Ico(r.C, "check", 18.5, 13, 11, 1, Ui.DK, 3); var x = Ui.Txt(r.C, t.Text, 35, 13, 13.5, 500, t.Done ? .5 : 1, "left", W0 - 60); if (t.Done) x.TextDecorations = TextDecorations.Strikethrough; }
    }
    void Plan() {
        Ui.Txt(c, "Coming up", 18, 24, 14.5, 600); var l = S.Exams.Where(e => e.On >= DateTime.Today).Select(e => (At: e.On, Icon: "pen", e.Name, When: Study.In(e.On))).Concat(S.Classes.Select(q => (At: Study.Next(q), Icon: "cal", q.Name, When: Study.Day(q.Day) + " " + Study.Next(q).ToShortTimeString()))).OrderBy(e => e.At).Take(4).ToArray(); if (l.Length == 0) Ui.Txt(c, "Add exams and classes in Study", W0 / 2, 92, 13, 400, .6, "center", W0 - 10);
        for (int i = 0; i < l.Length; i++) { double y = 56 + i * 27; Ui.Ico(c, l[i].Icon, 25, y, 14, .8); Ui.Txt(c, l[i].Name, 42, y, 13.5, 600, 1, "left", 106); Ui.Txt(c, l[i].When, W0 - 16, y, 12.5, 500, .7, "right", 92); }
    }
    void Song() {
        var m = N.Media; Ui.At(c, new Rectangle { Width = 56, Height = 56, RadiusX = 13, RadiusY = 13, Fill = m.Art != null ? new ImageBrush(m.Art) { Stretch = Stretch.UniformToFill } : Ui.B(Ui.AC), IsHitTestVisible = false }, 14, 14); Ui.Txt(c, m.Has ? m.Title : "Nothing playing", 82, 32, 14.5, 600, 1, "left", 100); Ui.Txt(c, m.Has ? m.Artist : "", 82, 53, 12.5, 400, .7, "left", 100);
        void B(double x, Action a, string geo, string tip) { var k = Ui.At(c, new Card(30, 30, 15, Ui.FG, .1, a) { ToolTip = tip }, x, 27); Ui.At(k.C, new Path { Data = Geometry.Parse(geo), Fill = Ui.B(Ui.FG), IsHitTestVisible = false }, 15, 15); } B(186, () => m.Skip(-1), "M0 0L6 -5V5ZM-7 0L-1 -5V5Z", "Previous"); B(219, m.Toggle, m.Playing ? "M-5 -6H-1.5V6H-5ZM1.5 -6H5V6H1.5Z" : "M-3.500 -6L6 0L-3.500 6Z", m.Playing ? "Pause" : "Play"); B(252, () => m.Skip(1), "M0 0L-6 -5V5ZM7 0L1 -5V5Z", "Next");
    }
    void Sky() {
        _ = N.Sky.Update(); if (S.City == null) { Ui.Txt(c, "Choose your city on the", W0 / 2, 38, 13, 400, .7, "center", W0 - 10); Ui.Txt(c, "Widgets page in the notch", W0 / 2, 57, 13, 400, .7, "center", W0 - 10); return; }
        var k = N.Sky; Ui.Ico(c, k.Icon, 36, 36, 32, 1, Ui.C("#ffd680"), 2); Ui.Txt(c, k.Temp ?? "\u2026", 64, 36, 28, 700, 1, "left", 80); Ui.Txt(c, k.High == null ? "" : "H " + k.High, W0 - 16, 27, 12.5, 500, .8, "right", 60); Ui.Txt(c, k.Low == null ? "" : "L " + k.Low, W0 - 16, 46, 12.5, 500, .8, "right", 60); Ui.Txt(c, (k.Text == null ? "" : k.Text + ", ") + S.City, 18, 76, 13, 500, .8, "left", W0 - 34);
    }
}

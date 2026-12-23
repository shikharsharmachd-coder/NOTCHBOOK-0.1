using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading.Tasks; using System.Windows; using System.Windows.Controls; using System.Windows.Input; using System.Windows.Interop; using System.Windows.Media; using System.Windows.Media.Animation; using System.Windows.Shapes; using System.Windows.Threading;
using Brushes = System.Windows.Media.Brushes; using Color = System.Windows.Media.Color; using Point = System.Windows.Point; using Rectangle = System.Windows.Shapes.Rectangle; using IOPath = System.IO.Path; using Image = System.Windows.Controls.Image; using Cursors = System.Windows.Input.Cursors; using MouseEventArgs = System.Windows.Input.MouseEventArgs; using KeyEventArgs = System.Windows.Input.KeyEventArgs; using Size = System.Windows.Size; using Brush = System.Windows.Media.Brush; using Pen = System.Windows.Media.Pen;
namespace NOTCHBOOK;
/// <summary>The settings window. It pours out of the notch as a plain sheet, fills in, and pours back when closed.</summary>
public class Panel : Window {
    public const double SW = 800, M = 46, TopY = 96; public static Panel I; public static string Page = "General"; readonly double SH = Math.Clamp(SystemParameters.PrimaryScreenHeight - TopY - 130, 480, 640);
    static readonly (string Name, string Icon)[] Pages = { ("General", "sliders"), ("Appearance", "palette"), ("Taskbar", "bar"), ("Alt+Tab", "stack"), ("Wallpaper", "pic"), ("Gaming", "pad"), ("Study", "book"), ("Coding", "solve"), ("Widgets", "grid"), ("Phone", "phone"), ("Shortcuts", "keys") };
    static Cfg S => Cfg.I; static Notch N => Notch.I; static readonly Dictionary<string, Spring> at = new();
    readonly Canvas root = new(), inner = new(), side = new(), body = new(); readonly Border sheet = new() { ClipToBounds = false }; readonly Shade shadow = new(); readonly Spring pw = new(0, 13, .8), ph = new(0, 10.5, .84); Rect from; bool frames, closing, filled; TimeSpan last; double offX, offY, homeX; Preview look; public int Frames; public bool Ready => filled; public Canvas Inner => inner; public Flow List;

    public static void Open(string page = null) { if (page != null) Page = page; if (I != null) { if (I.closing) return; if (page != null) I.Go(page); I.Activate(); return; } I = new Panel(); I.Show(); }
    Panel() {
        Title = "NOTCHBOOK settings"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = null; ShowInTaskbar = true; Width = SW + 2 * M; Height = TopY + SH + 70; homeX = Left = (SystemParameters.PrimaryScreenWidth - Width) / 2 + Wins.Aside; Top = 0; if (Cfg.TestDir != null) ShowActivated = false; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal); TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale); ToolTipService.SetInitialShowDelay(this, 700);
        Content = root; root.Children.Add(shadow); root.Children.Add(sheet); inner.Width = SW; inner.Height = SH; inner.Visibility = Visibility.Collapsed; inner.Opacity = 0; Canvas.SetLeft(inner, M); Canvas.SetTop(inner, TopY); root.Children.Add(inner); sheet.BorderThickness = new(1); Paint0();
        var grip = new Border { Width = SW, Height = 54, Background = Brushes.Transparent }; grip.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) try { DragMove(); } catch (InvalidOperationException) { } }; inner.Children.Add(grip); inner.Children.Add(side); inner.Children.Add(body);
        PreviewKeyDown += (_, e) => { if (rec != null) { e.Handled = true; if (!e.IsRepeat) Take(e.Key == Key.System ? e.SystemKey : e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key, Keyboard.Modifiers); return; } e.Handled = Press(e.Key, Keyboard.Modifiers); }; Deactivated += (_, _) => { if (rec != null && Cfg.TestDir == null) { Quit(); Again(); } }; PreviewMouseDown += (_, _) => nav.Stop(); nav = new(() => inner, _ => { }); FocusVisualStyle = null; Focusable = true; Closed += (_, _) => { CompositionTarget.Rendering -= Frame; look?.Stop(); I = null; }; Loaded += (_, _) => { from = N.Seen0; pw.Target = ph.Target = 1; Run(); }; Closing += (_, e) => { if (!closing) { e.Cancel = true; Shut(); } };
    }
    static Color Sheet => Color.FromRgb(Ui.BG.R, Ui.BG.G, Ui.BG.B); void Paint0() { sheet.Background = Ui.B(Ui.Mix(Sheet, Colors.White, .035)); sheet.BorderBrush = Ui.B(Colors.White, .13); }
    void Run() { if (frames) return; frames = true; last = TimeSpan.Zero; CompositionTarget.Rendering += Frame; }
    void Frame(object s, EventArgs e) {
        var t = ((RenderingEventArgs)e).RenderingTime; if (t == last) return; double dt = last == TimeSpan.Zero ? .016 : Math.Min(.04, (t - last).TotalSeconds); last = t; Frames++; pw.Step(dt); ph.Step(dt); Put(); if (!closing && !filled && ph.V > .955) Fill();
        if (closing && ph.V < .015) { CompositionTarget.Rendering -= Frame; frames = false; N.Bump(); Close(); return; } if (pw.Rest && ph.Rest && !closing) { CompositionTarget.Rendering -= Frame; frames = false; }
    }
    /// <summary>Places the sheet somewhere between the notch and its full size.</summary>
    void Put() {
        if (closing) { double k0 = Math.Clamp(ph.V, 0, 1); Left = homeX + offX * k0; Top = offY * k0; } double a = Math.Max(0, pw.V), b = Math.Max(0, ph.V), w = Ui.L(from.Width, SW, a), h = Ui.L(from.Height, SH, b), y = Ui.L(from.Y, TopY, Math.Pow(Math.Min(b, 1.1), 1.5)), x = (Width - w) / 2, r = Math.Min(Ui.L(16, 28, Math.Min(1, b)), Math.Min(w, h) / 2);
        sheet.Width = Math.Max(1, w); sheet.Height = Math.Max(1, h); sheet.CornerRadius = new(r); Canvas.SetLeft(sheet, x); Canvas.SetTop(sheet, y); shadow.Set(new Rect(x, y + 10 * b, w, h), 1, .7 * Math.Clamp(b * 1.4, 0, 1));
    }
    void Fill() { filled = true; inner.Visibility = Visibility.Visible; Build(); inner.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(190))); }
    /// <summary>Empties the sheet, then lets it run back into the notch.</summary>
    public void Shut() {
        if (closing) return; Tidy.Soon(); Quit(); nav.Stop(); closing = true; from = N.Seen0; look?.Stop(); offX = Left - homeX; offY = Top; void Go() { inner.Visibility = Visibility.Collapsed; pw.W = 15; ph.W = 13; pw.Z = ph.Z = 1; pw.Target = ph.Target = -.03; Run(); }
        if (!filled) { Go(); return; } var a = new DoubleAnimation(0, TimeSpan.FromMilliseconds(90)); a.Completed += (_, _) => Go(); inner.BeginAnimation(OpacityProperty, a);
    }
    public void Go(string p) { if (Page == p && look == null && body.Children.Count > 0) return; Quit(); Page = p; if (filled) { Build(); body.BeginAnimation(OpacityProperty, new DoubleAnimation(.15, 1, TimeSpan.FromMilliseconds(170))); } }
    public void Again() { if (filled && !closing) Build(); }

    /* ---------- building blocks ---------- */
    Canvas c; double y; const double X = 226, PWd = 532;
    TextBlock Para(string s, double w, double size = 13, double a = .68) { var t = new TextBlock { Text = s, FontSize = size, FontFamily = Ui.Font, Foreground = Ui.B(Ui.FG, a), TextWrapping = TextWrapping.Wrap, Width = w, LineHeight = size * 1.42, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, IsHitTestVisible = false }; t.Measure(new Size(w, 999)); return t; }
    void Head(string s) { if (y > 4) y += 16; Ui.Txt(c, s, 0, y + 11, 17, 650, 1, "left", PWd); y += 34; }
    /// <summary>A title, what it does, and its control on the right. Pass the control's size to leave room for it.</summary>
    void Row(string title, string text, double cw, double ch, Action<double, double> put) { var p = Para(text, PWd - cw - (cw > 0 ? 24 : 0)); double h = 22 + p.DesiredSize.Height; Ui.Txt(c, title, 0, y + 9, 14.5, 600, 1, "left", PWd - cw - 20); Ui.At(c, p, 0, y + 21); put?.Invoke(PWd - cw, y + (h - ch) / 2); y += Math.Max(h, ch) + 13; Line(); }
    void Line() { Ui.At(c, new Rectangle { Width = PWd, Height = 1, Fill = Ui.B(Ui.FG, .09), IsHitTestVisible = false }, 0, y); y += 13; }
    void Note(string s, Color? col = null) { var p = Para(s, PWd - 32, 13, .92); double h = p.DesiredSize.Height + 22; var k = Ui.At(c, new Card(PWd, h, 14, col ?? Ui.FG, col == null ? .08 : .2), 0, y); Ui.At(k.C, p, 16, 11); y += h + 14; }
    void Toggle(string title, string text, Func<bool> get, Action<bool> set) => Row(title, text, 46, 28, (x, yy) => Ui.At(c, new Knob(get(), v => { set(v); Cfg.Save(); }) { Tag = title }, x, yy));
    static double Wd(string s) => new FormattedText(s, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Ui.Font, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 12.5, Brushes.White, 1.75).Width + 24;
    double ChipsAt(double x, double yy, string[] o, int cur, Action<int> set, double max) {
        var w = o.Select(Wd).ToArray(); var lines = new List<List<int>> { new() }; double sum = 0; for (int i = 0; i < o.Length; i++) { if (sum + w[i] > max - 6) { lines.Add(new()); sum = 0; } lines[^1].Add(i); sum += w[i]; } double wide = lines.Max(l => l.Sum(i => w[i])) + 6, h = lines.Count * 28 + 6; var k = Ui.At(c, new Card(wide, h, 17, Ui.FG, .08), x, yy);
        for (int r = 0; r < lines.Count; r++) { double q = 3; foreach (int i in lines[r]) { int j = i; bool me = i == cur; var b = new Border { Width = w[i], Height = 28, CornerRadius = new(14), Background = me ? Ui.Grad(Colors.White, Ui.C("#dedbd3")) : Brushes.Transparent, Cursor = Cursors.Hand, Tag = "chip " + o[i] }; if (!me) { b.MouseEnter += (_, _) => b.Background = Ui.B(Ui.FG, .1); b.MouseLeave += (_, _) => b.Background = Brushes.Transparent; } b.MouseLeftButtonUp += (_, _) => { if (j == cur) return; set(j); Cfg.Save(); Again(); }; Ui.At(k.C, b, q, 3 + r * 28); Ui.Txt(k.C, o[i], q + w[i] / 2, 17 + r * 28, 12.5, 600, me ? 1 : .85, "center", w[i], me ? Ui.DK : Ui.FG); q += w[i]; } } return h;
    }
    void Chips(string title, string text, string[] o, int cur, Action<int> set) { double w = o.Sum(Wd) + 6; if (w < 290) { Row(title, text, w, 34, (x, yy) => ChipsAt(x, yy, o, cur, set, 999)); return; } var p = Para(text, PWd); Ui.Txt(c, title, 0, y + 9, 14.5, 600); Ui.At(c, p, 0, y + 21); y += 30 + p.DesiredSize.Height; y += ChipsAt(0, y, o, cur, set, PWd) + 13; Line(); }
    void Slide(string title, string text, double min, double max, double mid, Func<double> get, Action<double> set, Func<double, string> say) => Row(title, text, 236, 30, (x, yy) => { var v = Ui.Txt(c, say(get()), PWd, yy + 15, 13, 600, .9, "right", 60); var sl = Ui.At(c, new Slider1(172, min, max, mid, get(), q => { set(q); v.Text = say(q); }, Cfg.Save) { Tag = title }, x, yy); Nav.Step(sl, d => { sl.To(get() + d * (max - min) * .03); Cfg.Save(); }); });
    void Button(string title, string text, string b, Action a, string icon = null) { double w = Wd(b) + (icon == null ? 10 : 32); Row(title, text, w, 34, (x, yy) => Ui.Btn(c, b, x, yy, w, 34, a, false, icon)); }

    void Build() {
        look?.Stop(); look = null; side.Children.Clear(); body.Children.Clear(); Paint0(); Ui.At(side, new Border { Width = 28, Height = 28, CornerRadius = new(9), Background = Ui.B(Ui.AC), Child = new Viewbox { Child = Ui.Icon("gear", 24, Ui.DK, 1, 2), Margin = new(5) }, IsHitTestVisible = false }, 20, 16); Ui.Txt(side, "Settings", 58, 30, 15.5, 650);
        for (int i = 0; i < Pages.Length; i++) { var p = Pages[i]; bool me = p.Name == Page; var k = Ui.At(side, new Card(176, 38, 12, Ui.FG, me ? .15 : 0, () => Go(p.Name)), 14, 64 + i * Math.Min(42, (SH - 72) / Pages.Length)); if (!me) k.Fill = Brushes.Transparent; Ui.Ico(k.C, p.Icon, 23, 19, 18, me ? 1 : .75, null, 1.9); Ui.Txt(k.C, p.Name, 43, 18.5, 14, me ? 600 : 500, me ? 1 : .85); }
        Ui.At(side, new Rectangle { Width = 1, Height = SH - 40, Fill = Ui.B(Ui.FG, .1), IsHitTestVisible = false }, 204, 20); var q = Ui.At(side, new Card(32, 32, 16, Ui.FG, .1, Shut) { ToolTip = "Close" }, SW - 48, 14); Ui.Ico(q.C, "x", 16, 16, 15, .9, null, 2.2);
        Ui.Txt(body, Page, X, 31, 24, 700, 1, "left", 400); double top = 60; if (Page == "Appearance") { look = Ui.At(body, new Preview(PWd, 156), X, 60); top = 228; }
        c = new Canvas { Width = PWd + 12 }; y = 4; switch (Page) { case "General": General(); break; case "Appearance": Looks1(); break; case "Taskbar": Bar(); break; case "Alt+Tab": Tabs1(); break; case "Wallpaper": Walls(); break; case "Gaming": Game(); break; case "Study": Learn(); break; case "Coding": Code0(); break; case "Widgets": Loose(); break; case "Shortcuts": Shorts(); break; default: Phone(); break; }
        var page = c; if (!at.TryGetValue(Page, out var sp)) at[Page] = sp = Flow.New(); double view = SH - top - 16; Flow f = null; f = new Flow(sp, false, X, top, PWd + 12, view, Math.Max(view, y + 8), 0, 1, _ => Ui.At(f.Inner, page, X, top)); Ui.At(body, f, X, top); f.Ready(body); List = f; nav.Again();
    }

    /* ---------- shortcuts ---------- */
    readonly Nav nav; string rec, said, saidFor; bool saidOk; public Nav Keys => nav;
    void Quit() { if (rec == null) return; rec = null; Hot.Wait(false); }
    void Record(string id) { said = null; rec = id; Hot.Wait(true); if (Cfg.TestDir == null) { Activate(); Focus(); } Again(); }
    /// <summary>A key while a new combination is being chosen, otherwise one that moves around this window.</summary>
    public void Take(Key k, ModifierKeys m) {
        if (k is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return; var id = rec; if (k == Key.Escape && m == 0) { Quit(); Again(); return; } if (k is Key.Back or Key.Delete && m == 0) { Quit(); Hot.Clear(id); Again(); return; }
        var (ok, s) = Hot.Set(id, m, k); said = s; saidFor = id; saidOk = ok; if (ok) Quit(); Again();
    }
    public bool Press(Key k, ModifierKeys m) { if (rec != null) { Take(k, m); return true; } if (k == Key.Escape) { Shut(); return true; } if (k == Key.Tab && (m & ~ModifierKeys.Shift & ~ModifierKeys.Control) == 0) { int i = Array.FindIndex(Pages, p => p.Name == Page); Go(Pages[(i + (m.HasFlag(ModifierKeys.Shift) ? Pages.Length - 1 : 1)) % Pages.Length].Name); return true; } return filled && !closing && nav.Press(k, m); }
    void Shorts() {
        Toggle("Use shortcuts", "They work in every app, also while the notch is closed.", () => S.Hot, v => { S.Hot = v; Hot.Apply(); Dispatcher.BeginInvoke(new Action(Again)); });
        Note("Click the keys on the right, then press the new ones. Backspace leaves an action without keys, Esc keeps the old ones."); string gr = null;
        foreach (var a in Hot.All) {
            if (a.Group != gr) { Head(gr = a.Group); } bool me = rec == a.Id, busy = Hot.Busy.Contains(a.Id) && S.Hot; var s = Hot.Show(Hot.Of(a.Id)); var tx = me ? "Press the keys\u2026" : s == "" ? "Choose keys" : s; double w = Wd(tx) + 8, r = PWd - 44; var k = Ui.At(c, new Card(PWd, 44, 13, Ui.FG, .07) { Opacity = S.Hot ? 1 : .5 }, 0, y); Ui.Txt(k.C, a.Name, 16, 22, 14, 600, 1, "left", 230); if (busy && !me) Ui.Txt(k.C, "Another app has these", r - w - 12, 22, 12.5, 600, 1, "right", 150, Ui.C("#f2c14e"));
            var b = Ui.Btn(k.C, tx, r - w, 7, w, 30, () => { if (rec == a.Id) { Quit(); Again(); } else { Quit(); Record(a.Id); } }, me); b.Tag = "keys " + a.Id; if (s == "" && !me) b.Opacity = .6; if (s != "" && !me) { var z = Ui.At(k.C, new Card(30, 30, 15, Ui.FG, 0, () => { Quit(); said = null; Hot.Clear(a.Id); Again(); }) { Fill = Brushes.Transparent, ToolTip = "Leave it without keys", Tag = "none " + a.Id }, PWd - 38, 7); Ui.Ico(z.C, "x", 15, 15, 13, .7, null, 2.2); } y += 50;
            if (said != null && saidFor == a.Id) { var p = Para(said, PWd - 32, 13, 1); if (!saidOk) p.Foreground = Ui.B(Ui.C("#ff9a8c")); Ui.At(c, p, 16, y - 1); y += p.DesiredSize.Height + 8; }
        }
        y += 6; Line(); Button("Start again", "Every action gets the keys it had at first.", "Use the first keys", () => { Quit(); said = null; Hot.Usual(); Again(); }); Head("When the notch is open");
        foreach (var (k, t) in new[] { ("Arrows", "Move around the page. On a slider they change it."), ("Enter", "Click. Shift + Enter is a right-click."), ("Tab", "Next page. Shift + Tab goes back."), ("1 to 9", "Go straight to a page, counted from the left."), ("Esc", "One step back, or close.") }) { Ui.Txt(c, k, 0, y + 9, 13.5, 600, 1, "left", 90); Ui.Txt(c, t, 96, y + 9, 13.5, 400, .75, "left", PWd - 96); y += 27; } var tail = Para("This works after you open the notch with a shortcut. If you open it with the mouse, your keys stay with the app you are in.", PWd); Ui.At(c, tail, 0, y + 6); y += tail.DesiredSize.Height + 18;
    }

    /* ---------- pages ---------- */
    void General() {
        Toggle("Run at startup", "Start the notch when you sign in to Windows.", () => Program.AtStart, v => Program.AtStart = v);
        Toggle("Tuck away over apps", "When an app or browser window is beneath it, the notch becomes a thin line and lets every click through to that window.", () => S.Slim, v => S.Slim = v);
        Chips("Open it over an app", "Rest the cursor at the very top edge for a moment, or only with the shortcut, so it never opens by accident.", new[] { "Top edge", "Shortcut only" }, S.Edge, i => S.Edge = i);
        if (S.Edge == 0) Chips("How long to rest there", "The thin line grows as soon as the notch notices you. Quick opens almost at once.", new[] { "Quick", "Normal", "Slow" }, S.Hold, i => S.Hold = i);
        Chips("When the notch opens", "Last tab opens the page you were on. Music always opens the song.", new[] { "Last tab", "Music" }, S.OpenOn, i => S.OpenOn = i);
        Chips("How long the notch stays open", "Opened from the taskbar it waits 3, 7 or 14 seconds for you. When you leave it, it closes sooner.", new[] { "Short", "Normal", "Long" }, S.Stay, i => S.Stay = i);
        Head("Rules for one app"); var t = Para("Choose what the notch does while a certain app is in front.", PWd); Ui.At(c, t, 0, y); y += t.DesiredSize.Height + 12;
        foreach (var r in S.Rules.ToArray()) { var k = Ui.At(c, new Card(PWd, 50, 15, Ui.FG, .07), 0, y); var im = Shell.Thumb(r.Exe, true); if (im != null) Ui.At(k.C, new Image { Source = im, Width = 26, Height = 26, IsHitTestVisible = false }, 13, 12); Ui.Txt(k.C, Wins.Name(r.Exe), 50, 25, 14, 600, 1, "left", 190); ChipsAt(256, y + 8, new[] { "Hide", "Strip", "As usual" }, r.Do, i => r.Do = i, 999); var z = Ui.At(k.C, new Card(30, 30, 15, Ui.FG, 0, () => { S.Rules.Remove(r); Cfg.Save(); Again(); }) { Fill = Brushes.Transparent, ToolTip = "Remove this rule" }, PWd - 40, 10); Ui.Ico(z.C, "x", 15, 15, 13, .7, null, 2.2); y += 58; }
        if (!adding) { Ui.Btn(c, "Add an app", 0, y, 122, 34, () => { adding = true; Again(); }, false, "plus"); y += 48; }
        else { var l = Wins.List(false).Where(w => w.Exe != "" && w.App == "" && !S.Rules.Any(r => string.Equals(r.Exe, w.Exe, StringComparison.OrdinalIgnoreCase))).GroupBy(w => w.Exe.ToLowerInvariant()).Select(g => g.First()).Take(12).ToArray(); Ui.Txt(c, l.Length == 0 ? "Open the app first, then add it here." : "Pick one of your open apps", 0, y + 8, 13, 500, .75, "left", 400); y += 24; double x = 0; foreach (var w in l) { var nm = Wins.Name(w.Exe); double wd = Math.Min(200, Wd(nm) + 26); if (x + wd > PWd) { x = 0; y += 44; } var k = Ui.At(c, new Card(wd, 38, 12, Ui.FG, .1, () => { S.Rules.Add(new() { Exe = w.Exe, Do = 0 }); Cfg.Save(); adding = false; Again(); }) { Tag = "app" }, x, y); var im = Wins.Icon(w); if (im != null) Ui.At(k.C, new Image { Source = im, Width = 20, Height = 20, IsHitTestVisible = false }, 10, 9); Ui.Txt(k.C, nm, 38, 19, 12.5, 600, 1, "left", wd - 44); x += wd + 8; } y += l.Length > 0 ? 46 : 4; Ui.Btn(c, "Cancel", 0, y, 84, 34, () => { adding = false; Again(); }); y += 48; }
        Line(); Toggle("Draw with the processor", "Turn this on only if a black box shows around the notch or it flickers. It uses more of the processor. Takes effect the next time the notch starts.", () => S.Cpu, v => S.Cpu = v);
        Button("Save a copy of the settings", "Every setting, rule and list in one file, to keep or to take to another PC. Paired phones stay out of it.", "Save a copy", SaveCopy, "down"); Button("Restore from a copy", "Everything goes back to what the copy holds. Your current settings are kept beside it as a safety copy.", "Open a copy", OpenCopy, "up");
    }
    bool adding; void SaveCopy() { var d = new Microsoft.Win32.SaveFileDialog { Title = "Save a copy of the settings", FileName = "Notch settings.json", Filter = "Notch settings|*.json" }; if (d.ShowDialog(this) != true) return; try { Cfg.Export(d.FileName); N.Alert("down", Ui.AC, "Copy saved", IOPath.GetFileName(d.FileName), seconds: 3); } catch (Exception e) { Log.Write("export", e); N.Alert("down", Ui.C("#d8365f"), "Not saved", e.Message); } }
    void OpenCopy() { var d = new Microsoft.Win32.OpenFileDialog { Title = "Open a copy of the settings", Filter = "Notch settings|*.json" }; if (d.ShowDialog(this) == true) Restore(d.FileName); }
    public void Restore(string f) { if (!Cfg.Import(f)) { N.Alert("up", Ui.C("#d8365f"), "That is not a copy of the settings", "Nothing was changed"); return; } N.Look(); Extras.Apply(); Again(); N.Alert("check", Ui.GRN, "Settings restored", IOPath.GetFileName(f), seconds: 3); }

    static readonly string[] Bars = { "Wave", "Pixels", "Comet", "Song shape", "Simple", "Hearts" };
    void Looks1() {
        void Now() { N.Look(); look?.Kick(); } string Pc(double v) => Math.Round(v * 100) + "%";
        Chips("Shape", "Notch hangs from the edge of the screen. Island floats just below it, round all over.", new[] { "Island", "Notch" }, S.Shape == 1 ? 0 : 1, i => { S.Shape = i == 0 ? 1 : 0; Now(); });
        if (S.Shape == 1) Slide("Distance from top", "The space between the top of the screen and the island.", 0, 60, 6, () => S.Top, v => { S.Top = Math.Round(v); N.Wake(); look.Kick(); }, v => Math.Round(v) + " px");
        Chips("Place", "Where along the top of the screen the notch sits.", new[] { "Left", "Middle", "Right" }, S.Along == -1 ? 0 : S.Along == 0 ? 1 : S.Along == 1 ? 2 : -1, i => { S.Along = i - 1; Now(); }); Slide("Exact place", "Slide it to any spot.", -1, 1, 0, () => S.Along, v => { S.Along = Math.Round(v, 2); Now(); }, v => Math.Round((v + 1) * 50) + "%");
        Chips("When resting, show", "What the notch shows while nothing plays.", new[] { "Time", "Nothing" }, S.Rest, i => { S.Rest = i; Now(); });
        int sz = S.Scale == .85 ? 0 : S.Scale == 1 ? 1 : S.Scale == 1.2 ? 2 : -1; Chips("Size", "The notch, its pages and their text together.", new[] { "Small", "Regular", "Large" }, sz, i => { S.Scale = new[] { .85, 1, 1.2 }[i]; Now(); }); Slide("Exact size", "Fine-tune the size.", .75, 1.4, 1, () => S.Scale, v => { S.Scale = Math.Round(v, 2); Now(); }, Pc);
        Slide("Open size", "How big it grows when it opens. The resting notch stays the same.", .75, 1.25, 1, () => S.Open, v => { S.Open = Math.Round(v, 2); Now(); }, Pc);
        Slide("Corners", "From square to fully round.", 0, 1, 1, () => S.Corners, v => { S.Corners = Math.Round(v, 2); N.Wake(); look.Kick(); }, Pc);
        Chips("Motion", "Fluid uses your screen's full speed. Battery saver stays near 60 frames a second, and Balanced does that only on battery.", new[] { "Fluid", "Balanced", "Battery saver" }, S.Motion, i => S.Motion = i);
        Chips("Visualizer", "What plays beside the cover while music plays.", new[] { "Pixels", "Bars" }, S.Vis, i => { S.Vis = i; Now(); }); Chips("Progress bar", "How the song's position is drawn.", Bars, S.Bar, i => { S.Bar = i; Now(); });
        Chips("Font", "The typefaces found on this PC.", Ui.Fonts, Math.Max(0, Array.IndexOf(Ui.Fonts, S.Font ?? "Segoe")), i => { S.Font = i == 0 ? null : Ui.Fonts[i]; Now(); });
        Chips("Surface", "The colour of the notch. Clear lets the screen show through.", Notch.Surfaces.Select(s => s.Name).ToArray(), S.Surface, i => { S.Surface = i; Now(); Extras.Theme(); }); Chips("Music background", "Behind the song.", new[] { "Album colours", "Plain" }, S.Bg, i => { S.Bg = i; Now(); });
    }
    void Bar() {
        if (Extras.Rival() && !S.Task) Note("NotchPixel is running and may be showing its own taskbar. Turn that off in NotchPixel first, so you don't get two.", Ui.C("#f2c14e"));
        Toggle("Use the notch taskbar", "Takes the place of Windows' taskbar: Start, your pinned and open apps, the song, quick settings and the clock. Windows' taskbar comes back when you turn this off or quit the notch.", () => S.Task, v => { S.Task = v; Extras.Apply(); });
        Chips("Style", "Notch hangs from the edge of the screen. Island floats beside it.", new[] { "Notch", "Island" }, S.TaskStyle, i => { S.TaskStyle = i; Extras.Theme(); }); Chips("Position", "Along the bottom, or down one side.", new[] { "Bottom", "Left", "Right" }, S.TaskSide, i => { S.TaskSide = i; Extras.Theme(); });
        int ts = S.TaskSize == 1 ? 0 : S.TaskSize == 1.2 ? 1 : S.TaskSize == 1.4 ? 2 : -1; Chips("Size", "The bar, its icons and its text together.", new[] { "Small", "Regular", "Large" }, ts, i => { S.TaskSize = new[] { 1, 1.2, 1.4 }[i]; Extras.Theme(); }); Slide("Exact size", "Fine-tune the size.", .85, 1.6, 1.2, () => S.TaskSize, v => { S.TaskSize = Math.Round(v, 2); Extras.Theme(); }, v => Math.Round(v * 100) + "%");
        Note("Right-click an app to pin or close it. The small arrow opens the apps that run in the background: click or right-click them as usual. The taskbar slides away under maximized windows: push the cursor against the edge to bring it back.");
    }
    void Tabs1() {
        if (Extras.Rival() && !S.Alt) Note("NotchPixel can also change Alt+Tab. If both are on, turn NotchPixel's off.", Ui.C("#f2c14e"));
        Toggle("Use the notch's Alt+Tab", "Hold Alt and press Tab to move through your windows. Let go of Alt to switch, press Esc to stay, or click a window. It never takes over in a full-screen game.", () => S.Alt, v => { S.Alt = v; Extras.Apply(); });
        Chips("Style", "Ring turns your windows on a circle. Fan spreads them like playing cards. Flip stacks them and flips through.", new[] { "Ring", "Fan", "Flip" }, S.AltStyle, i => S.AltStyle = i); Button("See it", "Shows the chosen style with your open windows. Nothing is switched.", "Preview", () => Switcher.Demo(), "eye");
    }
    void Code0() {
        void Set(bool leet, bool v) { if (leet) S.ShowLeet = v; else S.ShowHub = v; if (!v) Free.Shed(leet ? "leet" : "hub"); if (v || S.CodeView == (leet ? 0 : 1)) S.CodeView = S.ShowHub && (!S.ShowLeet || v && !leet) ? 1 : 0; N.Pages(); N.Rebuild(); }
        Note("Turn on only what you use. With both off, the coding page is not in the notch at all.");
        Toggle("LeetCode", "Your streak, solved problems and a calendar of the days you practised.", () => S.ShowLeet, v => Set(true, v));
        Toggle("GitHub", "Your streak, repositories and a calendar of your contributions.", () => S.ShowHub, v => Set(false, v));
        Button("Coding page", "Add your user name there. Only public details are read, and it never asks for a password.", "Open it", () => { if (S.Coding) N.Open("leet"); else N.Alert("solve", Ui.AC, "Nothing is on yet", "Turn on LeetCode or GitHub", seconds: 3); }, "solve");
    }
    void Loose() {
        Note("Widgets can live outside the notch. Drag them where you like: on the wallpaper they stay behind your apps, on an app they stay above it. Right-click one to change its size, keep it above apps or remove it.");
        foreach (var k in Free.Kinds) { var id = k.Id; if (id == "leet" && !S.ShowLeet || id == "hub" && !S.ShowHub) continue; Toggle(k.Name, k.About, () => Free.Shown(id), v => { if (v) Free.Put(id); else Free.Shed(id); }); }
    }
    void Learn() {
        Toggle("Keep other apps away", "During a study session only browsers, music players and the apps you allow stay open. Others are minimised, never closed. A break opens everything again.", () => S.StudyBlock, v => S.StudyBlock = v);
        Toggle("Motivation and achievements", "Short pop-ups while you study. Achievements are kept on the Study page either way.", () => S.StudyPop, v => S.StudyPop = v);
        Toggle("Countdown over apps", "Keeps a small clock at the top while you study in an app. Clicks go through it to the window beneath.", () => S.StudyClock, v => { S.StudyClock = v; N.Size(); });
        Button("Allowed apps", "Choose which apps may stay open, such as your code editor.", "Open Study", () => N.Open("study"), "book");
        Note("To tell coding from reading, the notch looks at the name of the app in front and the title of its window. This stays on your PC. Only the minutes for each kind of work are kept, never the titles.");
    }
    void Game() {
        Chips("In full-screen games and videos", "Hide takes the notch away. Strip leaves a thin line at the top. PC stats shows how hard the processor, graphics and memory are working.", new[] { "Hide", "Strip", "As usual", "PC stats" }, S.Full, i => S.Full = i);
        Note("Some games take the whole screen for themselves, and nothing can be drawn over those. Set the game to borderless or windowed full screen to see the strip. For one game only, add a rule on the General page.");
    }
    void Walls() {
        Head("Wallpaper Engine"); var dir = Engine.Dir; if (dir == null) Note("Wallpaper Engine isn't installed on this PC.");
        else {
            var all = Engine.All; if (all == null) { Note("Looking through your wallpapers…"); var me = this; Task.Run(Engine.Read).ContinueWith(_ => Dispatcher.BeginInvoke(new Action(() => { if (Page == "Wallpaper") me.Again(); }))); }
            else { var p = Para(all.Length + " of your wallpapers. Click one to put it on your desktop.", PWd); Ui.At(c, p, 0, y); y += 28; int per = 4; double w = (PWd - 3 * 10) / per, h = w * .62; int shown = more ? all.Length : Math.Min(8, all.Length); for (int i = 0; i < shown; i++) { var a = all[i]; bool me = a.File == Engine.Now; var k = Ui.At(c, new Card(w, h + 24, 13, Ui.FG, .07, () => { Engine.Use(a); Again(); }) { ToolTip = a.Title, Tag = "wall" }, i % per * (w + 10), y + i / per * (h + 34)); var im = a.Image(); Ui.At(k.C, new Rectangle { Width = w, Height = h, RadiusX = 13, RadiusY = 13, Fill = im == null ? Ui.B(Ui.FG, .08) : new ImageBrush(im) { Stretch = Stretch.UniformToFill }, IsHitTestVisible = false }, 0, 0); if (me) Ui.At(k.C, new Rectangle { Width = w, Height = h, RadiusX = 13, RadiusY = 13, Stroke = Ui.B(Ui.WH), StrokeThickness = 2.5, IsHitTestVisible = false }, 0, 0); Ui.Txt(k.C, a.Title, 8, h + 11.5, 12, 500, .9, "left", w - 14); } y += (shown + per - 1) / per * (h + 34) + 2;
                double x = 0; if (all.Length > 8) { double bw = more ? 100 : 104; Ui.Btn(c, more ? "Show fewer" : "Show all " + all.Length, x, y, bw + 14, 34, () => { more = !more; Again(); }); x += bw + 24; } Ui.Btn(c, "Pause", x, y, 82, 34, () => Engine.Tell("pause")); Ui.Btn(c, "Play", x + 90, y, 72, 34, () => Engine.Tell("play")); Ui.Btn(c, "Open Wallpaper Engine", x + 170, y, 184, 34, Engine.Show); y += 50; }
        }
        Head("Your own video"); Toggle("Play a live wallpaper", "A video of yours plays behind the desktop icons, without sound. It rests while a window covers the desktop.", () => S.Wall, v => { if (v && S.WallFile == null) PickVideo(); S.Wall = v && S.WallFile != null; Extras.Apply(); Dispatcher.BeginInvoke(new Action(Again)); });
        Button("Video", S.WallFile == null ? "MP4, MOV, WMV, AVI, MKV or WebM. Nothing chosen yet." : IOPath.GetFileName(S.WallFile), "Choose a video", () => { PickVideo(); Extras.Apply(); Again(); }, "filei"); if (Wall.Trouble != null) Note(Wall.Trouble, Ui.C("#ff8a7a"));
        Head("Colours of the video"); void Tint() => Wall.Tint(); Slide("Hue", "Turns every colour around the colour wheel.", -180, 180, 0, () => S.Hue, v => { S.Hue = Math.Round(v); Tint(); }, v => Math.Round(v) + "°"); Slide("Saturation", "Less colour to the left, more to the right.", 0, 200, 100, () => S.Sat, v => { S.Sat = Math.Round(v); Tint(); }, v => Math.Round(v) + "%"); Slide("Brightness", "Darker or lighter.", -50, 50, 0, () => S.Bri, v => { S.Bri = Math.Round(v); Tint(); }, v => Math.Round(v).ToString("+0;-0;0")); Slide("Contrast", "Softer or stronger.", 50, 150, 100, () => S.Con, v => { S.Con = Math.Round(v); Tint(); }, v => Math.Round(v) + "%"); Button("As made", "All four back to the video's own colours.", "Reset colours", () => { S.Hue = S.Bri = 0; S.Sat = S.Con = 100; Cfg.Save(); Tint(); Again(); }, "again");
    }
    static bool more; void PickVideo() { var d = new Microsoft.Win32.OpenFileDialog { Title = "Choose a video", Filter = "Videos|*.mp4;*.mov;*.wmv;*.avi;*.mkv;*.webm;*.m4v" }; if (d.ShowDialog(this) == true) { S.WallFile = d.FileName; S.Wall = true; Cfg.Save(); } }
    void Phone() {
        Toggle("Phone control", "Use your phone as a trackpad, a music remote, an app launcher and a slide clicker. No app needed: it opens in the phone's browser on the same Wi-Fi.", () => S.Deck, v => { S.Deck = v; Extras.Apply(); Dispatcher.BeginInvoke(new Action(Again)); }); if (S.Deck) { Button("Connect a phone", "Shows a code to scan in the notch. Each new phone waits for your OK.", "Show the code", () => N.Open("phone"), "phone"); }
        Head("Allowed phones"); if (S.Phones.Count == 0) { var p = Para("None yet.", PWd); Ui.At(c, p, 0, y); y += 28; } foreach (var f in S.Phones.ToArray()) { var k = Ui.At(c, new Card(PWd, 50, 15, Ui.FG, .07), 0, y); Ui.Ico(k.C, "phone", 26, 25, 20); Ui.Txt(k.C, f.Name + ", since " + f.Since.ToString("d MMM"), 50, 25, 14, 600, 1, "left", 330); Ui.Btn(k.C, "Remove", PWd - 96, 9, 86, 32, () => { Deck.Forget(f); Again(); }); y += 58; }
        if (S.Phones.Count > 0) { Ui.Btn(c, "Remove all and make a new code", 0, y, 246, 34, () => { Deck.Reset(); Again(); }); y += 48; }
    }
}
/// <summary>An on-off switch.</summary>
public class Knob : FrameworkElement {
    static readonly DependencyProperty KP = DependencyProperty.Register("K", typeof(double), typeof(Knob), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender)); bool on; readonly Action<bool> set; public bool On => on;
    public Knob(bool v, Action<bool> s) { on = v; set = s; Width = 46; Height = 28; Cursor = Cursors.Hand; SetValue(KP, v ? 1.0 : 0.0); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { on = !on; BeginAnimation(KP, new DoubleAnimation(on ? 1 : 0, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase() }); e.Handled = true; try { set(on); } catch (Exception x) { Log.Write("switch", x); } }
    protected override void OnRender(DrawingContext d) { double k = (double)GetValue(KP); d.DrawRoundedRectangle(Ui.B(Ui.Mix(Ui.A(Ui.FG, .2), Ui.WH, k)), null, new Rect(0, 0, 46, 28), 14, 14); d.DrawEllipse(Ui.B(Ui.Mix(Ui.WH, Ui.DK, k)), null, new Point(Ui.L(14, 32, k), 14), 10, 10); }
}
/// <summary>A slider that snaps softly to its usual value.</summary>
public class Slider1 : FrameworkElement {
    readonly double a, b, mid; double v; readonly Action<double> set; readonly Action done; bool drag, over;
    public Slider1(double w, double min, double max, double usual, double val, Action<double> s, Action end) { Width = w; Height = 30; a = min; b = max; mid = usual; v = val; set = s; done = end; Cursor = Cursors.Hand; MouseEnter += (_, _) => { over = true; InvalidateVisual(); }; MouseLeave += (_, _) => { over = false; InvalidateVisual(); }; }
    public void To(double q) { q = Math.Clamp(q, a, b); if (Math.Abs(q - mid) < (b - a) * .025) q = mid; if (q == v) return; v = q; InvalidateVisual(); set(v); } double At(MouseEventArgs e) => a + (e.GetPosition(this).X - 10) / (Width - 20) * (b - a);
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { drag = true; CaptureMouse(); To(At(e)); e.Handled = true; } protected override void OnMouseMove(MouseEventArgs e) { if (drag) To(At(e)); } protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (!drag) return; drag = false; ReleaseMouseCapture(); InvalidateVisual(); done(); }
    protected override void OnRender(DrawingContext d) { d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, Width, 30)); double x = 10 + (v - a) / (b - a) * (Width - 20), m = 10 + (mid - a) / (b - a) * (Width - 20); d.DrawRoundedRectangle(Ui.B(Ui.FG, .2), null, new Rect(6, 13, Width - 12, 4), 2, 2); d.DrawRoundedRectangle(Ui.B(Ui.WH), null, new Rect(Math.Min(x, a < 0 ? m : 6), 13, Math.Abs(x - (a < 0 ? m : 6)), 4), 2, 2); if (over || drag) d.DrawEllipse(Ui.B(Ui.WH, .2), null, new Point(x, 15), 14, 14); d.DrawEllipse(Ui.B(Ui.WH), null, new Point(x, 15), 8, 8); }
}
/// <summary>A small living copy of the notch, so a change can be judged before looking up.</summary>
public class Preview : Canvas {
    readonly Spring w = new(150, 14, .78), h = new(34, 14, .78), d = new(0, 12, .8), o = new(0, 14, .9); static bool open = true; readonly DispatcherTimer tm = new() { Interval = TimeSpan.FromMilliseconds(16) }; readonly Paper art; double t; readonly Border knob; readonly TextBlock a, b;
    public Preview(double wd, double ht) {
        Width = wd; Height = ht; Children.Add(art = new Paper(this) { Width = wd, Height = ht }); Clip = new RectangleGeometry(new Rect(0, 0, wd, ht), 20, 20); var k = Ui.At(this, new Card(136, 32, 16, Colors.Black, .45), wd - 148, ht - 44); knob = Ui.At(k.C, new Border { Width = 65, Height = 26, CornerRadius = new(13), Background = Ui.B(Ui.WH), IsHitTestVisible = false }, open ? 68 : 3, 3); a = Ui.Txt(k.C, "Resting", 35.5, 16, 12.5, 600, 1, "center", 64); b = Ui.Txt(k.C, "Open", 100, 16, 12.5, 600, 1, "center", 64); foreach (int i in new[] { 0, 1 }) { var z = new Border { Width = 67, Height = 32, Background = Brushes.Transparent, Cursor = Cursors.Hand, Tag = i == 0 ? "rest" : "open" }; z.MouseLeftButtonUp += (_, _) => { open = i == 1; Kick(); }; Ui.At(k.C, z, i * 68, 0); }
        Aim(); w.V = w.Target; h.V = h.Target; d.V = d.Target; o.V = o.Target; tm.Tick += (_, _) => { t += .016; foreach (var s in new[] { w, h, d, o }) s.Step(.016); art.InvalidateVisual(); }; Loaded += (_, _) => tm.Start(); Unloaded += (_, _) => tm.Stop(); Kick();
    }
    public void Stop() => tm.Stop(); public void Kick() { Aim(); knob.BeginAnimation(Canvas.LeftProperty, new DoubleAnimation(open ? 68 : 3, TimeSpan.FromMilliseconds(200)) { EasingFunction = new CubicEase() }); a.Foreground = Ui.B(open ? Ui.FG : Ui.DK); b.Foreground = Ui.B(open ? Ui.DK : Ui.FG); a.FontFamily = b.FontFamily = Ui.Font; }
    void Aim() { w.Target = open ? 604 : 250; h.Target = open ? 212 : 38; d.Target = Cfg.I.Shape; o.Target = open ? 1 : 0; }
    class Paper : FrameworkElement {
        readonly Preview p; static readonly Brush Sky = Ui.Grad(Ui.C("#2f6f8f"), Ui.C("#7a4a8c"), 35), Art = Ui.Grad(Ui.C("#ff7a59"), Ui.C("#7c3f98"), 65); public Paper(Preview q) { p = q; IsHitTestVisible = false; }
        static FormattedText Tx(string s, double z, int w, Brush b) => new(s, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Ui.Font, FontStyles.Normal, FontWeight.FromOpenTypeWeight(w), FontStretches.Normal), z, b, 1.75);
        protected override void OnRender(DrawingContext g) {
            var S = Cfg.I; double op = Math.Clamp(p.o.V, 0, 1), W = p.w.V, H = Math.Max(1, p.h.V), k = .55 * S.Scale * Ui.L(1, S.Open, op), top = Math.Max(0, 2 * p.d.V - 1) * S.Top; g.DrawRectangle(Sky, null, new Rect(0, 0, Width, Height)); g.PushTransform(new MatrixTransform(k, 0, 0, k, Width / 2 - Notch.CX * k, 0)); var o = Notch.Shape(Notch.Outline(W, H, p.d.V, 0, 0, top, S.Corners), true); g.DrawGeometry(Ui.B(Ui.BG), null, o); g.PushClip(o);
            var fg = Ui.B(Ui.FG); double z = Ui.L(24, 104, op), x = Notch.CX - W / 2 + Ui.L(8, 34, op), y = top + Ui.L(7, 52, op); if (S.Bg == 0 && op > .01) { g.PushOpacity(op * .55); g.DrawRectangle(Art, null, new Rect(Notch.CX - W / 2, top, W, H)); g.Pop(); } g.DrawRoundedRectangle(Art, null, new Rect(x, y, z, z), Ui.L(7, 20, op), Ui.L(7, 20, op));
            if (op < .5) { g.PushOpacity(1 - op * 2); if (S.Rest == 0) { var c = Tx(DateTime.Now.ToShortTimeString(), 13.5, 600, fg); g.DrawText(c, new(Notch.CX - c.Width / 2, top + 10)); } g.Pop(); } else { g.PushOpacity(op * 2 - 1); for (int i = 0; i < 11; i++) g.DrawEllipse(i == 0 ? fg : Ui.B(Ui.FG, .4), null, new(Notch.CX + Notch.TX(i), top + 20), 3.4, 3.4); g.DrawText(Tx("Paper Lanterns", 25, 700, fg), new(x + z + 20, top + 62)); g.DrawText(Tx("Mara Venn", 16, 500, Ui.B(Ui.FG, .75)), new(x + z + 20, top + 96)); double l = Notch.CX - 268, r = 536 * .42, yy = top + 182; g.DrawRoundedRectangle(Ui.B(Ui.FG, .22), null, new Rect(l, yy - 2, 536, 4), 2, 2); g.DrawRoundedRectangle(Ui.B(Ui.AC), null, new Rect(l, yy - 2.5, r, 5), 2.5, 2.5); g.DrawRoundedRectangle(fg, null, new Rect(l + r - 2.5, yy - 9, 5, 18), 2.5, 2.5); g.Pop(); }
            var ac = Ui.B(Ui.AC); double vx = Notch.CX + W / 2 - Ui.L(41, 66, op), vy = top + Ui.L(26, 98, op); for (int i = 0; i < 5; i++) { double v = Math.Abs(Math.Sin(p.t * (2.7 + i * .83) + i * 1.7) * Math.Cos(p.t * 1.6 + i * 2.1)); if (S.Vis == 1) { double q = 4 + 14 * v; g.DrawRoundedRectangle(ac, null, new Rect(vx + i * 6, vy - 7 - q / 2, 3.4, q), 1.7, 1.7); } else for (int j = 0; j < 1 + (int)Math.Round(4 * v); j++) g.DrawRectangle(ac, null, new Rect(vx + i * 6, vy - j * 4.4, 3.4, 3.2)); } g.Pop(); g.Pop();
        }
    }
}

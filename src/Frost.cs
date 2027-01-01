using System; using System.Numerics; using System.Runtime.InteropServices; using System.Windows; using System.Windows.Interop; using System.Windows.Media; using Windows.UI.Composition; using WF = System.Windows.Forms; using ContainerVisual = Windows.UI.Composition.ContainerVisual; using CompositionTarget = System.Windows.Media.CompositionTarget;
namespace NOTCHBOOK;
/// <summary>A pane of real glass under one of the app's windows: what lies behind is blurred live by Windows itself. The window above draws the dark tint: the two are never shown at quite the same instant while something moves, and a blur that is a frame early or late cannot be seen, a tint can. WPF cannot blur what is behind a see-through window, so the pane is a small window of its own that always stays right beneath. It is never drawn by the app: once it stands still it costs nothing.</summary>
public sealed class Frost : IDisposable {
    /* ---------- once for the whole app ---------- */
    /// <summary>Whether anything should shine through, and can.</summary>
    public static bool On => Cfg.I.Clear > .005 && Can;
    /// <summary>The quietest words at rest, along the taskbar and on a page: how strongly they are written, from 0 to 1.</summary>
    public const double Rest = 1, Bar = .7, Page = .5;
    /// <summary>Up to this much clearness every word can be read on anything, even over a white window. Beyond it that is up to what lies behind.</summary>
    public const double Fair = .35;
    static readonly System.Collections.Generic.Dictionary<(Color, double, int), double> least = new();
    /// <summary>The contrast of words on glass this dark, with something this bright behind it: 0 is black, 1 is a white window.</summary>
    public static double Reads(double dark, double say, double bright = 1) { static double F(double v) => v <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4); double w = Ui.Voice(say, bright); var g = Ui.BG; var f = Ui.FG; double one = 0, two = 0; foreach (var (k, b, t) in new[] { (.2126, g.R, f.R), (.7152, g.G, f.G), (.0722, g.B, f.B) }) { double v = (1 - dark) * bright + dark * b / 255; one += k * F(v); two += k * F(v + (t / 255.0 - v) * w); } return (two + .05) / (one + .05); }
    static double Least(double say, double bright) { int q = (int)Math.Ceiling(Math.Clamp(bright, 0, 1) * 40); if (least.TryGetValue((Ui.BG, say, q), out var v)) return v; double a = .16; while (a < .97 && Reads(a, say, q / 40.0) < 4.55) a += .005; return least[(Ui.BG, say, q)] = a; }
    /// <summary>How dark the glass has to be there: solid at one end of the slider, as light as words allow over what lies behind in between, and nearly nothing at the other end.</summary>
    public static double Tint(double say, double most, double bright) { double c = Math.Min(most, Cfg.I.Clear), low = Least(say, bright); return c <= Fair ? Ui.L(1, low, c / Fair) : Ui.L(low, .02, (c - Fair) / (1 - Fair)); }
    public static Color Dark(double a) => Ui.A(Color.FromRgb(Ui.BG.R, Ui.BG.G, Ui.BG.B), a);
    /// <summary>How much of the blur is left. Fully clear means clear: nothing is blurred any more.</summary>
    float Mist => Always ? 1 : (float)Math.Clamp((1 - Cfg.I.Clear) / .15, 0, 1); /// <summary>Keeps the blur however clear everything else is.</summary>
    public bool Always;
    /// <summary>Everything but the shape, so that a shadow falls around the glass and not into it.</summary>
    public static Geometry Around(double w, double h, Geometry shape) { var g = new GeometryGroup { FillRule = FillRule.EvenOdd }; g.Children.Add(new RectangleGeometry(new Rect(-200, -200, w + 400, h + 400))); g.Children.Add(shape); g.Freeze(); return g; }
    /// <summary>The fine bright rim, as if light came from above.</summary>
    public static Brush Rim(double k = 1) { var b = new LinearGradientBrush(new GradientStopCollection { new(Ui.A(Colors.White, .66 * k), 0), new(Ui.A(Colors.White, .2 * k), .34), new(Ui.A(Colors.White, .12 * k), .66), new(Ui.A(Colors.White, .42 * k), 1) }, new Point(.1, 0), new Point(.9, 1)); b.Freeze(); return b; }
    static Compositor comp; static IntPtr queue; static bool tried; static Windows.UI.ViewManagement.UISettings looks;
    [StructLayout(LayoutKind.Sequential)] struct OPT { public int Size, Thread, Apartment; }
    [DllImport("CoreMessaging.dll")] static extern int CreateDispatcherQueueController(OPT o, out IntPtr c);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n); [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c); [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, int c); [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, int key, byte a, int f);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Make(IntPtr self, IntPtr hwnd, int top, out IntPtr target);
    /// <summary>Raised when transparency is switched on or off in Windows.</summary>
    public static event Action Changed;
    /// <summary>Whether Windows can and may show glass now. Not while transparency effects are off, or a contrast theme is on.</summary>
    public static bool Can { get { Ready(); return comp != null && !SystemParameters.HighContrast && (looks == null || looks.AdvancedEffectsEnabled); } }
    static void Ready() {
        if (tried) return; tried = true;
        try {
            looks = new(); var ui = System.Windows.Threading.Dispatcher.CurrentDispatcher; looks.AdvancedEffectsEnabledChanged += (_, _) => ui.BeginInvoke(new Action(() => Changed?.Invoke())); if (Windows.System.DispatcherQueue.GetForCurrentThread() == null) Marshal.ThrowExceptionForHR(CreateDispatcherQueueController(new OPT { Size = 12, Thread = 2, Apartment = 0 }, out queue)); comp = new Compositor();
        } catch (Exception e) { Log.Write("glass", e); comp = null; }
    }
    /// <summary>The colour Windows uses for what stands out, light enough for a dark surface.</summary>
    public static Color Accent { get { try { Ready(); var c = looks.GetColorValue(Windows.UI.ViewManagement.UIColorType.AccentLight2); int hi = Math.Max(c.R, Math.Max(c.G, c.B)), lo = Math.Min(c.R, Math.Min(c.G, c.B)); /* a grey or dark one would be lost on the glass */ if (hi < 150 || hi - lo < 24) return Ui.C("#c6b6ff"); return Color.FromRgb(c.R, c.G, c.B); } catch (Exception) { return Ui.C("#c6b6ff"); } } }

    /* ---------- one pane ---------- */
    sealed class Host : WF.NativeWindow { protected override void WndProc(ref WF.Message m) { if (m.Msg == 0x84) { m.Result = new IntPtr(-1); return; } base.WndProc(ref m); } }
    readonly Host host = new(); readonly Window over; readonly Windows.UI.Composition.Desktop.DesktopWindowTarget target; readonly SpriteVisual back; readonly CompositionRoundedRectangleGeometry shape; readonly ContainerVisual root; bool shown; int px, py, pw, ph; IntPtr top;
    readonly HwndSource above; readonly HwndSourceHook eye;
    Frost(Window w) {
        over = w; top = new WindowInteropHelper(w).Handle; host.CreateHandle(new WF.CreateParams { Caption = "Notch glass", Style = unchecked((int)0x80000000), ExStyle = 0x00200000 | 0x00080000 | 0x20 | 0x80 | 0x08000000 | 0x8, Width = 1, Height = 1 }); SetLayeredWindowAttributes(host.Handle, 0, 255, 2); int on = 1; DwmSetWindowAttribute(host.Handle, 17, ref on, 4);
        target = Aim(host.Handle);
        root = comp.CreateContainerVisual(); root.RelativeSizeAdjustment = Vector2.One; back = comp.CreateSpriteVisual(); back.RelativeSizeAdjustment = Vector2.One; back.Brush = comp.CreateHostBackdropBrush(); root.Children.InsertAtBottom(back); Lamps(); shape = comp.CreateRoundedRectangleGeometry(); root.Clip = comp.CreateGeometricClip(shape); target.Root = root; above = HwndSource.FromHwnd(top); eye = See; above?.AddHook(eye); all.Add(this); if (round == null) { round = new(System.Windows.Threading.DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(600) }; round.Tick += (_, _) => { foreach (var f in all.ToArray()) f.Glance(); }; } round.Start();
    }
    internal static Compositor Comp { get { Ready(); return comp; } }
    /// <summary>Lets the compositor draw into a window, with what lies behind it at hand.</summary>
    internal static Windows.UI.Composition.Desktop.DesktopWindowTarget Aim(IntPtr window) { int on = 1; DwmSetWindowAttribute(window, 17, ref on, 4); IntPtr self = IntPtr.Zero; try { var unk = ((WinRT.IWinRTObject)(object)comp).NativeObject.ThisPtr; var id = new Guid("29E691FA-4567-4DCA-B319-D0F207EB6807"); Marshal.ThrowExceptionForHR(Marshal.QueryInterface(unk, ref id, out self)); var make = Marshal.GetDelegateForFunctionPointer<Make>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(self), 3 * IntPtr.Size)); Marshal.ThrowExceptionForHR(make(self, window, 0, out var raw)); var t = Windows.UI.Composition.Desktop.DesktopWindowTarget.FromAbi(raw); Marshal.Release(raw); return t; } finally { if (self != IntPtr.Zero) Marshal.Release(self); } }

    /* ---------- light of its own: dark apps give glass nothing to show, so it brings a glow, a sheen and a bright inner edge ---------- */
    ContainerVisual light; readonly System.Collections.Generic.List<(SpriteVisual V, CompositionColorGradientStop[] S, double A, Vector3 At)> lamps = new(); bool flowing;
    void Lamps() {
        light = comp.CreateContainerVisual(); root.Children.InsertAtTop(light); foreach (var (x, y, w, h, a) in new[] { (.04f, -.05f, .9f, 1.1f, .42), (.98f, .9f, .8f, 1.2f, .34), (.62f, .1f, .55f, .8f, .16) }) { var v = comp.CreateSpriteVisual(); v.AnchorPoint = new(.5f, .5f); v.RelativeOffsetAdjustment = new(x, y, 0); v.RelativeSizeAdjustment = new(w, h); var b = comp.CreateRadialGradientBrush(); var s = new[] { comp.CreateColorGradientStop(0, default), comp.CreateColorGradientStop(.5f, default), comp.CreateColorGradientStop(1, default) }; foreach (var q in s) b.ColorStops.Add(q); v.Brush = b; light.Children.InsertAtTop(v); lamps.Add((v, s, a, Vector3.Zero)); }
        static Windows.UI.Color W(double a) => Windows.UI.Color.FromArgb((byte)(255 * a), 255, 255, 255); CompositionLinearGradientBrush G(params (float At, double A)[] q) { var g = comp.CreateLinearGradientBrush(); g.StartPoint = Vector2.Zero; g.EndPoint = Vector2.One; foreach (var (at, a) in q) g.ColorStops.Add(comp.CreateColorGradientStop(at, W(a))); return g; }
        var sheen = comp.CreateSpriteVisual(); sheen.RelativeSizeAdjustment = Vector2.One; sheen.Brush = G((0, .17), (.26f, .05), (.5f, .01), (.78f, .02), (1, .10)); light.Children.InsertAtTop(sheen); var rim = comp.CreateShapeVisual(); rim.RelativeSizeAdjustment = Vector2.One; foreach (var (wide, k) in new[] { (14f, .5), (6f, 1.0) }) { var s = comp.CreateSpriteShape(shape); s.StrokeThickness = wide; s.StrokeBrush = G((0, .26 * k), (.4f, .05 * k), (.65f, .03 * k), (1, .18 * k)); rim.Shapes.Add(s); } root.Children.InsertAtTop(rim); Shine(Ui.AC);
    }
    /// <summary>The colour of the glow: that of what stands out, and its neighbour on the colour wheel.</summary>
    public void Shine(Color a) { var b = Color.FromRgb((byte)(a.R * .55 + a.B * .45), (byte)(a.G * .72), (byte)Math.Min(255, a.B * .7 + a.R * .45)); for (int i = 0; i < lamps.Count; i++) { var c = i == 1 ? b : a; double k = lamps[i].A; var s = lamps[i].S; s[0].Color = Windows.UI.Color.FromArgb((byte)(255 * k), c.R, c.G, c.B); s[1].Color = Windows.UI.Color.FromArgb((byte)(95 * k), c.R, c.G, c.B); s[2].Color = Windows.UI.Color.FromArgb(0, c.R, c.G, c.B); } }
    /// <summary>Lets the glow wander slowly. Only while something is open: a screen that never stands still costs power.</summary>
    public void Flow(bool on) { on &= Pulse.Lively; if (on == flowing) return; flowing = on; for (int i = 0; i < lamps.Count; i++) { var v = lamps[i].V; if (!on) { v.StopAnimation("Offset"); v.Offset = Vector3.Zero; continue; } var k = comp.CreateVector3KeyFrameAnimation(); float w = (float)Math.Max(60, here.Width * .2), h = (float)Math.Max(30, here.Height * .2); k.InsertKeyFrame(.3f, new(i == 1 ? -w : w, h * (i - 1), 0)); k.InsertKeyFrame(.65f, new(i == 1 ? -w * .4f : w * .5f, i == 1 ? -h : h, 0)); k.InsertKeyFrame(1, Vector3.Zero); k.Duration = TimeSpan.FromSeconds(11 + 3 * i); k.IterationBehavior = AnimationIterationBehavior.Forever; v.StartAnimation("Offset", k); } }

    /* ---------- how bright it is behind: over a dark window the glass can be far clearer than over a white one ---------- */
    static readonly System.Collections.Generic.List<Frost> all = new(); static System.Windows.Threading.DispatcherTimer round; Rect here; double bright = 1, goal = 1, inside; bool looking, known; IntPtr front; long next;
    /// <summary>For checks: pretend that it is this bright behind.</summary>
    public static double? Pretend;
    /// <summary>How bright it is behind, from 0 to 1. It follows softly.</summary>
    public double Bright => Pretend ?? bright; public event Action Eased; /// <summary>It has become much brighter or darker behind: what is written on the glass should be written anew.</summary>
    public event Action Settled; double told = 1; public double Tint(double say, double most = 1) => Tint(say, most, Math.Min(1, Bright + .04));
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h); [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d); [DllImport("gdi32.dll")] static extern bool StretchBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int a, int b, int c, int e, int r); [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr d, int m);
    /// <summary>Looks at places on the screen and answers how bright their brighter parts are. The picture is a few dots large, and only that one number is kept.</summary>
    public static double Level(params Int32Rect[] places) {
        try { const int W = 24, H = 12; using var b = new System.Drawing.Bitmap(W, H * places.Length, System.Drawing.Imaging.PixelFormat.Format32bppRgb); using (var g = System.Drawing.Graphics.FromImage(b)) { var d = g.GetHdc(); var s = GetDC(IntPtr.Zero); SetStretchBltMode(d, 4); for (int i = 0; i < places.Length; i++) if (places[i].Width > 0 && places[i].Height > 0) StretchBlt(d, 0, i * H, W, H, s, places[i].X, places[i].Y, places[i].Width, places[i].Height, 0xCC0020); ReleaseDC(IntPtr.Zero, s); g.ReleaseHdc(d); }
            var l = new System.Collections.Generic.List<double>(); for (int i = 0; i < places.Length; i++) { if (places[i].Width <= 0 || places[i].Height <= 0) continue; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { var c = b.GetPixel(x, i * H + y); double v = .2126 * Math.Pow(c.R / 255.0, 2.2) + .7152 * Math.Pow(c.G / 255.0, 2.2) + .0722 * Math.Pow(c.B / 255.0, 2.2); l.Add(Math.Pow(v, 1 / 2.2)); } } if (l.Count == 0) return 1; l.Sort(); return l[(int)(l.Count * .88)]; } catch (Exception) { return 1; }
    }
    /// <summary>Looks at the place itself, before anything of ours is there.</summary>
    public void Before(Rect r, bool wait) { double d = PresentationSource.FromVisual(over)?.CompositionTarget?.TransformToDevice.M11 ?? 1; var q = new Int32Rect((int)((over.Left + r.X) * d), (int)((over.Top + r.Y) * d), (int)(r.Width * d), (int)(r.Height * d)); front = Native.GetForegroundWindow(); next = Environment.TickCount64 + 1500; if (wait) { inside = goal = bright = told = Level(q); known = true; return; } var ui = over.Dispatcher; System.Threading.Tasks.Task.Run(() => { double v = Level(q); ui.BeginInvoke(new Action(() => { inside = v; Turn(v); })); }); }
    void Glance() {
        if (!shown || looking || Pretend != null) return; var fg = Native.GetForegroundWindow(); long now = Environment.TickCount64; bool other = fg != front; if (other) { front = fg; inside = 0; next = Math.Min(next, now + 250); } if (known && now < next) return; next = now + (known ? 2600 : 900); looking = true; double k = PresentationSource.FromVisual(over)?.CompositionTarget?.TransformToDevice.M11 ?? 1; int a = (int)(26 * k), b = (int)(34 * k), x = (int)here.X, y = (int)here.Y, w = (int)here.Width, h = (int)here.Height, sw = (int)(SystemParameters.PrimaryScreenWidth * k), sh = (int)(SystemParameters.PrimaryScreenHeight * k);
        Int32Rect In(int l, int t, int r, int o) { l = Math.Max(0, l); t = Math.Max(0, t); r = Math.Min(sw, r); o = Math.Min(sh, o); return r - l < 4 || o - t < 4 ? default : new(l, t, r - l, o - t); } var ring = new[] { In(x, y - a - b, x + w, y - a), In(x, y + h + a, x + w, y + h + a + b), In(x - a - b, y, x - a, y + h), In(x + w + a, y, x + w + a + b, y + h) }; var ui = over.Dispatcher; System.Threading.Tasks.Task.Run(() => { double v = Level(ring); ui.BeginInvoke(new Action(() => { looking = false; Turn(Math.Max(v, inside)); })); });
    }
    void Turn(double v) { v = Math.Clamp(v, 0, 1); if (!known) { known = true; } if (Math.Abs(v - goal) < .025) return; goal = v; if (!Pulse.Lively) { bright = goal; Eased?.Invoke(); return; } Pulse.Go(ease ??= Ease); }
    Func<double, bool> ease; bool Ease(double dt) { if (!all.Contains(this)) return false; bright += (goal - bright) * Math.Min(1, dt * (goal > bright ? 9 : 4)); bool more = Math.Abs(goal - bright) > .006; if (!more) { bright = goal; if (Math.Abs(bright - told) > .12) { told = bright; Settled?.Invoke(); } } light.Opacity = (float)Ui.L(1, .4, Bright); Eased?.Invoke(); return more; }

    /// <summary>A pane for a window that is already on the screen, or null when there can be no glass.</summary>
    public static Frost Under(Window w) { if (!Can) return null; try { return new Frost(w); } catch (Exception e) { Log.Write("glass", e); return null; } }
    /// <summary>Puts the glass where the shape is now. Places are in units of the window above.</summary>
    public void Set(Rect r, double radius) {
        if (!shown || Lag == 0) { late.Clear(); Put(r, radius); return; } late.Add((r, radius, 0)); if (!waiting) { waiting = true; CompositionTarget.Rendering += Later; }
    }
    /// <summary>What the window above draws reaches the screen about a frame after it was drawn, the glass at once. So the glass waits that long, and both move as one.</summary>
    public static int Lag = 1; readonly System.Collections.Generic.List<(Rect R, double Q, int Age)> late = new(); bool waiting; TimeSpan tick;
    void Later(object s, EventArgs e) {
        var t = ((RenderingEventArgs)e).RenderingTime; if (t == tick) return; tick = t; int due = -1; for (int i = 0; i < late.Count; i++) { late[i] = (late[i].R, late[i].Q, late[i].Age + 1); if (late[i].Age > Lag) due = i; }
        if (due >= 0) { var (r, q, _) = late[due]; late.RemoveRange(0, due + 1); if (shown) Put(r, q); } if (late.Count == 0) Rest0();
    }
    void Rest0() { if (waiting) CompositionTarget.Rendering -= Later; waiting = false; }
    void Put(Rect r, double radius) {
        var m = PresentationSource.FromVisual(over)?.CompositionTarget?.TransformToDevice; if (m == null || r.Width < 2 || r.Height < 2) { Hide(); return; } double d = m.Value.M11, k = d; int x = (int)Math.Round(over.Left * d), y = (int)Math.Round(over.Top * d), w = (int)Math.Ceiling(over.ActualWidth * d), h = (int)Math.Ceiling(over.ActualHeight * d); bool moved = x != px || y != py || w != pw || h != ph; if (moved) { px = x; py = y; pw = w; ph = h; }
        root.Opacity = Mist; here = new Rect(px + r.X * k, py + r.Y * k, r.Width * k, r.Height * k); light.Offset = new((float)(r.X * k), (float)(r.Y * k), 0); light.Size = new((float)(r.Width * k), (float)(r.Height * k)); shape.Offset = new((float)(r.X * k), (float)(r.Y * k)); shape.Size = new((float)(r.Width * k), (float)(r.Height * k)); var q = (float)(Math.Min(radius, Math.Min(r.Width, r.Height) / 2) * k); shape.CornerRadius = new(q); if (moved || !shown) { Native.SetWindowPos(host.Handle, top, x, y, w, h, 0x10 | (shown ? 0u : 0x40u)); shown = true; }
    }
    /// <summary>The window above was moved, raised or put away: the glass goes with it.</summary>
    IntPtr See(IntPtr h, int m, IntPtr w, IntPtr l, ref bool done) { if (m == 0x47 && shown) { if (Wins.IsIconic(top)) Hide(); else { if (Wins.GetWindowRect(top, out var r) && (r.L != px || r.T != py)) { px = r.L; py = r.T; Native.SetWindowPos(host.Handle, top, px, py, 0, 0, 0x11); } Stay(); } } return IntPtr.Zero; }
    /// <summary>Back to right beneath its window, after that one was raised.</summary>
    public void Stay() { if (shown && GetWindow(top, 2) != host.Handle) Native.SetWindowPos(host.Handle, top, 0, 0, 0, 0, 0x13); }
    public void Hide() { late.Clear(); Rest0(); if (!shown) return; shown = false; ShowWindow(host.Handle, 0); }
    public bool Shown => shown; public bool Beneath => GetWindow(top, 2) == host.Handle; public IntPtr Handle => host.Handle;
    public void Dispose() { all.Remove(this); if (all.Count == 0) round?.Stop(); Hide(); above?.RemoveHook(eye); try { target?.Dispose(); } catch (Exception) { } if (host.Handle != IntPtr.Zero) host.DestroyHandle(); }
}

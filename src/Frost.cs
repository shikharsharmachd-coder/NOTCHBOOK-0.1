using System; using System.Numerics; using System.Runtime.InteropServices; using System.Windows; using System.Windows.Interop; using System.Windows.Media; using Windows.UI.Composition; using WF = System.Windows.Forms; using ContainerVisual = Windows.UI.Composition.ContainerVisual; using CompositionTarget = System.Windows.Media.CompositionTarget;
namespace NOTCHBOOK;
/// <summary>A pane of real glass under one of the app's windows: what lies behind is blurred live by Windows itself. The window above draws the dark tint: the two are never shown at quite the same instant while something moves, and a blur that is a frame early or late cannot be seen, a tint can. WPF cannot blur what is behind a see-through window, so the pane is a small window of its own that always stays right beneath. It is never drawn by the app: once it stands still it costs nothing.</summary>
public sealed class Frost : IDisposable {
    /* ---------- once for the whole app ---------- */
    /// <summary>Whether the glass look is chosen and can be shown.</summary>
    public static bool On => Cfg.I.Surface == Notch.GlassAt && Can;
    /// <summary>How dark the glass is at rest, along the taskbar, and behind a full page. Dark enough that words keep a contrast of 4.5 to 1 even over a white window; checked in Live.</summary>
    public const double Rest = .70, Bar = .78, Page = .84;
    public static Color Dark(double a) => Ui.A(Ui.C("#10131a"), Math.Clamp(a + Cfg.I.Glass switch { 0 => -.16, 2 => .08, _ => 0 }, .3, .95));
    /// <summary>Everything but the shape, so that a shadow falls around the glass and not into it.</summary>
    public static Geometry Around(double w, double h, Geometry shape) { var g = new GeometryGroup { FillRule = FillRule.EvenOdd }; g.Children.Add(new RectangleGeometry(new Rect(-200, -200, w + 400, h + 400))); g.Children.Add(shape); g.Freeze(); return g; }
    /// <summary>The fine bright rim, as if light came from above.</summary>
    public static Brush Rim(double k = 1) { var b = new LinearGradientBrush(new GradientStopCollection { new(Ui.A(Colors.White, .40 * k), 0), new(Ui.A(Colors.White, .13 * k), .5), new(Ui.A(Colors.White, .24 * k), 1) }, 90); b.Freeze(); return b; }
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
    Frost(Window w) {
        over = w; top = new WindowInteropHelper(w).Handle; host.CreateHandle(new WF.CreateParams { Caption = "Notch glass", Style = unchecked((int)0x80000000), ExStyle = 0x00200000 | 0x00080000 | 0x20 | 0x80 | 0x08000000 | 0x8, Width = 1, Height = 1 }); SetLayeredWindowAttributes(host.Handle, 0, 255, 2); int on = 1; DwmSetWindowAttribute(host.Handle, 17, ref on, 4);
        IntPtr self = IntPtr.Zero; try { var unk = ((WinRT.IWinRTObject)(object)comp).NativeObject.ThisPtr; var id = new Guid("29E691FA-4567-4DCA-B319-D0F207EB6807"); Marshal.ThrowExceptionForHR(Marshal.QueryInterface(unk, ref id, out self)); var make = Marshal.GetDelegateForFunctionPointer<Make>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(self), 3 * IntPtr.Size)); Marshal.ThrowExceptionForHR(make(self, host.Handle, 0, out var raw)); target = Windows.UI.Composition.Desktop.DesktopWindowTarget.FromAbi(raw); Marshal.Release(raw); } finally { if (self != IntPtr.Zero) Marshal.Release(self); }
        root = comp.CreateContainerVisual(); root.RelativeSizeAdjustment = Vector2.One; back = comp.CreateSpriteVisual(); back.RelativeSizeAdjustment = Vector2.One; back.Brush = comp.CreateHostBackdropBrush(); root.Children.InsertAtBottom(back); shape = comp.CreateRoundedRectangleGeometry(); root.Clip = comp.CreateGeometricClip(shape); target.Root = root;
    }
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
        shape.Offset = new((float)(r.X * k), (float)(r.Y * k)); shape.Size = new((float)(r.Width * k), (float)(r.Height * k)); var q = (float)(Math.Min(radius, Math.Min(r.Width, r.Height) / 2) * k); shape.CornerRadius = new(q); if (moved || !shown) { Native.SetWindowPos(host.Handle, top, x, y, w, h, 0x10 | (shown ? 0u : 0x40u)); shown = true; }
    }
    /// <summary>Back to right beneath its window, after that one was raised.</summary>
    public void Stay() { if (shown && GetWindow(top, 2) != host.Handle) Native.SetWindowPos(host.Handle, top, 0, 0, 0, 0, 0x13); }
    public void Hide() { late.Clear(); Rest0(); if (!shown) return; shown = false; ShowWindow(host.Handle, 0); }
    public bool Shown => shown; public bool Beneath => GetWindow(top, 2) == host.Handle; public IntPtr Handle => host.Handle;
    public void Dispose() { Hide(); try { target?.Dispose(); } catch (Exception) { } if (host.Handle != IntPtr.Zero) host.DestroyHandle(); }
}

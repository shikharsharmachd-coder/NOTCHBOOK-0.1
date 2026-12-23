using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
using Color = System.Windows.Media.Color; using Brush = System.Windows.Media.Brush; using Pen = System.Windows.Media.Pen; using Point = System.Windows.Point; using Brushes = System.Windows.Media.Brushes; using Application = System.Windows.Application;
namespace NOTCHBOOK;
/// <summary>The character and colour someone picked for an agent. No colour means the character's own.</summary>
public class LookPick { public string Look { get; set; } public string Color { get; set; } }
/// <summary>The 40 jelly characters. Each is a strip of pictures from left to right, with the places of its eyes.</summary>
public static class Looks {
    public class One { public string n { get; set; } public string g { get; set; } public string about { get; set; } public string c { get; set; } public double s { get; set; } public double[][][] eyes { get; set; } public int I; }
    static One[] all; public static One[] All { get { if (all == null) { using var s = Open("looks.json"); all = JsonSerializer.Deserialize<One[]>(s); for (int i = 0; i < all.Length; i++) all[i].I = i; } return all; } }
    public static readonly string[] Colors = { "#ef6a3a", "#f2b51a", "#6cc417", "#12b5a6", "#1f7fe0", "#7c4dff", "#ef4fa6", "#e33d3d", "#c9d3dc" };
    static Stream Open(string f) => Application.GetResourceStream(new Uri("/NOTCHBOOK;component/looks/" + f, UriKind.Relative)).Stream;
    public static One Get(string n) => All.FirstOrDefault(a => a.n == n) ?? All.First(a => a.n == "Robot");
    public static (One L, string C) For(Agent a) { if (a.Own != null) return (Get(a.Own.Look), a.Own.Color); return Cfg.I.Looks.TryGetValue(a.Kind, out var p) ? (Get(p.Look), p.Color) : (Get(a.Kind), null); }
    static BitmapSource Load(string f) { using var s = Open(f); var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = s; b.EndInit(); b.Freeze(); return b; }
    static WeakReference<ImageSource[]> thumbs; public static ImageSource Thumb(int i) { if (thumbs == null || !thumbs.TryGetTarget(out var t)) { var b = Load("all.png"); t = All.Select(o => (ImageSource)Cut(b, o.I % 8 * 96, o.I / 8 * 96, 96)).ToArray(); thumbs = new(t); } return t[i]; }
    static BitmapSource Cut(BitmapSource b, int x, int y, int w) { var c = new CroppedBitmap(b, new Int32Rect(x, y, w, w)); c.Freeze(); return c; }
    static readonly Dictionary<string, WeakReference<ImageSource[]>> strips = new();
    /// <summary>All angles of a character in a colour. Kept only while something shows it.</summary>
    public static ImageSource[] Strip(One o, string color) {
        var k = o.n + color; if (strips.TryGetValue(k, out var w) && w.TryGetTarget(out var t)) return t; var b = Load(o.I.ToString("00") + ".png"); if (color != null && color != o.c) b = Paint(b, Ui.C(o.c), Ui.C(color)); int h = b.PixelHeight; t = Enumerable.Range(0, b.PixelWidth / h).Select(i => (ImageSource)Cut(b, i * h, 0, h)).ToArray(); strips[k] = new(t); return t;
    }
    static (double H, double S, double L) Hsl(double r, double g, double b) { double x = Math.Max(r, Math.Max(g, b)), n = Math.Min(r, Math.Min(g, b)), d = x - n, l = (x + n) / 2; if (d < 1e-6) return (0, 0, l); double h = x == r ? (g - b) / d % 6 : x == g ? (b - r) / d + 2 : (r - g) / d + 4; return (h / 6, d / (1 - Math.Abs(2 * l - 1)), l); }
    /// <summary>Turns one colour into another and leaves the white shine white.</summary>
    static BitmapSource Paint(BitmapSource src, Color from, Color to) {
        var c = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0); int w = c.PixelWidth, h = c.PixelHeight; var p = new byte[w * h * 4]; c.CopyPixels(p, w * 4, 0); var A = Hsl(from.R / 255.0, from.G / 255.0, from.B / 255.0); var B = Hsl(to.R / 255.0, to.G / 255.0, to.B / 255.0); double pw = Math.Log(Math.Clamp(B.L, .05, .95)) / Math.Log(Math.Clamp(A.L, .05, .95)), sk = B.S / Math.Max(.05, A.S), grey = A.S < .35 ? 1 : 0;
        System.Threading.Tasks.Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { int i = (y * w + x) * 4; if (p[i + 3] == 0) continue; var (H, S, L) = Hsl(p[i + 2] / 255.0, p[i + 1] / 255.0, p[i] / 255.0); double hh = (grey > 0 ? B.H : H + B.H - A.H) + 2, s = Math.Min(1, S * sk), l = Math.Pow(Math.Max(L, 1e-4), pw); if (grey > 0) s = B.S * (1 - Math.Pow(L, 6)); hh -= Math.Floor(hh); double q = s * (1 - Math.Abs(2 * l - 1)), m = l - q / 2; byte F(double k) { double z = (k + hh * 6) % 6; return (byte)Math.Clamp(255 * (l + q * (Math.Clamp(Math.Abs(z - 3) - 1, 0, 1) - .5)), 0, 255); } p[i + 2] = F(0); p[i + 1] = F(4); p[i] = F(2); } });
        var o = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, p, w * 4); var f = new FormatConvertedBitmap(o, PixelFormats.Pbgra32, null, 0); var done = BitmapFrame.Create(f); done.Freeze(); return done;
    }
}
/// <summary>A living character: springs make it wobble, and its eyes and body show the mood. It only runs while it can be seen.</summary>
public class Jelly : FrameworkElement {
    readonly Looks.One o; readonly ImageSource[] im; readonly double z; Doing mood; readonly bool calm; double x, vx, s = 1, vs, h, vh, t, blink = 2, next; int hops; bool run; TimeSpan last; DispatcherTimer nap; static readonly Random R = new(); static readonly Brush Ink = Ui.B(Ui.C("#130d0e")), Glint = Ui.B(Colors.White), Low = Ui.B(Colors.White, .7), Shade = Ui.B(Colors.Black, .3); readonly Pen line;
    /// <param name="resting">Moves for a few seconds, then only now and then. For the ball, which can stay for hours.</param>
    public Jelly(Looks.One look, string color, double size, Doing m, bool resting = false) { o = look; im = Looks.Strip(look, color); z = Width = Height = size; calm = resting; t = R.NextDouble() * 9; line = new Pen(Ink, Math.Max(1.1, o.s * size / 2.56 * .42)) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; line.Freeze(); IsHitTestVisible = false; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality); mood = m; if (m == Doing.Stopped) s = .6; hops = m == Doing.Done && resting ? 3 : 0; Loaded += (_, _) => Go(); Unloaded += (_, _) => { Halt(); nap?.Stop(); }; IsVisibleChanged += (_, _) => { if (IsVisible) Go(); else Halt(); }; }
    public Doing Mood { get => mood; set { if (mood == value) return; mood = value; vs -= 1.5; hops = value == Doing.Done ? 3 : 0; Go(); } }
    public bool Moving => run; public void Poke(double side = .5) { vx += side * 5; vs -= 2.2; Go(); }
    double awake; void Go() { awake = calm ? t + 6 : double.MaxValue; nap?.Stop(); if (run || !IsLoaded || !IsVisible) return; run = true; last = TimeSpan.Zero; CompositionTarget.Rendering += Step; }
    void Halt() { if (!run) return; run = false; CompositionTarget.Rendering -= Step; }
    void Step(object q, EventArgs e) {
        var now = ((RenderingEventArgs)e).RenderingTime; if (now == last) return; if (last == TimeSpan.Zero) last = now; double dt = (now - last).TotalSeconds; if (mood is Doing.Idle or Doing.Stopped && dt < .045 && Math.Abs(vs) < .3 && Math.Abs(vx) < .3) return; last = now; dt = Math.Min(.05, dt); t += dt;
        double g = mood switch { Doing.Idle => .95 + .03 * Math.Sin(t * 1.6), Doing.Working => 1 + .035 * Math.Sin(t * 5), Doing.Waiting => 1.04 + .015 * Math.Sin(t * 3), Doing.Stopped => .6, _ => 1 + .015 * Math.Sin(t * 2) }, lean = mood == Doing.Working ? .07 * Math.Sin(t * 2.5) : mood == Doing.Waiting ? .13 * Math.Sin(t * 4) : 0;
        if (hops > 0 && h <= 0 && t > next) { hops--; vh = calm ? 1.1 : 2.5; vs = calm ? 2 : 3.2; next = t + 1.1; } for (int n = Math.Max(1, (int)Math.Ceiling(dt / .005)), i = 0; i < n; i++) { double k = dt / n; vs += ((g - s) * 160 - vs * 7.5) * k; s = Math.Clamp(s + vs * k, .4, 1.4); vx += ((lean - x) * 120 - vx * 5) * k; x += vx * k; if (h > 0 || vh > 0) { vh -= 9 * k; h += vh * k; if (h <= 0) { h = 0; vs += vh * 1.3; vh = 0; } } }
        if (t > blink + .14) blink = t + 2 + R.NextDouble() * 3; InvalidateVisual(); if (t > awake && h <= 0) { Halt(); nap ??= Nap(); nap.Start(); }
    }
    DispatcherTimer Nap() { var d = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) }; d.Tick += (_, _) => { d.Stop(); if (!IsVisible) { d.Start(); return; } hops = 1; next = 0; Go(); awake = t + 2; }; return d; }
    protected override void OnRender(DrawingContext d) {
        double u = z / 2.56, sway = Math.Sin(t * .7), at = (Math.Clamp(sway * .75 - x * 1.2, -1, 1) + 1) / 2 * (im.Length - 1); int f = (int)Math.Round(at); double w = Math.Min(1 / Math.Sqrt(s), 1.14), by = z * .87;
        d.DrawEllipse(Shade, null, new(z / 2, z * .9), z * .25 * w / (1 + h), z * .026);
        var m = new Matrix(1, 0, 0, 1, -z / 2, -by); m.Scale(w, s); m.Append(new Matrix(1, 0, -x * .8, 1, 0, 0)); m.Translate(z / 2, by - h * .5 * u); d.PushTransform(new MatrixTransform(m)); d.DrawImage(im[f], new Rect(0, 0, z, z)); double e = o.s * u * 1.06 * (mood == Doing.Waiting ? 1.18 : 1), look = mood == Doing.Working ? Math.Sin(t * 2.1) * .03 * u : 0; bool shut = t > blink && t < blink + .14; foreach (var p in o.eyes[f]) Eye(d, p[0] * z + look, p[1] * z, e, shut); d.Pop();
    }
    void Eye(DrawingContext d, double X, double Y, double e, bool shut) {
        void Curve(double up) { var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new(X - e * .8, Y - up * e * .3), false, false); c.QuadraticBezierTo(new(X, Y + up * e * .75), new(X + e * .8, Y - up * e * .3), true, false); } d.DrawGeometry(null, line, g); }
        if (mood == Doing.Stopped) { double k = e * .62; d.DrawLine(line, new(X - k, Y - k), new(X + k, Y + k)); d.DrawLine(line, new(X + k, Y - k), new(X - k, Y + k)); return; } if (mood == Doing.Done) { Curve(-1); return; } if (mood == Doing.Idle || shut) { Curve(1); return; }
        d.DrawEllipse(Ink, null, new(X, Y), e * .72, e); d.DrawEllipse(Glint, null, new(X - e * .18, Y - e * .42), e * .25, e * .3); if (e > 4) d.DrawEllipse(Low, null, new(X + e * .2, Y + e * .5), e * .12, e * .12);
    }
}

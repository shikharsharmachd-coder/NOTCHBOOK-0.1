using System; using System.Collections.Generic; using System.Windows; using System.Windows.Controls; using System.Windows.Input; using System.Windows.Media; using System.Windows.Shapes;
using Brushes = System.Windows.Media.Brushes; using Rectangle = System.Windows.Shapes.Rectangle; using Color = System.Windows.Media.Color;
namespace NOTCHBOOK;
/// <summary>A list that glides. The wheel or touchpad moves a target, and the content follows it smoothly. Rows are only made once they come into view.
/// Whatever is put in Inner uses the same coordinates as the page around it. The position lives in the spring, so it survives a redraw.</summary>
public class Flow : Canvas {
    public readonly Canvas Inner = new(); public readonly bool Side; readonly Spring s; readonly double item, max, len; readonly int n; readonly Action<int> make; readonly HashSet<int> made = new(); readonly TranslateTransform tr; readonly double x0, y0; readonly Rectangle bar; readonly GradientStop a = new(Colors.Black, 0), b = new(Colors.Black, 1); bool run; TimeSpan last;
    public static Spring New() => new(0, 11, 1); public double Max => max; public double Pos => s.V;
    public Flow(Spring spring, bool side, double x, double y, double w, double h, double itemSize, double gap, int count, Action<int> build) {
        s = spring; Side = side; Width = w; Height = h; item = itemSize; n = count; make = build; x0 = x; y0 = y; len = side ? w : h; max = Math.Max(0, count * itemSize - gap - len); s.Target = Math.Clamp(s.Target, 0, max); s.V = Math.Clamp(s.V, 0, max); ClipToBounds = true; Background = Brushes.Transparent; Children.Add(Inner); Inner.RenderTransform = tr = new TranslateTransform();
        if (max > 0) { double t = Math.Max(28, len * len / (max + len)); bar = new Rectangle { Width = side ? t : 3, Height = side ? 3 : t, RadiusX = 1.5, RadiusY = 1.5, Fill = Ui.B(Ui.FG, .35), IsHitTestVisible = false }; double e = Math.Min(.2, 22 / len); OpacityMask = new LinearGradientBrush(new GradientStopCollection { a, new(Colors.Black, e), new(Colors.Black, 1 - e), b }, side ? 0 : 90); }
        Loaded += (_, _) => { if (!s.Rest) Go(); }; Unloaded += (_, _) => Halt();
    }
    /// <summary>Call once the list is on the page. The bar sits beside the list, outside the part that fades.</summary>
    public void Ready(Canvas page) { if (bar != null) { SetLeft(bar, Side ? x0 : x0 + Width + 4); SetTop(bar, Side ? y0 + Height + 6 : y0); page.Children.Add(bar); } Put(); }
    void Put() {
        tr.X = -x0 - (Side ? s.V : 0); tr.Y = -y0 - (Side ? 0 : s.V); int f = Math.Max(0, (int)Math.Floor(s.V / item) - 1), t = Math.Min(n - 1, (int)Math.Ceiling((s.V + len) / item)); for (int i = f; i <= t; i++) if (made.Add(i)) make(i);
        if (bar == null) return; double k = s.V / max * (len - (Side ? bar.Width : bar.Height)); bar.RenderTransform = new TranslateTransform(Side ? k : 0, Side ? 0 : k); a.Color = Color.FromArgb((byte)(255 * (1 - Math.Clamp(s.V / 24, 0, 1))), 0, 0, 0); b.Color = Color.FromArgb((byte)(255 * (1 - Math.Clamp((max - s.V) / 24, 0, 1))), 0, 0, 0);
    }
    /// <summary>One mouse wheel step is 120. Touchpads send many small amounts, and each moves the list by its own share.</summary>
    public bool Wheel(double delta) { if (max <= 0) return false; s.Target = Math.Clamp(s.Target - delta / 120 * (Side ? 95 : 62), 0, max); Go(); return true; }
    protected override void OnMouseWheel(MouseWheelEventArgs e) { if (Wheel(e.Delta)) e.Handled = true; }
    /// <summary>Scrolls just far enough for a row to be seen whole, with a little of the next one.</summary>
    public void Show(FrameworkElement e) { if (max <= 0) return; var r = e.TransformToAncestor(Inner).TransformBounds(new Rect(0, 0, e.ActualWidth, e.ActualHeight)); double p = Side ? r.X - x0 : r.Y - y0, q = p + (Side ? r.Width : r.Height), pad = Math.Min(24, Math.Max(0, (len - (q - p)) / 2)); double t = s.Target; if (p - pad < t) t = p - pad; else if (q + pad > t + len) t = q + pad - len; s.Target = Math.Clamp(t, 0, max); for (int i = Math.Max(0, (int)(s.Target / item) - 1); i <= Math.Min(n - 1, (int)Math.Ceiling((s.Target + len) / item)); i++) if (made.Add(i)) make(i); Go(); }
    void Go() { if (run) return; run = true; last = TimeSpan.Zero; CompositionTarget.Rendering += Step; } void Halt() { if (!run) return; run = false; CompositionTarget.Rendering -= Step; }
    void Step(object o, EventArgs e) { var t = ((RenderingEventArgs)e).RenderingTime; if (t == last) return; double dt = last == TimeSpan.Zero ? .016 : Math.Min(.05, (t - last).TotalSeconds); last = t; s.Step(dt); if (Math.Abs(s.V - s.Target) < .15 && Math.Abs(s.Vel) < 2) { s.V = s.Target; s.Vel = 0; Put(); Halt(); return; } Put(); }
}

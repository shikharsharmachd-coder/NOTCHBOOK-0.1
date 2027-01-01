using System; using System.Collections.Generic; using System.Windows; using System.Windows.Media; using Brushes = System.Windows.Media.Brushes; using Color = System.Windows.Media.Color; using Pen = System.Windows.Media.Pen; using Point = System.Windows.Point;
namespace NOTCHBOOK;
/// <summary>Steps everything that is moving, once per frame, and sleeps while nothing is.</summary>
public static class Pulse {
    static readonly List<Func<double, bool>> on = new(); static bool run; static TimeSpan last; /// <summary>How many things are moving now.</summary>
    public static int Count => on.Count;
    /// <summary>False when Windows, or the person, asked for no animations. Things then go straight to where they belong.</summary>
    public static bool Lively => SystemParameters.ClientAreaAnimation;
    /// <summary>Calls back every frame until it answers false.</summary>
    public static void Go(Func<double, bool> f) { if (on.Contains(f)) return; on.Add(f); if (run) return; run = true; last = TimeSpan.Zero; CompositionTarget.Rendering += Step; }
    static void Step(object s, EventArgs e) { var t = ((RenderingEventArgs)e).RenderingTime; if (t == last) return; double dt = last == TimeSpan.Zero ? .012 : Math.Min(.04, (t - last).TotalSeconds); last = t; for (int i = on.Count - 1; i >= 0; i--) { bool more; try { more = on[i](dt); } catch (Exception x) { Log.Write("motion", x); more = false; } if (!more) on.RemoveAt(i); } if (on.Count == 0) { run = false; CompositionTarget.Rendering -= Step; } }
}
/// <summary>The light patch that marks what is chosen. It flows from one place to the next like a drop: the front edge hurries ahead, the rest is pulled after it.</summary>
public sealed class Bead : FrameworkElement {
    readonly Spring l = new(0, 20, .8), t = new(0, 20, .8), r = new(0, 20, .8), b = new(0, 20, .8); readonly double round; readonly bool pearl; double w0 = 1, h0 = 1; bool placed; readonly Func<double, bool> step;
    /// <param name="solid">White as a pearl for small choices, otherwise a patch of brighter glass.</param>
    public Bead(double radius, bool solid) { round = radius; pearl = solid; IsHitTestVisible = false; step = Step; }
    public Rect Goal => new(l.Target, t.Target, Math.Max(0, r.Target - l.Target), Math.Max(0, b.Target - t.Target)); public bool Moving => !(l.Rest && t.Rest && r.Rest && b.Rest); public Rect Now => new(Math.Min(l.V, r.V), Math.Min(t.V, b.V), Math.Abs(r.V - l.V), Math.Abs(b.V - t.V));
    public void To(Rect q) {
        if (placed && q == Goal) { InvalidateVisual(); return; } w0 = Math.Max(1, q.Width); h0 = Math.Max(1, q.Height); bool right = q.X + q.Width / 2 > (l.Target + r.Target) / 2, down = q.Y + q.Height / 2 > (t.Target + b.Target) / 2; (l.W, r.W) = right ? (13.5, 24.0) : (24.0, 13.5); (t.W, b.W) = down ? (13.5, 24.0) : (24.0, 13.5); foreach (var s in new[] { l, t, r, b }) s.Z = s.W > 20 ? .78 : .66;
        l.Target = q.X; t.Target = q.Y; r.Target = q.Right; b.Target = q.Bottom; if (!placed || !Pulse.Lively) { placed = true; foreach (var s in new[] { l, t, r, b }) { s.V = s.Target; s.Vel = 0; } InvalidateVisual(); return; } Pulse.Go(step);
    }
    bool Step(double dt) { l.Step(dt); t.Step(dt); r.Step(dt); b.Step(dt); InvalidateVisual(); return Moving; }
    protected override void OnRender(DrawingContext d) {
        if (!placed) return; var q = Now; /* the longer it is drawn out, the thinner it gets */ double sx = Math.Clamp((q.Width / w0 - 1) * .1, 0, .2), sy = Math.Clamp((q.Height / h0 - 1) * .1, 0, .2); q.Inflate(-q.Width * sy / 2, -q.Height * sx / 2); if (q.Width < 1 || q.Height < 1) return; double k = Math.Min(round, Math.Min(q.Width, q.Height) / 2);
        if (pearl) { d.DrawRoundedRectangle(Ui.B(Colors.Black, .14), null, new Rect(q.X, q.Y + 1.2, q.Width, q.Height), k, k); d.DrawRoundedRectangle(Ui.Grad(Colors.White, Ui.C("#dedbd3")), null, q, k, k); return; }
        d.DrawRoundedRectangle(Ui.Grad(Ui.A(Colors.White, .25), Ui.A(Colors.White, .1)), null, q, k, k); var i = new Rect(q.X + .5, q.Y + .5, Math.Max(0, q.Width - 1), Math.Max(0, q.Height - 1)); d.DrawRoundedRectangle(null, new Pen(Shine, 1), i, k, k);
    }
    /// <summary>Light along the rim of a piece of glass: bright where it comes in, a little where it leaves.</summary>
    public static readonly Brush Shine = Make(); static Brush Make() { var g = new LinearGradientBrush(new GradientStopCollection { new(Ui.A(Colors.White, .55), 0), new(Ui.A(Colors.White, .1), .42), new(Ui.A(Colors.White, .06), .65), new(Ui.A(Colors.White, .3), 1) }, new Point(0, 0), new Point(1, 1)); g.Freeze(); return g; }
}

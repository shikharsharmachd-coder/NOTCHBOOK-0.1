using System; using System.Collections.Generic; using System.Linq; using System.Windows; using System.Windows.Controls; using System.Windows.Controls.Primitives; using System.Windows.Input; using System.Windows.Media; using System.Windows.Shapes; using System.Windows.Threading;
using Control = System.Windows.Controls.Control; using Point = System.Windows.Point; using Rectangle = System.Windows.Shapes.Rectangle; using Cursors = System.Windows.Input.Cursors;
namespace NOTCHBOOK;
/// <summary>Moves a ring over everything that can be clicked on a page, so the arrow keys and Enter do what the mouse does.</summary>
public class Nav {
    /// <summary>What Enter does where a plain click does nothing.</summary>
    public static readonly DependencyProperty GoProperty = DependencyProperty.RegisterAttached("Go", typeof(Action), typeof(Nav));
    /// <summary>What the arrow keys do on a slider: +1 or -1.</summary>
    public static readonly DependencyProperty StepProperty = DependencyProperty.RegisterAttached("Step", typeof(Action<int>), typeof(Nav)); public static readonly DependencyProperty TallProperty = DependencyProperty.RegisterAttached("Tall", typeof(bool), typeof(Nav));
    public static T Step<T>(T e, Action<int> a, bool tall = false) where T : DependencyObject { e.SetValue(StepProperty, a); e.SetValue(TallProperty, tall); return e; }
    readonly Func<Canvas> page; readonly Action<bool> typing; readonly Rectangle ring = new() { IsHitTestVisible = false, StrokeThickness = 2 }; FrameworkElement cur; Point at; string tip; public bool On { get; private set; } public FrameworkElement Cur => cur;
    public Nav(Func<Canvas> p, Action<bool> t) { page = p; typing = t; }
    static bool Text(object o) => o is TextBoxBase or PasswordBox; public static bool Writing => Text(Keyboard.FocusedElement);
    List<FrameworkElement> All() {
        var l = new List<FrameworkElement>(); void Walk(DependencyObject o) { for (int i = 0, n = VisualTreeHelper.GetChildrenCount(o); i < n; i++) { if (VisualTreeHelper.GetChild(o, i) is not UIElement u || u.Visibility != Visibility.Visible || !u.IsHitTestVisible) continue; bool go = false; if (u is FrameworkElement e && e != ring) { go = e.GetValue(GoProperty) != null; if ((go || e.Cursor == Cursors.Hand || Text(e)) && e.ActualWidth > 1) l.Add(e); } if (!go && !Text(u)) Walk(u); } } var c = page(); if (c != null) { c.UpdateLayout(); Walk(c); } return l;
    }
    Rect Box(FrameworkElement e) => e.TransformToAncestor(page()).TransformBounds(new Rect(0, 0, e.ActualWidth, e.ActualHeight)); static Point Mid(Rect r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);
    static T Up<T>(DependencyObject o) where T : class { while (o != null && o is not T) o = VisualTreeHelper.GetParent(o); return o as T; }
    void Off() { (ring.Parent as Canvas)?.Children.Remove(ring); cur = null; } public void Stop() { On = false; Off(); }
    void Pick(FrameworkElement e, bool scroll) {
        Off(); if (e == null) return; cur = e; var r = Box(e); at = Mid(r); tip = e.ToolTip as string; var f = Up<Flow>(VisualTreeHelper.GetParent(e)); if (VisualTreeHelper.GetParent(e) is not Canvas p) p = page(); double g = f != null || e is Card { Width: > 500 } ? 0 : 3, x = p == page() ? r.X : Canvas.GetLeft(e), y = p == page() ? r.Y : Canvas.GetTop(e); if (double.IsNaN(x)) x = 0; if (double.IsNaN(y)) y = 0;
        double q = e is Border b ? Math.Min(b.CornerRadius.TopLeft, Math.Min(e.ActualWidth, e.ActualHeight) / 2) : Math.Min(e.ActualHeight / 2, 18); ring.Width = e.ActualWidth + 2 * g; ring.Height = e.ActualHeight + 2 * g; ring.RadiusX = ring.RadiusY = q + g; ring.Stroke = Ui.B(Ui.Mix(Ui.AC, Colors.White, .35)); Ui.At(p, ring, x - g, y - g); System.Windows.Controls.Panel.SetZIndex(ring, 99); if (scroll && f != null) f.Show(e);
    }
    /// <summary>Starts on the page's main button, or the first thing on it.</summary>
    public void Begin() { On = true; Off(); var l = All(); if (l.Count == 0) return; Pick(l.FirstOrDefault(e => (e.ToolTip as string) is "Play" or "Pause") ?? l.Where(e => (e.ToolTip as string) != "Back").DefaultIfEmpty(l[0]).OrderBy(e => Math.Round(Box(e).Y / 24)).ThenBy(e => Box(e).X).First(), false); }
    /// <summary>After the page was drawn again: the ring goes back to the same place.</summary>
    public void Again() { if (!On) return; if (cur == null) { Begin(); return; } var t = tip; var p = at; Off(); var l = All(); if (l.Count == 0) return; Pick(l.OrderBy(e => (Mid(Box(e)) - p).Length + (t != null && (e.ToolTip as string) == t ? -8 : 0)).First(), false); }
    public void Move(int dx, int dy) {
        if (cur == null || !cur.IsVisible) { Begin(); return; } var c = Box(cur); var m = Mid(c); FrameworkElement best = null; double least = 1e9;
        foreach (var e in All()) { if (e == cur) continue; var r = Box(e); var q = Mid(r); if ((dx != 0 ? (q.X - m.X) * dx : (q.Y - m.Y) * dy) < 3) continue; double gx = Math.Max(0, Math.Max(r.Left - c.Right, c.Left - r.Right)), gy = Math.Max(0, Math.Max(r.Top - c.Bottom, c.Top - r.Bottom)), main = dx != 0 ? gx : gy, side = dx != 0 ? gy : gx; if (dx != 0 && side > 20) continue; double s = main + 2.5 * side + .15 * Math.Abs(dx != 0 ? q.Y - m.Y : q.X - m.X); if (dy != 0 && main == 0 && side == 0 && !c.Contains(q)) s += 30; if (s < least) { least = s; best = e; } }
        if (best != null) Pick(best, true);
    }
    /// <summary>Clicks what the ring is on, or right-clicks it.</summary>
    public void Do(bool right) {
        var e = cur; if (e == null || !e.IsVisible) { Begin(); return; } if (Text(e)) { Write(e); return; } int had = All().Count(Text); void Raise(RoutedEvent ev, MouseButton b) => e.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, b) { RoutedEvent = ev });
        if (right) Raise(UIElement.MouseRightButtonUpEvent, MouseButton.Right); else if (e.GetValue(GoProperty) is Action a) a(); else if (e.GetValue(StepProperty) != null) return; else { Raise(UIElement.MouseLeftButtonDownEvent, MouseButton.Left); Raise(UIElement.MouseLeftButtonUpEvent, MouseButton.Left); }
        if (!On || page() == null) return; var t = All().Where(Text).ToList(); if (had == 0 && t.Count > 0) Write(t[0]);
    }
    void Write(FrameworkElement e) { Pick(e, true); typing(true); e.Focus(); Keyboard.Focus(e); }
    bool Click(Func<FrameworkElement, bool> f) { var e = All().FirstOrDefault(f); if (e == null) return false; cur = e; Do(false); return true; } static bool Says(FrameworkElement e, params string[] s) => e is Card k && k.C.Children.OfType<TextBlock>().Any(t => s.Contains(t.Text));
    /// <summary>Leaves a list or a question on the page. False when there was nothing to leave.</summary>
    public bool Back() => Click(e => (e.ToolTip as string) == "Back") || Click(e => Says(e, "Cancel", "No"));
    /// <summary>Handles arrows, Enter and Space, also while writing in a field. Returns whether the key was used.</summary>
    public bool Press(Key k, ModifierKeys m) {
        if (Writing) { var t = All().Where(Text).ToList(); int i = t.IndexOf(Keyboard.FocusedElement as FrameworkElement); if (k == Key.Tab && t.Count > 1 && i >= 0) { Write(t[(i + (m == ModifierKeys.Shift ? t.Count - 1 : 1)) % t.Count]); return true; } if (k is not (Key.Up or Key.Down) || i < 0) return false; Pick(t[i], false); typing(false); Move(0, k == Key.Down ? 1 : -1); return true; }
        int dx = k == Key.Left ? -1 : k == Key.Right ? 1 : 0, dy = k == Key.Up ? -1 : k == Key.Down ? 1 : 0; if (dx != 0 || dy != 0) { if (m != 0) return false; if (cur?.GetValue(StepProperty) is Action<int> s) { bool tall = (bool)cur.GetValue(TallProperty); if (tall ? dy != 0 : dx != 0) { s(tall ? -dy : dx); return true; } } Move(dx, dy); return true; }
        if (k is Key.Enter or Key.Space or Key.Apps && (m == 0 || m == ModifierKeys.Shift)) { Do(k == Key.Apps || m == ModifierKeys.Shift); return true; } return false;
    }
}

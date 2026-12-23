using System; using System.Collections.Generic; using System.Linq; using System.Runtime.InteropServices; using System.Text; using System.Threading.Tasks; using System.Windows.Input;
namespace NOTCHBOOK;
/// <summary>Shortcuts that work in every app: what they do, which keys they have, and asking Windows for them.</summary>
public static class Hot {
    public record Act(string Id, string Name, string Group, string Usual, Action Do);
    static Notch N => Notch.I; static Cfg S => Cfg.I;
    static Act Page(string id, string name, string usual) => new(id, name, "Pages", usual, () => N.Call(id));
    public static readonly Act[] All = {
        new("notch", "Open or close the notch", "Notch", "Ctrl+Alt+N", () => N.Call(null)), new("settings", "Settings", "Notch", "Ctrl+Alt+O", () => { Panel.Open(); if (Panel.I != null && Pretend == null) Wins.Front(new System.Windows.Interop.WindowInteropHelper(Panel.I).Handle); }),
        Page("music", "Music", "Ctrl+Alt+P"), Page("sites", "Sites", ""), Page("notif", "Notifications", "Ctrl+Alt+B"), Page("agents", "Agents", "Ctrl+Alt+A"), Page("shelf", "Shelf", "Ctrl+Alt+F"), Page("clip", "Clipboard", "Ctrl+Alt+V"), Page("widgets", "Widgets", "Ctrl+Alt+W"), Page("quick", "Quick settings", "Ctrl+Alt+Q"), Page("capture", "Capture and apps", "Ctrl+Alt+C"), Page("phone", "Phone", ""), Page("calls", "Calls", ""), Page("study", "Study", "Ctrl+Alt+S"), Page("leet", "LeetCode and GitHub", "Ctrl+Alt+G"),
        new("play", "Play or pause", "Song", "Ctrl+Alt+K", () => N.Media.Toggle()), new("prev", "Previous song", "Song", "Ctrl+Alt+J", () => N.Media.Skip(-1)), new("next", "Next song", "Song", "Ctrl+Alt+L", () => N.Media.Skip(1)),
        new("session", "Start studying, or take a break", "Study", "", Study.Flip),
        new("mic", "Microphone on or off", "PC", "", Mic), new("mute", "Sound on or off", "PC", "", () => { bool m = !N.Out.Mute; N.Out.Mute = m; Say(m ? "mute" : "vol", !m, "Sound"); N.Rebuild(); }), new("wifi", "Wi-Fi on or off", "PC", "", () => Radio(false)), new("bt", "Bluetooth on or off", "PC", "", () => Radio(true)),
        new("focus", "Focus on or off", "PC", "", () => { if (Sys.Focus is bool f && Sys.SetFocus(!f)) Say("nobell", !f, "Focus"); else Sys.Open("ms-settings:quiethours"); }), new("night", "Night light on or off", "PC", "", () => { if (Sys.Night is bool f && Sys.SetNight(!f)) Say("moon", !f, "Night light"); else Sys.Open("ms-settings:nightlight"); }),
        new("shot", "Take a screenshot", "PC", "", CaptureTab.Shot), new("snip", "Snip a part of the screen", "PC", "", () => { N.Fold(); Sys.Open("ms-screenclip:"); }),
    };
    static void Say(string icon, bool on, string what) => N.Alert(icon, on ? Ui.C("#2f7fd6") : Ui.C("#5a5f63"), what + (on ? " is on" : " is off"), "From your shortcut", seconds: 1.8);
    static void Mic() { if (!N.Mic.Exists) { N.Alert("mic", Ui.C("#d8365f"), "No microphone", "Nothing was changed", seconds: 2.5); return; } bool m = !N.Mic.Mute; N.Mic.Mute = m; Say("mic", !m, "Microphone"); }
    static bool busy; static async void Radio(bool b) { if (busy) return; busy = true; try { var r = await Sys.GetRadio(b); if (r == null) { Sys.Open(b ? "ms-settings:bluetooth" : "ms-settings:network-wifi"); return; } bool on = r.State != Windows.Devices.Radios.RadioState.On; if (await Sys.SetRadio(b, on)) Say(b ? "bt" : "wifi", on, b ? "Bluetooth" : "Wi-Fi"); else Sys.Open(b ? "ms-settings:bluetooth" : "ms-settings:network-wifi"); } catch (Exception e) { Log.Write("radio", e); } finally { busy = false; } }

    /* ---- keys as text ---- */
    public static string Of(string id) => S.Hots.TryGetValue(id, out var v) ? v ?? "" : All.First(a => a.Id == id).Usual;
    public static string Text(ModifierKeys m, Key k) => (m.HasFlag(ModifierKeys.Control) ? "Ctrl+" : "") + (m.HasFlag(ModifierKeys.Alt) ? "Alt+" : "") + (m.HasFlag(ModifierKeys.Shift) ? "Shift+" : "") + k;
    public static bool Read(string s, out ModifierKeys m, out Key k) {
        m = 0; k = Key.None; if (string.IsNullOrEmpty(s)) return false; var p = s.Split('+'); foreach (var x in p[..^1]) { if (x == "Ctrl") m |= ModifierKeys.Control; else if (x == "Alt") m |= ModifierKeys.Alt; else if (x == "Shift") m |= ModifierKeys.Shift; else return false; } return Enum.TryParse(p[^1], out k) && Enum.IsDefined(k) && k != Key.None && Wrong(m, k) == null;
    }
    [DllImport("user32.dll")] static extern int MapVirtualKey(int c, int t); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ToUnicodeEx(int vk, int sc, byte[] st, [Out] StringBuilder b, int n, int f, IntPtr l); [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(int t);
    static string Name(Key k) {
        if (k >= Key.D0 && k <= Key.D9) return ((int)(k - Key.D0)).ToString(); if (k >= Key.NumPad0 && k <= Key.NumPad9) return "Num " + (int)(k - Key.NumPad0); switch (k) { case Key.Return: return "Enter"; case Key.Prior: return "Page Up"; case Key.Next: return "Page Down"; case Key.Left: return "\u2190"; case Key.Up: return "\u2191"; case Key.Right: return "\u2192"; case Key.Down: return "\u2193"; case Key.Snapshot: return "Print Screen"; case Key.Back: return "Backspace"; }
        if (k.ToString().StartsWith("Oem")) { int c = MapVirtualKey(KeyInterop.VirtualKeyFromKey(k), 2) & 0x7fff; if (c > 32) return ((char)c).ToString(); } return k.ToString();
    }
    public static string Show(string s) => Read(s, out var m, out var k) ? Text(m, Key.A)[..^1].Replace("+", " + ") + Name(k) : "";
    /// <summary>Why a combination would get in the way of other apps, or null when it is fine.</summary>
    public static string Wrong(ModifierKeys m, Key k) {
        if (k is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.System or Key.None or Key.ImeProcessed or Key.DeadCharProcessed) return "Add a letter, number or other key."; if (m.HasFlag(ModifierKeys.Windows)) return "Windows keeps shortcuts with the Windows key for itself."; bool c = m.HasFlag(ModifierKeys.Control), a = m.HasFlag(ModifierKeys.Alt);
        if (!c && !a) return "Start with Ctrl or Alt, or the key would stop working everywhere else."; if (c && !a && !m.HasFlag(ModifierKeys.Shift)) return "Add Alt or Shift too. Other apps need " + "Ctrl + " + Name(k) + "."; if (a && !c && k is Key.Tab or Key.F4 or Key.Escape or Key.Space) return "Windows uses that one."; if (k == Key.Escape || k == Key.Delete && c && a) return "Windows uses that one."; return null;
    }
    /// <summary>The character that the right Alt key would type with these keys, or null.</summary>
    static string Types(ModifierKeys m, Key k) { if (!m.HasFlag(ModifierKeys.Control) || !m.HasFlag(ModifierKeys.Alt)) return null; var st = new byte[256]; st[0x11] = st[0x12] = st[0xA2] = st[0xA5] = 0x80; if (m.HasFlag(ModifierKeys.Shift)) st[0x10] = st[0xA0] = 0x80; var b = new StringBuilder(8); int n = ToUnicodeEx(KeyInterop.VirtualKeyFromKey(k), 0, st, b, 8, 4, GetKeyboardLayout(0)); return n > 0 && b.Length > 0 && b[0] > 32 ? b.ToString()[..Math.Min(n, b.Length)] : null; }

    /* ---- asking Windows ---- */
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint m, uint vk); [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id); const int First = 0x300;
    /// <summary>For checks: answers instead of Windows whether a combination is free.</summary>
    public static Func<string, bool> Pretend; static readonly HashSet<int> held = new(); public static readonly HashSet<string> Busy = new(); static bool on, waiting; public static int Held => held.Count;
    static bool Ask(int id, string s) { if (!Read(s, out var m, out var k)) return false; if (Pretend != null) return Pretend(s); uint f = 0x4000 | (m.HasFlag(ModifierKeys.Alt) ? 1u : 0) | (m.HasFlag(ModifierKeys.Control) ? 2u : 0) | (m.HasFlag(ModifierKeys.Shift) ? 4u : 0); return RegisterHotKey(N.Handle, id, f, (uint)KeyInterop.VirtualKeyFromKey(k)); }
    static void Let(int id) { if (Pretend == null) UnregisterHotKey(N.Handle, id); }
    static void Drop() { foreach (int i in held) Let(i); held.Clear(); }
    public static void Start() { on = true; Apply(); } public static void Stop() { Drop(); on = false; }
    /// <summary>Gives the keys back while a new combination is being typed in Settings.</summary>
    public static void Wait(bool w) { if (waiting == w) return; waiting = w; if (w) Drop(); else Apply(); }
    public static void Apply() { if (!on || waiting) return; Drop(); Busy.Clear(); if (!S.Hot) return; var used = new HashSet<string>(); for (int i = 0; i < All.Length; i++) { var s = Of(All[i].Id); if (!Read(s, out _, out _)) continue; if (used.Add(s) && Ask(First + i, s)) held.Add(First + i); else Busy.Add(All[i].Id); } }
    public static bool Fire(int id) { int i = id - First; if (i < 0 || i >= All.Length) return false; try { All[i].Do(); } catch (Exception e) { Log.Write("shortcut", e); } return true; }
    /// <summary>Gives an action new keys, or none. Returns whether it was accepted and something worth saying.</summary>
    public static (bool Ok, string Say) Set(string id, ModifierKeys m, Key k) {
        var no = Wrong(m, k); if (no != null) return (false, no); var s = Text(m, k); if (s == Of(id) && !Busy.Contains(id)) return (true, null); Drop(); if (!Ask(First - 1, s)) { Apply(); return (false, "Windows or another app already uses " + Show(s) + "."); } Let(First - 1);
        var had = All.FirstOrDefault(a => a.Id != id && Of(a.Id) == s); if (had != null) Put(had.Id, ""); Put(id, s); Cfg.Save(); Apply(); var ch = Types(m, k); return (true, had != null ? "Taken over from \u201c" + had.Name + "\u201d, which has no keys now." : ch != null ? "On your keyboard these keys also type " + ch + ". That stops while this shortcut is on." : null);
    }
    static void Put(string id, string s) { if (s == All.First(a => a.Id == id).Usual) S.Hots.Remove(id); else S.Hots[id] = s; }
    public static void Clear(string id) { Put(id, ""); Cfg.Save(); Apply(); }
    public static void Usual() { S.Hots.Clear(); Cfg.Save(); Apply(); }
}

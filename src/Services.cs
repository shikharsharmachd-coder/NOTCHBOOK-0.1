using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Net.Http; using System.Net.WebSockets; using System.Text; using System.Text.Json; using System.Text.RegularExpressions; using System.Threading; using System.Threading.Tasks; using System.Windows; using System.Windows.Media; using System.Windows.Media.Imaging;
using Windows.Media.Control;
namespace NOTCHBOOK;
/// <summary>Whatever Windows says is playing: Spotify, a browser tab, any player.</summary>
public class Media {
    GlobalSystemMediaTransportControlsSessionManager mgr; GlobalSystemMediaTransportControlsSession ses; bool busy;
    public string Title = "", Artist = ""; public bool Playing, Has; public BitmapSource Art, Wash; public Color Accent = Color.FromRgb(255, 154, 102); public TimeSpan Length; TimeSpan pos; DateTimeOffset at; string key; DateTime hold; public bool CanSeek;
    public event Action Changed;
    public double Fraction { get { if (Length.TotalSeconds < 1) return 0; return Math.Clamp(Position.TotalSeconds / Length.TotalSeconds, 0, 1); } }
    public TimeSpan Position { get { var p = Playing ? pos + (DateTimeOffset.Now - at) : pos; return p < TimeSpan.Zero ? TimeSpan.Zero : Length > TimeSpan.Zero && p > Length ? Length : p; } }
    public async Task Poll() {
        if (busy) return; busy = true;
        try {
            mgr ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync(); ses = mgr.GetCurrentSession();
            if (ses == null) { if (Has) { Has = Playing = false; key = null; Title = Artist = ""; Art = Wash = null; Changed?.Invoke(); } return; }
            var inf = ses.GetPlaybackInfo(); var tl = ses.GetTimelineProperties(); bool pl = inf.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing, ch = pl != Playing || !Has; Playing = pl; CanSeek = inf.Controls.IsPlaybackPositionEnabled;
            if (DateTime.Now > hold) { Length = tl.EndTime - tl.StartTime; pos = tl.Position - tl.StartTime; at = tl.LastUpdatedTime.Year < 2000 ? DateTimeOffset.Now : tl.LastUpdatedTime; }
            var p = await ses.TryGetMediaPropertiesAsync(); var k = ses.SourceAppUserModelId + "|" + p.Title + "|" + p.Artist; Has = !string.IsNullOrEmpty(p.Title);
            if (k != key || (Art == null && p.Thumbnail != null)) {
                Title = p.Title ?? ""; Artist = p.Artist ?? ""; if (k != key) { Art = Wash = null; } key = k; ch = true;
                if (p.Thumbnail != null) try { using var s = await p.Thumbnail.OpenReadAsync(); var ms = new MemoryStream(); await s.AsStreamForRead().CopyToAsync(ms); ms.Position = 0; var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 300; b.StreamSource = ms; b.EndInit(); b.Freeze(); Art = b; Colours(b); } catch (Exception e) { Log.Write("art", e); }
            }
            if (ch) Changed?.Invoke();
        } catch (Exception e) { Log.Write("media", e); mgr = null; } finally { busy = false; }
    }
    /// <summary>Sample track for layout checks only.</summary>
    public void Sample(string file) { busy = true; var b = new BitmapImage(new Uri(file)); b.Freeze(); Title = "Slow Harbor"; Artist = "Mara Venn"; Has = Playing = CanSeek = true; Length = TimeSpan.FromSeconds(228); pos = TimeSpan.FromSeconds(137); at = DateTimeOffset.Now; Art = b; Colours(b); Changed?.Invoke(); }
    void Colours(BitmapSource b) {
        var s = new FormatConvertedBitmap(new TransformedBitmap(b, new ScaleTransform(24.0 / b.PixelWidth, 24.0 / b.PixelHeight)), PixelFormats.Bgra32, null, 0); int w = s.PixelWidth, h = s.PixelHeight; var px = new byte[w * h * 4]; s.CopyPixels(px, w * 4, 0);
        double best = -1; Color c = Accent; for (int i = 0; i < px.Length; i += 4) { double r = px[i + 2] / 255.0, g = px[i + 1] / 255.0, bl = px[i] / 255.0, mx = Math.Max(r, Math.Max(g, bl)), mn = Math.Min(r, Math.Min(g, bl)), sc = (mx - mn) * (.4 + mx); if (sc > best) { best = sc; c = Color.FromRgb(px[i + 2], px[i + 1], px[i]); } }
        double m = Math.Max(c.R, Math.Max(c.G, c.B)); if (m < 1 || best < .12) c = Color.FromRgb(235, 230, 220); else { double k = 255 / m; byte f(byte v) => (byte)Math.Min(255, v * k * .72 + 255 * .28); c = Color.FromRgb(f(c.R), f(c.G), f(c.B)); } Accent = c;
        const int W = 9, H = 5; var o = new byte[W * H * 4]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { double[] a = new double[3]; int n = 0; for (int yy = y * h / H; yy < Math.Max(y * h / H + 1, (y + 1) * h / H); yy++) for (int xx = x * w / W; xx < Math.Max(x * w / W + 1, (x + 1) * w / W); xx++) { int q = (Math.Min(yy, h - 1) * w + Math.Min(xx, w - 1)) * 4; a[0] += px[q]; a[1] += px[q + 1]; a[2] += px[q + 2]; n++; } int t = (y * W + x) * 4; for (int j = 0; j < 3; j++) o[t + j] = (byte)(a[j] / n * .78); o[t + 3] = 255; }
        var bs = BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgra32, null, o, W * 4); bs.Freeze(); Wash = bs;
    }
    public async void Toggle() { try { if (ses != null) { await ses.TryTogglePlayPauseAsync(); await Task.Delay(120); await Poll(); } } catch (Exception e) { Log.Write("play", e); } }
    public async void Skip(int d) { try { if (ses != null) { if (d > 0) await ses.TrySkipNextAsync(); else await ses.TrySkipPreviousAsync(); await Task.Delay(300); await Poll(); } } catch (Exception e) { Log.Write("skip", e); } }
    public async void Seek(double f) { try { if (ses == null || Length.TotalSeconds < 1) return; pos = Length * f; at = DateTimeOffset.Now; hold = DateTime.Now.AddSeconds(1.5); await ses.TryChangePlaybackPositionAsync((ses.GetTimelineProperties().StartTime + pos).Ticks); } catch (Exception e) { Log.Write("seek", e); } }
}
public class Clip { public byte[] Print; public string Temp; public string Kind, Text; public string[] Files; public BitmapSource Image; public DateTime At = DateTime.Now; }
/// <summary>Clipboard history, in memory only. Password managers mark their copies; those are skipped.</summary>
public class ClipBook {
    public readonly List<Clip> Items = new(); public event Action Changed; bool own;
    public void Capture() {
        if (own) { own = false; return; }
        for (int go = 0; go < 4; go++) try {
            var d = Clipboard.GetDataObject(); if (d == null) return; if (d.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing") || d.GetDataPresent("Clipboard Viewer Ignore")) return;
            if (d.GetDataPresent("CanIncludeInClipboardHistory") && d.GetData("CanIncludeInClipboardHistory") is MemoryStream m && m.ReadByte() == 0) return;
            Clip c = null; if (Clipboard.ContainsFileDropList()) c = new() { Kind = "Files", Files = Clipboard.GetFileDropList().Cast<string>().ToArray() };
            else if (Clipboard.ContainsText()) { var t = Clipboard.GetText(); if (string.IsNullOrWhiteSpace(t)) return; if (t.Length > 200_000) return; c = new() { Kind = Regex.IsMatch(t.Trim(), @"^https?://\S+$") ? "Links" : "Text", Text = t }; }
            else if (Clipboard.ContainsImage()) { var i = Clipboard.GetImage(); if (i == null) return; var f = new FormatConvertedBitmap(i, PixelFormats.Bgr32, null, 0); f.Freeze(); c = new() { Kind = "Images", Image = f }; }
            if (c != null) Add(c); return;
        } catch (Exception e) when (go < 3) { Thread.Sleep(25); _ = e; } catch (Exception e) { Log.Write("clipboard", e); }
    }
    /// <summary>Adds a copy once. Windows often announces the same screenshot two or three times.</summary>
    public void Add(Clip c) {
        if (c.Image != null) c.Print = Hash(c.Image);
        if (c.Files?.Length == 1 && Items.FirstOrDefault() is { Image: not null } top && c.At - top.At < TimeSpan.FromSeconds(6) && SameSize(c.Files[0], top.Image)) return;
        Items.RemoveAll(x => x.Kind == c.Kind && (x.Text != null ? x.Text == c.Text : x.Files != null ? c.Files != null && x.Files.SequenceEqual(c.Files) : x.Image != null && (x.Print.AsSpan().SequenceEqual(c.Print) || c.At - x.At < TimeSpan.FromSeconds(3) && Alike(x.Image, c.Image))));
        Items.Insert(0, c); if (Items.Count > 40) Items.RemoveRange(40, Items.Count - 40); int im = 0; Items.RemoveAll(x => x.Image != null && ++im > 8); Changed?.Invoke();
    }
    static byte[] Hash(BitmapSource b) { var px = new byte[b.PixelWidth * 4 * b.PixelHeight]; b.CopyPixels(px, b.PixelWidth * 4, 0); for (int i = 3; i < px.Length; i += 4) px[i] = 0; return System.Security.Cryptography.SHA256.HashData(px); }
    static bool SameSize(string f, BitmapSource b) { try { if (!Regex.IsMatch(f, @"\.(png|jpe?g|bmp)$", RegexOptions.IgnoreCase)) return false; using var s = File.OpenRead(f); var d = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0]; return d.PixelWidth == b.PixelWidth && d.PixelHeight == b.PixelHeight; } catch { return false; } }
    static bool Alike(BitmapSource a, BitmapSource b) { if (a.PixelWidth != b.PixelWidth || a.PixelHeight != b.PixelHeight) return false; int w = a.PixelWidth, st = Math.Max(1, a.PixelHeight / 60); var p = new byte[w * 4]; var q = new byte[w * 4]; long diff = 0, n = 0; for (int y = 0; y < a.PixelHeight; y += st) { a.CopyPixels(new Int32Rect(0, y, w, 1), p, w * 4, 0); b.CopyPixels(new Int32Rect(0, y, w, 1), q, w * 4, 0); for (int i = 0; i < p.Length; i++) if (i % 4 != 3) { diff += Math.Abs(p[i] - q[i]); n++; } } return diff < n * 2; }
    /// <summary>What another app receives when a card is dropped on it.</summary>
    public static DataObject Pack(Clip c) {
        var d = new DataObject(); if (c.Files != null) d.SetData(DataFormats.FileDrop, c.Files);
        else if (c.Image != null) { if (c.Temp == null || !File.Exists(c.Temp)) { Directory.CreateDirectory(Tmp.Dir); var p = Path.Combine(Tmp.Dir, $"Image {c.At:yyyy-MM-dd HHmmss}-{c.At.Millisecond:000}.png"); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(c.Image)); using (var s = File.Create(p)) e.Save(s); c.Temp = p; } d.SetData(DataFormats.FileDrop, new[] { c.Temp }); d.SetImage(c.Image); }
        else { d.SetText(c.Text, TextDataFormat.UnicodeText); d.SetData(DataFormats.Text, c.Text); if (c.Kind == "Links") d.SetData("UniformResourceLocatorW", new MemoryStream(Encoding.Unicode.GetBytes(c.Text.Trim() + "\0"))); } return d;
    }
    public void Put(Clip c) { try { own = true; if (c.Files != null) { var l = new System.Collections.Specialized.StringCollection(); l.AddRange(c.Files); Clipboard.SetFileDropList(l); } else if (c.Image != null) Clipboard.SetImage(c.Image); else Clipboard.SetText(c.Text); } catch (Exception e) { own = false; Log.Write("put", e); } }
}
public static class Web { public static readonly HttpClient H = new() { Timeout = TimeSpan.FromSeconds(12) }; }
/// <summary>Weather from Open-Meteo, for the city the user types. Nothing is requested until then.</summary>
public class Weather {
    public string Temp, High, Low, Text, Icon = "sun"; DateTime got; bool busy; public event Action Changed;
    static bool F => RegionInfo.CurrentRegion.Name is "US" or "LR" or "MM";
    public async Task<bool> Find(string city) {
        try { using var j = JsonDocument.Parse(await Web.H.GetStringAsync("https://geocoding-api.open-meteo.com/v1/search?count=1&name=" + Uri.EscapeDataString(city))); if (!j.RootElement.TryGetProperty("results", out var r) || r.GetArrayLength() == 0) return false; var a = r[0]; Cfg.I.City = a.GetProperty("name").GetString(); Cfg.I.Lat = a.GetProperty("latitude").GetDouble(); Cfg.I.Lon = a.GetProperty("longitude").GetDouble(); Cfg.Save(); got = default; await Update(); return true; } catch (Exception e) { Log.Write("city", e); return false; }
    }
    public async Task Update() {
        if (busy || Cfg.I.City == null || (DateTime.Now - got).TotalMinutes < 20) return; busy = true;
        try { var c = CultureInfo.InvariantCulture; using var j = JsonDocument.Parse(await Web.H.GetStringAsync($"https://api.open-meteo.com/v1/forecast?latitude={Cfg.I.Lat.ToString("0.##", c)}&longitude={Cfg.I.Lon.ToString("0.##", c)}&current=temperature_2m,weather_code&daily=temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=1" + (F ? "&temperature_unit=fahrenheit" : "")));
            var r = j.RootElement; string d(JsonElement e) => Math.Round(e.GetDouble()) + "°"; Temp = d(r.GetProperty("current").GetProperty("temperature_2m")); High = d(r.GetProperty("daily").GetProperty("temperature_2m_max")[0]); Low = d(r.GetProperty("daily").GetProperty("temperature_2m_min")[0]);
            int k = r.GetProperty("current").GetProperty("weather_code").GetInt32(); (Text, Icon) = k switch { 0 => ("Clear", "sun"), 1 or 2 => ("Partly cloudy", "sun"), 3 => ("Cloudy", "cloud"), 45 or 48 => ("Fog", "cloud"), >= 95 => ("Storm", "bolt"), (>= 71 and <= 77) or 85 or 86 => ("Snow", "cloud"), _ => ("Rain", "rain") }; got = DateTime.Now; Changed?.Invoke();
        } catch (Exception e) { Log.Write("weather", e); got = DateTime.Now.AddMinutes(-18); } finally { busy = false; }
    }
}
public static class Sys {
    public static double Brightness = -1; static int want = -1; static bool setting;
    public static Task ReadBrightness() => Task.Run(() => { try { using var s = new System.Management.ManagementObjectSearcher("root\\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness"); foreach (var o in s.Get()) { Brightness = Convert.ToInt32(o["CurrentBrightness"]) / 100.0; return; } } catch (Exception e) { Log.Write("brightness", e); } });
    public static void SetBrightness(double v) { Brightness = v; want = (int)Math.Round(v * 100); if (setting) return; setting = true; Task.Run(() => { try { while (want >= 0) { int w = want; want = -1; using var s = new System.Management.ManagementObjectSearcher("root\\WMI", "SELECT * FROM WmiMonitorBrightnessMethods"); foreach (System.Management.ManagementObject o in s.Get()) { o.InvokeMethod("WmiSetBrightness", new object[] { 0u, (byte)w }); break; } } } catch (Exception e) { Log.Write("brightness", e); } finally { setting = false; } }); }
    [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("6bff4732-81ec-4ffb-ae67-b6c1bc29631f"), System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
    interface IQuiet { [System.Runtime.InteropServices.PreserveSig] int Get([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] out string s); [System.Runtime.InteropServices.PreserveSig] int Set([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] string s); }
    const string Loud = "Microsoft.QuietHoursProfile.Unrestricted"; static IQuiet Quiet() => (IQuiet)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("f53321fa-34f8-4b7f-b9a3-361877cb94cf")));
    /// <summary>Windows "Do not disturb". Null when Windows does not offer it.</summary>
    public static bool? Focus { get { try { return Quiet().Get(out var s) == 0 ? s != Loud : null; } catch (Exception e) { Log.Write("focus", e); return null; } } }
    public static bool SetFocus(bool on) { try { return Quiet().Set(on ? "Microsoft.QuietHoursProfile.PriorityOnly" : Loud) == 0 && Focus == on; } catch (Exception e) { Log.Write("focus", e); return false; } }

    /* Night light lives in a small binary record: header, time, length, then the state. "10 00" at the start of the state means on. */
    const string Store = @"Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current";
    static List<string> NightKeys() { var l = new List<string>(); using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Store); if (k == null) return l; foreach (var a in k.GetSubKeyNames().Where(n => n.EndsWith("bluelightreductionstateperdevice") || n.EndsWith("bluelightreductionstate")).OrderByDescending(n => n.EndsWith("perdevice"))) { using var c = k.OpenSubKey(a); foreach (var b in c.GetSubKeyNames()) l.Add(Store + "\\" + a + "\\" + b); } return l; }
    static int Body(byte[] d) { for (int i = 10; d != null && i + 6 < d.Length; i++) if (d[i] == 0x43 && d[i + 1] == 0x42 && d[i + 2] == 1 && d[i + 3] == 0 && d[i - 2] == 0x0e) return i; return -1; }
    static byte[] Data(string key) { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(key); return k?.GetValue("Data") as byte[]; }
    public static bool? Night { get { try { foreach (var k in NightKeys()) { var d = Data(k); int i = Body(d); if (i > 0) return d[i + 4] == 0x10 && d[i + 5] == 0; } } catch (Exception e) { Log.Write("night", e); } return null; } }
    public static byte[] NightData(byte[] d, bool on, long unix) {
        int i = Body(d); if (i < 0 || d[8] != 0x2a || d[9] != 6 || d[15] != 0x2a) return null; bool was = d[i + 4] == 0x10 && d[i + 5] == 0; var l = d.ToList(); if (on && !was) { l.InsertRange(i + 4, new byte[] { 0x10, 0 }); l[i - 1] += 2; } else if (!on && was) { l.RemoveRange(i + 4, 2); l[i - 1] -= 2; } for (int q = 0; q < 5; q++) { l[10 + q] = (byte)(unix & 0x7f | (q < 4 ? 0x80 : 0)); unix >>= 7; } return l.ToArray();
    }
    public static bool SetNight(bool on) { try { int n = 0; foreach (var k in NightKeys()) { var d = Data(k); if (d == null || d.Length < 20) continue; var r = NightData(d, on, DateTimeOffset.UtcNow.ToUnixTimeSeconds()); if (r == null) continue; using var w = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(k, true); w.SetValue("Data", r, Microsoft.Win32.RegistryValueKind.Binary); n++; } return n > 0; } catch (Exception e) { Log.Write("night", e); return false; } }
    public static async Task<Windows.Devices.Radios.Radio> GetRadio(bool bt) { try { var k = bt ? Windows.Devices.Radios.RadioKind.Bluetooth : Windows.Devices.Radios.RadioKind.WiFi; return (await Windows.Devices.Radios.Radio.GetRadiosAsync()).FirstOrDefault(r => r.Kind == k); } catch (Exception e) { Log.Write("radio", e); return null; } }
    public static int Flips; public static async Task<bool> SetRadio(bool bt, bool on) { if (Cfg.TestDir != null || Notch.I.Testing) { Flips++; return true; } try { if (await Windows.Devices.Radios.Radio.RequestAccessAsync() != Windows.Devices.Radios.RadioAccessStatus.Allowed) return false; var r = await GetRadio(bt); return r != null && await r.SetStateAsync(on ? Windows.Devices.Radios.RadioState.On : Windows.Devices.Radios.RadioState.Off) == Windows.Devices.Radios.RadioAccessStatus.Allowed; } catch (Exception e) { Log.Write("radio", e); return false; } }
    /// <summary>First connected Bluetooth device that reports a battery level.</summary>
    public static async Task<(string, int)?> Headset() {
        const string B = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2", C = "{83DA6326-97A6-4088-9453-A1923F573B29} 15";
        try { var l = await Windows.Devices.Enumeration.DeviceInformation.FindAllAsync("System.Devices.DeviceInstanceId:~<\"BTH\"", new[] { B, C }, Windows.Devices.Enumeration.DeviceInformationKind.Device); foreach (var d in l) if (d.Properties.TryGetValue(B, out var v) && v is byte p && d.Properties.TryGetValue(C, out var c) && c is true) return (d.Name.Replace(" Hands-Free AG", ""), p); } catch (Exception e) { Log.Write("headset", e); }
        return null;
    }
    /// <summary>For checks: hears what would have been opened.</summary>
    public static Action<string> Pretend; public static void Open(string target) { if (Pretend != null) { Pretend(target); return; } Notch.I?.Handover(); try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(target) { UseShellExecute = true }); } catch (Exception e) { Log.Write("open", e); } }
}
public record Note(uint Id, string App, string Title, string Body, DateTimeOffset At);
/// <summary>Windows notifications, once the user has allowed access.</summary>
public class Notes {
    Windows.UI.Notifications.Management.UserNotificationListener L; public List<Note> Items = new(); public string Status = "?"; HashSet<uint> hidden = new(); bool ready; public event Action Changed;
    public async Task Ask() { try { L = Windows.UI.Notifications.Management.UserNotificationListener.Current; Status = (await L.RequestAccessAsync()).ToString(); await Poll(); } catch (Exception e) { Log.Write("notes", e); Status = "Failed"; } Changed?.Invoke(); }
    public async Task Poll() {
        try { L ??= Windows.UI.Notifications.Management.UserNotificationListener.Current; var st = L.GetAccessStatus().ToString(); if (st != Status) { Status = st; if (st != "Allowed") Changed?.Invoke(); } if (Status != "Allowed") return; var skip = hidden.ToHashSet(); var r = await Task.Run(async () => { var r = new List<Note>();
            foreach (var n in await L.GetNotificationsAsync(Windows.UI.Notifications.NotificationKinds.Toast)) { if (skip.Contains(n.Id)) continue; var t = n.Notification?.Visual?.GetBinding("ToastGeneric")?.GetTextElements().Select(x => x.Text).ToList(); if (t == null || t.Count == 0) continue; string app = ""; try { app = n.AppInfo.DisplayInfo.DisplayName; } catch { } r.Add(new(n.Id, app, t[0], string.Join("  ", t.Skip(1)).Replace("\n", " "), n.CreationTime)); }
            return r.OrderByDescending(x => x.At).ToList(); }); if (!ready || !r.Select(x => x.Id).SequenceEqual(Items.Select(x => x.Id))) { ready = true; Items = r; Changed?.Invoke(); }
        } catch (Exception e) { Log.Write("notes", e); Status = "Failed"; }
    }
    public void Clear() { foreach (var n in Items) hidden.Add(n.Id); Items.Clear(); Changed?.Invoke(); }
}

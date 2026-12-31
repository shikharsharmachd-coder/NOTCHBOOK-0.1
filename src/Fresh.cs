using System; using System.Diagnostics; using System.IO; using System.Linq; using System.Net.Http; using System.Security.Cryptography; using System.Text.Json; using System.Threading.Tasks; using System.Windows.Threading;
namespace NOTCHBOOK;
/// <summary>Looks once a day whether a newer version has been published, and offers it. Nothing is downloaded or installed without a click, and only a file that matches the fingerprint GitHub gives for it is ever opened.</summary>
public static class Fresh {
    const string Repo = "shikharsharmachd-coder/NOTCHBOOK-0.1", Setup = "NOTCHBOOK-Setup.exe"; static Cfg S => Cfg.I; static Notch N => Notch.I; static readonly HttpClient slow = new() { Timeout = TimeSpan.FromMinutes(20) };
    record Found(Version V, string Url, string Hash, long Size, bool Same); /// <summary>The fingerprint of the installer this copy came from. The installer leaves it there.</summary>
    static string Mark => Path.Combine(AppContext.BaseDirectory, "setup.sha256"); static Found next; static bool busy, asked; static DispatcherTimer tm; static DateTime askAt;
    public static Version Mine { get { var v = typeof(Fresh).Assembly.GetName().Version; return new(v.Major, v.Minor, Math.Max(0, v.Build)); } }
    public static void Begin() { if (Cfg.TestDir != null || tm != null) return; tm = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(1) }; tm.Tick += async (_, _) => { try { await Turn(); } catch (Exception e) { Log.Write("update", e); } }; tm.Start(); }
    public static void End() { tm?.Stop(); tm = null; }
    static async Task Turn() {
        if (!S.AltTold && N.CanSay && !Study.On && !Native.FullScreenApp()) { S.AltTold = true; Cfg.Save(); if (!S.Alt) { N.Alert("stack", Ui.AC, "New Alt+Tab", "See all your windows", "Turn on", () => { S.Alt = true; Cfg.Save(); Extras.Apply(); Switcher.Demo(); }, "Later", null, 20); return; } }
        if (!S.GlassTold && N.CanSay && !Study.On && !Native.FullScreenApp()) { S.GlassTold = true; Cfg.Save(); if (S.Surface != Notch.GlassAt && Frost.Can) { N.Alert("palette", Ui.AC, "New look: Glass", "Blurs what is behind it", "Try it", () => { S.Surface = Notch.GlassAt; Cfg.Save(); N.Look(); Extras.Theme(); }, "Later", null, 20); return; } }
        if (!S.Updates || busy) return; if (next == null && Math.Abs((DateTime.UtcNow - S.UpdateAt).TotalHours) >= 24) { S.UpdateAt = DateTime.UtcNow; Cfg.Save(); await Look(); }
        /* never in the middle of studying, a game or something else that is being said */ if (next != null && (!asked || DateTime.UtcNow > askAt) && N.CanSay && !Study.On && !Native.FullScreenApp()) Offer();
    }
    static void Offer() { asked = true; askAt = DateTime.UtcNow.AddHours(24); N.Alert("down", Ui.AC, "Update available", next.Same ? "Fixes for " + next.V : "Version " + next.V, "Update", () => _ = Get(), "Later", null, 20); }
    /// <summary>The button in the settings.</summary>
    public static async void Now() { if (busy) return; S.UpdateAt = DateTime.UtcNow; Cfg.Save(); bool ok = await Look(); if (next != null) Offer(); else N.Alert(ok ? "check" : "globe", ok ? Ui.GRN : Ui.C("#5a5f63"), ok ? "You have the newest version" : "Could not check", ok ? "Version " + Mine : "Look at your internet and try again", seconds: 3.5); }
    /// <summary>Asks GitHub for the newest release. False when it could not be asked.</summary>
    static async Task<bool> Look() {
        busy = true; try {
            using var q = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/repos/" + Repo + "/releases/latest"); q.Headers.TryAddWithoutValidation("User-Agent", "NOTCHBOOK/" + Mine); q.Headers.TryAddWithoutValidation("Accept", "application/vnd.github+json"); using var r = await Web.H.SendAsync(q); if (!r.IsSuccessStatusCode) return false; using var j = JsonDocument.Parse(await r.Content.ReadAsStringAsync()); next = Read(j.RootElement, Mine); return true;
        } catch (Exception e) { Log.Write("update check", e); return false; } finally { busy = false; }
    }
    static Found Read(JsonElement e, Version mine) {
        string Str(JsonElement x, string k) => x.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : ""; if (!Version.TryParse(Str(e, "tag_name").TrimStart('v', 'V'), out var t)) return null; t = new(t.Major, t.Minor, Math.Max(0, t.Build)); bool same = t == mine; string from = ""; DateTime when = default; if (same && File.Exists(Mark)) { from = File.ReadAllText(Mark).Trim(); when = File.GetLastWriteTimeUtc(Mark); } if (t < mine || same && from.Length != 64 || !e.TryGetProperty("assets", out var l) || l.ValueKind != JsonValueKind.Array) return null;
        foreach (var a in l.EnumerateArray()) { string url = Str(a, "browser_download_url"), h = Str(a, "digest"); if (Str(a, "name") != Setup || !url.StartsWith("https://github.com/" + Repo + "/releases/download/", StringComparison.OrdinalIgnoreCase) || !h.StartsWith("sha256:") || h.Length != 71 || !a.TryGetProperty("size", out var z)) continue; /* the same version can be published again with a newer file */ if (same && (from.Equals(h[7..], StringComparison.OrdinalIgnoreCase) || !DateTimeOffset.TryParse(Str(a, "updated_at"), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var put) || put.UtcDateTime <= when)) return null; return new(t, url, h[7..], z.GetInt64(), same); } return null;
    }
    static async Task Get() {
        if (busy || next == null) return; busy = true; var f = next; var dir = Path.Combine(Path.GetTempPath(), "NOTCHBOOK-Update"); var file = Path.Combine(dir, Setup); N.Alert("down", Ui.AC, "Getting the update", "About " + f.Size / 1_000_000 + " MB. You can carry on.", seconds: 4);
        try {
            Directory.CreateDirectory(dir); using (var r = await slow.GetAsync(f.Url, HttpCompletionOption.ResponseHeadersRead)) { r.EnsureSuccessStatusCode(); using var i = await r.Content.ReadAsStreamAsync(); using var o = File.Create(file); await i.CopyToAsync(o); }
            string got = await Task.Run(() => { using var s = File.OpenRead(file); return Convert.ToHexString(SHA256.HashData(s)); }); if (new FileInfo(file).Length != f.Size || !got.Equals(f.Hash, StringComparison.OrdinalIgnoreCase)) { File.Delete(file); throw new InvalidDataException("The downloaded file is not the one that was published"); }
            if (Study.On) { N.Alert("check", Ui.GRN, "The update is ready", "It installs after your session", seconds: 4); while (Study.On) await Task.Delay(5000); } /* the installer closes the notch, replaces it and starts it again */ Process.Start(new ProcessStartInfo(file) { UseShellExecute = true })?.Dispose();
        } catch (Exception e) { Log.Write("update", e); N.Alert("down", Ui.C("#d8365f"), "The update did not work", "Nothing was changed. Try again later.", seconds: 5); } finally { busy = false; }
    }
}

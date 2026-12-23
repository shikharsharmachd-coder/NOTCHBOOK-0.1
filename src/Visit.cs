using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Text.Json; using System.Text.RegularExpressions; using System.Threading.Tasks;
namespace NOTCHBOOK;
/// <summary>Takes you to an agent: the exact chat where its app has a link for that, otherwise the window it runs in.</summary>
public static class Visit {
    /// <summary>What a click does. Link opens a chat, Pid is a program whose window to bring forward, Sorry says why neither is possible.</summary>
    public record Way(string Link, int Pid, string Sorry); public static Way Last;
    static string Key(Agent a) { var m = Regex.Match(Path.GetFileNameWithoutExtension(a.Id), "[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}$"); return m.Success ? m.Value : ""; }
    static JsonDocument Json(string f) { using var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); return JsonDocument.Parse(s); }
    static string Get(JsonElement e, string k) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
    static readonly EnumerationOptions Deep = new() { RecurseSubdirectories = true, MaxRecursionDepth = 3, IgnoreInaccessible = true };

    /// <summary>The Claude app names its chats differently from the records, so the pair is looked up in the app's own chat list.</summary>
    static string ClaudeChat(string key, string home, out int pid) {
        pid = 0; var dir = Path.Combine(home, ".claude", "sessions"); if (Directory.Exists(dir)) foreach (var f in Directory.EnumerateFiles(dir, "*.json")) try { using var d = Json(f); if (Get(d.RootElement, "sessionId") != key) continue; if (d.RootElement.TryGetProperty("pid", out var p) && p.TryGetInt32(out int n)) pid = n; if (Get(d.RootElement, "hostSessionId") is var h && h.StartsWith("local_")) return h; } catch (Exception e) when (e is JsonException or IOException) { }
        var roots = new List<string> { Path.Combine(home, "AppData", "Roaming", "Claude") }; var data = Path.Combine(home, "AppData", "Local", "Claude-Data"); if (Directory.Exists(data)) roots.AddRange(Directory.GetDirectories(data));
        foreach (var r in roots.Select(r => Path.Combine(r, "claude-code-sessions")).Where(Directory.Exists)) foreach (var f in new DirectoryInfo(r).EnumerateFiles("local_*.json", Deep).OrderByDescending(f => f.LastWriteTimeUtc).Take(300)) try { using var d = Json(f.FullName); if (Get(d.RootElement, "cliSessionId") == key) return Path.GetFileNameWithoutExtension(f.Name); } catch (Exception e) when (e is JsonException or IOException) { }
        return "";
    }
    public static Way Find(Agent a, string home) {
        if (a.Own != null) return a.Link != null ? new(a.Link, 0, null) : a.Pid > 0 ? new(a.Own.Dir(), a.Pid, null) : Directory.Exists(a.Own.Dir()) ? new(a.Own.Dir(), 0, null) : new(null, 0, "Its folder is gone");
        var key = Key(a);
        if (a.Kind == "Claude") {
            var chat = ClaudeChat(key, home, out int pid); if (Regex.IsMatch(chat, "^local_[A-Za-z0-9-]{1,64}$")) return new("claude://code/continue?session=" + chat, 0, null);
            if (a.Via == "claude-vscode" && key != "") return new("vscode://anthropic.claude-code/open?session=" + key, 0, null); return pid > 0 ? new(null, pid, null) : new(null, 0, "It ran in a terminal that is closed now");
        }
        if (a.Kind == "Codex") { if (a.Via.Contains("vscode") && key != "") return new("vscode://openai.chatgpt/local/" + key, 0, null); int p = First("codex"); return p > 0 ? new(null, p, null) : new(null, 0, "Codex is not open"); }
        int g = First("Antigravity"); if (g > 0) return new(null, g, null); var exe = Path.Combine(home, "AppData", "Local", "Programs", "Antigravity", "Antigravity.exe"); return File.Exists(exe) ? new(exe, 0, null) : new(null, 0, "Antigravity is not installed or not open");
    }
    static int First(string name) { int r = 0; foreach (var p in Process.GetProcessesByName(name)) using (p) if (r == 0 || p.MainWindowHandle != IntPtr.Zero) r = p.Id; return r; }
    /// <summary>The window of a program, or of whatever it was started from: a terminal has the window, not the agent inside it.</summary>
    static IntPtr Window(int pid) {
        for (int i = 0; i < 8 && pid > 4; i++) { try { using var p = Process.GetProcessById(pid); if (p.ProcessName == "explorer") break; if (p.MainWindowHandle != IntPtr.Zero) return p.MainWindowHandle; } catch (ArgumentException) { break; } pid = Native.Parent(pid); } return IntPtr.Zero;
    }
    /// <summary>Goes there. Returns null when it worked, otherwise the reason.</summary>
    public static async Task<string> Go(Agent a, string home) {
        var (w, h) = await Task.Run(() => { var x = Find(a, home); return (x, x.Pid > 0 ? Window(x.Pid) : IntPtr.Zero); }); Last = w; if (w.Sorry != null) return w.Sorry; if (Cfg.TestDir != null || Notch.I.Testing) return null;
        if (h != IntPtr.Zero) { Native.Front(h); return null; } if (w.Link != null) { try { Process.Start(new ProcessStartInfo(w.Link) { UseShellExecute = true }); return null; } catch (Exception e) { Log.Write("visit", e); return "Its app could not be opened"; } }
        return "Its window could not be found";
    }
}

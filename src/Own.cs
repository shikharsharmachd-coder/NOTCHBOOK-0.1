using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Text; using System.Text.Json; using System.Text.RegularExpressions;
namespace NOTCHBOOK;
/// <summary>An agent the user made and added: a program, a script, or the folder it lives in.</summary>
public class MyAgent {
    public string Name { get; set; } public string Path { get; set; } public string Color { get; set; } public string Look { get; set; }
    public string Dir() => Directory.Exists(Path) ? Path : System.IO.Path.GetDirectoryName(Path) ?? "";
}
/// <summary>Reads how a program was started: its file, its command line and the folder it runs in. Only looks, never changes anything.</summary>
static class Proc {
    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr h, out uint code);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr h, out long made, out long gone, out long k, out long u);
    [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr h, IntPtr at, byte[] b, IntPtr n, out IntPtr got);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder s, ref int n);
    [DllImport("ntdll.dll")] static extern int NtQueryInformationProcess(IntPtr p, int c, IntPtr[] info, int size, out int got);
    [DllImport("kernel32.dll", EntryPoint = "K32EnumProcesses")] static extern bool EnumProcesses(int[] ids, int size, out int got);
    public static int[] Ids() { var b = new int[4096]; return EnumProcesses(b, b.Length * 4, out int n) ? b.Take(n / 4).ToArray() : Array.Empty<int>(); }
    public class Info { public int Pid; public string Exe = "", Cwd = ""; public string[] Args = Array.Empty<string>(), Full = Array.Empty<string>(); }
    static long Ptr(IntPtr h, long at) { var b = new byte[8]; return ReadProcessMemory(h, new IntPtr(at), b, 8, out _) ? BitConverter.ToInt64(b) : 0; }
    static string Text(IntPtr h, long at) { var b = new byte[16]; if (!ReadProcessMemory(h, new IntPtr(at), b, 16, out _)) return ""; int n = BitConverter.ToUInt16(b); long p = BitConverter.ToInt64(b, 8); if (n == 0 || p == 0) return ""; var t = new byte[n]; return ReadProcessMemory(h, new IntPtr(p), t, n, out _) ? Encoding.Unicode.GetString(t) : ""; }
    /// <summary>Null when Windows does not let us look, as with programs run as administrator.</summary>
    public static Info Look(int pid) {
        if (pid <= 4) return null; var h = OpenProcess(0x1000 | 0x10, false, pid); if (h == IntPtr.Zero) return null;
        try {
            var s = new StringBuilder(1024); int n = 1024; var i = new Info { Pid = pid }; if (QueryFullProcessImageName(h, 0, s, ref n)) i.Exe = s.ToString(); var b = new IntPtr[6]; if (NtQueryInformationProcess(h, 0, b, 48, out _) != 0) return i;
            long par = Ptr(h, b[1].ToInt64() + 0x20); if (par == 0) return i; i.Cwd = Text(h, par + 0x38); i.Args = Regex.Matches(Text(h, par + 0x70), "\"([^\"]*)\"|[^\\s\"]+").Select(m => m.Groups[1].Success ? m.Groups[1].Value : m.Value).Where(x => x != "").Take(60).ToArray();
            i.Full = i.Args.Skip(1).Where(x => x[0] != '-' && !x.Contains("://")).Select(x => { try { return Path.GetFullPath(x, i.Cwd != "" ? i.Cwd : @"C:\"); } catch (Exception) { return ""; } }).Where(x => x != "").ToArray(); return i;
        } finally { CloseHandle(h); }
    }
    public static IntPtr Hold(int pid) => OpenProcess(0x1000 | 0x100000, false, pid); public static void Free(IntPtr h) => CloseHandle(h);
    public static bool Over(IntPtr h, out uint code) { code = 0; if (WaitForSingleObject(h, 0) != 0) return false; GetExitCodeProcess(h, out code); return true; }
    public static DateTime Began(IntPtr h) => GetProcessTimes(h, out long m, out _, out _, out _) ? DateTime.FromFileTimeUtc(m) : DateTime.UtcNow;
}
/// <summary>Follows the agents the user added. One counts as working while it runs. If it keeps a notch.json, that says more: the step, the share done, and when a job is finished.</summary>
public class OwnWatch {
    public const string FileName = "notch.json";
    class One { public Agent A; public readonly Dictionary<int, (IntPtr H, DateTime T)> Runs = new(); public DateTime File, Ended; public bool Told; }
    readonly Dictionary<string, One> all = new(); readonly Dictionary<int, Proc.Info> seen = new();
    static readonly HashSet<string> Not = new(StringComparer.OrdinalIgnoreCase) { "explorer", "code", "cursor", "windsurf", "antigravity", "notepad", "notepad++", "devenv", "claude", "codex", "git", "conhost", "windowsterminal", "openconsole", "notchbook", "ournotch", "sublime_text", "idea64", "pycharm64", "webstorm64", "rg", "tail", "vim", "nvim" };
    static readonly HashSet<string> Shell = new(StringComparer.OrdinalIgnoreCase) { "cmd", "powershell", "pwsh", "bash", "sh", "wsl" };
    static readonly HashSet<string> Runs = new(StringComparer.OrdinalIgnoreCase) { "python", "pythonw", "python3", "py", "node", "deno", "bun", "java", "javaw", "dotnet", "ruby", "php", "uv", "go", "cargo", "tsx" };
    static bool Under(string p, string dir) => p.Length > dir.Length && p.StartsWith(dir, StringComparison.OrdinalIgnoreCase) && p[dir.Length] == '\\';
    static bool Same(string a, string b) => string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
    /// <summary>Is this program the agent at that path? Editors that merely have its files open are not.</summary>
    internal static bool Fits(Proc.Info i, string path, bool dir) {
        if (i == null || i.Exe == "") return false; if (!dir && Same(i.Exe, path)) return true; var n = Path.GetFileNameWithoutExtension(i.Exe); if (Not.Contains(n) || i.Args.Any(a => a.Contains(@"\extensions\") || a.Contains("tsserver") || a.Contains("languageserver", StringComparison.OrdinalIgnoreCase))) return false;
        if (!dir) { if (i.Full.Any(f => Same(f, path))) return true; int m = Array.IndexOf(i.Args, "-m"); return m > 0 && m + 1 < i.Args.Length && i.Cwd != "" && Same(Path.Combine(i.Cwd, i.Args[m + 1].Replace('.', '\\') + ".py"), path); }
        if (Under(i.Exe, path) && !Shell.Contains(n)) return true; if (Shell.Contains(n)) return i.Full.Any(f => Under(f, path) && Path.HasExtension(f)); return i.Full.Any(f => Under(f, path)) || Runs.Contains(n) && i.Cwd != "" && (Same(i.Cwd, path) || Under(i.Cwd, path));
    }
    public List<Agent> Read(MyAgent[] mine, List<Agent> done, DateTime since) {
        foreach (var k in all.Keys.Where(k => mine.All(m => m.Path != k)).ToArray()) { foreach (var r in all[k].Runs.Values) Proc.Free(r.H); all.Remove(k); } if (mine.Length == 0) { seen.Clear(); return new(); }
        var ids = Proc.Ids(); var now = ids.ToHashSet(); foreach (var p in seen.Keys.Where(p => !now.Contains(p)).ToArray()) seen.Remove(p); foreach (var p in ids) if (!seen.ContainsKey(p)) seen[p] = Proc.Look(p);
        var res = new List<Agent>(); foreach (var m in mine) { if (!all.TryGetValue(m.Path, out var o)) all[m.Path] = o = new One { A = new Agent { Id = "own:" + m.Path } }; o.A.Own = m; o.A.Kind = o.A.Title = m.Name; try { Step(o, m, done, since); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } res.Add(o.A); } return res;
    }
    void Step(One o, MyAgent m, List<Agent> done, DateTime since) {
        var a = o.A; var t = DateTime.UtcNow; bool dir = Directory.Exists(m.Path), had = o.Runs.Count > 0; uint code = 0; var first = DateTime.MaxValue;
        foreach (var (p, r) in o.Runs.ToArray()) if (Proc.Over(r.H, out var c)) { if (r.T < first) { first = r.T; code = c; } Proc.Free(r.H); o.Runs.Remove(p); seen.Remove(p); }
        foreach (var i in seen.Values) if (i != null && !o.Runs.ContainsKey(i.Pid) && Fits(i, m.Path, dir)) { var h = Proc.Hold(i.Pid); if (h == IntPtr.Zero) continue; if (Proc.Over(h, out _)) { Proc.Free(h); continue; } o.Runs[i.Pid] = (h, Proc.Began(h)); }
        bool on = o.Runs.Count > 0; a.Pid = on ? o.Runs.OrderBy(r => r.Value.T).First().Key : 0; if (on && !had) { a.Start(o.Runs.Values.Min(r => r.T)); a.Act = "Running"; a.Share = null; a.Link = null; o.Told = false; } if (on) a.Seen = t;
        Status(o, m, on, done); if (on && !o.Told && a.State == Doing.Working && Log(m.Dir(), a.Began) is var l and not "") a.Act = l;
        if (had && !on) { o.Ended = t; if (a.Live) { Agents.End(a, code == 0 ? Doing.Done : Doing.Stopped, t); if (code == 0) done.Add(a); } } if (!on && a.Live && t - a.Seen > TimeSpan.FromMinutes(20)) Agents.End(a, Doing.Stopped, a.Seen);
    }
    static string Str(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : ""; static double? Num(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;
    void Status(One o, MyAgent m, bool on, List<Agent> done) {
        var f = new FileInfo(Path.Combine(m.Dir(), FileName)); if (!f.Exists || f.Length > 100_000) return; var w = f.LastWriteTimeUtc; var a = o.A; if (w == o.File || w < (on ? a.Began.AddSeconds(-2) : DateTime.UtcNow.AddMinutes(-20)) || !on && w <= o.Ended) return;
        try {
            using var s = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); using var d = JsonDocument.Parse(s); var e = d.RootElement; o.File = w; if (e.ValueKind != JsonValueKind.Object || Str(e, "name") is var n && n != "" && !n.Equals(m.Name, StringComparison.OrdinalIgnoreCase)) return;
            var st = Str(e, "state").ToLowerInvariant() switch { "done" or "finished" or "completed" => Doing.Done, "waiting" => Doing.Waiting, "stopped" or "failed" or "error" => Doing.Stopped, "idle" => Doing.Idle, _ => Doing.Working }; bool live = st is Doing.Working or Doing.Waiting, was = a.Live; if (live && !was) a.Start(w); o.Told = true; a.Seen = w;
            double? dn = Num(e, "done"), tot = Num(e, "total"), pc = Num(e, "percent"); a.Share = tot > 0 && dn != null ? Math.Clamp(dn.Value / tot.Value, 0, 1) : pc != null ? Math.Clamp(pc.Value / 100, 0, 1) : null; var step = Agents.Say(Str(e, "step")); a.Act = tot > 0 && dn < tot ? $"Step {(int)dn + 1} of {(int)tot}" + (step != "" ? ": " + step : "") : step != "" ? step : "Running";
            a.Link = Uri.TryCreate(Str(e, "open"), UriKind.Absolute, out var u) && u.Scheme is "http" or "https" ? u.AbsoluteUri : null; if (live) a.State = st; else if (st == Doing.Idle) a.State = st; else if (a.State != st) { if (a.Began == default) a.Began = w; Agents.End(a, st, w); if (st == Doing.Done && was) done.Add(a); }
        } catch (JsonException) { }
    }
    /// <summary>The newest line of the newest log file next to the agent, if it is writing one.</summary>
    static string Log(string dir, DateTime from) {
        var o = new EnumerationOptions { IgnoreInaccessible = true }; var f = new[] { dir, Path.Combine(dir, "logs"), Path.Combine(dir, "log") }.Where(Directory.Exists).SelectMany(d => new DirectoryInfo(d).EnumerateFiles("*.log", o)).Where(x => x.LastWriteTimeUtc >= from.AddSeconds(-2)).OrderByDescending(x => x.LastWriteTimeUtc).FirstOrDefault(); if (f == null) return "";
        using var s = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); s.Position = Math.Max(0, s.Length - 4096); using var r = new StreamReader(s); var l = r.ReadToEnd().Split('\n').Select(x => x.Trim()).LastOrDefault(x => x != "") ?? ""; l = Regex.Replace(l, @"\x1b\[[0-9;]*m", ""); l = Regex.Replace(l, @"^[\[(]?\d{4}-\d\d-\d\d[T ]?[\d:.,]*(Z|[+-]\d\d:?\d\d)?[\])]?[\s:-]*", ""); l = Regex.Replace(l, @"^[\[(]?(DEBUG|INFO|WARN(ING)?|ERROR)[\])]?[\s:-]*", "", RegexOptions.IgnoreCase); return Agents.Say(l);
    }
    /// <summary>Why a pick can't be used, or null. A folder like the desktop would match every program started from it.</summary>
    public static string Bad(string p) {
        if (!Directory.Exists(p)) return File.Exists(p) ? null : "That file is gone"; if (Path.GetPathRoot(p) == p) return "Pick the agent's own folder, not a whole drive"; string G(Environment.SpecialFolder f) => Environment.GetFolderPath(f); var home = G(Environment.SpecialFolder.UserProfile);
        return new[] { home, Path.Combine(home, "Downloads"), G(Environment.SpecialFolder.DesktopDirectory), G(Environment.SpecialFolder.MyDocuments), G(Environment.SpecialFolder.Windows), G(Environment.SpecialFolder.ProgramFiles), G(Environment.SpecialFolder.LocalApplicationData), G(Environment.SpecialFolder.ApplicationData) }.Any(x => x != "" && (Same(x, p) || Under(x, p))) ? "Too many other things live there. Pick the agent's own folder." : null;
    }
    /// <summary>What to paste to whoever writes the agent's code.</summary>
    public static string Guide(MyAgent m) => $$"""
        Please make my agent "{{m.Name}}" report its progress to my desktop notch.

        While it works, keep this file up to date: {{Path.Combine(m.Dir(), FileName)}}
        Write it as UTF-8 JSON each time the step changes. Write to a temporary file first, then replace the old one.

        {
          "name": "{{m.Name}}",
          "state": "working",
          "step": "Reading the invoices",
          "done": 3,
          "total": 8,
          "open": "http://localhost:3000"
        }

        state: "working", "waiting" (needs an answer from me), "done" or "stopped".
        step: one short line about what it is doing now.
        done and total: steps finished and steps in all. Leave both out if the total is not known. Do not guess.
        open: optional web address to open when I click the agent.
        Set state to "done" when the job is finished, even if the program keeps running, and to "stopped" if it fails.
        Do not put passwords, keys or private data in this file.
        """;
}

using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using System.Text.Json; using System.Text.RegularExpressions; using System.Threading.Tasks;
namespace NOTCHBOOK;
public enum Doing { Idle, Working, Waiting, Done, Stopped }
/// <summary>One conversation with one agent, as far as its own record on this PC tells.</summary>
public class Agent {
    public string Id, Kind, Title = "", Folder = "", Act = "", Via = "", Link; public MyAgent Own; public int Pid; public double? Share; public Doing State; public DateTime Began, Ended, Seen; public List<(string Text, int St)> Steps = new(); internal long At; internal int Made; internal readonly Dictionary<string, int> Tasks = new(); public double Shown = -1;
    public bool Live => State is Doing.Working or Doing.Waiting; public string Name => Title != "" ? Title : Folder != "" ? Folder : Kind;
    public int Finished => Steps.Count(s => s.St == 2);
    /// <summary>Share of its own step list that is finished. Null when it has not made a list, because then nobody knows.</summary>
    public double? Part => State == Doing.Done ? 1 : Share != null ? Share : Steps.Count == 0 ? null : (double)Finished / Steps.Count;
    public string Line { get { if (State == Doing.Idle) return "Not running. Start it and it shows up here."; if (State == Doing.Done) return "Finished"; if (State == Doing.Stopped) return "Stopped before finishing"; int i = Steps.FindIndex(s => s.St == 1); if (State == Doing.Waiting) return "Waiting for your answer"; return i >= 0 ? $"Step {i + 1} of {Steps.Count}: {Steps[i].Text}" : Act != "" ? Act : "Thinking"; } }
    internal void Start(DateTime t) { State = Doing.Working; Began = t; Steps = new(); Tasks.Clear(); Act = "Thinking"; Shown = -1; }
    internal void Next() { int i = Steps.FindIndex(s => s.St == 1); if (i >= 0) Steps[i] = (Steps[i].Text, 2); i = Steps.FindIndex(s => s.St == 0); if (i >= 0) Steps[i] = (Steps[i].Text, 1); }
}
/// <summary>Follows Claude, Codex and Gemini (Antigravity) by reading the records they keep on this PC. Read only, and nothing leaves the PC.</summary>
public class Agents {
    public string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); public event Action Changed; public event Action<Agent> Finished; public List<Agent> All = new(); public DateTime Since = DateTime.UtcNow; readonly Dictionary<string, Agent> map = new(); readonly HashSet<string> off = new(); List<(string, string)> files = new(); DateTime listed; readonly OwnWatch own = new(); bool busy; string last = "";
    static readonly TimeSpan Keep = TimeSpan.FromHours(3), Quiet = TimeSpan.FromMinutes(20);
    public int Working => All.Count(a => a.Live);
    static bool Is(JsonElement e, string k, out JsonElement v) { v = default; return e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out v) && v.ValueKind != JsonValueKind.Null; }
    static string Str(JsonElement e, params string[] ks) { foreach (var k in ks) if (Is(e, k, out var v) && v.ValueKind == JsonValueKind.String) return v.GetString(); return ""; }
    /// <summary>First sentence of what an agent wrote, without markup, short enough for one line.</summary>
    public static string Say(string s) { s = Regex.Replace(s ?? "", @"```.*?(```|$)", " ", RegexOptions.Singleline); s = Regex.Replace(s, @"\[([^\]]*)\]\([^)]*\)", "$1"); s = Regex.Replace(s, @"[*`#>|_]+", ""); s = Regex.Replace(s, @"\s+", " ").Trim(); var m = Regex.Match(s, @"^.{12,}?[.!?:](?=\s|$)"); if (m.Success) s = m.Value.TrimEnd('.', ':'); return s.Length > 110 ? s[..109] + "…" : s; }
    static string Cut(string p) { try { return Path.GetFileName(p.TrimEnd('\\', '/')); } catch { return p; } }

    void Scan() {
        var l = new List<(string, string)>(); void Add(string kind, string dir, string pat, int deep, Func<string, bool> ok = null) { if (!Directory.Exists(dir)) return; try { l.AddRange(new DirectoryInfo(dir).EnumerateFiles(pat, new EnumerationOptions { RecurseSubdirectories = deep > 0, MaxRecursionDepth = deep, IgnoreInaccessible = true, AttributesToSkip = 0 }).Where(f => ok == null || ok(f.FullName)).OrderByDescending(f => f.LastWriteTimeUtc > f.CreationTimeUtc ? f.LastWriteTimeUtc : f.CreationTimeUtc).Take(40).Select(f => (kind, f.FullName))); } catch (Exception e) { Log.Write("agents", e); } }
        Add("Claude", Path.Combine(Home, ".claude", "projects"), "*.jsonl", 1); Add("Codex", Path.Combine(Home, ".codex", "sessions"), "rollout-*.jsonl", 3); Add("Gemini", Path.Combine(Home, ".gemini", "antigravity", "brain"), "transcript.jsonl", 3, f => f.EndsWith(@"\logs\transcript.jsonl")); files = l;
    }
    public async Task Poll() {
        if (busy) return; busy = true; var mine = Cfg.I.Agents.ToArray();
        try {
            var done = await Task.Run(() => Read(mine)); var now = string.Join("|", All.Select(a => a.Id + a.State + a.Line + a.Part + a.Finished + a.Name)); if (now != last) { last = now; Changed?.Invoke(); } foreach (var a in done) Finished?.Invoke(a);
        } catch (Exception e) { Log.Write("agents", e); } finally { busy = false; }
    }
    List<Agent> Read(MyAgent[] mine) {
        var now = DateTime.UtcNow; var done = new List<Agent>(); if ((now - listed).TotalSeconds > 12) { listed = now; Scan(); }
        foreach (var (kind, f) in files) {
            var i = new FileInfo(f); if (!i.Exists || now - i.LastWriteTimeUtc > Keep) continue; bool fresh = !map.TryGetValue(f, out var a); if (fresh) { a = new Agent { Id = f, Kind = kind }; if (kind == "Gemini") a.Title = "Antigravity"; if (kind == "Codex") try { First(a, f); } catch (Exception e) { Log.Write("agents", e); } }
            if (i.Length < a.At) a.At = 0; if (i.Length > a.At) { var was = a.State; try { Tail(a, f, i.Length); } catch (Exception e) { Log.Write("agents", e); } a.Seen = i.LastWriteTimeUtc; if (a.State == Doing.Done && (was != Doing.Done || fresh) && a.Ended > Since) done.Add(a); if (a.Live) off.Remove(f); } map[f] = a;
            if (kind == "Gemini") Boxes(a, f);
            if (a.Live && now - a.Seen > Quiet) { a.State = Doing.Stopped; a.Ended = a.Seen; }
        }
        foreach (var k in map.Where(k => now - k.Value.Seen > Keep).Select(k => k.Key).ToArray()) map.Remove(k);
        var mineNow = own.Read(mine, done, Since); All = map.Values.Where(a => a.State != Doing.Idle && !off.Contains(a.Id)).Concat(mineNow).OrderByDescending(a => a.Live).ThenBy(a => a.State == Doing.Idle).ThenByDescending(a => a.Live ? a.Began : a.Ended).ToList(); return done;
    }
    /// <summary>Announces the list again at the next look, for when it could not be redrawn just now.</summary>
    public void Again() => last = "";
    /// <summary>Takes finished ones off the list. Their records are not touched.</summary>
    public void Clear() { foreach (var a in All.Where(a => !a.Live)) if (a.Own != null) a.State = Doing.Idle; else off.Add(a.Id); All = All.Where(a => a.Live || a.Own != null).ToList(); last = ""; Changed?.Invoke(); }
    static FileStream Open(string f) => new(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16);
    static void First(Agent a, string f) { using var r = new StreamReader(Open(f)); var b = new char[4000]; int n = r.ReadBlock(b, 0, b.Length); var m = Regex.Match(new string(b, 0, n), "\"cwd\":\"((?:[^\"\\\\]|\\\\.)*)\""); if (m.Success) a.Folder = Cut(Regex.Unescape(m.Groups[1].Value)); m = Regex.Match(new string(b, 0, n), "\"originator\":\"([^\"]*)\""); if (m.Success) a.Via = m.Groups[1].Value; }
    static void Tail(Agent a, string f, long end) {
        const long Max = 12_000_000; using var s = Open(f); bool cut = end - a.At > Max; s.Position = cut ? end - Max : a.At; long pos = s.Position; var b = new byte[1 << 16]; var line = new MemoryStream(); int n;
        while (pos < end && (n = s.Read(b, 0, (int)Math.Min(b.Length, end - pos))) > 0) { int from = 0; for (int i = 0; i < n; i++) if (b[i] == 10) { line.Write(b, from, i - from); from = i + 1; a.At = pos + from; if (cut) cut = false; else if (line.Length is > 2 and < 4_000_000) Row(a, line.GetBuffer().AsMemory(0, (int)line.Length)); line.SetLength(0); } line.Write(b, from, n - from); pos += n; }
    }
    static void Row(Agent a, ReadOnlyMemory<byte> raw) {
        try { using var d = JsonDocument.Parse(raw); var o = d.RootElement; var ts = Str(o, "timestamp", "created_at"); var t = DateTime.TryParse(ts, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var x) ? x : DateTime.UtcNow; if (a.Kind == "Claude") Claude(a, o, t); else if (a.Kind == "Codex") Codex(a, o, t); else Gemini(a, o, t); } catch (JsonException) { }
    }
    internal static void End(Agent a, Doing s, DateTime t) { a.State = s; a.Ended = t; if (a.Began == default) a.Began = t; if (s == Doing.Done) for (int i = 0; i < a.Steps.Count; i++) a.Steps[i] = (a.Steps[i].Text, 2); }

    /* ---- Claude ---- */
    static void Claude(Agent a, JsonElement o, DateTime t) {
        var ty = Str(o, "type"); if (ty == "custom-title") { a.Title = Str(o, "customTitle"); return; } if (ty == "ai-title" && a.Title == "") { a.Title = Str(o, "aiTitle"); return; }
        if (ty is not ("user" or "assistant") || Is(o, "isSidechain", out var sc) && sc.ValueKind == JsonValueKind.True || !Is(o, "message", out var m)) return; if (Str(o, "entrypoint") is var ep and not "") a.Via = ep; if (Str(o, "cwd") is var cwd and not "") a.Folder = Cut(cwd);
        if (!Is(m, "content", out var c)) return;
        if (ty == "user") {
            if (Is(o, "isMeta", out var me) && me.ValueKind == JsonValueKind.True || Is(o, "isCompactSummary", out var cs) && cs.ValueKind == JsonValueKind.True) return; bool res = false; var tx = ""; if (c.ValueKind == JsonValueKind.String) tx = c.GetString(); else if (c.ValueKind == JsonValueKind.Array) foreach (var b in c.EnumerateArray()) { if (Str(b, "type") == "tool_result") res = true; else if (Str(b, "type") == "text") tx += Str(b, "text"); }
            if (tx.StartsWith("[Request interrupted")) { End(a, Doing.Stopped, t); return; } if (res) { if (a.State == Doing.Waiting) a.State = Doing.Working; return; } if (tx.StartsWith("<local-command") || tx.StartsWith("<command-name>")) return; if (!a.Live) a.Start(t); return;
        }
        if (Is(o, "isApiErrorMessage", out var er) && er.ValueKind == JsonValueKind.True) { End(a, Doing.Stopped, t); return; } if (!a.Live && Str(m, "stop_reason") != "end_turn") a.Start(t); if (c.ValueKind != JsonValueKind.Array) return;
        foreach (var b in c.EnumerateArray()) { var k = Str(b, "type"); if (k == "text") { var s = Say(Str(b, "text")); if (s != "") a.Act = s; } else if (k == "tool_use" && Is(b, "input", out var i)) Tool(a, Str(b, "name"), i); }
        if (Str(m, "stop_reason") == "end_turn" && a.State != Doing.Done) End(a, Doing.Done, t);
    }
    static int St(string s) => s switch { "completed" => 2, "in_progress" => 1, _ => 0 };
    static void Tool(Agent a, string n, JsonElement i) {
        if (n.EndsWith("update_plan") || n == "TodoWrite") {
            if ((Is(i, "items", out var l) || Is(i, "todos", out l) || Is(i, "plan", out l)) && l.ValueKind == JsonValueKind.Array) { a.Steps = l.EnumerateArray().Select(x => (Say(Str(x, "content", "step")), St(Str(x, "status")))).ToList(); return; }
            if (Is(i, "advance", out var ad) && ad.ValueKind == JsonValueKind.True) a.Next(); if (Is(i, "done", out var dn) && dn.ValueKind == JsonValueKind.Array) foreach (var q in dn.EnumerateArray()) if (q.TryGetInt32(out int k) && k >= 1 && k <= a.Steps.Count) a.Steps[k - 1] = (a.Steps[k - 1].Text, 2); if (Is(i, "start", out var sn) && sn.TryGetInt32(out int w) && w >= 1 && w <= a.Steps.Count) a.Steps[w - 1] = (a.Steps[w - 1].Text, 1); return;
        }
        if (n == "TaskCreate") { a.Tasks[(++a.Made).ToString()] = a.Steps.Count; a.Steps.Add((Say(Str(i, "subject")), 0)); return; } if (n == "TaskUpdate") { if (a.Tasks.TryGetValue(Str(i, "taskId"), out int k) && Str(i, "status") is var s and not "" && k < a.Steps.Count) a.Steps[k] = (a.Steps[k].Text, s == "deleted" ? 2 : St(s)); return; }
        if (n is "AskUserQuestion" or "ExitPlanMode") { a.State = Doing.Waiting; return; } if (n.StartsWith("mcp__ccd_")) return; var p = Cut(Str(i, "file_path", "path", "notebook_path")); var w2 = Str(i, "description");
        a.Act = n switch { "Edit" or "Write" or "NotebookEdit" => "Editing " + p, "Read" => "Reading " + p, "Grep" or "Glob" => "Searching the files", "WebSearch" or "WebFetch" => "Looking on the web", _ => w2 != "" ? Say(w2) : a.Act };
    }

    /* ---- Codex ---- */
    static void Codex(Agent a, JsonElement o, DateTime t) {
        if (!Is(o, "payload", out var p)) return; var k = Str(p, "type");
        switch (k) {
            case "task_started": a.Start(t); break; case "turn_aborted": End(a, Doing.Stopped, t); break; case "task_complete": End(a, Is(p, "error", out _) ? Doing.Stopped : Doing.Done, t); break;
            case "agent_message": if (Say(Str(p, "message")) is var g and not "") a.Act = g; break;
            case "item_completed": if (a.Live && Is(p, "item", out var it) && Str(it, "type") == "AgentMessage" && Is(it, "content", out var c)) { var s = c.ValueKind == JsonValueKind.String ? c.GetString() : c.ValueKind == JsonValueKind.Array ? string.Concat(c.EnumerateArray().Select(x => Str(x, "text"))) : ""; if (Say(s) is var q and not "") a.Act = q; } break;
            case "function_call": case "custom_tool_call": {
                    if (!a.Live) break; if (a.State == Doing.Waiting) a.State = Doing.Working; var n = Str(p, "name"); var x = Str(p, "arguments", "input"); if (n.StartsWith("request_user_input") || x.Contains("tools.request_user_input")) { a.State = Doing.Waiting; break; }
                    if (n == "update_plan") { try { using var d = JsonDocument.Parse(x); Tool(a, n, d.RootElement); } catch (JsonException) { } } else if (x.Contains("update_plan(")) { var l = Regex.Matches(x, @"[""']?step[""']?\s*:\s*([""'`])(.*?)\1\s*,\s*[""']?status[""']?\s*:\s*[""'`](\w+)", RegexOptions.Singleline); if (l.Count > 0) a.Steps = l.Select(m => (Say(m.Groups[2].Value), St(m.Groups[3].Value))).ToList(); }
                    else if (n == "apply_patch" || x.Contains("tools.apply_patch")) a.Act = "Editing files"; else if (x.Contains("tools.web__")) a.Act = "Looking on the web"; else if (x.Contains("image_gen")) a.Act = "Making an image"; break;
                }
            case "function_call_output": case "custom_tool_call_output": if (a.State == Doing.Waiting) a.State = Doing.Working; break;
        }
    }

    /* ---- Gemini, in Antigravity ---- */
    static void Gemini(Agent a, JsonElement o, DateTime t) {
        var k = Str(o, "type"); if (k == "USER_INPUT") { a.Start(t); return; } if (k != "PLANNER_RESPONSE") return; if (!a.Live) a.Start(t);
        if (Is(o, "tool_calls", out var l) && l.ValueKind == JsonValueKind.Array && l.GetArrayLength() > 0) { foreach (var c in l.EnumerateArray()) { var n = Str(c, "name"); Is(c, "args", out var g); if (Say(Str(g, "toolSummary", "toolAction").Trim('"')) is var s and not "") a.Act = s; else a.Act = n switch { "read_file" or "view_file" => "Reading " + Cut(Str(g, "Path", "AbsolutePath").Trim('"')), "run_command" => "Running a command", "update_focus" => a.Act, _ => n.Contains("write") || n.Contains("replace") || n.Contains("edit") ? "Editing files" : n.Contains("search") ? "Searching" : a.Act }; } }
        else if (Str(o, "content") != "") End(a, Doing.Done, t);
    }
    static void Boxes(Agent a, string f) { try { var p = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(f), @"..\..\task.md")); if (!a.Live || !File.Exists(p) || File.GetLastWriteTimeUtc(p) < a.Began) return; a.Steps = Regex.Matches(File.ReadAllText(p), @"^\s*[-*] \[([ x/X])\]\s*(.+?)\s*$", RegexOptions.Multiline).Select(m => (Say(m.Groups[2].Value), m.Groups[1].Value switch { " " => 0, "/" => 1, _ => 2 })).ToList(); } catch (IOException) { } }
}

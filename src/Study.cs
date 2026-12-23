using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Text.RegularExpressions; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Shapes; using System.Windows.Threading;
using Color = System.Windows.Media.Color; using Brushes = System.Windows.Media.Brushes; using Rectangle = System.Windows.Shapes.Rectangle; using IOPath = System.IO.Path; using Image = System.Windows.Controls.Image;
namespace NOTCHBOOK;
public class Exam { public string Name { get; set; } public DateTime On { get; set; } }
/// <summary>A class that comes round every week. Day counts from Sunday, At is "HH:mm".</summary>
public class Lesson { public string Name { get; set; } public int Day { get; set; } public string At { get; set; } }

/// <summary>Study sessions: the countdown, keeping other apps away, a rough idea of what is being worked on, hours and achievements.
/// Windows reports every change of the front window, so nothing is searched for while waiting. Window titles are only looked at, never kept or sent.</summary>
public static class Study {
    public enum St { Idle, Focus, Break }
    static Cfg S => Cfg.I; static Notch N => Notch.I;
    public static St Now { get; private set; } public static bool On => Now != St.Idle; public static double Left { get; private set; } public static double Total { get; private set; } = 1;
    /// <summary>What was left of the focus time when a short break began.</summary>
    static (double Left, double Total)? saved; public static bool Midway => saved != null;
    public static readonly Dictionary<string, double> Did = new(); static string kind; static double away, off, offRow, row; static int stopped; static bool half, near, rowSaid, warned; static long last, savedAt, nudged, checkedAt;
    static DispatcherTimer tm, bell; static readonly Queue<Action> says = new(); static readonly HashSet<string> rung = new();

    /* ---------- the countdown ---------- */
    public static string F(double sec) { int s = (int)Math.Ceiling(Math.Max(0, sec)); return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}"; }
    /// <summary>What the resting notch shows, or null when nothing runs.</summary>
    public static string Text => Now switch { St.Focus => F(Left), St.Break => "Break " + F(Left), _ => null };
    public static string Doing => Now != St.Focus ? "" : Idle() > 300 && kind != "Lectures" ? "Away" : kind ?? "Getting started";
    public static void Start() { if (Now == St.Focus) return; Did.Clear(); kind = null; away = off = offRow = row = 0; stopped = 0; half = near = rowSaid = false; saved = null; Go(St.Focus, S.StudyMin * 60, S.StudyMin * 60); N.Alert("book", Ui.AC, "Study time", S.StudyMin + " minutes. " + (S.StudyBlock ? "Other apps wait." : "Good luck."), seconds: 2.5); }
    /// <summary>A short break in the middle. Everything opens again, and the focus time goes on afterwards.</summary>
    public static void Rest(int min) { if (Now != St.Focus) return; Keep(); saved = (Left, Total); Go(St.Break, min * 60, min * 60); N.Alert("again", Ui.GRN, min + " minute break", "Every app opens again", seconds: 2.5); }
    public static void More(int min) { if (Now != St.Break) return; Left += min * 60; Total = Math.Max(Total, Left); warned = false; Told(); }
    /// <summary>Ends the break early.</summary>
    public static void Back() { if (Now != St.Break) return; if (saved is (double l, double t)) { saved = null; Go(St.Focus, l, t); } else { Now = St.Idle; Start(); } }
    public static void End() { if (!On) return; double m = Did.Values.Sum() / 60; Keep(); saved = null; Now = St.Idle; Unhook(); Told(); N.Alert("check", Ui.AC, "Study session ended", m < 1 ? "Come back any time" : Min(m) + " added to today", seconds: 2.5); }
    /// <summary>The shortcut: starts, takes a break, or goes back to work.</summary>
    public static void Flip() { if (Now == St.Idle) Start(); else if (Now == St.Focus) Rest(5); else Back(); }
    static void Go(St s, double left, double total) { Now = s; Left = left; Total = total; warned = false; last = Environment.TickCount64; seenH = IntPtr.Zero; seenT = ""; site = null; if (s == St.Focus) { Hook(); Sweep(); } else Unhook(); Clock(); Told(); }
    static void Told() { N.Size(); N.ShowClock(); if (N.IsOpen && N.Page0 == "study") N.Rebuild(); }
    static void Clock() { if (tm == null) { tm = new(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(500) }; tm.Tick += (_, _) => { try { Tick(); } catch (Exception e) { Log.Write("study", e); } }; } if (!tm.IsEnabled) { last = Environment.TickCount64; tm.Start(); } }
    static void Tick() {
        long t = Environment.TickCount64; double dt = (t - last) / 1000.0; last = t; if (dt > 5) dt = 0; /* the PC was asleep */ if (says.Count > 0 && N.CanSay) says.Dequeue()(); if (!On) { if (says.Count == 0) tm.Stop(); return; }
        Left -= dt; if (Now == St.Focus) Watch(dt, t); if (Left <= 0) { if (Now == St.Focus) Done(); else Over(); return; }
        if (Now == St.Break && !warned && Left < 60 && Total > 90) { warned = true; Say("timer", Ui.C("#f2c14e"), "1 minute left", saved != null ? "Then other apps go away" : "Then back to work"); } N.ShowClock();
    }
    static void Done() {
        Keep(); S.StudyDone++; if (stopped == 0 && off < 30 && Total >= 900) S.StudyClean++; var top = Did.OrderByDescending(d => d.Value).FirstOrDefault(); string what = top.Key == null ? "" : " Mostly " + top.Key.ToLowerInvariant() + "."; if (DateTime.Now.Hour is >= 4 and < 8) Win("early"); double m = Total / 60; saved = null;
        Go(St.Break, S.StudyBreak * 60, S.StudyBreak * 60); Badges(); Cfg.Save(); System.Media.SystemSounds.Asterisk.Play(); N.Alert("check", Ui.GRN, Math.Round(m) + " minutes done", "Break time." + what, seconds: 5);
    }
    static void Over() { System.Media.SystemSounds.Asterisk.Play(); if (saved is (double l, double t)) { saved = null; Go(St.Focus, l, t); N.Alert("book", Ui.AC, "Back to study", F(l) + " to go", seconds: 3); return; } Now = St.Idle; Told(); N.Alert("book", Ui.AC, "Break is over", "Another round?", "Start", Start, "Later", null, 20); }

    /* ---------- pop-ups ---------- */
    static readonly Random R = new(); static string One(params string[] s) => s[R.Next(s.Length)];
    static void Say(string icon, Color c, string a, string b, double sec = 3.5) { says.Enqueue(() => N.Alert(icon, c, a, b, seconds: sec)); Clock(); }
    static void Cheer(string a, string b) { if (S.StudyPop) Say("bolt", Ui.AC, a, b, 3); }
    static string Line(string k) => k switch { "Coding" => One("One function at a time", "Every bug teaches you something", "Good code is on its way"), "Reading" => One("Page by page", "What was the main idea?", "It is adding up"), "Writing" => One("Get it down, polish later", "The words are coming"), "Practice" => One("Every question counts", "Check why, not just what"), "Lectures" => One("Write down one key point", "Pause and explain it to yourself"), "Research" => One("Follow the good questions", "Note what you find"), _ => One("Keep going", "Small steps, big results", "You are doing well") };

    /* ---------- what is being worked on ---------- */
    static readonly HashSet<string> Web = Set("chrome msedge firefox brave opera vivaldi arc zen librewolf waterfox thorium chromium comet dia duckduckgo iexplore"), Songs = Set("spotify applemusic itunes amazonmusic deezer tidal foobar2000 musicbee aimp winamp jiosaavn wynk gaana cider soundcloud dopamine qqmusic youtubemusic youtubemusicdesktopapp ytmdesktop microsoft.media.player music.ui"),
        /* never in the way: screenshots, passwords, screen readers */ Tools = Set("snippingtool screenclippinghost 1password bitwarden keepass keepassxc nvda jfw widgets notchbook"),
        Code = Set("code cursor windsurf idea64 pycharm64 webstorm64 clion64 rider64 studio64 devenv eclipse sublime_text notepad++ mysqlworkbench windowsterminal powershell pwsh cmd netbeans64 insomnia postman dbeaver"), Paper = Set("winword wps et wpp excel powerpnt onenote obsidian notion notepad"), Books = Set("acrobat acrord32 sumatrapdf foxitpdfreader kindle calibre wpspdf"), Calls = Set("zoom teams ms-teams webex"), Play = Set("steam steamwebhelper epicgameslauncher discord robloxplayerbeta robloxstudiobeta riotclientservices battle.net eadesktop xboxpcapp minecraftlauncher whatsapp telegram instagram netflix primevideo");
    static HashSet<string> Set(string s) => new(s.Split(' '), StringComparer.OrdinalIgnoreCase); static string Short(string exe) => IOPath.GetFileNameWithoutExtension(exe).Replace(" ", "").Replace("-", exe.Contains("ms-teams", StringComparison.OrdinalIgnoreCase) ? "-" : "");
    static readonly HashSet<string> Fun = new(StringComparer.OrdinalIgnoreCase) { "Netflix", "Facebook", "Reddit", "X", "Twitter", "TikTok", "Twitch", "Discord", "Prime Video", "Pinterest", "Snapchat", "Crunchyroll", "Hotstar", "JioHotstar", "9GAG" };
    static readonly string[] Seps = { " - ", " | ", " \u2022 ", " / ", " : ", " \u2014 ", " \u2013 " };
    static readonly (string Kind, Regex Re)[] Topics = new[] { ("Coding", @"leetcode|github|gitlab|stack overflow|geeksforgeeks|hackerrank|codeforces|codechef|w3schools|mdn web docs|replit|jupyter|\bcolab\b"), ("Practice", @"\bquiz|mock test|practice|assignment|\bmcqs?\b|previous year|question paper"), ("Writing", @"google (docs|slides|sheets)|overleaf|\bnotion\b"), ("Lectures", @"youtube|coursera|udemy|nptel|khan academy|unacademy|\blecture|google meet|physics wallah"), ("Reading", @"\.pdf|wikipedia|documentation|\bdocs\b|arxiv|\bnotes\b|chapter") }.Select(t => (t.Item1, new Regex(t.Item2, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))).ToArray();
    /// <summary>A site that is not for studying, by the name at the start or end of the page's title, or null.</summary>
    static string Site(string title) { foreach (var p0 in title.Split(Seps, StringSplitOptions.RemoveEmptyEntries)) { var p = p0.Trim(); if (p.StartsWith('(') && p.IndexOf(") ") is > 0 and var i) p = p[(i + 2)..].Trim(); if (Fun.Contains(p)) return p; if (p.StartsWith("Instagram", StringComparison.OrdinalIgnoreCase)) return "Instagram"; if (p.StartsWith("r/")) return "Reddit"; } return null; }
    /// <summary>The kind of work a window is for. Null when it says nothing, as with music.</summary>
    static string Kind(string exe, string title) {
        var n = Short(exe); if (Songs.Contains(n) || Tools.Contains(n)) return null; if (Web.Contains(n)) { foreach (var (k, re) in Topics) if (re.IsMatch(title)) return k; return "Research"; }
        if (Code.Contains(n)) return "Coding"; if (Books.Contains(n) || title.Contains(".pdf", StringComparison.OrdinalIgnoreCase)) return "Reading"; if (Paper.Contains(n)) return "Writing"; if (Calls.Contains(n)) return "Lectures"; return System0(exe) ? null : "Other work";
    }
    static IntPtr seenH; static string seenT = "", site;
    static void Watch(double dt, long t) {
        var h = Native.GetForegroundWindow(); if (t - checkedAt > 900) { checkedAt = t; Check(h); } if (h != IntPtr.Zero && Now == St.Focus) { var ti = Wins.Title(h); if (h != seenH || ti != seenT) { seenH = h; seenT = ti; int pid = Wins.Owner(h); if (pid != Environment.ProcessId) { var exe = Wins.Exe(pid); site = Web.Contains(Short(exe)) ? Site(ti) : null; var k = Kind(exe, ti); if (k != null && k != kind) { kind = k; row = 0; } } } }
        if (Idle() > 300 && kind != "Lectures") { away += dt; return; }
        if (site != null) { off += dt; offRow += dt; if (offRow > 12 && t - nudged > 150_000) { nudged = t; Say("eye", Ui.C("#f2c14e"), site + " can wait", F(Left) + " to go", 4); } return; }
        offRow = 0; var kd = kind ?? "Other work"; Did[kd] = Did.GetValueOrDefault(kd) + dt; S.StudyLog[Key(DateTime.Today)] = S.StudyLog.GetValueOrDefault(Key(DateTime.Today)) + dt / 60; S.StudyKinds[kd] = S.StudyKinds.GetValueOrDefault(kd) + dt / 60; row += dt;
        if (!rowSaid && row > 600 && kind != null && kind != "Other work" && Left > 240) { rowSaid = true; Cheer("10 minutes of " + kind.ToLowerInvariant(), Line(kind)); } else if (!half && Total >= 1200 && Left < Total / 2) { half = true; Cheer("Halfway there", Line(kind)); } else if (!near && Total >= 900 && Left < 180) { near = true; Cheer("Last 3 minutes", "Finish strong"); }
        if (t - savedAt > 60_000) { savedAt = t; Badges(); Cfg.Save(); }
    }
    static void Keep() { savedAt = Environment.TickCount64; Badges(); Cfg.Save(); }
    [StructLayout(LayoutKind.Sequential)] struct INPUT0 { public uint N, T; } [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref INPUT0 i);
    /// <summary>Seconds since the last key or mouse move.</summary>
    static double Idle() { var i = new INPUT0 { N = 8 }; return GetLastInputInfo(ref i) ? unchecked((uint)Environment.TickCount - i.T) / 1000.0 : 0; }

    /* ---------- keeping other apps away ---------- */
    delegate void Ev(IntPtr k, uint e, IntPtr h, int o, int c, uint t, uint ms); [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr m, Ev f, int pid, uint tid, uint fl); [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr k); [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f); [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int c);
    static IntPtr hook; static readonly Ev keep = (_, _, h, o, _, _, _) => { if (o != 0) return; try { Check(h); } catch (Exception e) { Log.Write("study", e); } }; static string saidFor; static long saidAt;
    static void Hook() { if (hook == IntPtr.Zero) hook = SetWinEventHook(3, 3, IntPtr.Zero, keep, 0, 0, 2); } static void Unhook() { if (hook != IntPtr.Zero) { UnhookWinEvent(hook); hook = IntPtr.Zero; } }
    static readonly string WinDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\"; static bool System0(string exe) => exe.StartsWith(WinDir, StringComparison.OrdinalIgnoreCase);
    /// <summary>Browsers and music players, which always work.</summary>
    public static bool Always(string exe) { var n = Short(exe); return Web.Contains(n) || Songs.Contains(n) || Tools.Contains(n); }
    public static bool Picked(string exe) => S.StudyApps.Any(a => string.Equals(IOPath.GetFileName(a), IOPath.GetFileName(exe), StringComparison.OrdinalIgnoreCase));
    /// <summary>Whether an app may be used while studying. Windows itself always may, and so may what can't be identified.</summary>
    public static bool Allowed(string exe) => exe == "" || System0(exe) || Always(exe) || Picked(exe);
    static bool Allowed(IntPtr h, out string exe) { exe = ""; int pid = Wins.Owner(h); if (pid == 0 || pid == Environment.ProcessId) return true; exe = Wins.Exe(pid); return Allowed(exe); }
    /// <summary>Puts a window away if its app has to wait. It is only minimised, never closed, so nothing in it is lost.</summary>
    static void Check(IntPtr h) {
        if (Now != St.Focus || !S.StudyBlock || h == IntPtr.Zero || (Wins.Ex(h) & 0x80) != 0 || Allowed(h, out var exe)) return; var top = GetAncestor(h, 3); if (top == IntPtr.Zero) top = h; ShowWindowAsync(top, 6);
        long t = Environment.TickCount64; if (saidFor == exe && t - saidAt < 6000) return; saidFor = exe; saidAt = t; stopped++; S.StudyResist++; var n = Wins.Name(exe); bool fun = Play.Contains(Short(exe)) || Regex.IsMatch(exe, @"steamapps|epic games|riot games|roblox|xboxgames", RegexOptions.IgnoreCase);
        if (fun) N.Alert("lock", Ui.C("#d8365f"), n, "Waits " + F(Left), "Break", () => Rest(5), "OK", null, 5); else N.Alert("lock", Ui.C("#5a5f63"), n, "Needed for study?", "Allow", () => { Allow(exe); Native.Front(top); }, "No", null, 6);
    }
    public static void Allow(string exe) { if (exe != "" && !Picked(exe)) { S.StudyApps.Add(exe); Cfg.Save(); } }
    public static void Forbid(string exe) { S.StudyApps.RemoveAll(a => string.Equals(IOPath.GetFileName(a), IOPath.GetFileName(exe), StringComparison.OrdinalIgnoreCase)); Cfg.Save(); }
    /// <summary>At the start, whatever is open and has to wait goes down to the taskbar.</summary>
    static void Sweep() { if (!S.StudyBlock) return; foreach (var w in Wins.List(false)) if (!w.Min && !Allowed(w.Exe)) ShowWindowAsync(w.H, 6); }

    /* ---------- hours ---------- */
    public static string Key(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); static double Of(DateTime d) => S.StudyLog.GetValueOrDefault(Key(d));
    public static string Min(double m) { int n = (int)Math.Round(m); return n < 60 ? n + " min" : n / 60 + " h" + (n % 60 == 0 ? "" : " " + n % 60 + " min"); }
    public static double Today => Of(DateTime.Today); public static double Week { get { int back = ((int)DateTime.Today.DayOfWeek + 6) % 7; return Enumerable.Range(0, back + 1).Sum(i => Of(DateTime.Today.AddDays(-i))); } }
    /// <summary>Days in a row with ten minutes or more. Today only counts once it has them.</summary>
    public static int Streak { get { var d = DateTime.Today; if (Of(d) < 10) d = d.AddDays(-1); int n = 0; while (Of(d) >= 10) { n++; d = d.AddDays(-1); } return n; } }

    /* ---------- achievements ---------- */
    public record Badge(string Id, string Icon, string Name, string About, Func<bool> Got); static double K(string k) => S.StudyKinds.GetValueOrDefault(k); static double All => S.StudyLog.Values.Sum();
    public static readonly Badge[] Every = {
        new("first", "check", "First step", "Finish one session", () => S.StudyDone >= 1), new("clean", "eye", "Laser focus", "A session with no distraction", () => S.StudyClean >= 1), new("clean10", "eye", "Unshakeable", "10 sessions like that", () => S.StudyClean >= 10),
        new("code1", "code", "Code warrior", "1 hour of coding", () => K("Coding") >= 60), new("code10", "code", "Deep coder", "10 hours of coding", () => K("Coding") >= 600), new("solve1", "pen", "Problem solver", "1 hour of practice", () => K("Practice") >= 60),
        new("read1", "book", "Bookworm", "1 hour of reading", () => K("Reading") >= 60), new("write1", "text", "Wordsmith", "1 hour of writing", () => K("Writing") >= 60), new("watch2", "video", "Good listener", "2 hours of lectures", () => K("Lectures") >= 120),
        new("look1", "search", "Curious mind", "1 hour of research", () => K("Research") >= 60), new("early", "sun", "Early bird", "Finish before 8 am", () => false), new("done25", "stack", "Regular", "25 sessions", () => S.StudyDone >= 25),
        new("day2", "timer", "Solid day", "2 hours in one day", () => Today >= 120), new("day4", "timer", "Big day", "4 hours in one day", () => Today >= 240), new("run3", "bolt", "Warming up", "3 days in a row", () => Streak >= 3),
        new("run7", "bolt", "On fire", "7 days in a row", () => Streak >= 7), new("run30", "bolt", "Unstoppable", "30 days in a row", () => Streak >= 30), new("all50", "trophy", "Scholar", "50 hours in all", () => All >= 3000) };
    static void Win(string id) { if (S.StudyBadges.ContainsKey(id)) return; S.StudyBadges[id] = Key(DateTime.Today); var b = Every.First(x => x.Id == id); if (S.StudyPop) Say("trophy", Ui.C("#f2c14e"), b.Name, "Achievement: " + char.ToLowerInvariant(b.About[0]) + b.About[1..], 4.5); }
    static void Badges() { foreach (var b in Every) if (!S.StudyBadges.ContainsKey(b.Id) && b.Got()) Win(b.Id); }

    /* ---------- exams and classes ---------- */
    static readonly string[] Days = { "sun", "mon", "tue", "wed", "thu", "fri", "sat" }; public static string Day(int d) => CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)d);
    static int DayOf(string w) { w = w.Trim(',').ToLowerInvariant(); for (int i = 0; i < 7; i++) { var full = ((DayOfWeek)i).ToString().ToLowerInvariant(); if (w == full || w == Days[i] || w.Length > 3 && full.StartsWith(w)) return i; } return -1; }
    static string Hour(string w) { var m = Regex.Match(w, @"^(\d{1,2})(?::(\d{2}))?(am|pm)?$", RegexOptions.IgnoreCase); if (!m.Success || !m.Groups[2].Success && !m.Groups[3].Success) return null; int h = int.Parse(m.Groups[1].Value), n = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 0; if (m.Groups[3].Success) { if (h is < 1 or > 12) return null; h = h % 12 + (m.Groups[3].Value.ToLowerInvariant() == "pm" ? 12 : 0); } return h > 23 || n > 59 ? null : $"{h:00}:{n:00}"; }
    static readonly string[] Dates = { "d MMM yyyy", "d MMMM yyyy", "d MMM", "d MMMM", "MMM d", "MMMM d", "d/M/yyyy", "d/M", "d-M-yyyy", "d-M" };
    /// <summary>Takes "Maths Mon Wed 10:30" as a class and "Physics 12 Jan" as an exam. False when it is neither.</summary>
    public static bool Add(string s) {
        s = Regex.Replace(s, @"(\d)\s+(am|pm)\b", "$1$2", RegexOptions.IgnoreCase); var w = s.Split(' ', StringSplitOptions.RemoveEmptyEntries); var at = w.Select(Hour).LastOrDefault(x => x != null); var ds = w.Select(DayOf).Where(d => d >= 0).Distinct().ToArray();
        if (at != null && ds.Length > 0) { var nm = string.Join(" ", w.Where(x => Hour(x) == null && DayOf(x) < 0)); if (nm == "") nm = "Class"; foreach (int d in ds) S.Classes.Add(new() { Name = nm, Day = d, At = at }); Cfg.Save(); return true; }
        for (int n = Math.Min(3, w.Length); n > 0; n--) { var tail = string.Join(" ", w[^n..]); if (!DateTime.TryParseExact(tail, Dates, CultureInfo.InvariantCulture, DateTimeStyles.None, out var on)) continue; if (on < DateTime.Today && !Regex.IsMatch(tail, @"\d{4}$")) on = on.AddYears(1); if (on < DateTime.Today) return false; var nm = string.Join(" ", w[..^n]); S.Exams.Add(new() { Name = nm == "" ? "Exam" : nm, On = on }); Cfg.Save(); return true; } return false;
    }
    public static DateTime Next(Lesson l) { var t = TimeSpan.TryParse(l.At, CultureInfo.InvariantCulture, out var v) ? v : TimeSpan.Zero; var d = DateTime.Today.AddDays((l.Day - (int)DateTime.Today.DayOfWeek + 7) % 7) + t; return d < DateTime.Now ? d.AddDays(7) : d; }
    public static string In(DateTime d) { int n = (d.Date - DateTime.Today).Days; return n <= 0 ? "today" : n == 1 ? "tomorrow" : "in " + n + " days"; }
    static void Ring() { foreach (var l in S.Classes) { var at = Next(l); double m = (at - DateTime.Now).TotalMinutes; if (m > 10 || !rung.Add(l.Name + at.ToString("s"))) continue; Say("cal", Ui.C("#2f7fd6"), l.Name, "Starts at " + at.ToShortTimeString(), 8); } }

    public static void Begin() { if (Cfg.TestDir != null) return; bell ??= new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(30) }; bell.Tick -= Bell; bell.Tick += Bell; bell.Start(); } static void Bell(object s, EventArgs e) { try { Ring(); } catch (Exception x) { Log.Write("classes", x); } }
    /// <summary>The app is closing: every other app is free again.</summary>
    public static void Quit() { Unhook(); bell?.Stop(); tm?.Stop(); if (On) { Now = St.Idle; Cfg.Save(); } }
}

/// <summary>The study page: the session, the apps that may be used, exams and classes, and achievements.</summary>
class StudyTab : Tab {
    public override double Height => 284; int view; TextBlock clock, doing, did; Rectangle bar; readonly Spring apps = Flow.New(), plan = Flow.New(), wins = Flow.New(); string note;
    static readonly string[] Views = { "Focus", "Apps", "Plan", "Awards" }; static readonly double[] Wide = { 68, 60, 58, 72 };
    public override void Build() {
        clock = doing = did = null; bar = null; T("Study", -272, 63, 17, 600); Free.Grip(C, O - 212, 47, view == 2 ? "plan" : "study"); double x = 276 - Wide.Sum() - 18; for (int i = 0; i < 4; i++) { int k = i; Ui.Btn(C, Views[i], O + x, 47, Wide[i], 32, () => { if (view == k) return; view = k; note = null; N.Rebuild(); }, view == i); x += Wide[i] + 6; }
        switch (view) { case 1: Apps1(); break; case 2: Plan(); break; case 3: Wins1(); break; default: if (Study.On) Run(); else Ready(); break; } Tick(0);
    }
    static void Round(Canvas c, string ic, double x, double y, Action a, string tip) { var k = Ui.At(c, new Card(28, 28, 14, Ui.FG, .14, a) { ToolTip = tip }, x - 14, y - 14); Ui.Ico(k.C, ic, 14, 14, 13, 1, null, 2.2); }
    void Ready() {
        var a = K(-276, 90, 300, 96, 16); void Row(string l, double y, int v, int step, int lo, int hi, Action<int> set) { Ui.Txt(a.C, l, 18, y, 14, 600); void To(int n) { set(Math.Clamp(n, lo, hi)); Cfg.Save(); N.Rebuild(); } Round(a.C, "left", 144, y, () => To(v - step), "Less"); Ui.Txt(a.C, v + " min", 212, y, 15, 600, 1, "center", 90); Round(a.C, "right", 278, y, () => To(v + step), "More"); }
        Row("Focus", 28, S.StudyMin, 5, 5, 180, v => S.StudyMin = v); Row("Break", 66, S.StudyBreak, 1, 1, 60, v => S.StudyBreak = v); Ui.Btn(C, "Start studying", O + 36, 90, 240, 46, Study.Start, true, null, null, 15);
        var ex = S.Exams.Where(e => e.On >= DateTime.Today).OrderBy(e => e.On).FirstOrDefault(); var cl = S.Classes.OrderBy(Study.Next).FirstOrDefault(); T(ex != null ? ex.Name + " exam " + Study.In(ex.On) : "Add exams and classes in Plan", 40, 154, 13, 500, .85, "left", 234); T(cl != null ? "Next: " + cl.Name + ", " + Study.Day(cl.Day) + " " + Study.Next(cl).ToShortTimeString() : S.StudyBlock ? "Browser and music keep working" : "App blocking is off", 40, 174, 13, 400, .65, "left", 234); Stats(198, 68);
    }
    void Stats(double y, double h) { var k = K(-276, y, 552, h, 16); void One(int i, string v, string l) { double x = 92 + i * 184; Ui.Txt(k.C, v, x, h / 2 - 10, 18, 700, 1, "center", 176); Ui.Txt(k.C, l, x, h / 2 + 13, 12.5, 500, .65, "center", 176); } One(0, Study.Min(Study.Today), "Today"); One(1, Study.Min(Study.Week), "This week"); int n = Study.Streak; One(2, n + (n == 1 ? " day" : " days"), "Streak"); }
    void Run() {
        bool br = Study.Now == Study.St.Break; clock = T("", -273, 118, 46, 700, 1, "left", 250); doing = T("", -270, 156, 13.5, 500, .8, "left", 300);
        if (br) { Ui.Btn(C, "Back to study", O + 20, 100, 116, 36, Study.Back, true); Ui.Btn(C, "+5 min", O + 144, 100, 70, 36, () => Study.More(5)); Ui.Btn(C, "End", O + 222, 100, 54, 36, Study.End); } else { Ui.Btn(C, "5 min break", O + 28, 100, 104, 36, () => Study.Rest(5), true); Ui.Btn(C, "10 min", O + 140, 100, 74, 36, () => Study.Rest(10)); Ui.Btn(C, "End", O + 222, 100, 54, 36, Study.End); }
        Ui.Meter(C, O - 276, 176, 552, 5, 0, Ui.AC); bar = Ui.At(C, new Rectangle { Width = 5, Height = 5, RadiusX = 2.5, RadiusY = 2.5, Fill = Ui.B(br ? Ui.GRN : Ui.AC), IsHitTestVisible = false }, O - 276, 173.5); did = T("", -270, 194, 12.5, 500, .65, "left", 545); Stats(210, 58);
    }
    void Apps1() {
        T("Browsers, music players and Windows itself always work. Click an app to allow it.", -270, 96, 12.5, 400, .7, "left", 545); var l = S.StudyApps.Concat(Wins.List(false).Select(w => w.Exe).Where(e => e != "" && !Study.Allowed(e))).GroupBy(e => IOPath.GetFileName(e).ToLowerInvariant()).Select(g => g.First()).ToArray();
        if (l.Length == 0) { Empty("lock", "No other apps are open", "Open the app you need for studying, then come back here.", 186); return; }
        Roll(apps, false, -276, 112, 552, 158, 44, 6, l.Length, i => { var e = l[i]; bool ok = Study.Picked(e); var k = K(-276, 112 + i * 44, 552, 38, 13, ok ? .16 : .07, () => { if (ok) Study.Forbid(e); else Study.Allow(e); N.Rebuild(); }); var im = Shell.Thumb(e, true); if (im != null) Ui.At(k.C, new Image { Source = im, Width = 22, Height = 22, IsHitTestVisible = false }, 12, 8); Ui.Txt(k.C, Wins.Name(e), 46, 19, 14, 600, 1, "left", 350); Ui.Txt(k.C, ok ? "Allowed" : "Waits", ok ? 512 : 534, 19, 13, 600, ok ? 1 : .55, "right", 90); if (ok) Ui.Ico(k.C, "check", 528, 19, 14, 1, Ui.GRN, 2.6); });
    }
    void Plan() {
        Ui.Input(C, "Physics 12 Jan, or Maths Mon Wed 10:30", O - 276, 90, 552, 36, s => { bool ok = Study.Add(s); note = ok ? null : "Write a name with a date, or with days and a time"; N.Typing(false); N.Rebuild(); }); if (note != null) T(note, -262, 139, 12.5, 500, 1, "left", 530, Ui.C("#ff9a8c")); double y0 = note != null ? 152 : 134;
        var l = S.Exams.Where(e => e.On >= DateTime.Today).OrderBy(e => e.On).Select(e => (Icon: "pen", e.Name, When: e.On.ToString("d MMM") + ", " + Study.In(e.On), Drop: (Action)(() => S.Exams.Remove(e)))).Concat(S.Classes.OrderBy(Study.Next).Select(c => (Icon: "cal", c.Name, When: Study.Day(c.Day) + " " + Study.Next(c).ToShortTimeString(), Drop: (Action)(() => S.Classes.Remove(c))))).ToArray(); if (l.Length == 0) { T("Exams count down. Classes remind you 10 minutes before.", 0, 200, 13.5, 400, .65, "center", 540); return; }
        Roll(plan, false, -276, y0, 552, 270 - y0, 44, 6, l.Length, i => { var r = l[i]; var k = K(-276, y0 + i * 44, 552, 38, 13, .08); Ui.Ico(k.C, r.Icon, 24, 19, 16, .85); Ui.Txt(k.C, r.Name, 46, 19, 14, 600, 1, "left", 270); Ui.Txt(k.C, r.When, 506, 19, 13, 500, .8, "right", 180); var z = Ui.At(k.C, new Card(28, 28, 14, Ui.FG, 0, () => { r.Drop(); Cfg.Save(); N.Rebuild(); }) { Fill = Brushes.Transparent, ToolTip = "Remove" }, 517, 5); Ui.Ico(z.C, "x", 14, 14, 12, .7, null, 2.2); });
    }
    void Wins1() {
        var l = Study.Every; int per = 3; Roll(wins, false, -276, 90, 552, 180, 60, 6, (l.Length + per - 1) / per, row => { for (int i = row * per; i < Math.Min(l.Length, row * per + per); i++) { var b = l[i]; bool ok = S.StudyBadges.ContainsKey(b.Id); var k = K(-276 + i % per * 186, 90 + row * 60, 180, 54, 15, ok ? .16 : .05); k.Opacity = ok ? 1 : .55; Ui.At(k.C, new Ellipse { Width = 32, Height = 32, Fill = ok ? Ui.B(Ui.C("#f2c14e")) : Ui.B(Ui.FG, .14), IsHitTestVisible = false }, 10, 11); Ui.Ico(k.C, ok ? b.Icon : "lock", 26, 27, 16, 1, ok ? Ui.DK : Ui.FG, 2); Ui.Txt(k.C, b.Name, 50, 19, 13.5, 600, 1, "left", 126); Ui.Txt(k.C, b.About, 50, 36, 11.5, 400, .75, "left", 126); } });
    }
    static void Put(TextBlock t, string s) { if (t != null && t.Text != s) t.Text = s; }
    public override void Tick(double t) { if (view != 0 || clock == null || !Study.On) return; var s = Study.F(Study.Left); if (clock.Text == s) return; clock.Text = s; Put(doing, Study.Now == Study.St.Break ? Study.Midway ? "Short break. Every app works." : "Well earned. Every app works." : "Now: " + Study.Doing); if (bar != null) bar.Width = Math.Max(5, 552 * Math.Clamp(1 - Study.Left / Study.Total, 0, 1)); Put(did, string.Join("     ", Study.Did.Where(d => d.Value >= 30).OrderByDescending(d => d.Value).Take(4).Select(d => d.Key + " " + Study.Min(d.Value / 60)))); }
}

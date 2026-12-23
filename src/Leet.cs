using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Net.Http; using System.Text; using System.Text.Json; using System.Text.RegularExpressions; using System.Threading.Tasks; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Shapes;
using Brushes = System.Windows.Media.Brushes; using Color = System.Windows.Media.Color; using Rectangle = System.Windows.Shapes.Rectangle; using IOPath = System.IO.Path;
namespace NOTCHBOOK;
/// <summary>What a public LeetCode profile shows: days with submissions, solved problems and today's question. Only the user name is sent, and only once there is one.</summary>
public static class Leet {
    public class Data { public string User { get; set; } public Dictionary<string, int> Days { get; set; } = new(); public int All { get; set; } public int Easy { get; set; } public int Medium { get; set; } public int Hard { get; set; } public string Title { get; set; } public string Link { get; set; } public string Level { get; set; } public DateTime At { get; set; } }
    static Data d; static bool busy; static DateTime tried; public static string Trouble; public static event Action Changed; static string FileName => IOPath.Combine(Cfg.Dir, "leetcode.json");
    public static string User => Cfg.I.LeetUser;
    /// <summary>The last thing LeetCode told, also from an earlier run. Null before that.</summary>
    public static Data Now { get { if (User == null) return null; if (d == null) try { if (File.Exists(FileName)) d = JsonSerializer.Deserialize<Data>(File.ReadAllText(FileName)); } catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { Log.Write("leetcode", e); } return d != null && string.Equals(d.User, User, StringComparison.OrdinalIgnoreCase) ? d : null; } }
    /// <summary>LeetCode's days begin at midnight UTC.</summary>
    public static DateTime Today => DateTime.UtcNow.Date;
    public static void Profile() { if (User != null) Sys.Open("https://leetcode.com/u/" + Uri.EscapeDataString(User) + "/"); }
    public static void Question() => Sys.Open(Now?.Link is { Length: > 1 } l && l[0] == '/' ? "https://leetcode.com" + l : "https://leetcode.com/problemset/");
    /// <summary>Takes a user name or the address of a profile. False when it is neither.</summary>
    public static bool Take(string s) { s = s.Trim().TrimEnd('/'); int i = s.LastIndexOf('/'); if (i >= 0) s = s[(i + 1)..]; if (!Regex.IsMatch(s, @"^[A-Za-z0-9_.\-]{1,60}$")) return false; Cfg.I.LeetUser = s; Cfg.Save(); d = null; Trouble = null; _ = Update(true); return true; }
    const string Ask = "query notch($u: String!, $a: Int, $b: Int) { matchedUser(username: $u) { username submitStats: submitStatsGlobal { acSubmissionNum { difficulty count } } now: userCalendar(year: $a) { submissionCalendar } before: userCalendar(year: $b) { submissionCalendar } } activeDailyCodingChallengeQuestion { link question { title difficulty } } }";
    public static async Task Update(bool now = false) {
        if (User == null || busy || Cfg.TestDir != null) return; var t = DateTime.UtcNow; if (!now && ((t - tried).TotalMinutes < 2 || Now is { } o && (t - o.At).TotalMinutes < 15)) return; busy = true; tried = t; var who = User;
        try {
            using var q = new HttpRequestMessage(HttpMethod.Post, "https://leetcode.com/graphql/") { Content = new StringContent(JsonSerializer.Serialize(new { query = Ask, variables = new { u = who, a = t.Year, b = t.Year - 1 } }), Encoding.UTF8, "application/json") }; q.Headers.TryAddWithoutValidation("Referer", "https://leetcode.com/u/" + who + "/"); q.Headers.TryAddWithoutValidation("User-Agent", "NOTCHBOOK/1.0");
            using var r = await Web.H.SendAsync(q); r.EnsureSuccessStatusCode(); using var j = JsonDocument.Parse(await r.Content.ReadAsStringAsync()); if (!Has(j.RootElement, "data", out var data) || !Has(data, "matchedUser", out var m)) { Trouble = "No profile is called " + who; return; }
            var n = new Data { User = who, At = DateTime.UtcNow }; foreach (var y in new[] { "before", "now" }) if (Has(m, y, out var c) && Has(c, "submissionCalendar", out var sc)) { using var k = JsonDocument.Parse(sc.GetString() is { Length: > 1 } z ? z : "{}"); foreach (var p in k.RootElement.EnumerateObject()) if (long.TryParse(p.Name, out var sec) && p.Value.TryGetInt32(out int cnt) && cnt > 0) n.Days[Study.Key(DateTimeOffset.FromUnixTimeSeconds(sec).UtcDateTime)] = cnt; }
            if (Has(m, "submitStats", out var st) && Has(st, "acSubmissionNum", out var l)) foreach (var e in l.EnumerateArray()) { int v = e.GetProperty("count").GetInt32(); switch (e.GetProperty("difficulty").GetString()) { case "All": n.All = v; break; case "Easy": n.Easy = v; break; case "Medium": n.Medium = v; break; case "Hard": n.Hard = v; break; } }
            if (Has(data, "activeDailyCodingChallengeQuestion", out var a)) { if (Has(a, "link", out var li)) n.Link = li.GetString(); if (Has(a, "question", out var qu)) { if (Has(qu, "title", out var ti)) n.Title = ti.GetString(); if (Has(qu, "difficulty", out var di)) n.Level = di.GetString(); } }
            if (who != User) return; d = n; Trouble = null; try { Directory.CreateDirectory(Cfg.Dir); File.WriteAllText(FileName, JsonSerializer.Serialize(n)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Write("leetcode", e); }
        } catch (Exception e) { Log.Write("leetcode", e); Trouble = "LeetCode could not be reached"; } finally { busy = false; Changed?.Invoke(); }
    }
    static bool Has(JsonElement e, string k, out JsonElement v) { v = default; return e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out v) && v.ValueKind != JsonValueKind.Null; }
}

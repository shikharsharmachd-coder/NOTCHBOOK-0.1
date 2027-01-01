using System.Linq; using System; using System.Collections.Generic; using System.IO; using System.Text.Json;
namespace NOTCHBOOK;
public class Site { public string Name { get; set; } public string Url { get; set; } public string Color { get; set; } public string Icon { get; set; } }
public class Todo { public string Text { get; set; } public bool Done { get; set; } }
public class AppLink { public string Name { get; set; } public string Path { get; set; } }
public class Call { public string Title { get; set; } public DateTime At { get; set; } public string Link { get; set; } }
public class Rule { public string Exe { get; set; } public int Do { get; set; } }
/// <summary>An app on the taskbar and in the Start menu.</summary>
public class Pin { public string Name { get; set; } public string Path { get; set; } public string Exe { get; set; } }
public class PhoneId { public string Id { get; set; } public string Name { get; set; } public DateTime Since { get; set; } }
/// <summary>Everything the notch remembers between runs. Clipboard history is deliberately not here.</summary>
public class Cfg {
    public int Shape { get; set; } public int Surface { get; set; } /// <summary>How much shines through everything: 0 is solid, 1 is clear.</summary>
    public double Clear { get; set; } = .35; public bool ClearNew { get; set; } public int Bar { get; set; } public int Vis { get; set; } public int Bg { get; set; }
    public List<Site> Sites { get; set; } = new() {
        new() { Name = "YouTube", Url = "https://youtube.com", Color = "#e02f2f", Icon = "play" }, new() { Name = "Spotify", Url = "https://open.spotify.com", Color = "#1faf55", Icon = "music" },
        new() { Name = "Gmail", Url = "https://mail.google.com", Color = "#d8653a", Icon = "mail" }, new() { Name = "GitHub", Url = "https://github.com", Color = "#5a6472", Icon = "code" },
        new() { Name = "WhatsApp", Url = "https://web.whatsapp.com", Color = "#1d9d74", Icon = "chat" } };
    public List<Todo> Todos { get; set; } = new(); public List<string> Shelf { get; set; } = new(); public List<AppLink> Apps { get; set; } = new(); public List<MyAgent> Agents { get; set; } = new(); public Dictionary<string, LookPick> Looks { get; set; } = new(); public List<string> Snippets { get; set; } = new();
    /* general */ public bool Slim { get; set; } = true; /// <summary>What opens the notch over an app: 0 resting at the top edge, 1 only the shortcut, 2 pushing against the edge.</summary>
    public int Edge { get; set; } = 2; public bool PushNew { get; set; } public int Hold { get; set; } = 1; public int OpenOn { get; set; } public int Stay { get; set; } = 1; public bool Hot { get; set; } = true; public Dictionary<string, string> Hots { get; set; } = new(); /// <summary>Whether the processor draws the notch instead of the graphics card.</summary>
    public bool Cpu { get; set; } = true; public bool CpuNew { get; set; } public bool Updates { get; set; } = true; public DateTime UpdateAt { get; set; } public int Full { get; set; } public List<Rule> Rules { get; set; } = new();
    /* appearance */ public double Top { get; set; } = 6; public int Rest { get; set; } public double Along { get; set; } public double Scale { get; set; } = 1; public double Open { get; set; } = 1; public int Motion { get; set; } = 1; public string Font { get; set; } public double Corners { get; set; } = 1;
    /* taskbar, Alt+Tab, wallpaper, phone */ public bool Task { get; set; } public int TaskStyle { get; set; } public int TaskSide { get; set; } public bool TaskPeek { get; set; } = true; public bool TaskHide { get; set; } = true; public double TaskSize { get; set; } = 1.2; public List<Pin> Pins { get; set; } public bool PinsSeen { get; set; } public bool Alt { get; set; } public bool AltTold { get; set; } /// <summary>0 ring, 2 flip, 3 roots, 4 glass.</summary>
    public int AltStyle { get; set; } = 4; public bool AltGlass { get; set; } public bool AltGames { get; set; } = true; public bool AltNew { get; set; } public string AltWho { get; set; } = "Robot"; public string AltColor { get; set; } public string AltPic { get; set; } public int AltMove { get; set; }
    public bool Wall { get; set; } public string WallFile { get; set; } public double Hue { get; set; } public double Sat { get; set; } = 100; public double Bri { get; set; } public double Con { get; set; } = 100;
    public bool Deck { get; set; } public string DeckKey { get; set; } public List<PhoneId> Phones { get; set; } = new();
    /* study */ public int StudyMin { get; set; } = 25; public int StudyBreak { get; set; } = 5; public bool StudyBlock { get; set; } = true; public bool StudyPop { get; set; } = true; public bool StudyClock { get; set; } = true; public List<string> StudyApps { get; set; } = new(); public Dictionary<string, double> StudyLog { get; set; } = new(); public Dictionary<string, double> StudyKinds { get; set; } = new(); public Dictionary<string, string> StudyBadges { get; set; } = new(); public int StudyDone { get; set; } public int StudyClean { get; set; } public int StudyResist { get; set; } public List<Exam> Exams { get; set; } = new(); public List<Lesson> Classes { get; set; } = new();
    /* outside the notch */ public string LeetUser { get; set; } public string HubUser { get; set; } public int CodeView { get; set; } public bool ShowLeet { get; set; } public bool ShowHub { get; set; } public bool CodeAsked { get; set; }
    /// <summary>The coding page is there only for those who turned on one of its two halves.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool Coding => ShowLeet || ShowHub; public List<FloatAt> Floats { get; set; } = new();
    public string City { get; set; } public double Lat { get; set; } public double Lon { get; set; }
    public string Zone { get; set; } = "Tokyo Standard Time"; public Call Next { get; set; }

    public static string TestDir; public static string Dir => TestDir ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NOTCHBOOK");
    static string FilePath => Path.Combine(Dir, "settings.json");
    static readonly JsonSerializerOptions Opt = new() { WriteIndented = true };
    public static Cfg I = new();
    public static bool ReadOnly;
    /// <summary>The app was called OurNotch before. Copies what it remembered, once, and leaves the old folder as it is.</summary>
    public static bool Inherit(string from, string to) {
        try { if (File.Exists(Path.Combine(to, "settings.json")) || !File.Exists(Path.Combine(from, "settings.json"))) return false; Directory.CreateDirectory(to); foreach (var f in Directory.GetFiles(from).Where(f => Path.GetFileName(f) != "log.txt").OrderBy(f => Path.GetFileName(f) == "settings.json")) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true); return true; } catch (Exception e) { Log.Write("old settings", e); return false; }
    }
    public static void Load() {
        if (TestDir == null) Inherit(Path.Combine(Path.GetDirectoryName(Dir), "OurNotch"), Dir);
        try { if (File.Exists(FilePath)) I = JsonSerializer.Deserialize<Cfg>(File.ReadAllText(FilePath)) ?? new(); }
        catch (Exception e) { Log.Write("settings", e); try { File.Copy(FilePath, FilePath + ".broken", true); } catch { } } I.Tidy();
    }
    /// <summary>Writes a copy without the phone key, which belongs to this PC alone.</summary>
    public static void Export(string to) { var c = JsonSerializer.Deserialize<Cfg>(JsonSerializer.Serialize(I)); c.DeckKey = null; c.Phones = new(); c.Deck = false; File.WriteAllText(to, JsonSerializer.Serialize(c, Opt)); }
    /// <summary>Takes over a copy. What was there before is kept beside the settings file.</summary>
    public static bool Import(string from) {
        Cfg c; try { using var d = JsonDocument.Parse(File.ReadAllText(from)); if (d.RootElement.ValueKind != JsonValueKind.Object || !d.RootElement.TryGetProperty("Surface", out _)) return false; c = d.Deserialize<Cfg>(); } catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { return false; } if (c == null) return false;
        try { Directory.CreateDirectory(Dir); File.WriteAllText(Path.Combine(Dir, "settings.before-restore.json"), JsonSerializer.Serialize(I, Opt)); } catch (Exception e) { Log.Write("restore", e); return false; } c.DeckKey = I.DeckKey; c.Phones = I.Phones; c.Deck = I.Deck; I = c; I.Tidy(); Save(); return true;
    }
    /// <summary>Brings values from an edited or damaged file back into range.</summary>
    public void Tidy() {
        static double R(double v, double a, double b, double d) => double.IsFinite(v) ? Math.Clamp(v, a, b) : d; Sites ??= new(); Todos ??= new(); Shelf ??= new(); Apps ??= new(); Agents ??= new(); Looks ??= new(); Snippets ??= new(); Rules ??= new(); Phones ??= new(); Hots ??= new(); Floats ??= new(); Floats.RemoveAll(x => x?.Kind == null || !double.IsFinite(x.X) || !double.IsFinite(x.Y)); StudyApps ??= new(); StudyLog ??= new(); StudyKinds ??= new(); StudyBadges ??= new(); Exams ??= new(); Classes ??= new(); StudyMin = Math.Clamp(StudyMin, 5, 180); StudyBreak = Math.Clamp(StudyBreak, 1, 60); Shape = Math.Clamp(Shape, 0, 1); Surface = Math.Clamp(Surface, 0, Notch.Surfaces.Length - 1); Bar = Math.Clamp(Bar, 0, 5); Vis = Math.Clamp(Vis, 0, 1); Bg = Math.Clamp(Bg, 0, 1); Full = Math.Clamp(Full, 0, 3); OpenOn = Math.Clamp(OpenOn, 0, 1); if (!AltGlass) { AltGlass = true; AltStyle = 4; } if (AltStyle == 1) AltStyle = 4; /* the fan is gone */ if (!ClearNew) { ClearNew = true; if (Surface == 7) { Surface = 0; Clear = .75; } else if (Surface == 8) Surface = 7; /* clearness used to be two colours among the others */ } Clear = R(Clear, 0, 1, .35); if (!CpuNew) { CpuNew = true; Cpu = true; /* was only a way out of drawing troubles before; now it is the lighter way for everyone */ } if (!PushNew) { PushNew = true; if (Edge == 0) Edge = 2; /* resting was the only way with the mouse before, and got in the way of tabs */ } Edge = Math.Clamp(Edge, 0, 2); Hold = Math.Clamp(Hold, 0, 2); if (!CodeAsked) { CodeAsked = true; ShowLeet = ShowHub = LeetUser != null || HubUser != null; /* who used the page before keeps all of it */ } Along = R(Along, -1, 1, 0); TaskSize = R(TaskSize, .85, 1.6, 1.2); Rest = Math.Clamp(Rest, 0, 1); Motion = Math.Clamp(Motion, 0, 2); TaskStyle = Math.Clamp(TaskStyle, 0, 1); TaskSide = Math.Clamp(TaskSide, 0, 2); AltStyle = Math.Clamp(AltStyle, 0, 4); AltMove = Math.Clamp(AltMove, 0, 2); AltNew = true; if (AltPic != null && (AltPic != Path.GetFileName(AltPic) || AltPic == "")) AltPic = null;
        Top = R(Top, 0, 60, 6); Scale = R(Scale, .75, 1.4, 1); Open = R(Open, .75, 1.25, 1); Corners = R(Corners, 0, 1, 1); Hue = R(Hue, -180, 180, 0); Sat = R(Sat, 0, 200, 100); Bri = R(Bri, -50, 50, 0); Con = R(Con, 50, 150, 100);
    }
    public static void Save() {
        if (ReadOnly) return;
        try { Directory.CreateDirectory(Dir); var t = FilePath + ".tmp"; File.WriteAllText(t, JsonSerializer.Serialize(I, Opt)); File.Move(t, FilePath, true); }
        catch (Exception e) { Log.Write("save", e); }
    }
}
public static class Log {
    static readonly object L = new();
    public static void Write(string where, Exception e) { try { lock (L) { Directory.CreateDirectory(Cfg.Dir); var p = Path.Combine(Cfg.Dir, "log.txt"); if (File.Exists(p) && new FileInfo(p).Length > 500_000) File.Delete(p); File.AppendAllText(p, $"{DateTime.Now:s} {where}: {e.GetType().Name}: {e.Message}\n"); } } catch { } }
}

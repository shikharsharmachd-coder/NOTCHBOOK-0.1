using System; using System.Collections.Generic; using System.Linq; using System.Runtime.InteropServices; using System.Security; using System.Text; using System.Threading; using System.Threading.Tasks;
namespace NOTCHBOOK;
/// <summary>Lists nearby Wi-Fi networks and joins one, through the Windows wireless service.</summary>
public static class Wifi {
    public record Net(string Name, byte[] Id, int Signal, bool On, bool Lock, string Saved, int Auth, int Cipher) {
        /// <summary>Home and open networks can be joined here. Work and school sign-ins need Windows' own window.</summary>
        public bool Easy => Saved != null || !Lock || Auth is 4 or 7 or 9;
    }
    [DllImport("wlanapi")] static extern uint WlanOpenHandle(uint v, IntPtr r, out uint got, out IntPtr h); [DllImport("wlanapi")] static extern uint WlanCloseHandle(IntPtr h, IntPtr r); [DllImport("wlanapi")] static extern void WlanFreeMemory(IntPtr p);
    [DllImport("wlanapi")] static extern uint WlanEnumInterfaces(IntPtr h, IntPtr r, out IntPtr l); [DllImport("wlanapi")] static extern uint WlanScan(IntPtr h, ref Guid g, IntPtr s, IntPtr i, IntPtr r); [DllImport("wlanapi")] static extern uint WlanGetAvailableNetworkList(IntPtr h, ref Guid g, uint f, IntPtr r, out IntPtr l);
    [DllImport("wlanapi", CharSet = CharSet.Unicode)] static extern uint WlanSetProfile(IntPtr h, ref Guid g, uint f, string xml, string sec, bool over, IntPtr r, out uint why); [DllImport("wlanapi", CharSet = CharSet.Unicode)] static extern uint WlanDeleteProfile(IntPtr h, ref Guid g, string name, IntPtr r); [DllImport("wlanapi")] static extern uint WlanConnect(IntPtr h, ref Guid g, ref Conn c, IntPtr r);
    [StructLayout(LayoutKind.Sequential)] struct Conn { public int Mode; [MarshalAs(UnmanagedType.LPWStr)] public string Profile; public IntPtr Ssid, Bssids; public int Type; public uint Flags; }
    public static List<Net> Nets = new(); public static uint Error; public static bool Fake;
    /// <summary>The network being joined, or null.</summary>
    public static string Joining;
    static T With<T>(Func<IntPtr, Guid, int, T> f, T none) { if (WlanOpenHandle(2, IntPtr.Zero, out _, out var h) is uint e and not 0) { Error = e; return none; } try { if (WlanEnumInterfaces(h, IntPtr.Zero, out var l) != 0) return none; Guid g; int st; try { if (Marshal.ReadInt32(l) == 0) return none; g = Marshal.PtrToStructure<Guid>(l + 8); st = Marshal.ReadInt32(l + 8 + 528); } finally { WlanFreeMemory(l); } return f(h, g, st); } finally { WlanCloseHandle(h, IntPtr.Zero); } }
    static (List<Net>, int) List(IntPtr h, Guid g, int state) {
        var r = new List<Net>(); Error = WlanGetAvailableNetworkList(h, ref g, 0, IntPtr.Zero, out var l); if (Error != 0) return (r, state);
        try { int n = Marshal.ReadInt32(l); for (int i = 0; i < n; i++) { var p = l + 8 + i * 628; int I(int o) => Marshal.ReadInt32(p + o); int len = Math.Clamp(I(512), 0, 32); if (len == 0) continue; var id = new byte[len]; Marshal.Copy(p + 516, id, 0, len); var name = Encoding.UTF8.GetString(id); var prof = Marshal.PtrToStringUni(p); if (name.All(c => c == 0) || I(556) == 0 && prof == "") continue; r.Add(new(name, id, I(604), (I(620) & 1) != 0, I(608) != 0, prof == "" ? null : prof, I(612), I(616))); } } finally { WlanFreeMemory(l); }
        return (r.GroupBy(x => x.Name).Select(x => x.OrderByDescending(q => q.On).ThenByDescending(q => q.Saved != null).ThenByDescending(q => q.Signal).First()).OrderByDescending(x => x.On).ThenByDescending(x => x.Signal / 20).ThenByDescending(x => x.Saved != null).ThenBy(x => x.Name).ToList(), state);
    }
    public static void Scan() { if (!Fake) With((h, g, _) => WlanScan(h, ref g, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero), 0u); }
    public static void Read() { if (!Fake) Nets = With((h, g, s) => List(h, g, s).Item1, new List<Net>()); }
    /// <summary>The settings record Windows stores for a network.</summary>
    public static string Profile(Net n, string pass) {
        string auth = n.Auth switch { 9 => "WPA3SAE", 4 => "WPAPSK", 10 => "OWE", _ => n.Lock ? "WPA2PSK" : "open" }, enc = n.Lock || n.Auth == 10 ? n.Cipher switch { 2 => "TKIP", 8 => "GCMP", 9 => "GCMP256", _ => "AES" } : "none"; bool raw = pass?.Length == 64 && pass.All(Uri.IsHexDigit);
        return "<?xml version=\"1.0\"?><WLANProfile xmlns=\"http://www.microsoft.com/networking/WLAN/profile/v1\"><name>" + SecurityElement.Escape(n.Name) + "</name><SSIDConfig><SSID><hex>" + Convert.ToHexString(n.Id) + "</hex></SSID></SSIDConfig><connectionType>ESS</connectionType><connectionMode>auto</connectionMode><MSM><security><authEncryption><authentication>" + auth + "</authentication><encryption>" + enc + "</encryption><useOneX>false</useOneX></authEncryption>"
            + (pass == null ? "" : "<sharedKey><keyType>" + (raw ? "networkKey" : "passPhrase") + "</keyType><protected>false</protected><keyMaterial>" + SecurityElement.Escape(pass) + "</keyMaterial></sharedKey>") + "</security></MSM></WLANProfile>";
    }
    /// <summary>Test only: asks Windows to accept a record for a made-up network and removes it at once.</summary>
    public static uint Try(Net n, string pass) => With((h, g, _) => { uint r = WlanSetProfile(h, ref g, 0, Profile(n, pass), null, false, IntPtr.Zero, out uint _); if (r == 5) r = WlanSetProfile(h, ref g, 2, Profile(n, pass), null, false, IntPtr.Zero, out uint _); if (r == 0) { uint d = WlanDeleteProfile(h, ref g, n.Name, IntPtr.Zero); if (d != 0) return 100000 + d; } return r; }, 99999u);
    public static void Sample() { Fake = true; Net M(string s, int q, bool on, bool k, string p) => new(s, Encoding.UTF8.GetBytes(s), q, on, k, p, k ? 7 : 1, k ? 4 : 0); Nets = new() { M("Home network", 96, true, true, "Home network"), M("Studio 5G", 80, false, true, "Studio 5G"), M("Upstairs", 62, false, true, null), M("Corner Cafe Guest", 50, false, false, null), M("A very long network name here ok", 44, false, true, null), M("Printer", 30, false, true, null), M("Next door", 20, false, true, null) }; }
    /// <summary>Joins a network. Returns null when connected, or what went wrong. A failed new network is not kept, and the earlier one is joined again.</summary>
    public static async Task<string> Join(Net n, string pass) {
        if (Joining != null || Fake) return null; Joining = n.Name;
        try { return await Task.Run(() => With((h, g, _) => {
            var was = List(h, g, 0).Item1.FirstOrDefault(x => x.On); string prof = n.Saved; bool made = false;
            uint Go(string p) { var c = new Conn { Profile = p, Type = 1 }; return WlanConnect(h, ref g, ref c, IntPtr.Zero); }
            if (prof == null) { var x = Profile(n, pass); uint r = WlanSetProfile(h, ref g, 0, x, null, false, IntPtr.Zero, out uint why); if (r == 5) r = WlanSetProfile(h, ref g, 2, x, null, false, IntPtr.Zero, out why); if (r != 0) { Log.Write("wifi", new Exception($"profile {r} {why}")); return n.Lock ? "Windows did not accept that password" : "Windows could not add this network"; } made = true; prof = n.Name; }
            uint e = Go(prof); if (e == 0) for (int i = 0; i < 60; i++) { Thread.Sleep(300); var (l, st) = With((_, g2, s2) => List(h, g2, s2), (new List<Net>(), 0)); if (st == 1 && l.Any(x => x.On && x.Id.AsSpan().SequenceEqual(n.Id))) return null; } else Log.Write("wifi", new Exception("connect " + e));
            if (made) WlanDeleteProfile(h, ref g, prof, IntPtr.Zero); if (was?.Saved != null && was.Name != n.Name) Go(was.Saved); return made && n.Lock ? "Check the password and try again" : "The network did not answer";
        }, "Wi-Fi is not available")); } catch (Exception e) { Log.Write("wifi", e); return "Wi-Fi did not answer"; } finally { Joining = null; }
    }
}

using System; using System.Collections.Generic; using System.Linq; using System.Runtime.InteropServices; using System.Threading.Tasks; using Windows.Devices.Bluetooth; using Windows.Devices.Enumeration;
namespace NOTCHBOOK;
/// <summary>Lists paired Bluetooth devices, connects and disconnects headphones and speakers, and pairs new devices.</summary>
public static class Blue {
    public record Dev(string Id, string Name, bool On, string Cat, Guid Box, int Battery) {
        public string Icon => Cat.Contains("Headset") || Cat.Contains("Headphone") || Cat.Contains("Audio") || Cat.Contains("Speaker") ? "head" : Cat.Contains("Phone") ? "phone" : "bt";
    }
    /// <summary>Paired devices, and new ones found nearby while looking.</summary>
    public static List<Dev> Devices = new(), Near = new(); public static bool Fake; public static readonly List<string> Did = new();
    /// <summary>The device being connected, disconnected or paired, or null.</summary>
    public static string Working; public static bool Read1;
    const string Con = "System.Devices.Aep.IsConnected", Box = "System.Devices.Aep.ContainerId", Cat = "System.Devices.Aep.Category", Bat = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2", Live = "{83DA6326-97A6-4088-9453-A1923F573B29} 15", Node = "System.Devices.ContainerId"; static readonly string[] Want = { Con, Box, Cat };
    static T Of<T>(DeviceInformation d, string k, T none) => d.Properties.TryGetValue(k, out var v) && v is T t ? t : none;
    static Dev Make(DeviceInformation d, int battery) => new(d.Id, d.Name, Of(d, Con, false), string.Join(",", Of(d, Cat, Array.Empty<string>())), Of(d, Box, Guid.Empty), battery);
    public static async Task Read() {
        if (Fake) return; var l = new List<DeviceInformation>(); foreach (var q in new[] { BluetoothDevice.GetDeviceSelectorFromPairingState(true), BluetoothLEDevice.GetDeviceSelectorFromPairingState(true) }) l.AddRange(await DeviceInformation.FindAllAsync(q, Want, DeviceInformationKind.AssociationEndpoint)); var bat = new Dictionary<Guid, int>();
        if (l.Any(d => Of(d, Con, false))) foreach (var d in await DeviceInformation.FindAllAsync("System.Devices.DeviceInstanceId:~<\"BTH\"", new[] { Bat, Live, Node }, DeviceInformationKind.Device)) if (d.Properties.TryGetValue(Bat, out var v) && v is byte p && Of(d, Live, false)) bat[Of(d, Node, Guid.Empty)] = p;
        Devices = l.Where(d => !string.IsNullOrWhiteSpace(d.Name)).Select(d => Make(d, bat.TryGetValue(Of(d, Box, Guid.Empty), out var b) ? b : -1)).GroupBy(d => d.Name).Select(g => g.OrderByDescending(d => d.On).First()).OrderByDescending(d => d.On).ThenBy(d => d.Name).ToList(); Read1 = true;
    }

    /* ---- connecting: Windows lets apps ask the audio driver of a paired device to connect or let go ---- */
    [StructLayout(LayoutKind.Sequential)] struct Key { public Guid F; public int P; } [StructLayout(LayoutKind.Sequential)] struct Var { public short T, A, B, C; public IntPtr V, W; } [StructLayout(LayoutKind.Sequential)] struct Prop { public Guid Set; public int Id, Flags; } [DllImport("ole32.dll")] static extern int PropVariantClear(ref Var v);
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEnum { [PreserveSig] int All(int flow, int states, out IColl c); [PreserveSig] int Main(int a, int b, out IDev d); [PreserveSig] int Get([MarshalAs(UnmanagedType.LPWStr)] string id, out IDev d); }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IColl { [PreserveSig] int Count(out int n); [PreserveSig] int Item(int i, out IDev d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDev { [PreserveSig] int Activate(ref Guid i, int c, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int Props(int m, out IStore s); }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IStore { [PreserveSig] int A(out int n); [PreserveSig] int B(int i, out Key k); [PreserveSig] int Get(ref Key k, out Var v); }
    [ComImport, Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ITopo { [PreserveSig] int Count(out int n); [PreserveSig] int Item(int i, out IConn c); }
    [ComImport, Guid("9c2c4058-23f5-41de-877a-df3af236a09e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IConn { [PreserveSig] int A(out int t); [PreserveSig] int B(out int f); [PreserveSig] int C(IConn c); [PreserveSig] int D(); [PreserveSig] int E(out int b); [PreserveSig] int F(out IConn c); [PreserveSig] int G([MarshalAs(UnmanagedType.LPWStr)] out string s); [PreserveSig] int Other([MarshalAs(UnmanagedType.LPWStr)] out string s); }
    [ComImport, Guid("28F54685-06FD-11D2-B27A-00A0C9223196"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IKs { [PreserveSig] int Do(ref Prop p, int n, ref int d, int dn, out int got); }
    /// <summary>The Bluetooth audio drivers that belong to one device.</summary>
    static List<IKs> Drivers(Guid box) {
        var r = new List<IKs>(); if (box == Guid.Empty) return r; var en = (IEnum)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"))); if (en.All(2, 9, out var c) != 0) return r; c.Count(out int n); var used = new HashSet<string>();
        for (int i = 0; i < n; i++) { if (c.Item(i, out var d) != 0 || d.Props(0, out var ps) != 0) continue; var k = new Key { F = new("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c"), P = 2 }; if (ps.Get(ref k, out var v) != 0) continue; bool me = v.T == 72 && v.V != IntPtr.Zero && Marshal.PtrToStructure<Guid>(v.V) == box; PropVariantClear(ref v); if (!me) continue;
            var ti = typeof(ITopo).GUID; if (d.Activate(ref ti, 23, IntPtr.Zero, out var o) != 0 || ((ITopo)o).Item(0, out var cn) != 0 || cn.Other(out var id) != 0 || !id.Contains("bth", StringComparison.OrdinalIgnoreCase) || !used.Add(id) || en.Get(id, out var kd) != 0) continue; var ki = typeof(IKs).GUID; if (kd.Activate(ref ki, 23, IntPtr.Zero, out var ko) == 0 && ko is IKs ks) r.Add(ks); } return r;
    }
    static int Tell(IKs k, int what, int flags) { var p = new Prop { Set = new("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D"), Id = what, Flags = flags }; int d = 0; int hr = k.Do(ref p, 24, ref d, 4, out _); return hr != 0 ? hr : d; }
    /// <summary>Whether the notch can connect this device by itself. Only asks the driver, changes nothing.</summary>
    public static bool Can(Dev d) => Fake || Drivers(d.Box).Any(k => (Tell(k, 0, 0x200) & 1) != 0);
    /// <summary>Connects a device, or disconnects it. Returns null when done, or what went wrong.</summary>
    public static async Task<string> Switch(Dev d) {
        if (Working != null) return null; if (Fake) { Did.Add((d.On ? "off " : "on ") + d.Name); return null; } Working = d.Name;
        try { return await Task.Run(async () => { var l = Drivers(d.Box); if (l.Count == 0) return d.On ? "Turn it off to disconnect" : "Turn it on, it connects by itself"; foreach (var k in l) Tell(k, d.On ? 1 : 0, 1);
            for (int i = 0; i < 30; i++) { await Task.Delay(400); await Read(); if (Devices.FirstOrDefault(x => x.Name == d.Name) is not { } now || now.On != d.On) return null; } return d.On ? "It did not let go" : "No answer. Is it on and nearby?"; }); } catch (Exception e) { Log.Write("bluetooth", e); return "Bluetooth did not answer"; } finally { Working = null; }
    }

    /* ---- pairing ---- */
    static readonly List<DeviceWatcher> looking = new(); static readonly Dictionary<string, DeviceInformation> found = new(); public static bool Looking { get; private set; }
    public static void Find() {
        if (Looking) return; Looking = true; if (Fake) return; lock (found) found.Clear(); Near = new(); void Tidy() { lock (found) Near = found.Values.Where(d => !string.IsNullOrWhiteSpace(d.Name) && d.Pairing.CanPair && Devices.All(x => x.Name != d.Name)).GroupBy(d => d.Name).Select(g => Make(g.First(), -1)).OrderBy(d => d.Name).ToList(); }
        try { foreach (var q in new[] { BluetoothDevice.GetDeviceSelectorFromPairingState(false), BluetoothLEDevice.GetDeviceSelectorFromPairingState(false) }) { var w = DeviceInformation.CreateWatcher(q, Want, DeviceInformationKind.AssociationEndpoint); w.Added += (_, d) => { lock (found) found[d.Id] = d; Tidy(); }; w.Updated += (_, u) => { lock (found) if (found.TryGetValue(u.Id, out var d)) d.Update(u); Tidy(); }; w.Removed += (_, u) => { lock (found) found.Remove(u.Id); Tidy(); }; w.Start(); looking.Add(w); } } catch (Exception e) { Log.Write("bluetooth", e); }
    }
    public static void Quit() { Looking = false; foreach (var w in looking) try { if (w.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted) w.Stop(); } catch (Exception e) { Log.Write("bluetooth", e); } looking.Clear(); }
    /// <summary>Pairs a new device. When both sides show a number, <paramref name="same"/> is asked whether they match.</summary>
    public static async Task<string> Pair(Dev d, Func<string, Task<bool>> same) {
        if (Working != null) return null; if (Fake) { Working = d.Name; try { bool y = await same("482 913"); if (y) Did.Add("pair " + d.Name); return y ? null : "Not paired"; } finally { Working = null; } } DeviceInformation di; lock (found) if (!found.TryGetValue(d.Id, out di)) return "It is no longer nearby"; Working = d.Name; bool other = false, no = false;
        try {
            var c = di.Pairing.Custom; async void Ask(DeviceInformationCustomPairing s, DevicePairingRequestedEventArgs a) { var df = a.GetDeferral(); try { if (a.PairingKind == DevicePairingKinds.ConfirmOnly) a.Accept(); else if (a.PairingKind == DevicePairingKinds.ConfirmPinMatch) { if (await same(a.Pin)) a.Accept(); else no = true; } else other = true; } catch (Exception e) { Log.Write("bluetooth", e); } finally { df.Complete(); } }
            c.PairingRequested += Ask; try { var r = await c.PairAsync(DevicePairingKinds.ConfirmOnly | DevicePairingKinds.ConfirmPinMatch); if (r.Status is DevicePairingResultStatus.Paired or DevicePairingResultStatus.AlreadyPaired) { await Read(); return null; } Log.Write("bluetooth", new Exception("pair " + r.Status)); return no ? "Not paired" : other || r.Status == DevicePairingResultStatus.NoSupportedProfiles ? "Pair this one in Windows settings" : "It did not pair. Try pairing mode again"; } finally { c.PairingRequested -= Ask; }
        } catch (Exception e) { Log.Write("bluetooth", e); return "It did not pair. Try pairing mode again"; } finally { Working = null; }
    }
    public static void Sample() { Fake = true; Read1 = true; Dev M(string n, bool on, string c, int b = -1) => new(n, n, on, c, Guid.Empty, b); Devices = new() { M("Studio Buds", true, "Communication.Headset.Bluetooth", 80), M("Desk speaker", false, "Audio.Speaker"), M("My phone", false, "Communication.Phone"), M("Travel mouse with a long name", false, "Input.Mouse") }; Near = new() { M("Kitchen speaker", false, "Audio.Speaker"), M("Tablet", false, "") }; }
}

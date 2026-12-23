using System; using System.Runtime.InteropServices; using System.Threading;
namespace NOTCHBOOK;
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMEnum { }
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator { [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr c); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice { [PreserveSig] int Activate([MarshalAs(UnmanagedType.LPStruct)] Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int OpenPropertyStore(int a, out IntPtr s); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); }
[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioEndpointVolume {
    [PreserveSig] int RegisterControlChangeNotify(IntPtr n); [PreserveSig] int UnregisterControlChangeNotify(IntPtr n); [PreserveSig] int GetChannelCount(out int c);
    [PreserveSig] int SetMasterVolumeLevel(float l, IntPtr g); [PreserveSig] int SetMasterVolumeLevelScalar(float l, IntPtr g); [PreserveSig] int GetMasterVolumeLevel(out float l); [PreserveSig] int GetMasterVolumeLevelScalar(out float l);
    [PreserveSig] int SetChannelVolumeLevel(uint c, float l, IntPtr g); [PreserveSig] int SetChannelVolumeLevelScalar(uint c, float l, IntPtr g); [PreserveSig] int GetChannelVolumeLevel(uint c, out float l); [PreserveSig] int GetChannelVolumeLevelScalar(uint c, out float l);
    [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, IntPtr g); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
}
[ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioMeterInformation { [PreserveSig] int GetPeakValue(out float p); }
[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioClient {
    [PreserveSig] int Initialize(int mode, int flags, long buf, long period, IntPtr fmt, IntPtr session); [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long l); [PreserveSig] int GetCurrentPadding(out uint n);
    [PreserveSig] int IsFormatSupported(int mode, IntPtr f, out IntPtr c); [PreserveSig] int GetMixFormat(out IntPtr f); [PreserveSig] int GetDevicePeriod(out long d, out long m); [PreserveSig] int Start(); [PreserveSig] int Stop(); [PreserveSig] int Reset(); [PreserveSig] int SetEventHandle(IntPtr h);
    [PreserveSig] int GetService([MarshalAs(UnmanagedType.LPStruct)] Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
}
[ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioCaptureClient { [PreserveSig] int GetBuffer(out IntPtr d, out uint n, out uint flags, out ulong a, out ulong b); [PreserveSig] int ReleaseBuffer(uint n); [PreserveSig] int GetNextPacketSize(out uint n); }

/// <summary>Volume, mute and level of the default speaker (flow 0) or microphone (flow 1).</summary>
public class Endpoint {
    readonly int flow; public Endpoint(int f) { flow = f; }
    internal static IMMDevice Device(int flow) { var e = (IMMDeviceEnumerator)new MMEnum(); return e.GetDefaultAudioEndpoint(flow, flow == 1 ? 2 : 1, out var d) == 0 ? d : null; }
    static T Get<T>(IMMDevice d) where T : class => d != null && d.Activate(typeof(T).GUID, 23, IntPtr.Zero, out var o) == 0 ? o as T : null;
    R Use<R>(Func<IAudioEndpointVolume, R> f, R none) { try { var v = Get<IAudioEndpointVolume>(Device(flow)); return v == null ? none : f(v); } catch (Exception e) { Log.Write("audio", e); return none; } }
    public bool Exists => Use(_ => true, false);
    public double Volume { get => Use(v => { v.GetMasterVolumeLevelScalar(out var f); return (double)f; }, 0); set => Use(v => v.SetMasterVolumeLevelScalar((float)Math.Clamp(value, 0, 1), IntPtr.Zero), 0); }
    public bool Mute { get => Use(v => { v.GetMute(out var m); return m; }, false); set => Use(v => v.SetMute(value, IntPtr.Zero), 0); }
    IAudioMeterInformation meter; DateTime got;
    public double Peak { get { try { if (meter == null || (DateTime.Now - got).TotalSeconds > 3) { meter = Get<IAudioMeterInformation>(Device(flow)); got = DateTime.Now; } if (meter == null) return 0; return meter.GetPeakValue(out var p) == 0 ? p : 0; } catch { meter = null; return 0; } } }
}
/// <summary>Listens to a device: speaker loopback for the visualizer, or the microphone for its level test. Nothing is stored.</summary>
public class Listener {
    public readonly double[] Bands = new double[5]; public double Level; readonly bool mic; Thread th; volatile bool run;
    public Listener(bool microphone) { mic = microphone; }
    public bool Running => run;
    public void Start() { if (run) return; run = true; th = new Thread(Loop) { IsBackground = true }; th.SetApartmentState(ApartmentState.MTA); th.Start(); }
    public void Stop() { run = false; Level = 0; Array.Clear(Bands); }
    void Loop() {
        while (run) { try { Session(); } catch (Exception e) { Log.Write("listener", e); } if (run) Thread.Sleep(1000); }
    }
    void Session() {
        var d = Endpoint.Device(mic ? 1 : 0); if (d == null) return; d.GetId(out var id);
        if (d.Activate(typeof(IAudioClient).GUID, 23, IntPtr.Zero, out var o) != 0) return; var c = (IAudioClient)o;
        if (c.GetMixFormat(out var f) != 0) return;
        int ch = Marshal.ReadInt16(f, 2), rate = Marshal.ReadInt32(f, 4), bits = Marshal.ReadInt16(f, 14);
        int hr = c.Initialize(0, mic ? 0 : 0x20000, 2_000_000, 0, f, IntPtr.Zero); Marshal.FreeCoTaskMem(f); if (hr != 0 || bits != 32) return;
        if (c.GetService(typeof(IAudioCaptureClient).GUID, out var so) != 0) return; var cap = (IAudioCaptureClient)so; c.Start();
        const int N = 1024; var ring = new float[N]; int w = 0; float[] tmp = Array.Empty<float>(); var chk = DateTime.Now; var last = DateTime.Now;
        try {
            while (run) {
                Thread.Sleep(40); bool any = false; double pk = 0;
                while (cap.GetNextPacketSize(out var n) == 0 && n > 0) {
                    if (cap.GetBuffer(out var p, out n, out var fl, out _, out _) != 0) return; int len = (int)n * ch; if (tmp.Length < len) tmp = new float[len];
                    if ((fl & 2) != 0) Array.Clear(tmp, 0, len); else Marshal.Copy(p, tmp, 0, len); cap.ReleaseBuffer(n);
                    for (int i = 0; i < len; i += ch) { float s = 0; for (int k = 0; k < ch; k++) s += tmp[i + k]; s /= ch; ring[w] = s; w = (w + 1) % N; pk = Math.Max(pk, Math.Abs(s)); } any = true; last = DateTime.Now;
                }
                if (any) { Level = Math.Max(pk, Level * .72); if (!mic) Fft(ring, w, rate); } else if ((DateTime.Now - last).TotalMilliseconds > 120) { Level *= .64; for (int i = 0; i < 5; i++) Bands[i] *= .64; }
                if ((DateTime.Now - chk).TotalSeconds > 2) { chk = DateTime.Now; var nd = Endpoint.Device(mic ? 1 : 0); if (nd == null) return; nd.GetId(out var ni); if (ni != id) return; }
            }
        } finally { c.Stop(); }
    }
    double gain = .05; double[] win, cos, sin, re, im;
    void Fft(float[] ring, int start, int rate) {
        int n = ring.Length; if (win == null) { win = new double[n]; cos = new double[n / 2]; sin = new double[n / 2]; for (int i = 0; i < n; i++) win[i] = .5 - .5 * Math.Cos(2 * Math.PI * i / n); for (int i = 0; i < n / 2; i++) { cos[i] = Math.Cos(2 * Math.PI * i / n); sin[i] = -Math.Sin(2 * Math.PI * i / n); } re = new double[n]; im = new double[n]; } Array.Clear(im);
        for (int i = 0; i < n; i++) re[i] = ring[(start + i) % n] * win[i];
        for (int i = 1, j = 0; i < n; i++) { int b = n >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) (re[i], re[j]) = (re[j], re[i]); }
        for (int len = 2; len <= n; len <<= 1) { int st = n / len; for (int i = 0; i < n; i += len) for (int k = 0; k < len / 2; k++) { double cr = cos[k * st], ci = sin[k * st]; int u = i + k, v = u + len / 2; double xr = re[v] * cr - im[v] * ci, xi = re[v] * ci + im[v] * cr; re[v] = re[u] - xr; im[v] = im[u] - xi; re[u] += xr; im[u] += xi; } }
        double[] edge = { 40, 140, 400, 1100, 3000, 9000 }, tilt = { 1, 1.5, 2.4, 4, 7 }; double top = 0; var val = new double[5];
        for (int b = 0; b < 5; b++) { int a = Math.Max(1, (int)(edge[b] * n / rate)), z = Math.Max(a + 1, (int)(edge[b + 1] * n / rate)); double m = 0; for (int i = a; i < z && i < n / 2; i++) m = Math.Max(m, Math.Sqrt(re[i] * re[i] + im[i] * im[i])); val[b] = m / n * tilt[b]; top = Math.Max(top, val[b]); }
        gain = Math.Max(.004, Math.Max(top, gain * .99));
        for (int b = 0; b < 5; b++) { double v = Math.Pow(val[b] / gain, .7); Bands[b] = v > Bands[b] ? Bands[b] + (v - Bands[b]) * .91 : Bands[b] + (v - Bands[b]) * .44; }
    }
}

using System; using System.Runtime.InteropServices;
namespace NOTCHBOOK;
/// <summary>Tells a push against the top edge of the screen from a cursor that only came to rest there. Browser tabs live at that edge, so passing by or clicking there must never count; going on upward when the cursor can go no further does.</summary>
public sealed class Push {
    DateTime came = DateTime.MaxValue, last; double sum; bool ready;
    /// <summary>How far the mouse has to be pushed, in its own steps.</summary>
    public double Need = 120;
    /// <summary>From 0 to 1: how much of the push is done.</summary>
    public double Part => Math.Clamp(sum / Need, 0, 1); public bool Full => sum >= Need;
    /// <summary>How long the cursor has been at the edge, in seconds.</summary>
    public double Rest(DateTime now) => came == DateTime.MaxValue ? 0 : (now - came).TotalSeconds;
    /// <summary>Whether a push has begun and still goes on. It began at the notch, so it counts wherever along the edge the hand carries the cursor.</summary>
    public bool Going(DateTime now) => ready && sum > 0 && (now - last).TotalSeconds < .3;
    public void Come(DateTime now) { if (came != DateTime.MaxValue) return; came = last = now; sum = 0; ready = false; }
    public void Leave() { came = DateTime.MaxValue; sum = 0; ready = false; }
    /// <summary>One report from the mouse while the cursor is at the edge. Up is negative.</summary>
    public void Move(DateTime now, int dx, int dy) {
        if (came == DateTime.MaxValue) return; double still = (now - last).TotalSeconds, here = Rest(now);
        /* a hurried flick to a tab goes on for a moment after the cursor has stopped at the edge: that is over once the hand has paused, or after half a second */ if (!ready) { if (here > .12 && still > .06 || here > .5) ready = true; else { if (dy < -1) last = now; return; } }
        /* a hand never pushes straight up: it drifts to a side and slips back a little. Only going mostly sideways, along the tabs, takes away from the push */ if (still > .5) sum = 0; if (dy < 0) { sum = Math.Max(0, sum - dy - Math.Max(0, Math.Abs(dx) + 2 * dy)); last = now; } else sum = Math.Max(0, sum - 1.5 * dy - .5 * Math.Abs(dx));
    }

    /* ---------- the mouse itself: Windows stops the cursor at the edge, but still tells how the mouse moves ---------- */
    [StructLayout(LayoutKind.Sequential)] struct DEVICE { public ushort Page, Usage; public uint Flags; public IntPtr Target; }
    [StructLayout(LayoutKind.Sequential)] struct RAW { public uint Type, Size; public IntPtr Device, W; public ushort Flags, Pad; public uint Buttons, RawButtons; public int X, Y; public uint Extra; }
    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterRawInputDevices(DEVICE[] d, uint n, uint size); [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr h, uint what, out RAW r, ref uint size, uint head);
    public const int Message = 0xFF; bool on; public bool Listening => on;
    /// <summary>Listens only while the cursor is at the edge, so a moving mouse costs nothing the rest of the day.</summary>
    public void Listen(IntPtr h, bool want) { if (want == on) return; on = want; var d = new[] { new DEVICE { Page = 1, Usage = 2, Flags = want ? 0x100u : 1u, Target = want ? h : IntPtr.Zero } }; if (!RegisterRawInputDevices(d, 1, (uint)Marshal.SizeOf<DEVICE>()) && want) { on = false; if (!told) { told = true; Log.Write("push", new System.ComponentModel.Win32Exception()); } } } static bool told;
    /// <summary>How far the mouse moved, or nothing for pens, touch and remote screens, which only say where they are.</summary>
    public static bool Read(IntPtr l, out int dx, out int dy) { dx = dy = 0; uint n = (uint)Marshal.SizeOf<RAW>(); if (GetRawInputData(l, 0x10000003, out var r, ref n, (uint)(8 + 2 * IntPtr.Size)) is 0 or uint.MaxValue || r.Type != 0 || (r.Flags & 1) != 0) return false; dx = r.X; dy = r.Y; return true; }
}

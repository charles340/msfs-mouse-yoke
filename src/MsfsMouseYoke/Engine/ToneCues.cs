using System.Runtime.InteropServices;
using MsfsMouseYoke.Core.Sound;
using MsfsMouseYoke.Native;

namespace MsfsMouseYoke.Engine;

/// <summary>A rising beep when mouse yoke turns on and a falling one when it turns off.</summary>
internal static class ToneCues
{
    // PlaySound reads the sound from memory while it plays, after the call
    // returns, so the bytes live in unmanaged memory that is never moved or freed.
    private static readonly IntPtr OnSound = Allocate(ToneWave.Build([660.0, 990.0]));
    private static readonly IntPtr OffSound = Allocate(ToneWave.Build([990.0, 660.0]));

    public static void Play(bool on) =>
        WinMm.PlaySoundW(on ? OnSound : OffSound, IntPtr.Zero, WinMm.SND_MEMORY | WinMm.SND_ASYNC | WinMm.SND_NODEFAULT);

    private static IntPtr Allocate(byte[] wav)
    {
        IntPtr memory = Marshal.AllocHGlobal(wav.Length);
        Marshal.Copy(wav, 0, memory, wav.Length);
        return memory;
    }
}

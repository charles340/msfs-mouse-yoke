namespace MsfsMouseYoke.Core.Sound;

/// <summary>
/// Builds a short WAV file in memory: a few sine beeps in a row. Used for
/// the on and off sounds, which have to be heard over the simulator when
/// it fills the screen and the on-screen indicator is hidden.
/// </summary>
public static class ToneWave
{
    public const int SampleRate = 44100;

    /// <summary>
    /// 16-bit mono PCM. Each beep fades in and out over a few milliseconds
    /// so it does not click.
    /// </summary>
    public static byte[] Build(IReadOnlyList<double> frequencies, double beepSeconds = 0.07, double gapSeconds = 0.03, double volume = 0.3)
    {
        int beepSamples = (int)(beepSeconds * SampleRate);
        int gapSamples = (int)(gapSeconds * SampleRate);
        int fadeSamples = Math.Min(beepSamples / 4, SampleRate / 200);
        int totalSamples = frequencies.Count * beepSamples + Math.Max(0, frequencies.Count - 1) * gapSamples;
        int dataBytes = totalSamples * 2;

        var wav = new byte[44 + dataBytes];
        using var writer = new BinaryWriter(new MemoryStream(wav));
        writer.Write("RIFF"u8);
        writer.Write(36 + dataBytes);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);                // fmt chunk size
        writer.Write((short)1);          // PCM
        writer.Write((short)1);          // mono
        writer.Write(SampleRate);
        writer.Write(SampleRate * 2);    // bytes per second
        writer.Write((short)2);          // bytes per sample
        writer.Write((short)16);         // bits per sample
        writer.Write("data"u8);
        writer.Write(dataBytes);

        for (int i = 0; i < frequencies.Count; i++)
        {
            if (i > 0)
            {
                for (int s = 0; s < gapSamples; s++)
                    writer.Write((short)0);
            }

            double step = 2 * Math.PI * frequencies[i] / SampleRate;
            for (int s = 0; s < beepSamples; s++)
            {
                double envelope = Math.Min(1.0, Math.Min(s, beepSamples - 1 - s) / (double)Math.Max(1, fadeSamples));
                double sample = Math.Sin(s * step) * envelope * Math.Clamp(volume, 0.0, 1.0);
                writer.Write((short)Math.Round(sample * short.MaxValue));
            }
        }
        return wav;
    }
}

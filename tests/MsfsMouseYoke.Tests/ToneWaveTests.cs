using System.Text;
using MsfsMouseYoke.Core.Sound;

namespace MsfsMouseYoke.Tests;

public class ToneWaveTests
{
    [Fact]
    public void Header_describes_16_bit_mono_pcm()
    {
        byte[] wav = ToneWave.Build([440.0]);

        Assert.Equal("RIFF", Encoding.ASCII.GetString(wav, 0, 4));
        Assert.Equal(wav.Length - 8, BitConverter.ToInt32(wav, 4));
        Assert.Equal("WAVE", Encoding.ASCII.GetString(wav, 8, 4));
        Assert.Equal(1, BitConverter.ToInt16(wav, 20));
        Assert.Equal(1, BitConverter.ToInt16(wav, 22));
        Assert.Equal(ToneWave.SampleRate, BitConverter.ToInt32(wav, 24));
        Assert.Equal(16, BitConverter.ToInt16(wav, 34));
        Assert.Equal("data", Encoding.ASCII.GetString(wav, 36, 4));
        Assert.Equal(wav.Length - 44, BitConverter.ToInt32(wav, 40));
    }

    [Fact]
    public void Length_covers_every_beep_and_the_gaps_between()
    {
        byte[] wav = ToneWave.Build([440.0, 660.0], beepSeconds: 0.1, gapSeconds: 0.05);

        int samples = (wav.Length - 44) / 2;
        Assert.Equal(2 * 4410 + 2205, samples);
    }

    [Fact]
    public void Beeps_start_and_end_silent_and_stay_under_the_volume()
    {
        byte[] wav = ToneWave.Build([1000.0], volume: 0.5);
        var samples = Enumerable.Range(0, (wav.Length - 44) / 2)
            .Select(i => BitConverter.ToInt16(wav, 44 + i * 2))
            .ToArray();

        Assert.Equal(0, samples[0]);
        Assert.Equal(0, samples[^1]);
        Assert.True(samples.Max(s => Math.Abs((int)s)) <= short.MaxValue / 2 + 1);
        Assert.True(samples.Max() > short.MaxValue / 4);
    }
}

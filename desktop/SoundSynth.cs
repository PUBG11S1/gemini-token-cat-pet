using System.IO;
using System.Media;

namespace GeminiCatPet;

/// <summary>
/// Pure in-memory 16-bit PCM WAV synthesizer for cute cat sounds (zero external files).
/// </summary>
public sealed class SoundSynth
{
    private const int SampleRate = 22050;
    public bool Enabled { get; set; } = true;
    private DateTime _lastPurr = DateTime.MinValue;
    private DateTime _lastTick = DateTime.MinValue;
    private readonly Random _rng = new();

    public void PlayMeow(string style = "soft")
    {
        if (!Enabled) return;
        double baseFreq = style == "sleepy" ? 500 : style == "excited" ? 690 : 590;
        double peakFreq = style == "sleepy" ? 660 : style == "excited" ? 960 : 840;
        double endFreq  = style == "sleepy" ? 410 : 520;
        double dur      = style == "sleepy" ? 0.48 : 0.36;

        PlayAsync(BuildWav(dur, (t, u) =>
        {
            double freq = u < 0.34
                ? Lerp(baseFreq, peakFreq, u / 0.34)
                : Lerp(peakFreq, endFreq, (u - 0.34) / 0.66);
            double env = Math.Sin(Math.PI * Math.Pow(u, 0.72));
            double phase = 2 * Math.PI * freq * t;
            double sig = 0.65 * Math.Sin(phase) + 0.25 * Math.Sin(phase * 2.01) + 0.1 * Math.Sin(phase * 3.0);
            return sig * env * 0.24;
        }));
    }

    public void PlayPurr()
    {
        if (!Enabled) return;
        if ((DateTime.UtcNow - _lastPurr).TotalMilliseconds < 320) return;
        _lastPurr = DateTime.UtcNow;

        PlayAsync(BuildWav(0.24, (t, u) =>
        {
            double freq = Lerp(112, 92, u);
            double lfo = 0.55 + 0.45 * Math.Sin(2 * Math.PI * 26 * t);
            double env = Math.Sin(Math.PI * u);
            double sig = Math.Sin(2 * Math.PI * freq * t) + 0.35 * Math.Sin(2 * Math.PI * freq * 2 * t);
            return sig * lfo * env * 0.14;
        }));
    }

    public void PlaySparkle()
    {
        if (!Enabled) return;
        double[] notes = [587.33, 739.99, 880.0, 1174.66];
        double dur = 0.36;
        PlayAsync(BuildWav(dur, (t, u) =>
        {
            double sum = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                double start = i * 0.05;
                if (t >= start)
                {
                    double lt = t - start;
                    double env = Math.Exp(-lt * 11.0);
                    sum += Math.Sin(2 * Math.PI * notes[i] * lt) * env;
                }
            }
            return sum * 0.14;
        }));
    }

    public void PlayMathTick(int tier)
    {
        if (!Enabled) return;
        int minMs = tier >= 3 ? 110 : 180;
        if ((DateTime.UtcNow - _lastTick).TotalMilliseconds < minMs) return;
        _lastTick = DateTime.UtcNow;

        double[] scale = tier >= 3
            ? [523.25, 659.25, 783.99, 987.77, 1046.5]
            : [440.0, 523.25, 659.25];
        double f = scale[_rng.Next(scale.Length)];

        PlayAsync(BuildWav(0.06, (t, u) =>
        {
            double env = (1.0 - u) * Math.Min(1.0, u * 12.0);
            return Math.Sin(2 * Math.PI * f * t) * env * 0.10;
        }));
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * Math.Clamp(t, 0, 1);

    private static byte[] BuildWav(double durationSeconds, Func<double, double, double> sampleFn)
    {
        int samples = (int)(SampleRate * durationSeconds);
        using var ms = new MemoryStream(44 + samples * 2);
        using var bw = new BinaryWriter(ms);

        // RIFF WAV header
        bw.Write("RIFF"u8.ToArray());
        bw.Write(36 + samples * 2);
        bw.Write("WAVE"u8.ToArray());
        bw.Write("fmt "u8.ToArray());
        bw.Write(16);
        bw.Write((short)1); // PCM
        bw.Write((short)1); // Mono
        bw.Write(SampleRate);
        bw.Write(SampleRate * 2);
        bw.Write((short)2);
        bw.Write((short)16);
        bw.Write("data"u8.ToArray());
        bw.Write(samples * 2);

        for (int i = 0; i < samples; i++)
        {
            double t = (double)i / SampleRate;
            double u = (double)i / Math.Max(1, samples - 1);
            double v = Math.Clamp(sampleFn(t, u), -0.95, 0.95);
            bw.Write((short)(v * short.MaxValue));
        }
        return ms.ToArray();
    }

    private static void PlayAsync(byte[] wavBytes)
    {
        Task.Run(() =>
        {
            try
            {
                using var ms = new MemoryStream(wavBytes);
                using var player = new SoundPlayer(ms);
                player.PlaySync();
            }
            catch { }
        });
    }
}

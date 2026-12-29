namespace Hunter.Sim;

/// <summary>Procedural 16-bit mono PCM synth generators for SFX and looping music.</summary>
public static class SynthWave
{
    public const int SampleRate = 22050;

    public static byte[] CreateAssaultRifleShot()
    {
        var samples = SampleRate / 16; // ~62 ms
        return Render(samples, i =>
        {
            var t = (float)i / samples;
            var freq = Lerp(660f, 220f, t);
            var env = (1f - t) * (1f - t);
            var sq = Square(2f * MathF.PI * freq * i / SampleRate);
            return sq * env * 0.35f;
        });
    }

    public static byte[] CreateHunterHit()
    {
        var samples = (int)(SampleRate * 0.18f);
        return Render(samples, i =>
        {
            var t = (float)i / samples;
            var freq = Lerp(190f, 52f, t);
            var env = MathF.Pow(1f - t, 1.5f);
            var tri = Triangle(2f * MathF.PI * freq * i / SampleRate);
            var grit = HashNoise(i) * 0.25f * (1f - t);
            return (tri * 0.8f + grit) * env * 0.55f;
        });
    }

    public static byte[] CreateEnemyHit()
    {
        var samples = (int)(SampleRate * 0.045f);
        return Render(samples, i =>
        {
            var t = (float)i / samples;
            var freq = Lerp(940f, 520f, t);
            var env = (1f - t) * (1f - t);
            return MathF.Sin(2f * MathF.PI * freq * i / SampleRate) * env * 0.32f;
        });
    }

    public static byte[] CreateEnemyKill()
    {
        var samples = (int)(SampleRate * 0.22f);
        return Render(samples, i =>
        {
            var t = (float)i / samples;
            var freq = Lerp(480f, 70f, t);
            var env = MathF.Pow(1f - t, 1.4f);
            var saw = Saw(2f * MathF.PI * freq * i / SampleRate);
            var noise = HashNoise(i * 3 + 7) * 0.4f;
            return (saw * 0.65f + noise) * env * 0.48f;
        });
    }

    /// <summary>8-second (120 BPM, 4 bars) seamless dark synthwave loop in A minor.</summary>
    public static byte[] CreateMusicLoop()
    {
        const int seconds = 8;
        var samples = SampleRate * seconds;
        // Chord roots in Hz: A1 (55), F1 (43.65), G1 (49), E1 (41.20)
        float[] bassRoots = { 55.00f, 43.65f, 49.00f, 41.20f };
        // Arp ratios per chord: root, minor/major 3rd, 5th, octave
        float[][] arpNotes =
        {
            new[] { 220.00f, 261.63f, 329.63f, 440.00f }, // Am
            new[] { 174.61f, 220.00f, 261.63f, 349.23f }, // F
            new[] { 196.00f, 246.94f, 293.66f, 392.00f }, // G
            new[] { 164.81f, 196.00f, 246.94f, 329.63f }, // Em
        };

        var bassPhase = 0f;
        var arpPhase = 0f;
        return Render(samples, i =>
        {
            var sec = (float)i / SampleRate;
            var bar = Math.Min(3, (int)(sec / 2f));
            var beatInLoop = sec * 2f; // 120 BPM = 2 beats/sec
            var beatFrac = beatInLoop - MathF.Floor(beatInLoop);
            var eighthIndex = (int)(sec * 4f);
            var eighthFrac = sec * 4f - eighthIndex;
            var sixteenthIndex = (int)(sec * 8f);
            var sixteenthFrac = sec * 8f - sixteenthIndex;

            // Driving 8th-note bassline
            var bassFreq = bassRoots[bar] * (eighthIndex % 2 == 1 ? 2f : 1f);
            bassPhase += 2f * MathF.PI * bassFreq / SampleRate;
            var bassEnv = MathF.Exp(-eighthFrac * 3.5f);
            var bass = (Saw(bassPhase) * 0.6f + MathF.Sin(bassPhase) * 0.4f) * bassEnv * 0.24f;

            // 16th-note synth arpeggio
            var arpFreq = arpNotes[bar][sixteenthIndex % 4];
            arpPhase += 2f * MathF.PI * arpFreq / SampleRate;
            var arpEnv = MathF.Exp(-sixteenthFrac * 5.0f);
            var arp = Triangle(arpPhase) * arpEnv * 0.14f;

            // Subtle quarter-note kick pulse
            var kickFreq = Lerp(110f, 42f, Math.Min(1f, beatFrac * 4f));
            var kickEnv = MathF.Exp(-beatFrac * 9.0f);
            var kick = MathF.Sin(2f * MathF.PI * kickFreq * beatFrac * 0.5f) * kickEnv * 0.22f;

            return bass + arp + kick;
        });
    }

    static byte[] Render(int samples, Func<int, float> generator)
    {
        var pcm = new byte[samples * 2];
        for (var i = 0; i < samples; i++)
        {
            var clamped = Math.Clamp(generator(i), -1f, 1f);
            var val = (short)(clamped * short.MaxValue);
            pcm[i * 2] = (byte)(val & 0xFF);
            pcm[i * 2 + 1] = (byte)((val >> 8) & 0xFF);
        }
        return pcm;
    }

    static float Lerp(float a, float b, float t) => a + (b - a) * t;
    static float Square(float phase) => MathF.Sin(phase) >= 0f ? 1f : -1f;
    static float Saw(float phase) => 2f * (phase / (2f * MathF.PI) - MathF.Floor(phase / (2f * MathF.PI) + 0.5f));
    static float Triangle(float phase) => 2f * MathF.Abs(Saw(phase)) - 1f;

    static float HashNoise(int n)
    {
        unchecked
        {
            uint x = (uint)n * 747796405u + 2891336453u;
            x = ((x >> ((int)(x >> 28) + 4)) ^ x) * 277803737u;
            x = (x >> 22) ^ x;
            return (x & 0xFFFF) / 32767.5f - 1f;
        }
    }
}

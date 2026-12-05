using Hunter.Sim;

namespace Hunter.Tests;

public class SynthWaveTests
{
    [Theory]
    [InlineData("pulse")]
    [InlineData("hunter_hit")]
    [InlineData("enemy_hit")]
    [InlineData("enemy_kill")]
    [InlineData("music")]
    public void Generated_pcm_buffers_are_valid_and_audible(string kind)
    {
        var pcm = kind switch
        {
            "pulse" => SynthWave.CreatePulseShot(),
            "hunter_hit" => SynthWave.CreateHunterHit(),
            "enemy_hit" => SynthWave.CreateEnemyHit(),
            "enemy_kill" => SynthWave.CreateEnemyKill(),
            "music" => SynthWave.CreateMusicLoop(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        Assert.NotEmpty(pcm);
        Assert.Equal(0, pcm.Length % 2);

        short maxAbs = 0;
        for (var i = 0; i < pcm.Length; i += 2)
        {
            var sample = (short)(pcm[i] | (pcm[i + 1] << 8));
            var abs = sample == short.MinValue ? short.MaxValue : Math.Abs(sample);
            if (abs > maxAbs) maxAbs = abs;
        }

        Assert.True(maxAbs > 1000, $"Expected audible signal for {kind}, got peak {maxAbs}");
    }

    [Fact]
    public void Music_loop_has_exact_8_second_length()
    {
        var pcm = SynthWave.CreateMusicLoop();
        Assert.Equal(SynthWave.SampleRate * 8 * 2, pcm.Length);
    }

    [Fact]
    public void Pulse_shot_starts_with_positive_square_half_cycle()
    {
        var pcm = SynthWave.CreatePulseShot();
        var firstSample = (short)(pcm[0] | (pcm[1] << 8));
        Assert.True(firstSample > 0, $"Expected positive initial square sample, got {firstSample}");
    }

    [Fact]
    public void Music_loop_plays_root_bass_on_first_eighth_and_octave_on_second()
    {
        var pcm = SynthWave.CreateMusicLoop();
        // First 8th-note (0..0.25s) vs second 8th-note (0.25..0.50s), skipping the initial kick transient
        var eighthSamples = SynthWave.SampleRate / 4;
        var startOffset = (int)(SynthWave.SampleRate * 0.05f);
        var windowLen = eighthSamples - startOffset;

        var first55 = GoertzelPower(pcm, startOffset, windowLen, 55f);
        var first110 = GoertzelPower(pcm, startOffset, windowLen, 110f);
        Assert.True(first55 > first110, $"Expected 55 Hz root > 110 Hz octave on first 8th, got {first55} vs {first110}");

        var second55 = GoertzelPower(pcm, eighthSamples + startOffset, windowLen, 55f);
        var second110 = GoertzelPower(pcm, eighthSamples + startOffset, windowLen, 110f);
        Assert.True(second110 > second55, $"Expected 110 Hz octave > 55 Hz root on second 8th, got {second110} vs {second55}");
    }

    static double GoertzelPower(byte[] pcm, int startSample, int count, float targetFreq)
    {
        var omega = 2.0 * Math.PI * targetFreq / SynthWave.SampleRate;
        var coeff = 2.0 * Math.Cos(omega);
        double s1 = 0, s2 = 0;
        for (var i = 0; i < count; i++)
        {
            var idx = (startSample + i) * 2;
            var sample = (short)(pcm[idx] | (pcm[idx + 1] << 8)) / 32768.0;
            var s0 = sample + coeff * s1 - s2;
            s2 = s1;
            s1 = s0;
        }
        return s1 * s1 + s2 * s2 - coeff * s1 * s2;
    }
}

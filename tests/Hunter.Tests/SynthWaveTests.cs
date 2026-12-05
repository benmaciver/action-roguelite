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
}

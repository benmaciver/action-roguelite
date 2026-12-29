using Hunter.Sim;

namespace Hunter.Tests;

public class SynthWaveTests
{
    [Theory]
    [InlineData("assault_rifle")]
    [InlineData("hunter_hit")]
    [InlineData("enemy_hit")]
    [InlineData("enemy_kill")]
    [InlineData("music")]
    public void Generated_pcm_buffers_are_valid_and_audible(string kind)
    {
        var pcm = kind switch
        {
            "assault_rifle" => SynthWave.CreateAssaultRifleShot(),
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
    public void Assault_rifle_shot_starts_with_positive_square_half_cycle()
    {
        var pcm = SynthWave.CreateAssaultRifleShot();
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

    [Theory]
    [InlineData("assault_rifle", SynthWave.SampleRate / 16, 8000, 14000)]
    [InlineData("hunter_hit", (int)(SynthWave.SampleRate * 0.18f), 12000, 24000)]
    [InlineData("enemy_hit", (int)(SynthWave.SampleRate * 0.045f), 7000, 13000)]
    [InlineData("enemy_kill", (int)(SynthWave.SampleRate * 0.22f), 11000, 22000)]
    public void Sfx_buffers_have_expected_length_bounded_peak_and_decaying_envelope(
        string kind, int expectedSamples, int minPeak, int maxPeak)
    {
        var pcm = GetSfx(kind);
        Assert.Equal(expectedSamples * 2, pcm.Length);

        var peak = PeakAbs(pcm, 0, expectedSamples);
        Assert.InRange(peak, minPeak, maxPeak);

        var quarter = expectedSamples / 4;
        var q1Rms = Rms(pcm, 0, quarter);
        var q3Rms = Rms(pcm, quarter * 2, quarter);
        var q4Rms = Rms(pcm, quarter * 3, expectedSamples - quarter * 3);
        Assert.True(q1Rms > q3Rms, $"{kind}: expected Q1 RMS ({q1Rms:F1}) > Q3 RMS ({q3Rms:F1})");
        Assert.True(q3Rms > q4Rms, $"{kind}: expected Q3 RMS ({q3Rms:F1}) > Q4 RMS ({q4Rms:F1})");

        var tailStart = (int)(expectedSamples * 0.92);
        var tailPeak = PeakAbs(pcm, tailStart, expectedSamples - tailStart);
        Assert.True(tailPeak < 1500, $"{kind}: expected decayed tail < 1500, got {tailPeak}");
    }

    [Fact]
    public void Assault_rifle_shot_sweeps_downward_with_quadratic_envelope()
    {
        var pcm = SynthWave.CreateAssaultRifleShot();
        var total = pcm.Length / 2;
        var window = (int)(total * 0.30);

        var earlyCrossings = ZeroCrossings(pcm, 0, window);
        var lateCrossings = ZeroCrossings(pcm, total - window, window);
        Assert.True(earlyCrossings >= 12, $"Expected >= 12 early zero crossings, got {earlyCrossings}");
        Assert.True(earlyCrossings > lateCrossings, $"Expected downward sweep: early {earlyCrossings} > late {lateCrossings}");

        var midPeak = PeakAbs(pcm, (int)(total * 0.45), (int)(total * 0.10));
        Assert.InRange(midPeak, 1500, 4500);
    }

    [Fact]
    public void Enemy_hit_sweeps_downward_at_high_frequency_with_quadratic_envelope()
    {
        var pcm = SynthWave.CreateEnemyHit();
        var total = pcm.Length / 2;
        var half = total / 2;

        var totalCrossings = ZeroCrossings(pcm, 0, total);
        Assert.InRange(totalCrossings, 45, 90);

        var firstHalfCrossings = ZeroCrossings(pcm, 0, half);
        var secondHalfCrossings = ZeroCrossings(pcm, half, total - half);
        Assert.True(firstHalfCrossings > secondHalfCrossings,
            $"Expected downward sweep: first half {firstHalfCrossings} > second half {secondHalfCrossings}");

        var midPeak = PeakAbs(pcm, (int)(total * 0.45), (int)(total * 0.10));
        Assert.InRange(midPeak, 1500, 4500);
    }

    [Fact]
    public void Hunter_hit_has_low_frequency_sweep_and_zero_mean_grit()
    {
        var pcm = SynthWave.CreateHunterHit();
        var total = pcm.Length / 2;
        var half = total / 2;

        var mean = MeanSample(pcm, 0, total);
        Assert.True(Math.Abs(mean) < 800, $"Expected zero-mean signal, got mean {mean:F1}");

        var lowPower = GoertzelPower(pcm, 0, half, 150f);
        var highPower = GoertzelPower(pcm, 0, half, 600f);
        Assert.True(lowPower > highPower * 4, $"Expected dominant low-frequency energy: 150Hz={lowPower:F1} vs 600Hz={highPower:F1}");

        // Grit adds sample-to-sample jitter well above a pure 190 Hz triangle (~600 PCM step)
        var meanStep = MeanAbsStep(pcm, 0, total / 4);
        Assert.True(meanStep > 1000, $"Expected noise grit step > 1000, got {meanStep:F1}");
    }

    [Fact]
    public void Hunter_hit_triangle_sweeps_through_mid_low_band_and_grit_decays()
    {
        var pcm = SynthWave.CreateHunterHit();
        var total = pcm.Length / 2;
        var half = total / 2;
        var quarter = total / 4;

        var midLowPower = GoertzelPower(pcm, 0, half, 150f);
        var subBassPower = GoertzelPower(pcm, 0, half, 30f);
        Assert.True(midLowPower > subBassPower * 2,
            $"Expected 150 Hz sweep energy > 2x 30 Hz sub-bass: 150Hz={midLowPower:F2} vs 30Hz={subBassPower:F2}");

        var q1Step = MeanAbsStep(pcm, 0, quarter);
        var q4Step = MeanAbsStep(pcm, quarter * 3, total - quarter * 3);
        Assert.True(q1Step > q4Step * 3, $"Expected grit step to decay: Q1={q1Step:F1} vs Q4={q4Step:F1}");
        Assert.True(q4Step < 400, $"Expected decayed Q4 grit step < 400, got {q4Step:F1}");
    }

    [Fact]
    public void Enemy_kill_has_downward_sweep_and_zero_mean_noise()
    {
        var pcm = SynthWave.CreateEnemyKill();
        var total = pcm.Length / 2;
        var quarter = total / 4;

        var mean = MeanSample(pcm, 0, total);
        Assert.True(Math.Abs(mean) < 800, $"Expected zero-mean signal, got mean {mean:F1}");

        var q1Power350 = GoertzelPower(pcm, 0, quarter, 350f);
        var q3Power350 = GoertzelPower(pcm, quarter * 2, quarter, 350f);
        Assert.True(q1Power350 > q3Power350, $"Expected 350 Hz energy to sweep away: Q1={q1Power350:F1} vs Q3={q3Power350:F1}");

        var meanStep = MeanAbsStep(pcm, 0, quarter);
        Assert.True(meanStep > 1500, $"Expected saw+noise step > 1500, got {meanStep:F1}");
    }

    [Fact]
    public void Enemy_kill_saw_sweeps_from_high_to_low_without_subharmonic_collapse()
    {
        var pcm = SynthWave.CreateEnemyKill();
        var total = pcm.Length / 2;
        var quarter = total / 4;

        var q1High = GoertzelPower(pcm, 0, quarter, 350f);
        var q1Sub = GoertzelPower(pcm, 0, quarter, 50f);
        Assert.True(q1High > q1Sub * 2,
            $"Expected Q1 350 Hz saw energy > 2x 50 Hz sub-bass: 350Hz={q1High:F2} vs 50Hz={q1Sub:F2}");
    }

    [Fact]
    public void Hunter_hit_and_enemy_kill_have_deterministic_grit_waveform()
    {
        var hit = SynthWave.CreateHunterHit();
        short[] actualHit = { ReadSample(hit, 0), ReadSample(hit, 1), ReadSample(hit, 2), ReadSample(hit, 3) };
        Assert.Equal(new short[] { -17237, -10178, -10723, -8741 }, actualHit);

        var kill = SynthWave.CreateEnemyKill();
        short[] actualKill = { ReadSample(kill, 0), ReadSample(kill, 1), ReadSample(kill, 2), ReadSample(kill, 3) };
        Assert.Equal(new short[] { -5401, 1501, 1389, 5411 }, actualKill);
    }

    [Fact]
    public void Music_loop_kick_sweeps_downward_at_expected_rate_and_polarity()
    {
        var pcm = SynthWave.CreateMusicLoop();
        var beat1 = SynthWave.SampleRate / 2; // 0.50s
        // Sample at +2ms, +10ms, +25ms, +50ms into beat 1 to pin kick polarity, frequency, and sweep
        int[] offsets = { 44, 220, 551, 1102 };
        short[] actual = offsets.Select(o => ReadSample(pcm, beat1 + o)).ToArray();
        Assert.Equal(new short[] { 10792, -880, -2632, 2622 }, actual);
    }

    [Fact]
    public void Music_loop_is_zero_mean_and_unclipped()
    {
        var pcm = SynthWave.CreateMusicLoop();
        var total = pcm.Length / 2;

        var peak = PeakAbs(pcm, 0, total);
        Assert.InRange(peak, 10000, 24000);

        var mean = MeanSample(pcm, 0, total);
        Assert.True(Math.Abs(mean) < 300, $"Expected zero-mean music loop, got mean {mean:F1}");
    }

    [Fact]
    public void Music_loop_follows_four_bar_chord_progression()
    {
        var pcm = SynthWave.CreateMusicLoop();
        var windowLen = (int)(SynthWave.SampleRate * 0.20f);
        float[] roots = { 55.00f, 43.65f, 49.00f, 41.20f };

        for (var bar = 0; bar < 4; bar++)
        {
            // Sample at bar*2 + 0.55s (second beat's root 8th note, past kick transient)
            var start = (int)((bar * 2f + 0.55f) * SynthWave.SampleRate);
            var expectedFreq = roots[bar];
            var expectedPower = GoertzelPower(pcm, start, windowLen, expectedFreq);

            for (var other = 0; other < 4; other++)
            {
                if (other == bar) continue;
                var otherPower = GoertzelPower(pcm, start, windowLen, roots[other]);
                Assert.True(expectedPower > otherPower,
                    $"Bar {bar}: expected {expectedFreq} Hz power ({expectedPower:F2}) > {roots[other]} Hz ({otherPower:F2})");
            }
        }
    }

    [Fact]
    public void Music_loop_arpeggio_cycles_through_chord_tones_each_sixteenth()
    {
        var pcm = SynthWave.CreateMusicLoop();
        var sixteenth = SynthWave.SampleRate / 8;

        // Bar 0 (Am): 220.00, 261.63, 329.63, 440.00
        var p0_220 = GoertzelPower(pcm, 0 * sixteenth, sixteenth, 220.00f);
        var p0_440 = GoertzelPower(pcm, 0 * sixteenth, sixteenth, 440.00f);
        Assert.True(p0_220 > p0_440, $"16th 0: expected 220 Hz > 440 Hz ({p0_220:F2} vs {p0_440:F2})");

        var p1_261 = GoertzelPower(pcm, 1 * sixteenth, sixteenth, 261.63f);
        var p1_440 = GoertzelPower(pcm, 1 * sixteenth, sixteenth, 440.00f);
        Assert.True(p1_261 > p1_440, $"16th 1: expected 261.63 Hz > 440 Hz ({p1_261:F2} vs {p1_440:F2})");

        var p2_329 = GoertzelPower(pcm, 2 * sixteenth, sixteenth, 329.63f);
        var p2_220 = GoertzelPower(pcm, 2 * sixteenth, sixteenth, 220.00f);
        Assert.True(p2_329 > p2_220, $"16th 2: expected 329.63 Hz > 220 Hz ({p2_329:F2} vs {p2_220:F2})");

        var p3_440 = GoertzelPower(pcm, 3 * sixteenth, sixteenth, 440.00f);
        var p3_220 = GoertzelPower(pcm, 3 * sixteenth, sixteenth, 220.00f);
        Assert.True(p3_440 > p3_220, $"16th 3: expected 440 Hz > 220 Hz ({p3_440:F2} vs {p3_220:F2})");
    }

    [Fact]
    public void Music_loop_has_quarter_note_kick_and_decaying_note_envelopes()
    {
        var pcm = SynthWave.CreateMusicLoop();
        var win40ms = (int)(SynthWave.SampleRate * 0.04f);

        // Quarter-note kick at 0.5s and 1.0s vs mid-beat at 0.75s and 1.25s
        var beat1Rms = Rms(pcm, (int)(SynthWave.SampleRate * 0.50f), win40ms);
        var mid1Rms = Rms(pcm, (int)(SynthWave.SampleRate * 0.75f), win40ms);
        Assert.True(beat1Rms > mid1Rms * 1.15, $"Beat 1 kick RMS ({beat1Rms:F1}) should exceed mid-beat ({mid1Rms:F1})");

        var beat2Rms = Rms(pcm, (int)(SynthWave.SampleRate * 1.00f), win40ms);
        var mid2Rms = Rms(pcm, (int)(SynthWave.SampleRate * 1.25f), win40ms);
        Assert.True(beat2Rms > mid2Rms * 1.15, $"Beat 2 kick RMS ({beat2Rms:F1}) should exceed mid-beat ({mid2Rms:F1})");

        // 8th-note envelope decay (0.25s..0.50s)
        var win30ms = (int)(SynthWave.SampleRate * 0.03f);
        var eighthStartRms = Rms(pcm, (int)(SynthWave.SampleRate * 0.25f), win30ms);
        var eighthEndRms = Rms(pcm, (int)(SynthWave.SampleRate * 0.46f), win30ms);
        Assert.True(eighthStartRms > eighthEndRms * 1.3,
            $"8th-note start RMS ({eighthStartRms:F1}) should decay before end ({eighthEndRms:F1})");

        // 16th-note arp envelope decay (0.125s..0.250s at 261.63 Hz)
        var halfSixteenth = SynthWave.SampleRate / 16;
        var arpStartPower = GoertzelPower(pcm, SynthWave.SampleRate / 8, halfSixteenth, 261.63f);
        var arpEndPower = GoertzelPower(pcm, SynthWave.SampleRate / 8 + halfSixteenth, halfSixteenth, 261.63f);
        Assert.True(arpStartPower > arpEndPower * 1.5,
            $"16th-note arp start power ({arpStartPower:F2}) should decay before end ({arpEndPower:F2})");

        // Initial sample is dominated by negative triangle arp; kick starts positive after beat 1
        Assert.True(ReadSample(pcm, 0) < -2000, $"Expected negative initial arp sample, got {ReadSample(pcm, 0)}");
        var kickOnsetSum = 0L;
        var beat1Start = SynthWave.SampleRate / 2;
        for (var i = 1; i < 60; i++)
            kickOnsetSum += ReadSample(pcm, beat1Start + i);
        Assert.True(kickOnsetSum > 0, $"Expected positive kick onset sum at beat 1, got {kickOnsetSum}");
    }

    static int ZeroCrossings(byte[] pcm, int startSample, int count)
    {
        var crossings = 0;
        var prev = ReadSample(pcm, startSample);
        for (var i = 1; i < count; i++)
        {
            var cur = ReadSample(pcm, startSample + i);
            if ((prev < 0 && cur >= 0) || (prev >= 0 && cur < 0))
                crossings++;
            prev = cur;
        }
        return crossings;
    }

    static double MeanSample(byte[] pcm, int startSample, int count)
    {
        double sum = 0;
        for (var i = 0; i < count; i++)
            sum += ReadSample(pcm, startSample + i);
        return sum / count;
    }

    static double MeanAbsStep(byte[] pcm, int startSample, int count)
    {
        double sum = 0;
        var prev = ReadSample(pcm, startSample);
        for (var i = 1; i < count; i++)
        {
            var cur = ReadSample(pcm, startSample + i);
            sum += Math.Abs(cur - prev);
            prev = cur;
        }
        return sum / (count - 1);
    }

    static byte[] GetSfx(string kind) => kind switch
    {
        "assault_rifle" => SynthWave.CreateAssaultRifleShot(),
        "hunter_hit" => SynthWave.CreateHunterHit(),
        "enemy_hit" => SynthWave.CreateEnemyHit(),
        "enemy_kill" => SynthWave.CreateEnemyKill(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    static short ReadSample(byte[] pcm, int sampleIndex)
    {
        var idx = sampleIndex * 2;
        return (short)(pcm[idx] | (pcm[idx + 1] << 8));
    }

    static int PeakAbs(byte[] pcm, int startSample, int count)
    {
        var max = 0;
        for (var i = 0; i < count; i++)
        {
            var s = ReadSample(pcm, startSample + i);
            var abs = s == short.MinValue ? short.MaxValue : Math.Abs((int)s);
            if (abs > max) max = abs;
        }
        return max;
    }

    static double Rms(byte[] pcm, int startSample, int count)
    {
        double sumSq = 0;
        for (var i = 0; i < count; i++)
        {
            double s = ReadSample(pcm, startSample + i);
            sumSq += s * s;
        }
        return Math.Sqrt(sumSq / count);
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

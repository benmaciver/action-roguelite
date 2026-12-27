using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class RunLoopTests
{
    [Fact]
    public void Run_tracks_seed_waves_cleared_and_survival_time_until_health_zero()
    {
        var room = RoomGenerator.Generate(seed: 4242);
        var w = new SimulationWorld(room.Map, room.Spawn, seed: 4242);

        Assert.Equal(4242, w.Seed);
        Assert.Equal(0, w.WavesCleared);
        Assert.False(w.IsRunOver);

        w.StartWave();
        w.Run(30, Idle);
        Assert.True(w.SurvivalTimeSeconds > 0f);

        RunSummary? endedSummary = null;
        w.RunEnded += () => endedSummary = w.GetRunSummary();

        w.DamageHunter(Tuning.MaxShield + Tuning.MaxHealth);

        Assert.True(w.IsRunOver);
        Assert.NotNull(endedSummary);
        Assert.Equal(4242, endedSummary!.Value.Seed);
        Assert.Equal(0, endedSummary.Value.WavesCleared);
        Assert.Equal(w.SurvivalTimeSeconds, endedSummary.Value.SurvivalTimeSeconds);

        var timeAtEnd = w.SurvivalTimeSeconds;
        w.Run(30, Right);
        Assert.Equal(timeAtEnd, w.SurvivalTimeSeconds);
    }

    [Fact]
    public void Clearing_a_wave_increments_WavesCleared_in_run_summary()
    {
        var room = RoomGenerator.Generate(seed: 202);
        var w = new SimulationWorld(room.Map, room.Spawn, seed: 202);
        w.StartWave();

        for (var tick = 0; tick < 3600 && w.WavesCleared == 0; tick++)
        {
            var input = Idle;
            if (w.Enemies.Count > 0)
            {
                var target = w.Enemies[0];
                var dx = target.X - w.Hunter.X;
                var dy = (target.Y - target.Height / 2f) - (w.Hunter.Y - Tuning.HunterHeight / 2f);
                var len = MathF.Sqrt(dx * dx + dy * dy);
                if (len > 0.001f)
                {
                    input = new InputSnapshot
                    {
                        MoveX = MathF.Abs(dx) > 40f ? MathF.Sign(dx) : 0f,
                        JumpHeld = target.Y < w.Hunter.Y - 60f && tick % 20 == 0,
                        AimX = dx / len,
                        AimY = dy / len,
                        Fire = true,
                    };
                }
            }
            w.Tick(input);
        }

        Assert.Equal(1, w.WavesCleared);
        w.DamageHunter(Tuning.MaxShield + Tuning.MaxHealth);
        var summary = w.GetRunSummary();
        Assert.Equal(1, summary.WavesCleared);
        Assert.Equal(202, summary.Seed);
        Assert.True(summary.SurvivalTimeSeconds > 0f);
    }

    [Fact]
    public void WaveCleared_fires_before_draft_opens()
    {
        var room = RoomGenerator.Generate(seed: 202);
        var w = new SimulationWorld(room.Map, room.Spawn, seed: 202);
        var eventOrder = new List<string>();
        bool? draftOpenDuringWaveCleared = null;
        bool? flowFrozenDuringWaveCleared = null;
        int? draftChoicesDuringWaveCleared = null;

        w.WaveCleared += _ =>
        {
            eventOrder.Add("WaveCleared");
            draftOpenDuringWaveCleared = w.IsDraftOpen;
            flowFrozenDuringWaveCleared = w.FlowFrozen;
            draftChoicesDuringWaveCleared = w.DraftChoices.Count;
        };
        w.DraftOpened += _ => eventOrder.Add("DraftOpened");

        w.StartWave();
        for (var tick = 0; tick < 3600 && w.WavesCleared == 0; tick++)
        {
            var input = Idle;
            if (w.Enemies.Count > 0)
            {
                var target = w.Enemies[0];
                var dx = target.X - w.Hunter.X;
                var dy = (target.Y - target.Height / 2f) - (w.Hunter.Y - Tuning.HunterHeight / 2f);
                var len = MathF.Sqrt(dx * dx + dy * dy);
                if (len > 0.001f)
                {
                    input = new InputSnapshot
                    {
                        MoveX = MathF.Abs(dx) > 40f ? MathF.Sign(dx) : 0f,
                        JumpHeld = target.Y < w.Hunter.Y - 60f && tick % 20 == 0,
                        AimX = dx / len,
                        AimY = dy / len,
                        Fire = true,
                    };
                }
            }
            w.Tick(input);
        }

        Assert.Equal(new[] { "WaveCleared", "DraftOpened" }, eventOrder);
        Assert.False(draftOpenDuringWaveCleared);
        Assert.False(flowFrozenDuringWaveCleared);
        Assert.Equal(0, draftChoicesDuringWaveCleared);
        Assert.True(w.IsDraftOpen);
        Assert.True(w.FlowFrozen);
        Assert.Equal(3, w.DraftChoices.Count);
    }
}

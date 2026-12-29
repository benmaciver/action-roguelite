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
    public void WaveCleared_opens_portal_and_entering_portal_opens_draft_before_room_loads()
    {
        var room = RoomGenerator.Generate(seed: 202);
        var w = new SimulationWorld(room.Map, room.Spawn, seed: 202, portal: room.Portal);
        var eventOrder = new List<string>();
        bool? portalOpenDuringWaveCleared = null;
        bool? draftOpenDuringWaveCleared = null;
        bool? flowFrozenDuringWaveCleared = null;

        w.WaveCleared += _ =>
        {
            eventOrder.Add("WaveCleared");
            portalOpenDuringWaveCleared = w.IsPortalOpen;
            draftOpenDuringWaveCleared = w.IsDraftOpen;
            flowFrozenDuringWaveCleared = w.FlowFrozen;
        };
        w.DraftOpened += _ => eventOrder.Add("DraftOpened");
        w.RoomTransitioned += _ => eventOrder.Add("RoomTransitioned");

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

        Assert.Equal(new[] { "WaveCleared" }, eventOrder);
        Assert.True(portalOpenDuringWaveCleared);
        Assert.False(draftOpenDuringWaveCleared);
        Assert.True(flowFrozenDuringWaveCleared);
        Assert.True(w.IsPortalOpen);
        Assert.False(w.IsDraftOpen);
        Assert.True(w.FlowFrozen);
        Assert.Empty(w.DraftChoices);

        for (var tick = 0; tick < 3600 && !w.IsDraftOpen; tick++)
        {
            w.Tick(new InputSnapshot
            {
                MoveX = w.Hunter.X < w.PortalPosition.X ? 1 : -1,
                JumpHeld = tick % 16 < 8,
            });
        }

        Assert.Equal(new[] { "WaveCleared", "DraftOpened" }, eventOrder);
        Assert.False(w.IsPortalOpen);
        Assert.True(w.IsDraftOpen);
        Assert.True(w.FlowFrozen);
        Assert.Equal(3, w.DraftChoices.Count);
        Assert.Same(room.Map, w.Map);
        Assert.Equal(1, w.WaveNumber);

        w.SelectDraftChoice(0);

        Assert.Equal(new[] { "WaveCleared", "DraftOpened", "RoomTransitioned" }, eventOrder);
        Assert.False(w.IsDraftOpen);
        Assert.False(w.IsPortalOpen);
        Assert.False(w.FlowFrozen);
        Assert.NotSame(room.Map, w.Map);
        Assert.Equal(2, w.WaveNumber);
    }
}

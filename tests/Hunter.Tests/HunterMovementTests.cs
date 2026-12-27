using Hunter.Sim;

namespace Hunter.Tests;

public class HunterMovementTests
{
    static readonly float TileSize = Tuning.TileSize;
    static readonly float HalfW = Tuning.HunterWidth / 2f;

    static (HunterMovement Movement, HunterState Hunter, Collision Collision) Create(params string[] rows)
    {
        var map = TileMap.Parse(rows, out var spawn);
        var hunter = new HunterState
        {
            X = spawn.X,
            PrevX = spawn.X,
            Y = spawn.Y,
            PrevY = spawn.Y,
            Grounded = true,
        };
        return (new HunterMovement(), hunter, new Collision(map));
    }

    static HunterMovementResult Step(
        HunterMovement movement,
        HunterState hunter,
        Collision collision,
        InputSnapshot input,
        int doubleJumpHeightStacks = 0,
        int wallKickResetStacks = 0) =>
        movement.Step(hunter, input, collision, doubleJumpHeightStacks, wallKickResetStacks);

    [Fact]
    public void Horizontal_ground_run_and_turn_accelerate_and_decelerate_as_tuned()
    {
        var (movement, hunter, collision) = Create(
            "...........",
            "....@......",
            "###########");

        Step(movement, hunter, collision, new InputSnapshot { MoveX = 1f });
        Assert.Equal(Tuning.GroundAccel * Tuning.Dt, hunter.VX, 0.01f);

        // Reversing direction while moving uses GroundTurnAccel
        hunter.VX = Tuning.RunSpeed;
        Step(movement, hunter, collision, new InputSnapshot { MoveX = -1f });
        Assert.Equal(Tuning.RunSpeed - Tuning.GroundTurnAccel * Tuning.Dt, hunter.VX, 0.01f);

        // Releasing input uses GroundDecel
        hunter.VX = Tuning.RunSpeed;
        Step(movement, hunter, collision, default);
        Assert.Equal(Tuning.RunSpeed - Tuning.GroundDecel * Tuning.Dt, hunter.VX, 0.01f);
    }

    [Fact]
    public void Air_horizontal_velocity_uses_air_accel_and_overspeed_drag()
    {
        var (movement, hunter, collision) = Create(
            ".......",
            "...@...",
            ".......",
            ".......");
        hunter.Grounded = false;

        Step(movement, hunter, collision, new InputSnapshot { MoveX = 1f });
        Assert.Equal(Tuning.AirAccel * Tuning.Dt, hunter.VX, 0.01f);

        // Moving faster than RunSpeed in same direction decays with AirDrag
        hunter.VX = Tuning.RunSpeed + 200f;
        Step(movement, hunter, collision, new InputSnapshot { MoveX = 1f });
        Assert.Equal(Tuning.RunSpeed + 200f - Tuning.AirDrag * Tuning.Dt, hunter.VX, 0.01f);
    }

    [Fact]
    public void Coyote_jump_fires_within_window_and_not_after_expiry()
    {
        var (movement, hunter, collision) = Create(
            ".......",
            "...@...",
            ".......",
            ".......");
        hunter.Grounded = false;
        movement.ResetCoyote();

        var result = Step(movement, hunter, collision, new InputSnapshot { JumpHeld = true });

        Assert.False(result.WallKicked);
        Assert.Equal(-Tuning.JumpSpeed + Tuning.Gravity * Tuning.Dt, hunter.VY, 0.01f);
        Assert.False(hunter.Grounded);

        // After coyote expires with no double jump remaining, jump does not fire
        var (expiredMovement, expiredHunter, expiredCollision) = Create(
            ".......",
            "...@...",
            ".......",
            ".......");
        expiredHunter.Grounded = false;
        expiredHunter.CanDoubleJump = false;
        expiredMovement.ResetCoyote();
        for (var i = 0; i <= Tuning.CoyoteTicks; i++)
            Step(expiredMovement, expiredHunter, expiredCollision, default);

        var vyBefore = expiredHunter.VY;
        Step(expiredMovement, expiredHunter, expiredCollision, new InputSnapshot { JumpHeld = true });
        Assert.Equal(Math.Min(vyBefore + Tuning.Gravity * Tuning.Dt, Tuning.MaxFallSpeed), expiredHunter.VY, 0.01f);
    }

    [Fact]
    public void Buffered_jump_triggers_on_landing()
    {
        var (movement, hunter, collision) = Create(
            ".....",
            "..@..",
            ".....",
            "#####");
        hunter.Grounded = false;
        hunter.CanDoubleJump = false;
        hunter.Y = 3 * TileSize - 5f;
        hunter.VY = 300f;

        // Press jump just before touching floor
        Step(movement, hunter, collision, new InputSnapshot { JumpHeld = true });
        Assert.True(hunter.Grounded);

        // Next tick consumes buffered jump and launches upward
        Step(movement, hunter, collision, new InputSnapshot { JumpHeld = true });
        Assert.False(hunter.Grounded);
        Assert.Equal(-Tuning.JumpSpeed + Tuning.Gravity * Tuning.Dt, hunter.VY, 0.01f);
    }

    [Fact]
    public void Releasing_jump_cuts_upward_velocity_to_jump_cut_speed()
    {
        var (movement, hunter, collision) = Create(
            ".....",
            ".....",
            "..@..",
            "#####");
        movement.ResetCoyote();

        Step(movement, hunter, collision, new InputSnapshot { JumpHeld = true });
        Assert.True(hunter.VY < -Tuning.JumpCutSpeed);

        Step(movement, hunter, collision, new InputSnapshot { JumpHeld = false });
        Assert.Equal(-Tuning.JumpCutSpeed + Tuning.Gravity * Tuning.Dt, hunter.VY, 0.01f);
    }

    [Fact]
    public void Down_plus_jump_drops_through_air_platform()
    {
        var (movement, hunter, collision) = Create(
            ".....",
            "..@..",
            "=====",
            ".....",
            "#####");
        var platformY = hunter.Y;

        Step(movement, hunter, collision, new InputSnapshot { Down = true, JumpHeld = true });

        Assert.False(hunter.Grounded);
        Assert.True(hunter.Y > platformY);
    }

    [Fact]
    public void Wall_kick_launches_away_returns_wall_kicked_resets_double_jump_and_respects_grace_modifier()
    {
        var (movement, hunter, collision) = Create(
            "#...#",
            "#@..#",
            "#...#",
            "#...#",
            "#####");
        hunter.Grounded = false;
        hunter.CanDoubleJump = false;
        hunter.X = TileSize + HalfW;
        hunter.Y = 2.5f * TileSize;
        hunter.VY = 0f;

        // Touch left wall to populate wall grace (with 1 stack of WallKickResetWindow)
        Step(movement, hunter, collision, default, wallKickResetStacks: 1);

        // Move away from wall past base WallKickGraceTicks but still within modified grace window
        hunter.X = 2.5f * TileSize;
        for (var i = 0; i < Tuning.WallKickGraceTicks; i++)
            Step(movement, hunter, collision, default, wallKickResetStacks: 1);

        var result = Step(movement, hunter, collision, new InputSnapshot { JumpHeld = true }, wallKickResetStacks: 1);

        Assert.True(result.WallKicked);
        Assert.True(hunter.CanDoubleJump);
        Assert.True(hunter.VX > 0f);
        Assert.Equal(-Tuning.WallKickSpeedY + Tuning.Gravity * Tuning.Dt, hunter.VY, 0.01f);
    }

    [Fact]
    public void Double_jump_consumes_charge_and_scales_with_height_modifier()
    {
        var (baseMovement, baseHunter, baseCollision) = Create(
            ".....",
            "..@..",
            ".....",
            ".....");
        baseHunter.Grounded = false;
        baseHunter.CanDoubleJump = true;

        var (modMovement, modHunter, modCollision) = Create(
            ".....",
            "..@..",
            ".....",
            ".....");
        modHunter.Grounded = false;
        modHunter.CanDoubleJump = true;

        var baseResult = Step(baseMovement, baseHunter, baseCollision, new InputSnapshot { JumpHeld = true }, doubleJumpHeightStacks: 0);
        var modResult = Step(modMovement, modHunter, modCollision, new InputSnapshot { JumpHeld = true }, doubleJumpHeightStacks: 2);

        Assert.False(baseResult.WallKicked);
        Assert.False(modResult.WallKicked);
        Assert.False(baseHunter.CanDoubleJump);
        Assert.False(modHunter.CanDoubleJump);

        var expectedBaseVy = -Tuning.DoubleJumpSpeed + Tuning.Gravity * Tuning.Dt;
        var expectedModVy = -Tuning.DoubleJumpSpeed * (1f + 2 * Tuning.DoubleJumpSpeedPerStack) + Tuning.Gravity * Tuning.Dt;
        Assert.Equal(expectedBaseVy, baseHunter.VY, 0.01f);
        Assert.Equal(expectedModVy, modHunter.VY, 0.01f);
    }

    [Fact]
    public void Aim_normalizes_direction_and_retains_last_aim_when_input_is_unaimed()
    {
        var (movement, hunter, collision) = Create(
            ".....",
            "..@..",
            "#####");

        Assert.Equal((1f, 0f), movement.Aim);

        Step(movement, hunter, collision, new InputSnapshot { AimX = 3f, AimY = -4f });
        Assert.Equal(0.6f, movement.Aim.X, 0.001f);
        Assert.Equal(-0.8f, movement.Aim.Y, 0.001f);

        Step(movement, hunter, collision, default);
        Assert.Equal(0.6f, movement.Aim.X, 0.001f);
        Assert.Equal(-0.8f, movement.Aim.Y, 0.001f);
    }

    [Fact]
    public void Clone_copies_timers_jump_edge_and_aim_without_sharing_state()
    {
        var (movement, hunter, collision) = Create(
            "#...#",
            "#@..#",
            "#...#",
            "#####");
        hunter.Grounded = false;
        hunter.CanDoubleJump = false;
        hunter.X = TileSize + HalfW;
        hunter.Y = 2.5f * TileSize;

        // Prime aim and wall-grace state on original
        Step(movement, hunter, collision, new InputSnapshot { AimX = 0f, AimY = -5f });
        var clone = movement.Clone();

        Assert.Equal(movement.Aim, clone.Aim);

        // Mutating original via wall kick and new aim must not affect clone
        var origHunter = new HunterState { X = hunter.X, Y = hunter.Y, Grounded = false, CanDoubleJump = false };
        var cloneHunter = new HunterState { X = hunter.X, Y = hunter.Y, Grounded = false, CanDoubleJump = false };

        var origResult = Step(movement, origHunter, collision, new InputSnapshot { JumpHeld = true, AimX = -1f, AimY = 0f });
        Assert.True(origResult.WallKicked);
        Assert.Equal((-1f, 0f), movement.Aim);

        Assert.Equal((0f, -1f), clone.Aim);
        var cloneResult = Step(clone, cloneHunter, collision, new InputSnapshot { JumpHeld = true });
        Assert.True(cloneResult.WallKicked);

        // Holding jump across a clone boundary does not trigger a fresh edge jump
        var heldOriginal = new HunterMovement();
        var heldHunter = new HunterState { X = 2.5f * TileSize, Y = 2.5f * TileSize, Grounded = false, CanDoubleJump = true };
        Step(heldOriginal, heldHunter, collision, new InputSnapshot { JumpHeld = true });
        heldHunter.CanDoubleJump = true;
        var heldClone = heldOriginal.Clone();
        var afterCloneResult = Step(heldClone, heldHunter, collision, new InputSnapshot { JumpHeld = true });
        Assert.False(afterCloneResult.WallKicked);
        Assert.True(heldHunter.CanDoubleJump);
    }
}

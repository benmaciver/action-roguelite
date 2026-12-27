namespace Hunter.Sim;

/// <summary>Outcome of a single <see cref="HunterMovement"/> tick.</summary>
internal readonly record struct HunterMovementResult(bool WallKicked);

/// <summary>
/// Owns Hunter movement timers, jump/wall-kick state, drop-through state, and aim direction.
/// </summary>
internal sealed class HunterMovement
{
    const float HalfWidth = Tuning.HunterWidth / 2f;

    int _coyote;
    int _buffer;
    int _wallGrace;
    int _wallDir;
    int _dropTimer;
    bool _prevJumpHeld;

    /// <summary>Unit aim direction from the hunter; keeps the last aim when input is unaimed.</summary>
    public (float X, float Y) Aim { get; private set; } = (1, 0);

    public HunterMovementResult Step(
        HunterState hunter,
        InputSnapshot input,
        Collision collision,
        int doubleJumpHeightStacks,
        int wallKickResetStacks)
    {
        HandleJumpPress(hunter, input, collision);
        var wallKicked = ApplyBufferedJump(hunter, doubleJumpHeightStacks);

        if (!input.JumpHeld && hunter.VY < -Tuning.JumpCutSpeed)
            hunter.VY = -Tuning.JumpCutSpeed;

        UpdateAim(input);
        UpdateHorizontalVelocity(hunter, input.MoveX);
        hunter.VY = Math.Min(hunter.VY + Tuning.Gravity * Tuning.Dt, Tuning.MaxFallSpeed);
        if (_dropTimer > 0) _dropTimer--;

        var (nextX, nextVx) = collision.MoveBodyX(hunter.X, hunter.Y, hunter.VX, HalfWidth, Tuning.HunterHeight);
        hunter.X = nextX;
        hunter.VX = nextVx;
        collision.MoveHunterY(hunter, _dropTimer == 0);
        UpdateContactState(hunter, collision, wallKickResetStacks);

        return new HunterMovementResult(wallKicked);
    }

    public void ResetCoyote() => _coyote = Tuning.CoyoteTicks;

    internal HunterMovement Clone() => new()
    {
        _coyote = _coyote,
        _buffer = _buffer,
        _wallGrace = _wallGrace,
        _wallDir = _wallDir,
        _dropTimer = _dropTimer,
        _prevJumpHeld = _prevJumpHeld,
        Aim = Aim,
    };

    void HandleJumpPress(HunterState hunter, InputSnapshot input, Collision collision)
    {
        var jumpPressed = input.JumpHeld && !_prevJumpHeld;
        _prevJumpHeld = input.JumpHeld;
        if (!jumpPressed) return;

        if (input.Down && hunter.Grounded && collision.StandingOnlyOnOneWay(hunter.X, hunter.Y, HalfWidth))
        {
            _dropTimer = Tuning.DropThroughTicks;
            hunter.VY = Tuning.DropThroughKick;
            hunter.Grounded = false;
            _coyote = 0;
        }
        else if (!input.Down)
        {
            _buffer = Tuning.JumpBufferTicks;
        }
    }

    bool ApplyBufferedJump(HunterState hunter, int doubleJumpHeightStacks)
    {
        if (_buffer <= 0) return false;

        if (_coyote > 0)
        {
            hunter.VY = -Tuning.JumpSpeed;
            _buffer = 0;
            _coyote = 0;
            hunter.Grounded = false;
            return false;
        }

        if (!hunter.Grounded && _wallGrace > 0)
        {
            hunter.VX = -_wallDir * Tuning.WallKickSpeedX;
            hunter.VY = -Tuning.WallKickSpeedY;
            hunter.CanDoubleJump = true;
            _buffer = 0;
            _wallGrace = 0;
            return true;
        }

        if (!hunter.Grounded && hunter.CanDoubleJump)
        {
            var heightMult = 1f + doubleJumpHeightStacks * Tuning.DoubleJumpSpeedPerStack;
            hunter.VY = -Tuning.DoubleJumpSpeed * heightMult;
            hunter.CanDoubleJump = false;
            _buffer = 0;
            return false;
        }

        _buffer--;
        return false;
    }

    void UpdateContactState(HunterState hunter, Collision collision, int wallKickResetStacks)
    {
        _coyote = hunter.Grounded ? Tuning.CoyoteTicks : Math.Max(0, _coyote - 1);
        if (hunter.Grounded)
        {
            hunter.CanDoubleJump = true;
            _wallGrace = 0;
            _wallDir = 0;
            return;
        }

        var wall = collision.TouchingWall(hunter.X, hunter.Y, HalfWidth, Tuning.HunterHeight);
        if (wall != 0)
        {
            _wallDir = wall;
            _wallGrace = Tuning.WallKickGraceTicks + wallKickResetStacks * Tuning.WallKickGraceTicksPerStack;
        }
        else if (_wallGrace > 0)
        {
            _wallGrace--;
        }
    }

    void UpdateAim(InputSnapshot input)
    {
        var len = MathF.Sqrt(input.AimX * input.AimX + input.AimY * input.AimY);
        if (len > 0.0001f) Aim = (input.AimX / len, input.AimY / len);
    }

    static void UpdateHorizontalVelocity(HunterState hunter, float moveX)
    {
        var target = Math.Clamp(moveX, -1f, 1f) * Tuning.RunSpeed;
        var accel = ComputeHorizontalAccel(hunter.Grounded, hunter.VX, target);
        var step = accel * Tuning.Dt;
        hunter.VX = hunter.VX < target ? Math.Min(hunter.VX + step, target) : Math.Max(hunter.VX - step, target);
    }

    static float ComputeHorizontalAccel(bool grounded, float vx, float target)
    {
        if (grounded)
        {
            if (target == 0) return Tuning.GroundDecel;
            return Math.Sign(target) != Math.Sign(vx) && vx != 0 ? Tuning.GroundTurnAccel : Tuning.GroundAccel;
        }

        var overspeedSameDir = target != 0 && Math.Sign(vx) == Math.Sign(target) && Math.Abs(vx) > Math.Abs(target);
        return target == 0 || overspeedSameDir ? Tuning.AirDrag : Tuning.AirAccel;
    }
}

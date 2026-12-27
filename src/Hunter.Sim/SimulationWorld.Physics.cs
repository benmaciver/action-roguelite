namespace Hunter.Sim;

public sealed partial class SimulationWorld
{
    void StepHunterMovement(InputSnapshot input)
    {
        var hunter = Hunter;
        var jumpPressed = input.JumpHeld && !_prevJumpHeld;
        _prevJumpHeld = input.JumpHeld;

        if (jumpPressed)
        {
            if (input.Down && hunter.Grounded && _collision.StandingOnlyOnOneWay(hunter.X, hunter.Y, HalfWidth))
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

        ApplyBufferedJump(hunter);

        if (!input.JumpHeld && hunter.VY < -Tuning.JumpCutSpeed)
            hunter.VY = -Tuning.JumpCutSpeed;

        UpdateAim(input);
        HorizontalVelocity(input.MoveX);
        hunter.VY = Math.Min(hunter.VY + Tuning.Gravity * Tuning.Dt, Tuning.MaxFallSpeed);
        if (_dropTimer > 0) _dropTimer--;

        var (nextX, nextVx) = _collision.MoveBodyX(hunter.X, hunter.Y, hunter.VX, HalfWidth, Tuning.HunterHeight);
        hunter.X = nextX;
        hunter.VX = nextVx;
        _collision.MoveHunterY(hunter, _dropTimer == 0);
        UpdateContactState(hunter);
    }

    void ApplyBufferedJump(HunterState hunter)
    {
        if (_buffer <= 0) return;

        if (_coyote > 0)
        {
            hunter.VY = -Tuning.JumpSpeed;
            _buffer = 0;
            _coyote = 0;
            hunter.Grounded = false;
        }
        else if (!hunter.Grounded && _wallGrace > 0)
        {
            hunter.VX = -_wallDir * Tuning.WallKickSpeedX;
            hunter.VY = -Tuning.WallKickSpeedY;
            hunter.CanDoubleJump = true;
            _buffer = 0;
            _wallGrace = 0;
            if (!FlowFrozen)
            {
                var gainMult = 1f + GetModifierStacks(ModifierKind.FlowGainRate) * Tuning.FlowGainRatePerStack;
                hunter.Flow = Math.Min(Tuning.MaxFlow, hunter.Flow + Tuning.FlowWallKickBonus * gainMult);
            }
        }
        else if (!hunter.Grounded && hunter.CanDoubleJump)
        {
            var heightMult = 1f + GetModifierStacks(ModifierKind.DoubleJumpHeight) * Tuning.DoubleJumpSpeedPerStack;
            hunter.VY = -Tuning.DoubleJumpSpeed * heightMult;
            hunter.CanDoubleJump = false;
            _buffer = 0;
        }
        else
        {
            _buffer--;
        }
    }

    void UpdateContactState(HunterState hunter)
    {
        _coyote = hunter.Grounded ? Tuning.CoyoteTicks : Math.Max(0, _coyote - 1);
        if (hunter.Grounded)
        {
            hunter.CanDoubleJump = true;
            _wallGrace = 0;
            _wallDir = 0;
            return;
        }

        var wall = _collision.TouchingWall(hunter.X, hunter.Y, HalfWidth, Tuning.HunterHeight);
        if (wall != 0)
        {
            _wallDir = wall;
            _wallGrace = Tuning.WallKickGraceTicks +
                         GetModifierStacks(ModifierKind.WallKickResetWindow) * Tuning.WallKickGraceTicksPerStack;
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

    void HorizontalVelocity(float moveX)
    {
        var hunter = Hunter;
        var target = Math.Clamp(moveX, -1f, 1f) * Tuning.RunSpeed;
        float accel;
        if (hunter.Grounded)
        {
            if (target == 0) accel = Tuning.GroundDecel;
            else accel = Math.Sign(target) != Math.Sign(hunter.VX) && hunter.VX != 0 ? Tuning.GroundTurnAccel : Tuning.GroundAccel;
        }
        else
        {
            var overspeedSameDir = target != 0 && Math.Sign(hunter.VX) == Math.Sign(target) && Math.Abs(hunter.VX) > Math.Abs(target);
            accel = target == 0 || overspeedSameDir ? Tuning.AirDrag : Tuning.AirAccel;
        }
        var step = accel * Tuning.Dt;
        hunter.VX = hunter.VX < target ? Math.Min(hunter.VX + step, target) : Math.Max(hunter.VX - step, target);
    }

    static float Approach(float current, float target, float step) =>
        current < target ? Math.Min(current + step, target) : Math.Max(current - step, target);
}

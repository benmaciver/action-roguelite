namespace Hunter.Sim;

/// <summary>Headless, deterministic simulation driven by one <see cref="InputSnapshot"/> per tick.</summary>
public sealed class SimulationWorld
{
    const float Eps = 0.01f;
    const float Half = Tuning.HunterWidth / 2;
    const int T = Tuning.TileSize;

    readonly TileMap _map;
    int _coyote, _buffer, _dropTimer;
    bool _prevJumpHeld;

    public HunterState Hunter { get; } = new();
    public long TickCount { get; private set; }
    public TileMap Map => _map;

    public SimulationWorld(TileMap map, (float X, float Y) spawn)
    {
        _map = map;
        Hunter.X = Hunter.PrevX = spawn.X;
        Hunter.Y = Hunter.PrevY = spawn.Y;
    }

    public void Tick(InputSnapshot input)
    {
        var h = Hunter;
        h.PrevX = h.X; h.PrevY = h.Y;
        TickCount++;

        var jumpPressed = input.JumpHeld && !_prevJumpHeld;
        _prevJumpHeld = input.JumpHeld;

        if (jumpPressed)
        {
            if (input.Down && h.Grounded && StandingOnlyOnOneWay())
            {
                _dropTimer = Tuning.DropThroughTicks;
                h.VY = Tuning.DropThroughKick;
                h.Grounded = false;
                _coyote = 0;
            }
            else if (!input.Down) _buffer = Tuning.JumpBufferTicks;
        }

        if (_buffer > 0 && _coyote > 0)
        {
            h.VY = -Tuning.JumpSpeed;
            _buffer = 0; _coyote = 0;
            h.Grounded = false;
        }
        else if (_buffer > 0) _buffer--;

        if (!input.JumpHeld && h.VY < -Tuning.JumpCutSpeed) h.VY = -Tuning.JumpCutSpeed;

        HorizontalVelocity(input.MoveX);
        h.VY = Math.Min(h.VY + Tuning.Gravity * Tuning.Dt, Tuning.MaxFallSpeed);
        if (_dropTimer > 0) _dropTimer--;

        MoveX();
        MoveY();

        _coyote = h.Grounded ? Tuning.CoyoteTicks : Math.Max(0, _coyote - 1);
    }

    void HorizontalVelocity(float moveX)
    {
        var h = Hunter;
        var target = Math.Clamp(moveX, -1f, 1f) * Tuning.RunSpeed;
        float accel;
        if (h.Grounded)
        {
            if (target == 0) accel = Tuning.GroundDecel;
            else accel = Math.Sign(target) != Math.Sign(h.VX) && h.VX != 0 ? Tuning.GroundTurnAccel : Tuning.GroundAccel;
        }
        else accel = target == 0 ? Tuning.AirDrag : Tuning.AirAccel;
        var step = accel * Tuning.Dt;
        h.VX = h.VX < target ? Math.Min(h.VX + step, target) : Math.Max(h.VX - step, target);
    }

    void MoveX()
    {
        var h = Hunter;
        var nx = h.X + h.VX * Tuning.Dt;
        var top = (int)Math.Floor((h.Y - Tuning.HunterHeight + Eps) / T);
        var bottom = (int)Math.Floor((h.Y - Eps) / T);
        if (h.VX > 0)
        {
            var col = (int)Math.Floor((nx + Half) / T);
            for (var r = top; r <= bottom; r++)
                if (_map[col, r] == Tile.Solid) { nx = col * T - Half; h.VX = 0; break; }
        }
        else if (h.VX < 0)
        {
            var col = (int)Math.Floor((nx - Half) / T);
            for (var r = top; r <= bottom; r++)
                if (_map[col, r] == Tile.Solid) { nx = (col + 1) * T + Half; h.VX = 0; break; }
        }
        h.X = nx;
    }

    void MoveY()
    {
        var h = Hunter;
        var ny = h.Y + h.VY * Tuning.Dt;
        var c0 = (int)Math.Floor((h.X - Half + Eps) / T);
        var c1 = (int)Math.Floor((h.X + Half - Eps) / T);
        h.Grounded = false;

        if (h.VY >= 0)
        {
            var row = (int)Math.Floor(ny / T);
            var floorY = row * T;
            if (ny >= floorY && h.Y <= floorY + Eps)
                for (var c = c0; c <= c1; c++)
                {
                    var tile = _map[c, row];
                    if (tile == Tile.Solid || (tile == Tile.OneWay && _dropTimer == 0))
                    {
                        ny = floorY; h.VY = 0; h.Grounded = true; break;
                    }
                }
        }
        else
        {
            var row = (int)Math.Floor((ny - Tuning.HunterHeight) / T);
            for (var c = c0; c <= c1; c++)
                if (_map[c, row] == Tile.Solid)
                {
                    ny = (row + 1) * T + Tuning.HunterHeight; h.VY = 0; break;
                }
        }
        h.Y = ny;
    }

    bool StandingOnlyOnOneWay()
    {
        var h = Hunter;
        var row = (int)Math.Floor((h.Y + 0.5f) / T);
        var c0 = (int)Math.Floor((h.X - Half + Eps) / T);
        var c1 = (int)Math.Floor((h.X + Half - Eps) / T);
        var oneWay = false;
        for (var c = c0; c <= c1; c++)
        {
            var t = _map[c, row];
            if (t == Tile.Solid) return false;
            if (t == Tile.OneWay) oneWay = true;
        }
        return oneWay;
    }
}

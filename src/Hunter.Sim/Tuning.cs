namespace Hunter.Sim;

/// <summary>Movement/feel constants. Units: pixels, seconds, simulation ticks (60 Hz).</summary>
public static class Tuning
{
    public const int TickRate = 60;
    public const float Dt = 1f / TickRate;
    public const int TileSize = 60;

    public const float HunterWidth = 40;
    public const float HunterHeight = 80;

    public const float Gravity = 2400;
    public const float MaxFallSpeed = 1500;
    public const float JumpSpeed = 1000;
    public const float JumpCutSpeed = 300;

    public const float RunSpeed = 600;
    public const float GroundAccel = 6000;
    public const float GroundTurnAccel = 12000;
    public const float GroundDecel = 6000;
    public const float AirAccel = 2400;
    public const float AirDrag = 150;

    public const int CoyoteTicks = 6;
    public const int JumpBufferTicks = 6;
    public const int DropThroughTicks = 10;
    public const float DropThroughKick = 100;

    public const float PulseSpeed = 2400;
    public const float PulseDamage = 10;
    public const int PulseFireInterval = 6;
    public const float MuzzleDistance = 50;
    public const int MuzzleFlashTicks = 3;
    public const int ProjectilePoolSize = 32;
}

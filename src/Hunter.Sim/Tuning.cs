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
    public const float DoubleJumpSpeed = 950;
    public const float WallKickSpeedX = 600;
    public const float WallKickSpeedY = 950;
    public const float JumpCutSpeed = 300;

    public const float RunSpeed = 600;
    public const float GroundAccel = 6000;
    public const float GroundTurnAccel = 12000;
    public const float GroundDecel = 6000;
    public const float AirAccel = 2400;
    public const float AirDrag = 150;

    public const int CoyoteTicks = 6;
    public const int JumpBufferTicks = 6;
    public const int WallKickGraceTicks = 6;
    public const float CornerCorrectionPx = 12;
    public const int DropThroughTicks = 10;
    public const float DropThroughKick = 100;

    public const float MaxHealth = 100;
    public const float MaxShield = 50;
    public const int ShieldRechargeDelayTicks = 180;
    public const float ShieldRechargePerSecond = 25;
    public const int InvulnerabilityTicks = 60;
    public const float PitDamage = 10;
    public const float PulseSpeed = 2400;
    public const float PulseDamage = 10;
    public const int PulseFireInterval = 6;
    public const float AirRecoil = 240;
    public const float GroundRecoil = 25;
    public const float MuzzleDistance = 50;
    public const int MuzzleFlashTicks = 3;
    public const int ProjectilePoolSize = 32;

    public const float WalkerWidth = 40;
    public const float WalkerHeight = 64;
    public const float WalkerHealth = 30;
    public const float WalkerSpeed = 240;
    public const float WalkerAccel = 1800;
    public const float WalkerContactDamage = 15;
    public const float WalkerHitKnockback = 360;
    public const int EnemyHitFlashTicks = 4;

    public const float MaxFlow = 1f;
    public const float FlowMinMoveSpeed = 100f;
    public const float FlowSpeedGainPerSecond = 0.25f;
    public const float FlowAirGainPerSecond = 0.20f;
    public const float FlowWallKickBonus = 0.15f;
    public const float FlowDecayPerSecond = 0.20f;
    public const float FlowDamageBonus = 0.50f;
    public const float FlowReloadBonus = 1.00f;
    public const float FlowHitLoss = 0.15f;
}

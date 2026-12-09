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
    public const float GrenadeSpeed = 1000;
    public const float GrenadeGravity = 600;
    public const float GrenadeDamage = 35;
    public const int GrenadeFireInterval = 30;
    public const float GrenadeBlastRadius = 325;
    public const float GrenadeBlastVisualRadius = 195;
    public const int GrenadeBlastVisualTicks = 12;
    public const float ShotgunPelletSpeed = 1900;
    public const float ShotgunPelletDamage = 7;
    public const int ShotgunFireInterval = 32;
    public const int ShotgunPelletCount = 6;
    public const float ShotgunSpreadRad = 0.24f;
    public const float RailgunSpeed = 4200;
    public const float RailgunDamage = 35;
    public const int RailgunFireInterval = 36;
    public const float ShotRecoil = 25;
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
    public const float GroundEnemyJumpSpeed = 1091f;
    public const float GroundEnemyJumpHorizontalSpeed = 300f;
    public const float GroundEnemyMinJumpClearancePx = 20f;
    public const int EnemyHitFlashTicks = 4;

    public const float MaxFlow = 1f;
    public const float FlowMinMoveSpeed = 100f;
    public const float FlowSpeedGainPerSecond = 0.25f;
    public const float FlowAirGainPerSecond = 0.20f;
    public const float FlowWallKickBonus = 0.15f;
    public const float FlowDecayPerSecond = 0.40f;
    public const float FlowDamageBonus = 0.50f;
    public const float FlowReloadBonus = 1.00f;
    public const float FlowHitLoss = 0.30f;

    public const float DroneWidth = 42;
    public const float DroneHeight = 36;
    public const float DroneHealth = 25;
    public const float DroneSpeed = 200;
    public const float DroneAccel = 900;
    public const float DronePreferredRange = 260;
    public const float DroneContactDamage = 10;
    public const int DroneFireInterval = 90;
    public const float DroneFireRange = 720;
    public const float DroneShotDamage = 30;

    public const float TurretWidth = 44;
    public const float TurretHeight = 44;
    public const float TurretHealth = 40;
    public const float TurretRange = 780;
    public const int TurretFireInterval = 90;
    public const float TurretShotDamage = 30;

    public const float BruteWidth = 56;
    public const float BruteHeight = 84;
    public const float BruteHealth = 90;
    public const float BruteSpeed = 110;
    public const float BruteAccel = 900;
    public const float BruteContactDamage = 30;
    public const float BruteKnockbackMultiplier = 0.15f;

    public const int EnemyProjectilePoolSize = 32;
    public const float EnemyShotSpeed = 420;
    public const int EnemyTelegraphTicks = 30;
    public const float EnemyDamageWaveScale = 1.02f;

    public const int SpawnTelegraphTicks = 45;
    public const float MinSpawnDistanceFromHunter = 180;
    public const int BaseSubWaveIntervalTicks = 240;
    public const int MinSubWaveIntervalTicks = 90;
    public const int SubWavesPerWave = 3;

    public const float PortalRadius = 48;
    public const float PortalHeight = 100;

    public const float WeaponDamagePerStack = 0.06f;
    public const float WeaponFireRatePerStack = 0.06f;
    public const float WeaponProjectileSpeedPerStack = 0.06f;
    public const float FlowGainRatePerStack = 0.06f;
    public const float FlowDecayFactorPerStack = 0.94f;
    public const float FlowMaxDamageBonusPerStack = 0.06f;
    public const float FlowMaxReloadBonusPerStack = 0.06f;
    public const float ShieldRechargePerStack = 0.06f;
    public const float ShieldCapacityPerStack = 9f;
    public const float HealthRestorePerStack = 9f;
    public const float HealthCapacityPerStack = 9f;
    public const int WallKickGraceTicksPerStack = 2;
    public const float DoubleJumpSpeedPerStack = 0.06f;

    public static Difficulty NormalizeDifficulty(Difficulty difficulty) =>
        Enum.IsDefined(difficulty) ? difficulty : Difficulty.Normal;

    public static Difficulty CycleDifficulty(Difficulty current, int delta)
    {
        const int count = 3;
        var normalized = (int)NormalizeDifficulty(current);
        var next = ((normalized + delta) % count + count) % count;
        return (Difficulty)next;
    }

    public static float EnemyShotSpeedMultiplier(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Hard => 1.35f,
        Difficulty.Brutal => 1.7f,
        _ => 1f,
    };

    public static float EnemySpawnCountMultiplier(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Hard => 1.5f,
        Difficulty.Brutal => 2.0f,
        _ => 1f,
    };

    public static float EnemyDamageMultiplier(int waveNumber) =>
        MathF.Pow(EnemyDamageWaveScale, Math.Max(0, waveNumber - 1));
}

/// <summary>Selectable run difficulty preset scaling enemy projectile speed and spawn counts.</summary>
public enum Difficulty
{
    Normal = 0,
    Hard = 1,
    Brutal = 2,
}

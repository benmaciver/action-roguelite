namespace Hunter.Sim;

public sealed partial class Enemies
{
    static void UpdateDrone(
        TileMap map,
        Collision collision,
        HunterState hunter,
        Enemy enemy,
        float damageScale,
        ref List<float>? hunterDamages,
        ref List<EnemyShotRequest>? shots)
    {
        var (targetVx, targetVy) = ComputeDroneTargetVelocity(map, hunter, enemy);

        var step = Tuning.DroneAccel * Tuning.Dt;
        enemy.VX = Approach(enemy.VX, targetVx, step);
        enemy.VY = Approach(enemy.VY, targetVy, step);

        var halfW = enemy.Width / 2f;
        var (nextX, nextVx) = collision.MoveBodyX(enemy.X, enemy.Y, enemy.VX, halfW, enemy.Height);
        enemy.X = nextX;
        enemy.VX = nextVx;
        var (nextY, nextVy, _) = collision.MoveBodyY(enemy.X, enemy.Y, enemy.VY, halfW, enemy.Height, allowOneWay: false);
        enemy.Y = nextY;
        enemy.VY = nextVy;
        enemy.Grounded = false;

        CheckHunterContactDamage(enemy, hunter, Tuning.DroneContactDamage * damageScale, ref hunterDamages);
        UpdateEnemyRangedAttack(map, hunter, enemy, Tuning.DroneFireRange, Tuning.DroneFireInterval, Tuning.DroneShotDamage * damageScale, ref shots);
    }

    static (float Vx, float Vy) ComputeDroneTargetVelocity(TileMap map, HunterState hunter, Enemy enemy)
    {
        var droneCenter = (X: enemy.X, Y: enemy.Y - enemy.Height / 2f);
        var hunterCenter = (X: hunter.X, Y: hunter.Y - Tuning.HunterHeight / 2f);
        var halfW = enemy.Width / 2f;
        var halfH = enemy.Height / 2f;

        if (DronePathfinder.HasClearFlightPath(
            map, new Segment(droneCenter.X, droneCenter.Y, hunterCenter.X, hunterCenter.Y), halfW, halfH))
        {
            enemy.Path = null;
            enemy.RepathCooldown = 0;

            var hoverTarget = (X: hunter.X, Y: hunter.Y - Tuning.HunterHeight * 1.3f);
            var canHoverAbove = DronePathfinder.HasClearFlightPath(
                map, new Segment(droneCenter.X, droneCenter.Y, hoverTarget.X, hoverTarget.Y), halfW, halfH);
            var steerTarget = canHoverAbove ? hoverTarget : hunterCenter;
            return SteerToward(droneCenter, steerTarget, Tuning.DroneSpeed, Tuning.DronePreferredRange);
        }

        RefreshDronePath(map, enemy, droneCenter, hunterCenter);
        if (enemy.Path is not { Count: > 0 })
            return (0f, 0f);

        var waypoint = DronePathfinder.PickWaypoint(map, droneCenter, enemy.Path, halfW, halfH);
        return SteerToward(droneCenter, waypoint, Tuning.DroneSpeed);
    }

    static void RefreshDronePath(
        TileMap map, Enemy enemy, (float X, float Y) droneCenter, (float X, float Y) hunterCenter)
    {
        if (enemy.RepathCooldown <= 0)
        {
            enemy.Path = DronePathfinder.FindPath(map, droneCenter.X, droneCenter.Y, hunterCenter.X, hunterCenter.Y);
            enemy.RepathCooldown = Tuning.DroneRepathInterval - 1;
        }
        else
        {
            enemy.RepathCooldown--;
        }
    }

    static (float Vx, float Vy) SteerToward(
        (float X, float Y) from, (float X, float Y) to, float speed, float minDistance = 1f)
    {
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        var dist = MathF.Sqrt(dx * dx + dy * dy);
        if (dist <= Math.Max(minDistance, 1f))
            return (0f, 0f);
        return (dx / dist * speed, dy / dist * speed);
    }
}

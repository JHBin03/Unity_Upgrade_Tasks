using System.Collections.Generic;
using UnityEngine;

internal enum DungeonRushAttack
{
    Horizontal,
    Return,
    Overhead
}

internal sealed class DungeonRushCombat
{
    public const float GripRadius = 19f;
    public const float BladeStartRadius = 25f;
    public const float BladeHalfWidth = 4f;
    private const float ComboGraceDuration = 0.22f;
    public static readonly Vector2 OriginOffset = Vector2.up * 17f;

    private readonly HashSet<DungeonRushEnemies.Enemy> hitThisSwing = new();
    private float damageCooldown;
    private int swingDamage;
    private bool bufferedAttack;

    public DungeonRushAttack Attack { get; private set; }
    public bool IsOverhead => Attack == DungeonRushAttack.Overhead;
    public float WindupDuration => IsOverhead ? 0.16f : 0.085f;
    public float CutEndTime => WindupDuration + (IsOverhead ? 0.12f : 0.145f);
    public float PoseEndTime => IsOverhead ? 0.46f : 0.36f;
    private float SwingDuration => IsOverhead ? 0.52f : 0.39f;
    public float SwingTime { get; private set; } = float.PositiveInfinity;
    public bool IsSwinging => SwingTime < SwingDuration;
    public bool IsSwingSoundDue { get; private set; }
    public Vector2 SwingOrigin { get; private set; }
    public Vector2 Aim { get; private set; } = Vector2.down;
    public int SweepDirection { get; private set; } = 1;
    public bool IsPlayerFlashing => damageCooldown > 0.65f;
    public bool LocksMovement => SwingTime < CutEndTime;
    public float SlashProgress => GetSlashProgress(SwingTime);

    public void Reset()
    {
        CancelSwing();
        Aim = Vector2.down;
        SweepDirection = 1;
        damageCooldown = 0f;
    }

    public void CancelSwing()
    {
        Attack = DungeonRushAttack.Horizontal;
        SwingTime = float.PositiveInfinity;
        bufferedAttack = false;
        IsSwingSoundDue = false;
        hitThisSwing.Clear();
    }

    public bool TryBeginSwing(Vector2 player, Vector2 aimPoint, int damage, bool pressed, bool held)
    {
        if (IsSwinging)
        {
            bufferedAttack |= pressed;
            return false;
        }

        if (!pressed && !held && !bufferedAttack)
            return false;

        Attack = SwingTime >= SwingDuration + ComboGraceDuration || IsOverhead
            ? DungeonRushAttack.Horizontal
            : Attack + 1;
        bufferedAttack = false;
        SwingOrigin = player + OriginOffset;
        Vector2 direction = aimPoint - SwingOrigin;
        if (direction.sqrMagnitude >= 1f)
            Aim = direction.normalized;
        bool mirror = DungeonRushMovement.FacingFor(Aim) >= DungeonRushFacing.UpLeft;
        SweepDirection = (Attack == DungeonRushAttack.Return) != mirror ? -1 : 1;
        swingDamage = damage;
        SwingTime = 0f;
        hitThisSwing.Clear();
        return true;
    }

    public int Tick(float step, DungeonRushSword sword, List<DungeonRushEnemies.Enemy> enemies)
    {
        damageCooldown -= step;
        float previousTime = SwingTime;
        // Start the grace period once the last recovery frame has played.
        SwingTime = previousTime < SwingDuration
            ? Mathf.Min(previousTime + step, SwingDuration)
            : previousTime + step;

        IsSwingSoundDue = previousTime < WindupDuration && SwingTime >= WindupDuration;
        if (sword == null || SwingTime < WindupDuration || previousTime >= CutEndTime)
            return 0;

        float start = GetSlashAngle(sword, GetSlashProgress(previousTime));
        float end = GetSlashAngle(sword, SlashProgress);
        float minAngle = Mathf.Min(start, end);
        float maxAngle = Mathf.Max(start, end);
        float contactRadius = DungeonRushEnemies.EnemyRadius + BladeHalfWidth;
        int defeated = 0;
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            var enemy = enemies[i];
            if (hitThisSwing.Contains(enemy) ||
                !BladeTouches(enemy.Position - SwingOrigin, sword.Reach, minAngle, maxAngle, contactRadius))
                continue;

            hitThisSwing.Add(enemy);
            enemy.HitFlash = 0.12f;
            enemy.Health -= swingDamage;
            if (enemy.Health <= 0)
            {
                enemies.RemoveAt(i);
                defeated++;
            }
        }

        return defeated;
    }

    public float GetSlashAngle(DungeonRushSword sword, float progress)
    {
        float halfArc = GetHalfArc(sword);
        return Mathf.Lerp(-halfArc, halfArc, progress) * SweepDirection;
    }

    public float GetHalfArc(DungeonRushSword sword) => IsOverhead ? sword.HalfArc * 0.26f : sword.HalfArc;

    public static Vector2 DirectionAt(Vector2 aim, float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        float x = Mathf.Cos(radians);
        float y = Mathf.Sin(radians);
        return new Vector2(aim.x * x - aim.y * y, aim.x * y + aim.y * x);
    }

    private float GetSlashProgress(float time)
    {
        float progress = Mathf.InverseLerp(WindupDuration, CutEndTime, time);
        return Mathf.SmoothStep(0f, 1f, progress);
    }

    private bool BladeTouches(Vector2 offset, float reach, float minAngle, float maxAngle, float contactRadius)
    {
        float distance = offset.magnitude;
        if (distance > reach + contactRadius || distance < BladeStartRadius - contactRadius)
            return false;

        float angle = Vector2.SignedAngle(Aim, offset);
        if (angle >= minAngle && angle <= maxAngle)
            return true;

        // Across +/-180 degrees either boundary can be the nearest one.
        float contactSquared = contactRadius * contactRadius;
        return DistanceToBladeSquared(offset, DirectionAt(Aim, minAngle), reach) <= contactSquared ||
            DistanceToBladeSquared(offset, DirectionAt(Aim, maxAngle), reach) <= contactSquared;
    }

    private static float DistanceToBladeSquared(Vector2 offset, Vector2 blade, float reach)
    {
        float nearest = Mathf.Clamp(Vector2.Dot(offset, blade), BladeStartRadius, reach);
        return (offset - nearest * blade).sqrMagnitude;
    }

    public bool TakeContactDamage(Vector2 player, IReadOnlyList<DungeonRushEnemies.Enemy> enemies)
    {
        if (damageCooldown > 0f)
            return false;

        const float contactRadius = DungeonRushMovement.PlayerRadius + DungeonRushEnemies.EnemyRadius;
        foreach (var enemy in enemies)
        {
            if ((enemy.Position - player).sqrMagnitude <= contactRadius * contactRadius)
            {
                damageCooldown = 0.85f;
                return true;
            }
        }

        return false;
    }
}

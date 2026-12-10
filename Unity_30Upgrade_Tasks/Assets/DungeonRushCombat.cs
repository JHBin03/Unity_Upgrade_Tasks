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
    private readonly List<DungeonRushHitFeedback.Contact> hits = new();
    private readonly List<DungeonRushEnemies.Enemy> defeatedEnemies = new();
    public IReadOnlyList<DungeonRushEnemies.Enemy> DefeatedEnemies => defeatedEnemies;
    public IReadOnlyList<DungeonRushHitFeedback.Contact> Hits => hits;
    private float damageCooldown;
    private int swingDamage;
    private bool bufferedAttack;

    public DungeonRushAttack Attack { get; private set; }
    public DungeonRushWeaponKind WeaponKind { get; private set; }
    public void SelectWeapon(DungeonRushWeaponKind kind)
    {
        CancelSwing();
        WeaponKind = kind;
    }
    public bool IsSpear => WeaponKind == DungeonRushWeaponKind.Spear;
    public bool IsHammer => WeaponKind == DungeonRushWeaponKind.Hammer;
    public bool IsHeavyHit => IsHammer || IsOverhead;
    public bool IsOverhead => Attack == DungeonRushAttack.Overhead;
    public float WindupDuration => IsHammer ? 0.42f : IsSpear ? 0.14f : IsOverhead ? 0.16f : 0.085f;
    public float CutEndTime => WindupDuration + (IsHammer ? 0.18f : IsSpear ? 0.10f : IsOverhead ? 0.12f : 0.145f);
    public static float RecoveryTime(DungeonRushWeaponKind kind, bool overhead = false) =>
        kind == DungeonRushWeaponKind.Hammer ? 0.94f : kind == DungeonRushWeaponKind.Spear ? 0.48f : overhead ? 0.46f : 0.36f;
    public float PoseEndTime => RecoveryTime(WeaponKind, IsOverhead);
    private float SwingDuration => IsHammer ? 1f : IsSpear ? 0.54f : IsOverhead ? 0.52f : 0.39f;
    public float SwingTime { get; private set; } = float.PositiveInfinity;
    // Keep the clamped final recovery frame visible until the next input update.
    public bool IsSwinging => SwingTime <= SwingDuration;
    public bool IsSwingSoundDue { get; private set; }
    public Vector2 SwingOrigin { get; private set; }
    public Vector2 Aim { get; private set; } = Vector2.down;
    public int SweepDirection { get; private set; } = 1;
    public bool IsPlayerFlashing => damageCooldown > 0.65f;
    public bool LocksMovement => SwingTime < CutEndTime;
    public const float ShockwaveRange = 260f;
    public float ShockwaveRadius => ShockwaveRange * Mathf.Clamp01((SwingTime - WindupDuration) / .4f);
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
        hits.Clear();
        defeatedEnemies.Clear();
    }

    public bool TryBeginSwing(Vector2 player, Vector2 aimPoint, int damage, bool pressed, bool held)
    {
        if (IsSwinging)
        {
            // Reserve only the next hit, even when several clicks arrive during a swing.
            bufferedAttack |= pressed;
            // Let the final recovery pose lead directly into the next windup.
            if (SwingTime < PoseEndTime)
                return false;
        }

        if (!pressed && !held && !bufferedAttack)
            return false;

        Attack = WeaponKind != DungeonRushWeaponKind.Sword || SwingTime >= SwingDuration + ComboGraceDuration || IsOverhead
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
        IsSwingSoundDue = false;
        hitThisSwing.Clear();
        return true;
    }

    public int Tick(float step, DungeonRushSword sword, List<DungeonRushEnemies.Enemy> enemies)
    {
        hits.Clear();
        defeatedEnemies.Clear();
        damageCooldown -= step;
        float previousTime = SwingTime;
        // Start the grace period once the last recovery frame has played.
        SwingTime = previousTime < SwingDuration
            ? Mathf.Min(previousTime + step, SwingDuration)
            : previousTime + step;

        IsSwingSoundDue = previousTime < WindupDuration && SwingTime >= WindupDuration;
        if (sword == null || SwingTime < WindupDuration || previousTime >= (sword.CreatesShockwave ? WindupDuration + .4f : CutEndTime))
            return 0;

        float start = GetSlashAngle(sword, GetSlashProgress(previousTime));
        float end = GetSlashAngle(sword, SlashProgress);
        float minAngle = Mathf.Min(start, end);
        float maxAngle = Mathf.Max(start, end);
        int defeated = 0;
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            var enemy = enemies[i];
            float contactRadius = enemy.HitRadius + BladeHalfWidth;
            // A spear sweeps a thin capsule along its fixed aim, never a sword fan.
            bool touches = IsSpear
                ? DistanceToBladeSquared(enemy.Position - SwingOrigin, Aim,
                    Mathf.Lerp(BladeStartRadius, sword.Reach, SlashProgress)) <= contactRadius * contactRadius
                : BladeTouches(enemy.Position - SwingOrigin, sword.Reach, minAngle, maxAngle, contactRadius);
            if (sword.CreatesShockwave)
            {
                float distance = Vector2.Distance(enemy.Position, SwingOrigin);
                float before = ShockwaveRange * Mathf.Clamp01((previousTime - WindupDuration) / .4f);
                touches = distance >= before - contactRadius - 10 && distance <= ShockwaveRadius + contactRadius + 10;
            }
            if (hitThisSwing.Contains(enemy) || !touches)
                continue;

            hitThisSwing.Add(enemy);
            Vector2 impactDirection = enemy.Position - SwingOrigin;
            impactDirection = impactDirection.sqrMagnitude > 0.001f ? impactDirection.normalized : Aim;
            hits.Add(new DungeonRushHitFeedback.Contact(
                enemy.Position - impactDirection * enemy.HitRadius * 0.6f,
                impactDirection, IsHeavyHit));
            enemy.Health -= swingDamage * enemy.DamageMultiplier;
            if (enemy.Health <= 0)
            {
                defeatedEnemies.Add(enemy);
                enemies.RemoveAt(i);
                defeated++;
            }
            else
            {
                Vector2 pushDirection = enemy.Position - SwingOrigin;
                enemy.ReactToHit(pushDirection.sqrMagnitude > 0.001f ? pushDirection : Aim, IsHeavyHit);
            }
        }

        return defeated;
    }

    public float GetSlashAngle(DungeonRushSword sword, float progress)
    {
        float halfArc = GetHalfArc(sword);
        return Mathf.Lerp(-halfArc, halfArc, progress) * SweepDirection;
    }

    public float GetHalfArc(DungeonRushSword sword) => IsSpear ? 0f : IsHammer ? sword.HalfArc : IsOverhead ? sword.HalfArc * 0.26f : sword.HalfArc;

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

    public bool TakeEnemyDamage(bool attackHit)
    {
        if (!attackHit || damageCooldown > 0f)
            return false;
        damageCooldown = 0.85f;
        return true;
    }
}

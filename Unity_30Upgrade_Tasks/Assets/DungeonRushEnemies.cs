using System.Collections.Generic;
using UnityEngine;

internal enum DungeonRushEnemyKind { Wolf, Archer, Boar }
internal enum DungeonRushEnemyState { Moving, Windup, Attacking, Recovery, Idle, Returning }

internal sealed class DungeonRushEnemies
{
    public const float EnemyRadius = 12f;
    public const int GroupCount = 3;

    internal sealed class Enemy
    {
        public Vector2 Position;
        public Vector2 Home;
        public int GroupId = -1;
        public int MaxHealth = 2;
        public float HitRadius = EnemyRadius;
        public bool Immovable;
        public int DamageMultiplier = 1;
        public float DetectionRange = 140f;
        public float ChaseRange = 260f;
        public float LeashRange = 220f;
        public bool AlertPending;
        public List<Vector2> ReturnPath;
        public int ReturnWaypoint;
        public int Health;
        public DungeonRushEnemyKind Kind;
        public int ExperienceReward => Kind switch
        {
            DungeonRushEnemyKind.Wolf => 20,
            DungeonRushEnemyKind.Archer => 30,
            DungeonRushEnemyKind.Boar => 50,
            _ => 0
        };
        public DungeonRushEnemyState State;
        public Vector2 Facing = Vector2.left;
        public float StateTime;
        public float AnimationTime;
        public float Cooldown;
        public bool AttackConnected;
        public int AttackSerial;
        public float WindupDuration => Kind == DungeonRushEnemyKind.Wolf ? 0.32f : Kind == DungeonRushEnemyKind.Archer ? 0.7f : 0.8f;
        public float Preparation => State == DungeonRushEnemyState.Windup ? Mathf.Clamp01(StateTime / WindupDuration) : 0f;
        public float HitFlash;
        public float HitStun { get; private set; }
        public float KnockbackTime { get; private set; }
        private Vector2 knockbackVelocity;

        public void ReactToHit(Vector2 direction, bool finisher)
        {
            if (Immovable) { HitFlash = 0.12f; return; }
            // A sword hit cancels the current tell/attack before damage can be dealt.
            if (State != DungeonRushEnemyState.Returning)
            {
                State = DungeonRushEnemyState.Moving;
                AlertPending = true;
            }
            StateTime = 0f;
            ReturnPath = null;
            Cooldown = 0.45f;
            HitFlash = 0.12f;
            HitStun = finisher ? 0.36f : 0.18f;
            KnockbackTime = finisher ? 0.28f : 0.12f;
            float distance = finisher ? 96f : 4f;
            knockbackVelocity = direction.normalized * (2f * distance / KnockbackTime);
        }

        public float AdvanceReaction(float step)
        {
            float chaseStep = Mathf.Max(0f, step - HitStun);
            HitStun = Mathf.Max(0f, HitStun - step);
            float pushStep = Mathf.Min(step, KnockbackTime);
            if (pushStep > 0f)
            {
                // Integrate a slowing push so distance stays the same at any frame rate.
                float remaining = 1f - pushStep / KnockbackTime;
                Vector2 displacement = knockbackVelocity * (pushStep * (1f + remaining) * 0.5f);
                Position = MoveWithinBounds(Position, displacement);
                knockbackVelocity *= remaining;
                KnockbackTime = Mathf.Max(0f, KnockbackTime - pushStep);
            }
            return chaseStep;
        }
    }

    internal sealed class Arrow
    {
        public Vector2 Position;
        public Vector2 Direction;
        public float Life = 2.5f;
        public Enemy Owner;
    }

    public List<Enemy> Active { get; } = new();
    public List<Arrow> Arrows { get; } = new();
    public bool PlayerHit { get; private set; }
    public const float RespawnDelay = 20f, RespawnSafeRadius = 180f;
    private readonly float[] respawnRemaining = new float[GroupCount * 3];
    public float[] CaptureRespawns() => (float[])respawnRemaining.Clone();
    public void ScheduleRespawn(Enemy enemy)
    {
        if (enemy.GroupId < 0 || enemy.GroupId >= GroupCount || enemy.Health > 0) return;
        int slot = enemy.GroupId * 3 + (int)enemy.Kind;
        if (respawnRemaining[slot] < 0) respawnRemaining[slot] = RespawnDelay;
    }
    public void RestoreForest(int[] health, float[] remaining)
    {
        foreach (var e in Active)
        {
            int slot = e.GroupId * 3 + (int)e.Kind;
            e.Health = Mathf.Min(e.MaxHealth, health[slot]);
            respawnRemaining[slot] = e.Health > 0 ? -1 : remaining != null && remaining.Length == respawnRemaining.Length && remaining[slot] >= 0 ? remaining[slot] : RespawnDelay;
        }
        Active.RemoveAll(e => e.Health <= 0);
    }
    public void TickRespawns(Vector2 player, float step)
    {
        for (int slot = 0; slot < respawnRemaining.Length; slot++)
        {
            if (respawnRemaining[slot] < 0) continue;
            respawnRemaining[slot] = Mathf.Max(0, respawnRemaining[slot] - Mathf.Max(0, step));
            if (respawnRemaining[slot] > .0001f) continue;
            int group = slot / 3, kind = slot % 3;
            Vector2[] centers = { new(-490, -45), new(280, 40), new(650, 50) };
            Vector2[] offsets = { new(-28, -22), new(0, 20), new(26, -25) };
            Vector2 home = centers[group] + offsets[kind];
            if (Vector2.Distance(home, player) < RespawnSafeRadius) continue;
            // Each spawn is a new life: XP/loot remain idempotent for each death.
            Active.RemoveAll(e => e.GroupId == group && (int)e.Kind == kind && e.Health <= 0);
            Active.Add(new Enemy { Position = home, Home = home, GroupId = group,
                Kind = (DungeonRushEnemyKind)kind, Health = 3 + group, MaxHealth = 3 + group,
                State = DungeonRushEnemyState.Idle, DetectionRange = kind == 0 ? 125 : kind == 1 ? 150 : 135 });
            respawnRemaining[slot] = -1;
        }
    }

    public void Reset()
    {
        Active.Clear();
        Arrows.Clear();
        PlayerHit = false;
        System.Array.Fill(respawnRemaining, -1f);
    }

    public void SpawnForestGroups()
    {
        Reset();
        // Fixed clearings on the trail; the open north/south margins allow bypassing.
        Vector2[] centers = { new(-490, -45), new(280, 40), new(650, 50) };
        Vector2[] slots = { new(-28, -22), new(0, 20), new(26, -25) };
        for (int group = 0; group < centers.Length; group++)
        for (int i = 0; i < slots.Length; i++)
        {
            Vector2 home = centers[group] + slots[i];
            Active.Add(new Enemy { Position = home, Home = home, GroupId = group,
                Health = 3 + group, MaxHealth = 3 + group,
                Kind = (DungeonRushEnemyKind)i, State = DungeonRushEnemyState.Idle,
                DetectionRange = i == 0 ? 125f : i == 1 ? 150f : 135f });
        }
    }

    public int RemainingGroups
    {
        get
        {
            var groups = new HashSet<int>();
            foreach (Enemy e in Active) groups.Add(e.GroupId);
            return groups.Count;
        }
    }

    private void AlertGroup(Enemy source)
    {
        foreach (Enemy e in Active)
            if (e == source || (source.GroupId >= 0 && e.GroupId == source.GroupId))
                if (e.State == DungeonRushEnemyState.Idle && e.Cooldown <= 0f)
                    Enter(e, DungeonRushEnemyState.Moving);
    }

    public void Chase(Vector2 player, int difficulty, float step)
    {
        PlayerHit = false;
        // Small simulation slices prevent fast charges/arrows tunnelling at low frame rates.
        while (step > 0f)
        {
            float dt = Mathf.Min(step, 1f / 120f);
            // Evaluate perception before movement so list order cannot spread alerts.
            foreach (Enemy enemy in Active)
            {
                bool seesPlayer = enemy.State == DungeonRushEnemyState.Idle && enemy.Cooldown <= 0f
                    && Vector2.Distance(enemy.Position, player) <= enemy.DetectionRange
                    && HasLineOfSight(enemy.Position, player);
                if (seesPlayer || enemy.AlertPending) AlertGroup(enemy);
                enemy.AlertPending = false;
            }
            foreach (Enemy enemy in Active)
            {
                enemy.AnimationTime += dt;
                float available = enemy.AdvanceReaction(dt);
                if (available > 0f)
                    TickEnemy(enemy, player, difficulty, available);
            }
            TickArrows(player, dt);
            step -= dt;
        }
    }

    private void TickEnemy(Enemy e, Vector2 player, int difficulty, float dt)
    {
        e.Cooldown = Mathf.Max(0f, e.Cooldown - dt);
        e.StateTime += dt;
        Vector2 offset = player - e.Position;
        float distance = offset.magnitude;
        if (e.GroupId >= 0 && e.State != DungeonRushEnemyState.Idle
            && e.State != DungeonRushEnemyState.Returning
            && (distance > e.ChaseRange || Vector2.Distance(e.Position, e.Home) > e.LeashRange
                || Vector2.Distance(player, e.Home) > e.LeashRange + 40f))
        {
            Enter(e, DungeonRushEnemyState.Returning);
            e.ReturnPath = null;
            e.AttackConnected = false;
            Arrows.RemoveAll(a => a.Owner == e);
        }
        if (e.State == DungeonRushEnemyState.Idle) return;
        if (e.State == DungeonRushEnemyState.Returning)
        {
            Vector2 homeward = DungeonRushNavigation.ReturnDisplacement(e, 110f * dt);
            if (homeward.sqrMagnitude > 0f) e.Facing = homeward.normalized;
            e.Position = MoveWithinBounds(e.Position, homeward);
            if (Vector2.Distance(e.Position, e.Home) <= 1f)
            {
                e.Position = e.Home;
                e.Cooldown = 1f;
                Enter(e, DungeonRushEnemyState.Idle);
            }
            return;
        }
        if (e.State == DungeonRushEnemyState.Recovery)
        {
            if (e.StateTime >= (e.Kind == DungeonRushEnemyKind.Boar ? 1.0f : 0.45f))
                Enter(e, DungeonRushEnemyState.Moving);
            return;
        }
        if (e.State == DungeonRushEnemyState.Windup)
        {
            // Facing is locked for the entire tell, so sidestepping always works.
            if (e.StateTime < e.WindupDuration)
                return;
            Enter(e, DungeonRushEnemyState.Attacking);
            if (e.Kind == DungeonRushEnemyKind.Archer)
            {
                Arrows.Add(new Arrow { Position = e.Position + e.Facing * 19f, Direction = e.Facing, Owner = e });
                e.Cooldown = 1.0f;
                Enter(e, DungeonRushEnemyState.Recovery);
                return;
            }
        }
        if (e.State == DungeonRushEnemyState.Attacking)
        {
            if (e.Kind == DungeonRushEnemyKind.Wolf)
            {
                if (!e.AttackConnected && distance <= 54f && (distance < 1f || Vector2.Dot(e.Facing, offset.normalized) > 0.45f)
                    && HasLineOfSight(e.Position, player))
                {
                    e.AttackConnected = true;
                    PlayerHit = true;
                }
                if (e.StateTime >= 0.12f)
                {
                    e.Cooldown = 0.55f;
                    Enter(e, DungeonRushEnemyState.Recovery);
                }
            }
            else
            {
                Vector2 previous = e.Position;
                Vector2 stride = e.Facing * (370f * dt);
                Vector2 target = previous + stride;
                // Charges stop on impact instead of sliding around obstacles.
                Vector2 moved = MoveWithinBounds(previous, stride);
                bool blocked = (moved - target).sqrMagnitude > 0.01f;
                if (!blocked) e.Position = moved;
                float radius = EnemyRadius + DungeonRushMovement.PlayerRadius;
                if (!e.AttackConnected && (e.Position - player).sqrMagnitude <= radius * radius)
                {
                    e.AttackConnected = true;
                    PlayerHit = true;
                }
                if (blocked || e.StateTime >= 0.7f)
                {
                    e.Cooldown = .9f;
                    Enter(e, DungeonRushEnemyState.Recovery);
                }
            }
            return;
        }

        if (distance > 0.01f) e.Facing = offset / distance;
        float range = e.Kind == DungeonRushEnemyKind.Wolf ? 43f : e.Kind == DungeonRushEnemyKind.Archer ? 300f : 245f;
        if (distance <= range && e.Cooldown <= 0f && HasLineOfSight(e.Position, player))
        {
            // Archers retreat before drawing if the player is already too close.
            if (e.Kind != DungeonRushEnemyKind.Archer || distance >= 145f)
            {
                e.AttackConnected = false;
                Enter(e, DungeonRushEnemyState.Windup);
                return;
            }
        }
        // Wait at bite range during cooldown rather than walking inside the player.
        if (e.Kind == DungeonRushEnemyKind.Wolf && distance <= 43f) return;
        float speed = (e.Kind == DungeonRushEnemyKind.Wolf ? 83f : e.Kind == DungeonRushEnemyKind.Archer ? 64f : 48f) + difficulty * 7f;
        speed *= 1.08f;
        Vector2 destination = player;
        if (e.Kind == DungeonRushEnemyKind.Archer)
        {
            if (distance < 155f) destination = e.Position - e.Facing * 100f;
            else if (distance <= 215f && HasLineOfSight(e.Position, player)) return;
        }
        Vector2 displacement = DungeonRushForest.GetChaseDisplacement(e.Position, destination, speed * dt, EnemyRadius);
        e.Position = MoveWithinBounds(e.Position, displacement);
    }

    private static void Enter(Enemy e, DungeonRushEnemyState state)
    {
        if (state == DungeonRushEnemyState.Attacking) e.AttackSerial++;
        e.State = state;
        e.StateTime = 0f;
    }

    private void TickArrows(Vector2 player, float dt)
    {
        for (int i = Arrows.Count - 1; i >= 0; i--)
        {
            Arrow arrow = Arrows[i];
            Vector2 next = arrow.Position + arrow.Direction * (260f * dt);
            arrow.Life -= dt;
            bool blocked = !DungeonRushMovement.FloorBounds.Contains(next)
                || (DungeonRushForest.Move(arrow.Position, next - arrow.Position, 3f) - next).sqrMagnitude > 0.01f;
            bool hit = !blocked && Vector2.Distance(next, player) <= DungeonRushMovement.PlayerRadius + 3f;
            if (hit) PlayerHit = true;
            if (blocked || hit || arrow.Life <= 0f) Arrows.RemoveAt(i);
            else arrow.Position = next;
        }
    }

    internal static bool HasLineOfSight(Vector2 from, Vector2 to)
    {
        Vector2 displacement = to - from;
        return (DungeonRushForest.Move(from, displacement, 3f) - to).sqrMagnitude < 0.01f;
    }

    private static Vector2 MoveWithinBounds(Vector2 position, Vector2 displacement)
    {
        Rect floor = DungeonRushMovement.FloorBounds;
        Vector2 target = position + displacement;
        target.x = Mathf.Clamp(target.x, floor.xMin + EnemyRadius, floor.xMax - EnemyRadius);
        target.y = Mathf.Clamp(target.y, floor.yMin + EnemyRadius, floor.yMax - EnemyRadius);
        return DungeonRushForest.Move(position, target - position, EnemyRadius);
    }
}

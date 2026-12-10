using System.Collections.Generic;
using UnityEngine;

internal enum GuardianPhase { Dormant, RootWarning, FanWarning, Firing, Recovery, Defeated }

// A fixed, damageable boss. Transient hazards end on travel; health lasts until restart.
internal sealed class DungeonRushGuardian
{
    public static readonly Vector2 Position = new(150, 80);
    public const int MaxHealth = 80;
    public const float RootRadius = 20f;
    public readonly DungeonRushEnemies.Enemy Body = new();
    public readonly List<DungeonRushEnemies.Enemy> Targets = new();
    public readonly List<Vector2> Roots = new();
    public int AttackSerial { get; private set; }
    public GuardianPhase Phase { get; private set; }
    public float Time { get; private set; }
    public Vector2 Aim { get; private set; } = Vector2.left;
    public int Health => Mathf.Max(0, Body.Health);
    public bool Defeated => Health == 0;
    public bool Enraged => Health <= MaxHealth / 2;
    // Lock the complete pattern at its start so crossing 50% never shortens an existing tell.
    public bool StrongPattern { get; private set; }
    public bool Engaged => Phase != GuardianPhase.Dormant && Phase != GuardianPhase.Defeated;
    public bool RootsActive => Phase == GuardianPhase.FanWarning || Phase == GuardianPhase.Firing;
    public float Range => StrongPattern ? 410f : 360f;
    public float HalfAngle => StrongPattern ? 55f : 40f;
    public float Duration => Phase switch
    {
        GuardianPhase.RootWarning => .95f,
        GuardianPhase.FanWarning => StrongPattern ? .85f : 1.15f,
        GuardianPhase.Firing => StrongPattern ? .7f : .25f,
        GuardianPhase.Recovery => StrongPattern ? 2.1f : 2.6f,
        _ => 0f
    };
    public string Status => Defeated ? "제압 완료 · 뿌리가 사라졌습니다" : Phase switch
    {
        GuardianPhase.Dormant => "가까이 다가가면 전투 시작",
        GuardianPhase.RootWarning => "뿌리 예고 · 노란 원에서 벗어나세요!",
        GuardianPhase.FanWarning => "가시 예고 · 부채꼴 밖으로 피하세요!",
        GuardianPhase.Firing => StrongPattern ? "강화 가시 · 2연속 분출!" : "가시 분출!",
        _ => $"반격 기회!  {Mathf.Max(0, Duration - Time):0.0}초"
    };
    public DungeonRushGuardian() { Reset(); }
    public void Reset()
    {
        Body.Position = Position; Body.Health = Body.MaxHealth = MaxHealth;
        Body.HitRadius = 68; Body.Immovable = true; Body.HitFlash = 0;
        Targets.Clear(); Targets.Add(Body); Leave();
    }
    public void Leave()
    {
        Roots.Clear(); Time = 0; Phase = Defeated ? GuardianPhase.Defeated : GuardianPhase.Dormant;
    }
    private void Begin(Vector2 player)
    {
        StrongPattern = Enraged;
        Aim = (player - Position).sqrMagnitude > 1 ? (player - Position).normalized : Vector2.left;
        Roots.Clear();
        Vector2 side = new(-Aim.y, Aim.x);
        for (int row = 0; row < (StrongPattern ? 2 : 1); row++)
        for (int sign = -1; sign <= 1; sign += 2)
        for (int i = 0; i < 3; i++)
            Roots.Add(Position + Aim * (190 + row * 100) + side * (sign * (108 + i * 37)));
        Phase = GuardianPhase.RootWarning; Time = 0;
    }
    public void CheckDefeat()
    {
        if (!Defeated) return;
        Phase = GuardianPhase.Defeated; Roots.Clear(); Time = 0;
    }
    public bool InFan(Vector2 player)
    {
        Vector2 offset = player - Position;
        float radius = DungeonRushMovement.PlayerRadius;
        if (offset.magnitude > Range + radius) return false;
        float padding = Mathf.Asin(Mathf.Clamp01(radius / Mathf.Max(radius, offset.magnitude))) * Mathf.Rad2Deg;
        return Mathf.Abs(Vector2.SignedAngle(Aim, offset)) <= HalfAngle + padding;
    }
    public bool Tick(Vector2 player, float step)
    {
        CheckDefeat();
        if (Defeated || step <= 0) return false;
        if (!Engaged) Begin(player);
        Body.HitFlash = Mathf.Max(0, Body.HitFlash - step);
        bool hit = false;
        // Consume boundaries so low frame rates cannot skip an attack or its recovery.
        while (step > 0)
        {
            float slice = Mathf.Min(step, Duration - Time);
            float before = Time; Time += slice; step -= slice;
            if (Phase == GuardianPhase.Firing && StrongPattern && before < .45f && Time >= .45f)
                { AttackSerial++; hit |= InFan(player); }
            if (Time + .00001f < Duration) break;
            Time = 0;
            if (Phase == GuardianPhase.RootWarning)
            {
                // Never materialize a solid root around the player's feet.
                Roots.RemoveAll(p => Vector2.Distance(p, player + DungeonRushMovement.PlayerFootOffset) < RootRadius + DungeonRushMovement.PlayerRadius + 2);
                Phase = GuardianPhase.FanWarning;
            }
            else if (Phase == GuardianPhase.FanWarning) { Phase = GuardianPhase.Firing; AttackSerial++; hit |= InFan(player); }
            else if (Phase == GuardianPhase.Firing) { Phase = GuardianPhase.Recovery; Roots.Clear(); }
            else Begin(player);
        }
        return hit;
    }
    public Vector2 Move(Vector2 feet, Vector2 displacement, float radius)
    {
        int steps = Mathf.CeilToInt(displacement.magnitude / 5f);
        if (steps == 0) return feet;
        Vector2 stride = displacement / steps;
        bool Clear(Vector2 at)
        {
            if (Vector2.Distance(at, Position) < 68 + radius) return false;
            if (RootsActive) foreach (Vector2 root in Roots)
                if (Vector2.Distance(at, root) < RootRadius + radius) return false;
            return true;
        }
        for (int i = 0; i < steps; i++)
        {
            Vector2 next = feet + stride;
            if (Clear(next)) feet = next;
            else
            {
                Vector2 x = new(next.x, feet.y); if (Clear(x)) feet = x;
                Vector2 y = new(feet.x, next.y); if (Clear(y)) feet = y;
            }
        }
        return feet;
    }
}

internal sealed partial class DungeonRushRun
{
    public DungeonRushGuardian Guardian { get; } = new();
    private void StepGuardian(Vector2 direction, Vector2 aim, bool pressed, bool held, bool rolling, float step)
    {
        QueueActions(direction, pressed, rolling);
        step = HitFeedback.Advance(Mathf.Max(0, step));
        if (step <= 0) return;
        pressed = pausedAttackPressed; rolling = pausedRollPressed;
        pausedAttackPressed = pausedRollPressed = false;
        // Small simulation slices preserve roll immunity at each actual damage instant.
        while (step > 0 && Health > 0 && !Guardian.Defeated)
        {
            float slice = Mathf.Min(step, 1f / 144f); step -= slice;
            if (rolling && movement.TryBeginRoll(queuedRollDirection, movement.Facing)) combat.CancelSwing();
            rolling = false;
            if (!movement.IsRolling && EquippedSword != null && combat.TryBeginSwing(PlayerPosition, aim, AttackDamage(EquippedSword), pressed, held)) movement.Face(combat.Aim);
            pressed = false;
            float walk = movement.AdvanceRoll(slice);
            if (walk > 0 && !combat.LocksMovement) movement.Move(direction, walk);
            combat.Tick(slice, EquippedSword, Guardian.Targets);
            SwingSoundDue |= combat.IsSwingSoundDue;
            HitFeedback.Register(combat.Hits);
            Guardian.CheckDefeat();
            bool hit = Guardian.Tick(PlayerPosition, slice);
            if (!HasRollInvulnerability && combat.TakeEnemyDamage(hit)) Health--;
        }
        if (Health <= 0) { Guardian.Leave(); combat.CancelSwing(); }
        if (Guardian.Defeated) { GrantBossRewards(); combat.CancelSwing(); }
    }
}

using System.Collections.Generic;
using UnityEngine;

internal enum GolemPhase { Dormant, ShockWarning, Shockwave, ChargeWarning, Charging, Gap, Recovery, Stunned, Defeated }

internal sealed class DungeonRushGolem
{
    public static readonly Vector2 Spawn = new(180, 65);
    public static readonly Vector2[] Pillars = { new(-260, 65), new(570, 65), new(160, -290), new(160, 310) };
    public const int MaxHealth = 100;
    public const float BodyRadius = 80, PillarRadius = 32, ShockRange = 340, ShockWidth = 18;
    public readonly DungeonRushEnemies.Enemy Body = new();
    public readonly List<DungeonRushEnemies.Enemy> Targets = new();
    public Vector2 Position => Body.Position;
    public Vector2 Aim { get; private set; } = Vector2.left;
    public Vector2 Origin { get; private set; }
    public int AttackSerial { get; private set; }
    public GolemPhase Phase { get; private set; }
    public float Time { get; private set; }
    public bool StrongPattern { get; private set; }
    public int AttackIndex { get; private set; }
    public int Health => Mathf.Max(0, Body.Health);
    public bool Defeated => Health == 0;
    public bool Enraged => Health <= MaxHealth / 2;
    public bool Engaged => Phase != GolemPhase.Dormant && !Defeated;
    public bool Weak => Phase == GolemPhase.Stunned && !Defeated;
    public float WaveRadius => ShockRange * Mathf.Clamp01(Time / .8f);
    public float Duration => Phase switch {
        GolemPhase.ShockWarning => 1f, GolemPhase.Shockwave => .8f,
        GolemPhase.ChargeWarning => 1.1f, GolemPhase.Charging => 1.15f,
        GolemPhase.Gap => .45f, GolemPhase.Recovery => 1.8f, GolemPhase.Stunned => 3f, _ => 0f };
    public string Status => Phase switch {
        GolemPhase.Dormant => "가까이 접근하면 전투 시작 · 돌진을 기둥으로 유도하세요",
        GolemPhase.ShockWarning => "바닥 충격파 예고 · 원 밖으로 이동하거나 파동을 구르세요!",
        GolemPhase.Shockwave => "충격파 확산!", GolemPhase.ChargeWarning => "직선 돌진 예고 · 방향 고정! 기둥 뒤로 피하세요",
        GolemPhase.Charging => "돌진! 기둥 충돌 시 약점 노출",
        GolemPhase.Stunned => $"기절 · 푸른 핵 노출! 피해 2배 · {Mathf.Max(0, Duration - Time):0.0}초",
        GolemPhase.Defeated => "광석 골렘 제압 완료", _ => "다음 공격 준비 · 반격 기회" };
    public DungeonRushGolem() { Reset(); }
    public void Reset()
    {
        Body.Position = Spawn; Body.Health = Body.MaxHealth = MaxHealth;
        Body.Immovable = true; Body.HitRadius = BodyRadius; Body.HitFlash = 0;
        Targets.Clear(); Targets.Add(Body); Leave();
    }
    public void Leave()
    {
        Phase = Defeated ? GolemPhase.Defeated : GolemPhase.Dormant;
        Time = 0; AttackIndex = 0; StrongPattern = false; Body.DamageMultiplier = 1;
    }
    public void CheckDefeat()
    {
        if (!Defeated) return;
        Phase = GolemPhase.Defeated; Time = 0; Targets.Clear(); Body.DamageMultiplier = 1;
    }
    private void SetPhase(GolemPhase phase)
    {
        if (phase == GolemPhase.Shockwave || phase == GolemPhase.Charging) AttackSerial++;
        Phase = phase; Time = 0; Body.DamageMultiplier = Weak ? 2 : 1;
    }
    private void BeginAttack(Vector2 player)
    {
        Origin = Position;
        Aim = (player - Position).sqrMagnitude > 1 ? (player - Position).normalized : Vector2.left;
        SetPhase(AttackIndex % 2 == 0 ? GolemPhase.ShockWarning : GolemPhase.ChargeWarning);
    }
    private void BeginCombo(Vector2 player)
    {
        StrongPattern = Enraged; AttackIndex = 0; BeginAttack(player);
    }
    public bool Tick(Vector2 player, float step)
    {
        CheckDefeat(); if (Defeated || step <= 0) return false;
        if (!Engaged) BeginCombo(player);
        Body.HitFlash = Mathf.Max(0, Body.HitFlash - step);
        bool hit = false;
        while (step > .000001f)
        {
            float slice = Mathf.Min(step, Mathf.Min(1f / 144f, Duration - Time));
            float oldRadius = WaveRadius;
            Time += slice; step -= slice;
            if (Phase == GolemPhase.Shockwave)
            {
                float distance = Vector2.Distance(player + DungeonRushMovement.PlayerFootOffset, Origin);
                hit |= distance >= oldRadius - ShockWidth - 14 && distance <= WaveRadius + ShockWidth + 14;
            }
            if (Phase == GolemPhase.Charging)
            {
                Vector2 next = Position + Aim * (620 * slice);
                bool pillar = false;
                foreach (Vector2 p in Pillars) pillar |= Vector2.Distance(next, p) <= BodyRadius + PillarRadius;
                if (pillar) { SetPhase(GolemPhase.Stunned); continue; }
                Rect floor = DungeonRushMovement.FloorBounds;
                if (next.x < floor.xMin + BodyRadius || next.x > floor.xMax - BodyRadius || next.y < floor.yMin + BodyRadius || next.y > floor.yMax - BodyRadius)
                { SetPhase(GolemPhase.Recovery); continue; }
                Body.Position = next;
                hit |= Vector2.Distance(player + DungeonRushMovement.PlayerFootOffset, Position) <= BodyRadius + 14;
            }
            if (Time + .00001f < Duration) continue;
            switch (Phase)
            {
                case GolemPhase.ShockWarning: SetPhase(GolemPhase.Shockwave); break;
                case GolemPhase.ChargeWarning: SetPhase(GolemPhase.Charging); break;
                case GolemPhase.Shockwave:
                case GolemPhase.Charging:
                    AttackIndex++; SetPhase(AttackIndex < (StrongPattern ? 4 : 2) ? GolemPhase.Gap : GolemPhase.Recovery); break;
                case GolemPhase.Gap: BeginAttack(player); break;
                default: BeginCombo(player); break;
            }
        }
        return hit;
    }
    public Vector2 Move(Vector2 feet, Vector2 displacement, float radius)
    {
        int steps = Mathf.CeilToInt(displacement.magnitude / 5f);
        if (steps == 0) return feet;
        Vector2 stride = displacement / steps;
        bool Clear(Vector2 p)
        {
            if (!Defeated && Vector2.Distance(p, Position) < BodyRadius + radius) return false;
            foreach (Vector2 pillar in Pillars) if (Vector2.Distance(p, pillar) < PillarRadius + radius) return false;
            return true;
        }
        for (int i = 0; i < steps; i++)
        {
            Vector2 next = feet + stride;
            if (Clear(next)) feet = next;
            else { Vector2 x = new(next.x, feet.y); if (Clear(x)) feet = x; Vector2 y = new(feet.x, next.y); if (Clear(y)) feet = y; }
        }
        return feet;
    }
}

internal sealed partial class DungeonRushRun
{
    public DungeonRushGolem Golem { get; } = new();
    private void StepGolem(Vector2 direction, Vector2 aim, bool pressed, bool held, bool rolling, float step)
    {
        QueueActions(direction, pressed, rolling);
        step = HitFeedback.Advance(Mathf.Max(0, step)); if (step <= 0) return;
        pressed = pausedAttackPressed; rolling = pausedRollPressed;
        pausedAttackPressed = pausedRollPressed = false;
        while (step > 0 && Health > 0 && !Golem.Defeated)
        {
            float slice = Mathf.Min(step, 1f / 144f); step -= slice;
            if (rolling && movement.TryBeginRoll(queuedRollDirection, movement.Facing)) combat.CancelSwing();
            rolling = false;
            if (!movement.IsRolling && EquippedSword != null && combat.TryBeginSwing(PlayerPosition, aim, AttackDamage(EquippedSword), pressed, held)) movement.Face(combat.Aim);
            pressed = false;
            float walk = movement.AdvanceRoll(slice);
            if (walk > 0 && !combat.LocksMovement) movement.Move(direction, walk);
            combat.Tick(slice, EquippedSword, Golem.Targets); SwingSoundDue |= combat.IsSwingSoundDue;
            HitFeedback.Register(combat.Hits); Golem.CheckDefeat();
            bool hit = Golem.Tick(PlayerPosition, slice);
            if (!HasRollInvulnerability && combat.TakeEnemyDamage(hit)) Health--;
        }
        if (Health <= 0) { Golem.Leave(); combat.CancelSwing(); }
        if (Golem.Defeated) { GrantBossRewards(); combat.CancelSwing(); }
    }
}

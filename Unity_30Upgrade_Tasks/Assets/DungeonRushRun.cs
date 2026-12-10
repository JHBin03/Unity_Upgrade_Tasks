using System.Collections.Generic;
using UnityEngine;

internal sealed class DungeonRushRun
{
    public const int LastWave = 3;
    public const int ExperiencePerLevel = 4;
    private const float WaveDelay = 1f;

    private readonly DungeonRushMovement movement = new();
    private readonly DungeonRushCombat combat = new();
    private readonly DungeonRushEnemies enemies = new();
    private float waveDelay;

    public Vector2 PlayerPosition => movement.Position;
    public DungeonRushFacing PlayerFacing => combat.IsSwinging
        ? DungeonRushMovement.FacingFor(combat.Aim)
        : movement.Facing;
    public bool IsPlayerRunning => !IsFinished && !combat.LocksMovement && movement.IsMoving;
    public float PlayerAnimationTime => IsFinished || combat.LocksMovement ? 0f : movement.AnimationTime;
    public IReadOnlyList<DungeonRushEnemies.Enemy> Enemies => enemies.Active;
    public int Health { get; private set; }
    public int Level { get; private set; }
    public int MaxHealth => 5 + Level;
    public int Experience { get; private set; }
    public int Wave { get; private set; }
    public bool Cleared { get; private set; }
    public bool IsFinished => Cleared || Health <= 0;
    public DungeonRushSword EquippedSword { get; private set; }
    public DungeonRushCombat Combat => combat;
    public bool IsPlayerFlashing => combat.IsPlayerFlashing;
    public bool IsPlayerRolling => !IsFinished && movement.IsRolling;
    public bool HasRollInvulnerability => movement.HasRollInvulnerability;
    public float RollProgress => movement.RollProgress;

    public void EquipSword(DungeonRushSword sword)
    {
        EquippedSword = sword;
        combat.Reset();
    }

    public void Restart()
    {
        Level = 1;
        Health = MaxHealth;
        Experience = 0;
        Wave = 1;
        Cleared = false;
        waveDelay = 0f;
        movement.Reset();
        combat.Reset();
        enemies.Active.Clear();
        enemies.SpawnWave(Wave, DungeonRushMovement.MapBounds.center);
    }

    public void Step(Vector2 direction, Vector2 aimPoint, bool attackPressed, bool attackHeld, bool rolling, float step)
    {
        if (IsFinished)
        {
            combat.Tick(step, null, enemies.Active);
            return;
        }

        if (rolling && movement.TryBeginRoll(direction, PlayerFacing))
            combat.CancelSwing();

        if (!movement.IsRolling && EquippedSword != null &&
            combat.TryBeginSwing(PlayerPosition, aimPoint, EquippedSword.Damage + Level - 1, attackPressed, attackHeld))
        {
            movement.Face(combat.Aim);
        }
        float walkStep = movement.AdvanceRoll(step);
        if (!combat.LocksMovement && walkStep > 0f)
            movement.Move(direction, walkStep);

        foreach (var enemy in enemies.Active)
            enemy.HitFlash -= step;

        int defeated = combat.Tick(step, EquippedSword, enemies.Active);
        if (defeated > 0)
        {
            GainExperience(defeated);
            if (Enemies.Count == 0)
                waveDelay = WaveDelay;
        }

        if (Enemies.Count == 0)
        {
            if (Wave == LastWave)
                Cleared = true;
            else
            {
                waveDelay -= step;
                if (waveDelay <= 0f)
                {
                    Wave++;
                    enemies.SpawnWave(Wave, DungeonRushMovement.MapBounds.center);
                }
            }

            return;
        }

        enemies.Chase(PlayerPosition, Wave, step);
        if (!HasRollInvulnerability && combat.TakeContactDamage(PlayerPosition, Enemies))
            Health--;
    }

    private void GainExperience(int defeated)
    {
        Experience += defeated;
        while (Experience >= ExperiencePerLevel)
        {
            Experience -= ExperiencePerLevel;
            Level++;
            Health = Mathf.Min(MaxHealth, Health + 2);
        }
    }
}

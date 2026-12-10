#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class DungeonRushExperienceChecks
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        DungeonRushInventoryChecks.Run();
        var sword = ScriptableObject.CreateInstance<DungeonRushSword>();
        var spear = DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Spear);
        try
        {
            foreach (int fps in new[] { 15, 30, 60, 144 })
            {
                float dt = 1f / fps;
                var run = new DungeonRushRun();
                run.Restart();
                run.EquipSword(sword);
                Require(run.Level == 1 && run.Experience == 0 && run.ExperienceToNextLevel == 100 && run.ExperienceProgress == 0f,
                    "New runs must start at level one with an empty XP bar.");
                var wolf = new DungeonRushEnemies.Enemy { Kind = DungeonRushEnemyKind.Wolf, Health = 1 };
                run.RewardDefeat(null);
                run.RewardDefeat(wolf);
                Require(run.Experience == 0 && run.Loot.Drops.Count == 0, "Living/null enemies must not award XP or loot.");
                wolf.Health = 0;
                run.RewardDefeat(wolf);
                run.RewardDefeat(wolf);
                Require(run.Experience == 20 && Mathf.Approximately(run.ExperienceProgress, 0.2f) && run.Loot.Drops.Count == 3,
                    "Wolf death must award 20 XP and loot exactly once.");
                Reward(run, DungeonRushEnemyKind.Archer);
                Require(run.Experience == 50 && run.Level == 1, "Archers must award 30 XP.");
                int attack = run.AttackDamage(sword);
                typeof(DungeonRushRun).GetProperty("Health").SetValue(run, 2);
                Reward(run, DungeonRushEnemyKind.Boar);
                Require(run.Level == 2 && run.Experience == 0 && run.ExperienceToNextLevel == 150 && run.MaxHealth == 7 &&
                    run.Health == 4 && run.AttackDamage(sword) == attack + 1,
                    "Boar 50 XP must reach the exact threshold, increase attack/max HP, and heal two.");
                Require(run.LevelUpNotice.Contains("공격력 +1") && run.LevelUpNotice.Contains("최대 체력 +1") &&
                    run.LevelUpNotice.Contains("6 -> 7"), "Level-up notice must describe the actual stat changes.");
                run.SetInventoryOpen(true);
                run.Step(Vector2.zero, Vector2.zero, false, false, false, 10f);
                Require(run.LevelUpNoticeRemaining == DungeonRushRun.LevelUpNoticeDuration, "Inventory must pause the notice timer.");
                run.SetInventoryOpen(false);
                for (int i = 0; i < fps * 6; i++) run.Step(Vector2.zero, Vector2.zero, false, false, false, dt);
                Require(run.LevelUpNoticeRemaining == 0f && run.LevelUpNotice == "", "Notice must expire at every frame rate.");
                run.Restart();
                for (int i = 0; i < 6; i++) Reward(run, DungeonRushEnemyKind.Boar);
                Require(run.Level == 3 && run.Experience == 50 && run.ExperienceToNextLevel == 200 && run.MaxHealth == 8 &&
                    run.Health == run.MaxHealth && Mathf.Approximately(run.ExperienceProgress, 0.25f),
                    "Large reward batches must cross multiple increasing thresholds, carry XP and clamp healing.");
                Require(run.LevelUpNotice.Contains("공격력 +2") && run.LevelUpNotice.Contains("최대 체력 +2"),
                    "Consecutive level-ups must preserve a combined stat notice.");
                run.AddWeapon(spear);
                Require(run.TryEquipWeapon(spear) && run.AttackDamage(spear) == spear.Damage + 2,
                    "Level attack bonus must apply after changing weapons.");
                run.Restart();
                Require(run.Level == 1 && run.Experience == 0 && run.MaxHealth == 6 && run.Health == 6 &&
                    run.LevelUpNotice == "" && run.LevelUpNoticeRemaining == 0 && run.AttackDamage(spear) == spear.Damage,
                    "Restart must reset XP, stat bonuses and notice while preserving the weapon.");
                run.RewardDefeat(wolf);
                Require(run.Experience == 20, "Restart must clear XP reward deduplication.");
                CheckCombat(fps, spear);
            }
            Debug.Log("DungeonRush experience checks passed: per-monster 20/30/50 XP, death-only unique rewards, exact/increasing thresholds, overflow, multiple levels, attack/max HP/healing, weapon switching, notice/expiry/pause, final multi-kill and restart; 15/30/60/144 FPS.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(sword);
            UnityEngine.Object.DestroyImmediate(spear);
        }
    }

    private static void Reward(DungeonRushRun run, DungeonRushEnemyKind kind) =>
        run.RewardDefeat(new DungeonRushEnemies.Enemy { Kind = kind, Health = 0 });

    private static void CheckCombat(int fps, DungeonRushSword spear)
    {
        var run = new DungeonRushRun();
        run.Restart();
        run.EquipSword(spear);
        var enemies = (List<DungeonRushEnemies.Enemy>)run.Enemies;
        enemies.Clear();
        for (int i = 0; i < 6; i++)
            enemies.Add(new DungeonRushEnemies.Enemy { Position = new Vector2(130, 17), Home = new Vector2(130, 17),
                Health = 1, Kind = DungeonRushEnemyKind.Boar, State = DungeonRushEnemyState.Idle });
        for (int i = 0; i < fps; i++)
            run.Step(Vector2.zero, new Vector2(200, 17), i == 0, false, false, 1f / fps);
        Require(run.Cleared && run.Level == 3 && run.Experience == 50 && run.Loot.Drops.Count == 18 &&
            run.LevelUpNotice.Contains("공격력 +2"), "Final multi-kill must award all XP and loot before clear.");
        for (int i = 0; i < fps * 6; i++) run.Step(Vector2.zero, Vector2.zero, false, false, false, 1f / fps);
        Require(run.Experience == 50 && run.LevelUpNotice == "", "Clear must not duplicate XP and must expire notices.");
    }
}
#endif

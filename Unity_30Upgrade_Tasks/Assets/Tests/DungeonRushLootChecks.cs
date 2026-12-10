#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

public static class DungeonRushLootChecks
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        DungeonRushWeaponChecks.Run();
        foreach (int fps in new[] { 15, 30, 60, 144 })
        {
            CheckDrops(fps);
            CheckCombatAndClear(fps);
        }
        Debug.Log("DungeonRush loot checks passed: per-kind quantities, death-only drops, idempotent death/pickup, distance, obstacle blocking, stacked pickups, notices, combat integration, final loot after clear and restart; 15/30/60/144 FPS.");
    }

    private static void CheckDrops(int fps)
    {
        var loot = new DungeonRushLoot();
        var enemies = new DungeonRushEnemies();
        enemies.SpawnForestGroups();
        foreach (var enemy in enemies.Active)
        {
            loot.Spawn(enemy);
            Require(loot.Drops.Count == 0, "Living enemies must not drop loot.");
        }
        foreach (var enemy in enemies.Active)
        {
            enemy.Health = 0;
            loot.Spawn(enemy);
            loot.Spawn(enemy);
        }
        Require(loot.Drops.Count == 27, "Each death must produce exactly three distinct drops once.");
        loot.Tick(Vector2.zero, 1f / fps);
        Require(loot.Gold == 0 && loot.Drops.Count == 27, "Distant loot must remain on ground.");
        var first = loot.Drops[0];
        foreach (var enemy in enemies.Active) loot.Tick(enemy.Position, 1f / fps);
        Require(loot.Drops.Count == 0 && loot.Gold == 48 && loot.Materials == 18 && loot.Potions == 12,
            "Wolf 3/2/1, archer 5/1/2 and boar 8/3/1 must stack correctly across all three groups.");
        for (int i = 0; i < fps; i++) loot.Tick(first.Position, 1f / fps);
        Require(first.Collected && loot.Gold == 48 && loot.Materials == 18 && loot.Potions == 12,
            "Remaining at a pickup point must never duplicate rewards.");
        Require(loot.Notices.Count == 5 && loot.Notices[0].Text.Contains("x"), "Notices must show names/counts with bounded history.");
        loot.Tick(Vector2.zero, 4f);
        Require(loot.Notices.Count == 0, "Pickup notices must expire.");
        loot.Reset();
        Require(loot.Gold == 0 && loot.Materials == 0 && loot.Potions == 0 && loot.Drops.Count == 0, "Reset must clear the inventory.");
        loot.Spawn(enemies.Active[0]);
        Require(loot.Drops.Count == 3, "Reset must clear death deduplication state.");
        loot.Reset();
        // A rock between two nearby points must prevent collecting through it.
        foreach (var prop in DungeonRushForest.Props)
        {
            if (prop.Radius <= 0 || prop.Radius > 18f) continue;
            var enemy = new DungeonRushEnemies.Enemy { Position = prop.Position + Vector2.right * (prop.Radius + 1), Health = 0 };
            loot.Spawn(enemy);
            Vector2 player = prop.Position - Vector2.right * (prop.Radius + 1);
            loot.Tick(player, 1f / fps);
            Require(loot.Gold == 0 && loot.Materials == 0 && loot.Potions == 0, "Obstacle must block nearby pickup.");
            break;
        }
    }

    private static void CheckCombatAndClear(int fps)
    {
        var weapon = DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Spear);
        try
        {
            var run = new DungeonRushRun();
            run.Restart();
            run.EquipSword(weapon);
            var enemies = (List<DungeonRushEnemies.Enemy>)run.Enemies;
            enemies.Clear();
            var enemy = new DungeonRushEnemies.Enemy { Position = new Vector2(130, 17), Home = new Vector2(130, 17),
                Health = 1, Kind = DungeonRushEnemyKind.Boar, State = DungeonRushEnemyState.Idle };
            enemies.Add(enemy);
            for (int i = 0; i < fps; i++)
                run.Step(Vector2.zero, new Vector2(200, 17), i == 0, false, false, 1f / fps);
            Require(run.Cleared && run.Loot.Drops.Count == 3 && run.Loot.Gold == 0, "Final kill must drop loot before clear.");
            for (int i = 0; i < fps; i++)
                run.Step(Vector2.right, Vector2.zero, false, false, false, 1f / fps);
            Require(run.PlayerPosition.x > 90 && run.Loot.Gold == 8 && run.Loot.Materials == 3 && run.Loot.Potions == 1,
                "Player must be able to walk and collect final drops after clearing.");
            run.Restart();
            Require(run.Loot.Drops.Count == 0 && run.Loot.Notices.Count == 0 && run.Loot.Gold == 0 &&
                run.Loot.Materials == 0 && run.Loot.Potions == 0 && run.Enemies.Count == 9, "Restart must reset the entire loot lifecycle.");
        }
        finally { UnityEngine.Object.DestroyImmediate(weapon); }
    }
}
#endif

#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEngine;

public static class DungeonRushInventoryChecks
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        DungeonRushLootChecks.Run();
        var sword = ScriptableObject.CreateInstance<DungeonRushSword>();
        var spear = DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Spear);
        var hammer = DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Hammer);
        var unowned = DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Hammer);
        try
        {
            foreach (int fps in new[] { 15, 30, 60, 144 })
            {
                float dt = 1f / fps;
                var run = new DungeonRushRun();
                run.Restart();
                run.EquipSword(sword);
                run.AddWeapon(spear);
                run.AddWeapon(hammer);
                run.AddWeapon(spear);
                Require(run.Weapons.Count == 3, "Owned weapons must be unique.");
                Require(run.AttackDamage(hammer) > run.AttackDamage(sword) &&
                    DungeonRushRun.AttackSpeed(sword) > DungeonRushRun.AttackSpeed(spear) &&
                    DungeonRushRun.AttackSpeed(spear) > DungeonRushRun.AttackSpeed(hammer), "Comparison must reflect damage and actual recovery speeds.");
                Require(!run.TryEquipWeapon(unowned) && !run.TryEquipWeapon(null), "Unowned/null weapons must not equip.");
                run.SetInventoryOpen(true);
                Vector2 position = run.PlayerPosition;
                Vector2 enemyPosition = run.Enemies[0].Position;
                for (int i = 0; i < fps; i++) run.Step(Vector2.right, Vector2.right * 200, true, true, true, dt);
                Require(run.PlayerPosition == position && run.Enemies[0].Position == enemyPosition && !run.Combat.IsSwinging,
                    "Inventory must pause world movement, attacks, rolls and enemies.");
                Require(run.EquippedSword == sword, "Selecting/comparing must not equip automatically.");
                Require(run.TryEquipWeapon(spear) && run.Combat.IsSpear, "Owned weapon must equip from inventory.");
                run.SetInventoryOpen(false);
                run.Step(Vector2.zero, new Vector2(200, 17), true, false, false, dt);
                Require(!run.TryEquipWeapon(hammer) && run.EquippedSword == spear, "Cannot bypass attack recovery by switching.");
                run.Step(Vector2.right, Vector2.zero, false, false, true, dt);
                Require(!run.TryEquipWeapon(hammer), "Cannot switch during roll.");
                run.Restart();
                Require(run.UsePotions(1) == 0, "Empty potion inventory must do nothing.");
                for (int i = 0; i < 3; i++)
                {
                    var enemy = new DungeonRushEnemies.Enemy { Position = Vector2.zero, Health = 0, Kind = DungeonRushEnemyKind.Archer };
                    run.Loot.Spawn(enemy);
                }
                run.Loot.Tick(Vector2.zero, dt);
                int count = run.Loot.Potions;
                int gold = run.Loot.Gold;
                int materials = run.Loot.Materials;
                Require(count == 6 && run.UsePotions(count) == 0 && run.Loot.Potions == count, "Full HP must never consume potions.");
                SetHealth(run, 1);
                Require(run.UsePotions(0) == 0 && run.UsePotions(-1) == 0, "Invalid quantities must not consume.");
                Require(run.UsePotions(1) == 1 && run.Health == 4 && run.Loot.Potions == count - 1, "One potion must heal three and consume exactly one.");
                Require(run.UsePotions(int.MaxValue) == 1 && run.Health == run.MaxHealth && run.Loot.Potions == count - 2,
                    "Bulk use must stop at max HP and consume only used potions.");
                Require(run.Loot.Gold == gold && run.Loot.Materials == materials, "Using potions must preserve other loot.");
                SetHealth(run, 0);
                Require(run.UsePotions(1) == 0 && run.Loot.Potions == count - 2 && !run.TryEquipWeapon(hammer), "Dead players cannot heal or equip.");
                run.Restart();
                SetHealth(run, 1);
                var one = new DungeonRushEnemies.Enemy { Position = Vector2.zero, Health = 0, Kind = DungeonRushEnemyKind.Wolf };
                run.Loot.Spawn(one);
                run.Loot.Tick(Vector2.zero, dt);
                Require(run.UsePotions(99) == 1 && run.Health == 4 && run.Loot.Potions == 0 && run.UsePotions(1) == 0,
                    "Insufficient stock must heal only available amount without negative counts.");
                run.SetInventoryOpen(true);
                run.Restart();
                Require(!run.InventoryOpen && run.Health == run.MaxHealth && run.Loot.Potions == 0 && run.EquippedSword == spear,
                    "Restart must close inventory, reset consumables and preserve equipment.");
            }
            Debug.Log("DungeonRush inventory checks passed: ownership, comparison, equip guards, pause, exact potion consumption, full HP, empty stock, bulk use, death and restart; 15/30/60/144 FPS.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(sword);
            UnityEngine.Object.DestroyImmediate(spear);
            UnityEngine.Object.DestroyImmediate(hammer);
            UnityEngine.Object.DestroyImmediate(unowned);
        }
    }

    private static void SetHealth(DungeonRushRun run, int health) =>
        typeof(DungeonRushRun).GetProperty("Health", BindingFlags.Instance | BindingFlags.Public).SetValue(run, health);
}
#endif

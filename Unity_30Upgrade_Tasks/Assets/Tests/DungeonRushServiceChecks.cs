#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEngine;

public static class DungeonRushServiceChecks
{
    private static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }
    private static void Funds(DungeonRushRun run, int gold, int materials)
    {
        var counts = (int[])typeof(DungeonRushLoot).GetField("counts", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run.Loot);
        counts[0] = gold; counts[1] = materials;
    }
    private static void HP(DungeonRushRun run, int hp) => typeof(DungeonRushRun).GetProperty("Health").SetValue(run, hp);
    public static void Run()
    {
        DungeonRushVillageChecks.Run();
        var sword = ScriptableObject.CreateInstance<DungeonRushSword>();
        var forged = DungeonRushSword.CreateForged(sword);
        try
        {
            foreach (int fps in new[] {15, 30, 60, 144})
            {
                var run = new DungeonRushRun();
                run.Restart(true); run.EquipSword(sword); run.RegisterShopWeapon(forged);
                var move = (DungeonRushMovement)typeof(DungeonRushRun).GetField("movement", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run);
                move.TravelTo(DungeonRushVillage.InnDoor); HP(run, 2); Funds(run, 4, 7);
                Require(run.Interact() && run.Service == VillageService.Inn, "Inn interaction opens service.");
                Require(!run.TryRest() && run.Health == 2 && run.Loot.Gold == 4, "Insufficient inn gold must not change state.");
                Funds(run, 5, 7);
                for (int i = 0; i < fps; i++) run.Step(Vector2.right, Vector2.zero, true, true, true, 1f/fps);
                Require(run.PlayerPosition == DungeonRushVillage.InnDoor && !run.IsPlayerRolling && !run.Interact(), "Service must pause movement and block gate interaction.");
                Require(run.TryRest() && run.Health == run.MaxHealth && run.Loot.Gold == 0 && run.Loot.Materials == 7, "Exact inn cost restores full HP once.");
                Funds(run, 30, 20);
                Require(!run.TryRest() && run.Loot.Gold == 30, "Full HP must not spend gold.");
                run.CloseService(); move.TravelTo(DungeonRushVillage.SmithDoor); run.Interact();
                Funds(run, 11, 3);
                Require(!run.TryBuy(forged) && run.Weapons.Count == 1 && run.Loot.Gold == 11 && run.Loot.Materials == 3, "Missing gold must prevent entire purchase.");
                Funds(run, 12, 2);
                Require(!run.TryBuy(forged) && run.Loot.Gold == 12 && run.Loot.Materials == 2, "Missing materials must prevent entire purchase.");
                Require(!run.TryBuy(sword) && !run.TryBuy(null) && !run.TryUpgrade(forged), "Reject invalid, owned and unowned upgrade targets.");
                Funds(run, 12, 3);
                move.TravelTo(Vector2.zero);
                Require(!run.TryBuy(forged) && run.Loot.Gold == 12 && run.Loot.Materials == 3, "Leaving the facility must block stale service transactions.");
                move.TravelTo(DungeonRushVillage.SmithDoor);
                run.SetInventoryOpen(true);
                Require(!run.ServiceOpen && !run.TryBuy(forged), "Inventory must close services and reject trading.");
                run.SetInventoryOpen(false); run.Interact();
                Require(run.TryBuy(forged) && run.Weapons.Count == 2 && run.Loot.Gold == 0 && run.Loot.Materials == 0 && run.EquippedSword == sword, "Purchase costs exact resources without auto equip.");
                Funds(run, 1000, 1000);
                Require(!run.TryBuy(forged) && run.Loot.Gold == 1000 && run.Weapons.Count == 2, "Duplicate purchase must not charge.");
                int original = run.AttackDamage(sword), assetDamage = sword.Damage;
                Funds(run, 6, 1);
                Require(!run.TryUpgrade(sword) && run.AttackDamage(sword) == original && run.Loot.Gold == 6 && run.Loot.Materials == 1, "Failed upgrade preserves all state.");
                Funds(run, 5, 2);
                Require(!run.TryUpgrade(sword) && run.Loot.Gold == 5 && run.Loot.Materials == 2, "Upgrade must require gold as well as materials.");
                Funds(run, 6, 2);
                Require(run.UpgradeGold(sword) == 6 && run.UpgradeMaterials(sword) == 2 && run.TryUpgrade(sword) && run.AttackDamage(sword) == original + 2 && run.Loot.Gold == 0 && run.Loot.Materials == 0, "Previewed first upgrade must match effect and costs.");
                Require(sword.Damage == assetDamage && run.AttackDamage(forged) == forged.Damage, "Upgrade must be per weapon and must not mutate shared assets.");
                Funds(run, 1000, 1000);
                for (int level = 1; level < DungeonRushRun.MaxUpgradeLevel; level++)
                {
                    int gold = run.Loot.Gold, material = run.Loot.Materials;
                    Require(run.UpgradeGold(sword) == 6 * (level + 1) && run.UpgradeMaterials(sword) == 2 * (level + 1), "Upgrade costs must scale with next level.");
                    Require(run.TryUpgrade(sword) && run.Loot.Gold == gold - 6 * (level + 1) && run.Loot.Materials == material - 2 * (level + 1), "Each level charges the displayed cost.");
                }
                int cappedGold = run.Loot.Gold;
                Require(!run.TryUpgrade(sword) && run.Loot.Gold == cappedGold && run.AttackDamage(sword) == original + 10, "Upgrade cap must not charge.");
                Require(run.TryUpgrade(forged) && run.UpgradeLevel(forged) == 1, "Purchased weapons can be independently upgraded.");
                run.CloseService(); move.TravelTo(DungeonRushVillage.Gate); run.Interact();
                Require(!run.TryRest() && !run.TryUpgrade(sword) && !run.TryBuy(forged), "Remote and forest trades must fail.");
                Require(run.AttackDamage(sword) == original + 10 && run.TryEquipWeapon(forged), "Travel preserves upgrades and bought weapons equip.");
                run.Step(Vector2.zero, run.PlayerPosition + Vector2.right * 100, true, false, false, 1f/fps);
                Require(run.Combat.IsSwinging, "Purchased weapon must be usable in combat.");
                var target = run.Enemies[0];
                target.Position = run.Combat.SwingOrigin + run.Combat.Aim * 70;
                target.Health = 100;
                run.Combat.Tick(run.Combat.WindupDuration + .08f, forged, new System.Collections.Generic.List<DungeonRushEnemies.Enemy> {target});
                Require(target.Health == 100 - run.AttackDamage(forged), "Actual purchased weapon hits must include its upgrade damage.");
                move.InVillage = true; move.TravelTo(DungeonRushVillage.SmithDoor); run.Interact();
                HP(run, 0); int before = run.Loot.Gold;
                Require(!run.TryUpgrade(forged) && run.Loot.Gold == before, "Death must reject service transactions.");
                run.Restart(true);
                Require(!run.ServiceOpen && run.Loot.Gold == 0 && run.Weapons.Count == 1 && run.EquippedSword == sword && run.UpgradeLevel(sword) == 0 && run.UpgradeLevel(forged) == 0, "Restart clears purchases/upgrades and restores starter equipment.");
                Require(!run.Loot.TrySpend(-1, 0) && !run.Loot.TrySpend(0, -1), "Negative costs must never grant resources.");
                Debug.Log($"Service checks passed at {fps} FPS.");
            }
            Debug.Log("DungeonRush service checks passed: inn, atomic purchases/upgrades, insufficient resources, preview costs/effects, cap, modal pause, per-weapon assets, combat, travel, death and restart.");
        }
        finally { UnityEngine.Object.DestroyImmediate(sword); UnityEngine.Object.DestroyImmediate(forged); }
    }
}
#endif

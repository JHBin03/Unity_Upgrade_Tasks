#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class DungeonRushSaveChecks
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    private static void Set(DungeonRushRun r, string property, object value) => typeof(DungeonRushRun).GetProperty(property, Flags).SetValue(r, value);
    private static void Call(DungeonRushRun r, string method, params object[] args) => typeof(DungeonRushRun).GetMethod(method, Flags).Invoke(r, args);
    private static void At(DungeonRushRun r, Vector2 position) => ((DungeonRushMovement)typeof(DungeonRushRun).GetField("movement", Flags).GetValue(r)).TravelTo(position);
    private static DungeonRushRun Create(string path)
    {
        var r = new DungeonRushRun(); r.Restart(true);
        foreach (DungeonRushWeaponKind kind in Enum.GetValues(typeof(DungeonRushWeaponKind)))
        {
            var w = DungeonRushSword.CreateTrial(kind); r.AddWeapon(w); r.RegisterShopWeapon(DungeonRushSword.CreateForged(w));
        }
        r.EquipSword(r.Weapons[0]); r.EnablePersistence(path); return r;
    }
    public static void Run()
    {
        DungeonRushCitadelChecks.Run();
        RunPersistence();
    }
    public static void RunPersistence()
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/prompt-29")); Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "isolated-test-save.json");
        foreach (string suffix in new[] { "", ".bak", ".tmp" }) if (File.Exists(path + suffix)) File.Delete(path + suffix);
        foreach (bool forest in new[] { true, false })
        {
            var r = Create(path); r.NewJourney();
            Set(r, "Route", forest ? RescueRoute.Forest : RescueRoute.Mine);
            Set(r, "MessengerQuest", MessengerQuestStage.LetterRecovered); Set(r, "LettersDelivered", true);
            Set(r, "RescueArrived", true); Set(r, "MinersRescued", 7); Set(r, "MineParts", 7); Set(r, "LiftRepaired", true);
            Set(r, "HerbQuest", HerbQuestStage.Arrived); Set(r, "KeepsakeClueMask", 5);
            Set(r, "ForestQuest", ForestQuestStage.InProgress); Set(r, "ForestQuestKills", 2);
            r.Loot.Restore(200, 200, 5, new());
            At(r, DungeonRushVillage.SmithDoor); r.Interact(); var forged = r.ShopWeapons[1];
            Check(r.TryBuy(forged) && r.TryUpgrade(forged), "Buy and upgrade before save"); r.CloseService(); r.TryEquipWeapon(forged);
            r.SetJournalOpen(true); Check(r.ClaimMainQuestReward(), "Main reward commits and saves"); r.SetJournalOpen(false);
            var loaded = Create(path); Check(loaded.MainQuestRewardClaimed && loaded.Route == r.Route && loaded.Level == r.Level && loaded.Experience == r.Experience, "Fresh instance restores story, reward and XP");
            Check(loaded.EquippedSword.Kind == forged.Kind && loaded.UpgradeLevel(loaded.EquippedSword) == 1 && loaded.Loot.Gold == r.Loot.Gold && loaded.Loot.Potions == 5, "Equipment, upgrades and inventory restore");
            loaded.SetJournalOpen(true); Check(!loaded.ClaimMainQuestReward(), "Reward cannot duplicate after reload");
            Call(r, forest ? "TravelGrove" : "TravelMine", forest ? (object)GroveArea.Village : MineArea.Village, new Vector2(-600, 0));
            Set(r, forest ? "SproutQuest" : "KeepsakeQuest", VillageRequestStage.Ready);
            At(r, forest ? DungeonRushRun.SproutKeeper : DungeonRushRun.KeepsakeKeeper); r.Interact(); r.AdvanceDialogue(); r.CloseDialogue();
            var charm = Create(path); Check(forest ? charm.HasSproutCharm : charm.HasKeepsakeCharm, "Side quest report autosaves accessory and reward flag");
            At(charm, forest ? DungeonRushRun.SproutKeeper : DungeonRushRun.KeepsakeKeeper); charm.Interact(); charm.AdvanceDialogue();
            Check(forest ? charm.MaxHealth == r.MaxHealth : charm.AttackDamage(charm.EquippedSword) == r.AttackDamage(r.EquippedSword), "Repeated report cannot stack accessory bonus");
            Call(r, forest ? "TravelGrove" : "TravelMine", forest ? (object)GroveArea.Clearing : MineArea.Depths, new Vector2(-600, 0));
            if (forest) r.Guardian.Body.Health = 0; else r.Golem.Body.Health = 0;
            Call(r, "GrantBossRewards"); int count = r.Weapons.Count;
            loaded = Create(path); Check(loaded.RescuedVillage && (forest ? loaded.Guardian.Defeated : loaded.Golem.Defeated), "Boss death and reward persist");
            Check(forest ? loaded.Grove == GroveArea.Clearing : loaded.Mine == MineArea.Depths, "Exact boss area restored");
            Call(loaded, "GrantBossRewards"); Check(loaded.Weapons.Count == count, "Boss reward not duplicated");
            Set(loaded, "Health", 0); Check(loaded.RetryFromSafety() && loaded.Health == loaded.MaxHealth, "Death restores full HP");
            Check(forest ? loaded.Grove == GroveArea.Village : loaded.Mine == MineArea.Village, "Latest safe village restored");
            Check(loaded.RescuedVillage && loaded.MainQuestRewardClaimed, "Retry preserves latest saved rewards");
            At(r, DungeonRushRun.CitadelGate); Check(r.Interact(), "Enter final boss area"); r.FinalBoss.Body.Health = 0; Call(r, "FinishJourney");
            loaded = Create(path); Check(loaded.EndingShown && loaded.FinalBoss.Defeated && loaded.EndingEpilogue == r.EndingEpilogue, "Ending and final boss persist across launch");
            loaded.NewJourney(); var clean = Create(path); Check(!clean.EndingShown && clean.Route == RescueRoute.None && clean.Level == 1 && !clean.MainQuestRewardClaimed, "New journey replaces old progress");
            Check(clean.SaveProgress("backup test"), "Second atomic save creates backup");
            File.WriteAllText(path, "truncated"); Check(clean.LoadProgress(false) && clean.SaveStatus.Contains("백업"), "Corrupt primary recovers from backup");
            File.WriteAllText(path + ".bak", "corrupt"); Check(!clean.LoadProgress(false), "Both corrupt files rejected without exception");
            Check(clean.SaveProgress("repair"), "Can save after corrupt records");
            Debug.Log("Save checks passed: " + (forest ? "forest" : "mine") + " route, fresh load, equipment, rewards, safe retry, ending, new journey and backup recovery.");
        }
        var lootRun = Create(path); lootRun.NewJourney();
        At(lootRun, DungeonRushVillage.Gate); Check(lootRun.Interact(), "Leave start village");
        var enemy = lootRun.Enemies[0]; enemy.Health = 0; lootRun.RewardDefeat(enemy);
        At(lootRun, DungeonRushVillage.ForestGate); Check(lootRun.Interact(), "Returning to start village autosaves");
        var lootLoaded = Create(path); int xp = lootLoaded.Experience;
        Check(lootLoaded.InVillage && lootLoaded.Loot.Drops.Count == 3, "Uncollected loot survives village save");
        At(lootLoaded, DungeonRushVillage.Gate); lootLoaded.Interact(); Check(lootLoaded.Enemies.Count == 8, "Defeated enemy cannot respawn for duplicate rewards");
        lootLoaded.RewardDefeat(lootLoaded.Enemies[0]); Check(lootLoaded.Experience == xp, "Live enemy cannot issue restored rewards");
        var failed = Create(path); failed.NewJourney();
        // A directory used as a file deterministically fails on Windows without relying on permissions.
        string blocked = Path.Combine(dir, "blocked-save"); Directory.CreateDirectory(blocked);
        typeof(DungeonRushRun).GetField("savePath", Flags).SetValue(failed, blocked);
        failed.Loot.GrantGold(77); Check(!failed.SaveProgress("failure test"), "Disk write failure reported");
        Set(failed, "Health", 0); Check(failed.RetryFromSafety() && failed.Loot.Gold == 77, "Write failure keeps latest in-memory retry checkpoint");
        Debug.Log("Prompt 29 save checks passed.");
    }
}
#endif

#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class DungeonRushMenuChecks
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    private static void At(DungeonRushRun r, Vector2 p) => ((DungeonRushMovement)typeof(DungeonRushRun).GetField("movement", Flags).GetValue(r)).TravelTo(p);
    private static void Health(DungeonRushRun r, int hp) => typeof(DungeonRushRun).GetProperty("Health").SetValue(r, hp);
    private static DungeonRushRun Create(string path)
    {
        var r = new DungeonRushRun(); r.Restart(true);
        r.EquipSword(DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Hammer));
        r.EnablePersistence(path); r.ShowTitle(false); return r;
    }
    private static void Use(DungeonRushRun r, Vector2 p, bool advance = false)
    {
        At(r, p); Check(r.Interact(), "Interaction failed at " + p + " in " + r.AreaName);
        if (advance) r.AdvanceDialogue();
        r.CloseDialogue();
    }
    private static DungeonRushRun Reload(DungeonRushRun r, string path)
    {
        int gold = r.Loot.Gold; Vector2 p = r.PlayerPosition; var route = r.Route;
        r.OpenPause(); r.OpenVolume();
        for (int i = 0; i < 60; i++) r.Step(Vector2.right, Vector2.zero, true, true, true, .1f);
        Check(r.PlayerPosition == p && r.Loot.Gold == gold && !r.Interact(), "Menus freeze world and interaction");
        r.BackFromMenu(); Check(r.Menu == JourneyMenu.Pause, "Volume back returns to pause");
        r.ShowTitle();
        var loaded = Create(path); Check(loaded.CanContinue && loaded.ContinueJourney(), "Fresh title continue");
        Check(loaded.Route == route && loaded.PlayerPosition == p && loaded.Loot.Gold == gold, "Continue exact progress");
        return loaded;
    }
    public static void Run()
    {
        DungeonRushSaveChecks.Run();
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/prompt-30")); Directory.CreateDirectory(dir);
        foreach (int fps in new[] { 15, 30, 60, 144 })
        foreach (bool forest in new[] { true, false }) Journey(Path.Combine(dir, $"journey-{forest}-{fps}.json"), forest, fps);
        Debug.Log("Prompt 30 ALL CHECKS PASSED: menus, full start-to-ending routes, death/retry, fresh continue, duplicate rewards, reset and backup.");
    }
    private static void Journey(string path, bool forest, int fps)
    {
        foreach (string suffix in new[] { "", ".bak", ".tmp" }) if (File.Exists(path + suffix)) File.Delete(path + suffix);
        var r = Create(path); Check(!r.CanContinue && !r.ContinueJourney() && !File.Exists(path), "Empty title does not create save");
        r.RequestNewGame(); Check(r.Menu == JourneyMenu.ConfirmNew && !File.Exists(path), "Confirmation precedes any save write");
        r.BackFromMenu(); Check(r.Menu == JourneyMenu.Title, "Cancel returns to title");
        r.RequestNewGame(); r.ConfirmNewGame(); Check(r.InVillage && !r.MenuOpen, "New game starts village");
        Use(r, DungeonRushVillage.Elder, true); Use(r, DungeonRushVillage.Gate);
        Use(r, DungeonRushRun.FirstTrace, true); Use(r, DungeonRushRun.SecondTrace, true); Use(r, DungeonRushRun.Courier, true);
        Check(r.MessengerQuest == MessengerQuestStage.LetterRecovered, "Letters recovered through interactions");
        r.SetJournalOpen(true); Check(r.ClaimMainQuestReward() && !r.ClaimMainQuestReward(), "Main reward once"); r.SetJournalOpen(false);
        Use(r, DungeonRushVillage.ForestGate);
        At(r, DungeonRushVillage.Elder); Check(r.Interact(), "Elder revisit"); r.AdvanceDialogue();
        Check(r.ChooseRescueRoute(forest ? RescueRoute.Forest : RescueRoute.Mine), "Explicit route choice"); r.CloseDialogue();
        r = Reload(r, path);
        Use(r, DungeonRushVillage.Gate); Use(r, r.RescueDestination, true); Use(r, r.RescueDestination);
        r = Reload(r, path);
        Health(r, 0); Check(r.RetryFromSafety() && r.Health == r.MaxHealth && r.MainQuestRewardClaimed, "Death retry preserves route and main reward");
        if (forest)
        {
            Use(r, DungeonRushRun.GroveResident, true); Use(r, DungeonRushRun.GroveEast);
            Use(r, DungeonRushRun.HerbBasket, true); Use(r, DungeonRushRun.CorruptSap, true); Use(r, DungeonRushRun.HerbJournal, true);
            r = Reload(r, path); Use(r, DungeonRushRun.GroveEast, true);
        }
        else
        {
            Use(r, DungeonRushRun.MineForeman, true); Use(r, DungeonRushRun.MineEast);
            for (int i = 0; i < 3; i++) { Use(r, DungeonRushRun.TrappedMiners[i], true); Use(r, DungeonRushRun.LiftParts[i], true); }
            Use(r, DungeonRushRun.MineEast, true); Check(r.LiftRepaired, "Lift repaired");
            r = Reload(r, path); Use(r, DungeonRushRun.MineEast, true);
        }
        // Assisted combat exercises full boss HP and actual weapon damage; teleport/refill avoids testing player skill.
        Fight(r, forest, false, fps);
        Check(r.RescuedVillage, "Regional boss reward"); int count = r.Weapons.Count;
        r = Reload(r, path); Health(r, 0); Check(r.RetryFromSafety(), "Post-boss death retry");
        Check(r.RescuedVillage && r.Weapons.Count == count, "Retry preserves exactly one boss weapon");
        if (forest) { Use(r, DungeonRushRun.GroveEast); Use(r, DungeonRushRun.GroveEast, true); }
        else { Use(r, DungeonRushRun.MineEast); Use(r, DungeonRushRun.MineEast, true); }
        r.Step(Vector2.zero, Vector2.zero, false, false, false, .1f);
        Check(r.Weapons.Count == count, "Boss revisit cannot duplicate reward");
        Use(r, DungeonRushRun.CitadelGate); Fight(r, forest, true, fps);
        Check(r.EndingShown && r.EndingEpilogue.Contains(forest ? "잎그늘" : "철등"), "Correct ending reached from start");
        r = Reload(r, path); Check(r.EndingShown && r.Weapons.Count == count, "Continue ending without duplicate rewards");
        r.ShowTitle(false); string before = File.ReadAllText(path);
        r.RequestNewGame(); r.BackFromMenu(); Check(File.ReadAllText(path) == before && r.EndingShown, "Cancel keeps save byte-for-byte");
        r.RequestNewGame(); r.ConfirmNewGame();
        File.WriteAllText(path, "corrupt"); var clean = Create(path); Check(clean.ContinueJourney() && !clean.EndingShown && clean.Route == RescueRoute.None && !clean.MainQuestRewardClaimed && clean.Weapons.Count == 1, "New-game backup cannot resurrect old journey");
        Debug.Log($"Prompt 30 journey PASSED: {(forest ? "forest" : "mine")} at {fps} FPS, start -> clues -> choice -> regional boss -> final boss -> ending; pause, continue, death retry, rewards and confirmation.");
    }
    private static void Fight(DungeonRushRun r, bool forest, bool final, int fps)
    {
        for (int i = 0; i < fps * 240; i++)
        {
            if (final ? r.EndingShown : forest ? r.Guardian.Defeated : r.Golem.Defeated) return;
            Vector2 boss = final ? DungeonRushFinalBoss.Position : forest ? DungeonRushGuardian.Position : r.Golem.Position;
            At(r, boss + Vector2.down * 110); Health(r, r.MaxHealth);
            r.Step(Vector2.zero, boss, i == 0, true, false, 1f / fps);
        }
        throw new Exception("Assisted full-health boss combat timed out");
    }
}
#endif

#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

public static class DungeonRushJournalChecks
{
    private static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }
    private static DungeonRushMovement Move(DungeonRushRun run) => (DungeonRushMovement)typeof(DungeonRushRun)
        .GetField("movement", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run);
    private static int TotalXP(DungeonRushRun run)
    {
        int total = run.Experience;
        for (int level = 1; level < run.Level; level++) total += 100 + (level - 1) * 50;
        return total;
    }
    public static void Run()
    {
        DungeonRushQuestChecks.Run();
        var weapon = ScriptableObject.CreateInstance<DungeonRushSword>();
        try
        {
            foreach (int fps in new[] { 15, 30, 60, 144 }) Check(fps, weapon);
            DungeonRushKoreanChecks.CheckFont();
            Debug.Log("DungeonRush journal checks passed: main/optional categories, all four statuses, selection and HUD, pause and modal transitions, real kills, travel persistence, exact one-time rewards, death and restart; 15/30/60/144 FPS and full regression.");
        }
        finally { UnityEngine.Object.DestroyImmediate(weapon); }
    }
    private static void Check(int fps, DungeonRushSword weapon)
    {
        var run = new DungeonRushRun();
        run.Restart(true); run.EquipSword(weapon);
        Require(run.TrackedQuest == JournalQuest.Main && run.QuestStatus(JournalQuest.Main) == JournalStatus.NotAccepted &&
            run.QuestStatus(JournalQuest.WolfRequest) == JournalStatus.NotAccepted && run.TrackedQuestHUD.Contains("촌장"), "Initial journal and main HUD.");
        Move(run).TravelTo(DungeonRushVillage.Elder); run.Interact(); run.AdvanceDialogue();
        Require(!run.TrackQuest((JournalQuest)99) && run.TrackedQuest == JournalQuest.Main, "Invalid selection preserves tracking.");
        run.TrackQuest(JournalQuest.WolfRequest);
        Require(run.TrackedQuestHUD.Contains("선택 의뢰") && run.TrackedQuestHUD.Contains("미수락") && run.TrackedQuestHUD.Contains("0/3"), "Unaccepted optional HUD.");
        Move(run).TravelTo(DungeonRushVillage.Guard); run.Interact();
        run.SetJournalOpen(true);
        Require(run.JournalOpen && !run.DialogueOpen && !run.Interact(), "Journal closes dialogue and blocks interactions.");
        run.SetInventoryOpen(true);
        Require(!run.JournalOpen && run.InventoryOpen, "Inventory closes journal.");
        run.SetJournalOpen(true);
        Require(!run.InventoryOpen, "Journal closes inventory.");
        run.SetJournalOpen(false); Move(run).TravelTo(DungeonRushVillage.InnDoor); run.Interact(); run.SetJournalOpen(true);
        Require(!run.ServiceOpen && !run.TryRest(), "Journal closes and blocks services.");
        run.SetJournalOpen(false); Move(run).TravelTo(DungeonRushVillage.Guard); run.Interact();
        run.AdvanceDialogue(); run.CloseDialogue();
        Move(run).TravelTo(DungeonRushVillage.Gate); Require(run.Interact(), "Enter forest.");
        run.Combat.TryBeginSwing(run.PlayerPosition, run.PlayerPosition + Vector2.right * 100, 2, true, true);
        run.SetJournalOpen(true);
        Require(!run.Combat.IsSwinging && !run.CanChangeWeapon && !run.ClaimMainQuestReward(), "Journal cancels attack and prevents early claim.");
        Vector2 player = run.PlayerPosition, enemy = run.Enemies[0].Position;
        for (int i = 0; i < fps; i++) run.Step(Vector2.right, Vector2.right * 100, true, true, true, 1f / fps);
        Require(run.PlayerPosition == player && run.Enemies[0].Position == enemy && !run.Combat.IsSwinging &&
            !run.SwingSoundDue && run.MainQuestKills == 0, "Journal pauses the world and discards combat input.");
        run.SetJournalOpen(false);
        run.Step(Vector2.zero, Vector2.right, false, false, false, 1f / fps);
        Require(!run.Combat.IsSwinging, "Closing does not replay journal inputs.");
        // Use real combat for all nine fixed targets, with wolves first to inspect independent completion.
        var targets = run.Enemies.OrderBy(e => e.Kind == DungeonRushEnemyKind.Wolf ? 0 : 1).ToArray();
        for (int n = 0; n < targets.Length; n++)
        {
            var target = targets[n];
            run.RewardDefeat(target);
            Require(run.MainQuestKills == n, "Living target cannot advance main quest.");
            run.Combat.Reset(); target.Health = 1;
            run.Combat.TryBeginSwing(run.PlayerPosition, run.PlayerPosition + Vector2.right * 100, 999, true, false);
            target.Position = run.Combat.SwingOrigin + run.Combat.Aim * 60;
            for (int i = 0; i < fps && target.Health > 0; i++)
                run.Step(Vector2.zero, run.PlayerPosition + Vector2.right * 100, false, false, false, 1f / fps);
            run.RewardDefeat(target); run.RewardDefeat(target);
            Require(target.Health <= 0 && run.MainQuestKills == n + 1, "Unique real deaths advance main exactly once.");
            if (n == 2)
                Require(run.QuestStatus(JournalQuest.WolfRequest) == JournalStatus.Completed &&
                    run.QuestStatus(JournalQuest.Main) == JournalStatus.InProgress && run.TrackedQuestHUD.Contains("3/3") &&
                    run.TrackedQuestHUD.Contains("보상 미수령"), "Optional completes independently, HUD changes objective.");
        }
        Require(run.Cleared && run.MainQuestKills == 9 && run.QuestStatus(JournalQuest.Main) == JournalStatus.InProgress, "Forest clear does not complete messenger quest.");
        foreach (var position in new[] { DungeonRushRun.FirstTrace, DungeonRushRun.SecondTrace, DungeonRushRun.Courier })
        { Move(run).TravelTo(position); Require(run.Interact(), "Messenger interaction after clear."); run.AdvanceDialogue(); run.CloseDialogue(); }
        Require(!run.ClaimMainQuestReward(), "Reward requires journal.");
        Move(run).TravelTo(DungeonRushVillage.ForestGate); Require(run.Interact(), "Return to village.");
        Require(run.TrackedQuest == JournalQuest.WolfRequest && run.MainQuestKills == 9 && run.ForestQuestReady, "Travel preserves tracking and both completions.");
        run.SetJournalOpen(true); run.TrackQuest(JournalQuest.Main);
        int gold = run.Loot.Gold, xp = TotalXP(run);
        typeof(DungeonRushRun).GetProperty("Health").SetValue(run, 0);
        Require(!run.ClaimMainQuestReward(), "Death cannot claim.");
        typeof(DungeonRushRun).GetProperty("Health").SetValue(run, 1);
        Require(run.ClaimMainQuestReward() && !run.ClaimMainQuestReward() &&
            run.Loot.Gold == gold + DungeonRushRun.MainQuestGold && TotalXP(run) == xp + DungeonRushRun.MainQuestExperience &&
            run.QuestStatus(JournalQuest.Main) == JournalStatus.RewardClaimed && run.TrackedQuestHUD.Contains("편지 회수 1/1"), "Exact one-time main reward and claimed HUD.");
        run.SetJournalOpen(false); Move(run).TravelTo(DungeonRushVillage.Guard); run.Interact(); run.AdvanceDialogue();
        Require(run.QuestStatus(JournalQuest.WolfRequest) == JournalStatus.RewardClaimed && run.MainQuestRewardClaimed &&
            run.Loot.Gold == gold + DungeonRushRun.MainQuestGold + DungeonRushRun.ForestQuestGold &&
            TotalXP(run) == xp + DungeonRushRun.MainQuestExperience + DungeonRushRun.ForestQuestExperience, "Optional report stays separate from main reward.");
        run.CloseDialogue(); run.TrackQuest(JournalQuest.WolfRequest); run.SetJournalOpen(true); run.Restart(true);
        Require(!run.JournalOpen && run.TrackedQuest == JournalQuest.Main && run.MainQuestKills == 0 && !run.MainQuestRewardClaimed &&
            run.QuestStatus(JournalQuest.WolfRequest) == JournalStatus.NotAccepted && run.Loot.Gold == 0 && TotalXP(run) == 0, "Restart resets journal and rewards.");
        Debug.Log($"Journal checks passed at {fps} FPS.");
    }
}
#endif

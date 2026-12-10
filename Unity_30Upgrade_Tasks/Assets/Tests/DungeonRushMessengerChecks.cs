#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEngine;

public static class DungeonRushMessengerChecks
{
    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }
    private static DungeonRushMovement Move(DungeonRushRun run) => (DungeonRushMovement)typeof(DungeonRushRun)
        .GetField("movement", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run);
    private static void At(DungeonRushRun run, Vector2 point) => Move(run).TravelTo(point);
    public static void Run()
    {
        DungeonRushJournalChecks.Run();
        foreach (int fps in new[] { 15, 30, 60, 144 }) Check(fps);
        Debug.Log("Messenger quest checks passed: elder acceptance, ordered clues, courier discovery, letter recovery, both rescue requests, modal/death/distance guards, persistence, restart and full regression.");
    }
    private static void Check(int fps)
    {
        var run = new DungeonRushRun(); run.Restart(true);
        At(run, DungeonRushVillage.Elder);
        Require(run.Interact() && run.SpeakerName.Contains("촌장") && run.DialogueText.Contains("전령"), "Elder offers messenger quest.");
        run.CloseDialogue();
        Require(run.MessengerQuest == MessengerQuestStage.NotAccepted, "Closing offer does not accept.");
        run.Interact(); run.AdvanceDialogue();
        Require(!run.DialogueOpen && run.MessengerQuest == MessengerQuestStage.SearchTrail, "Explicit elder acceptance.");
        At(run, DungeonRushVillage.Gate); Require(run.Interact(), "Enter forest.");
        At(run, DungeonRushRun.Courier); Require(!run.Interact(), "Cannot skip clues to courier.");
        At(run, DungeonRushRun.SecondTrace); Require(!run.Interact(), "Cannot skip first clue.");
        At(run, DungeonRushRun.FirstTrace + Vector2.down * 70); Require(!run.Interact(), "Remote clue cannot progress.");
        At(run, DungeonRushRun.FirstTrace);
        run.SetJournalOpen(true); Require(!run.Interact(), "Journal blocks clue."); run.SetJournalOpen(false);
        run.SetInventoryOpen(true); Require(!run.Interact(), "Inventory blocks clue."); run.SetInventoryOpen(false);
        Move(run).TryBeginRoll(Vector2.right, DungeonRushFacing.Right); Require(!run.Interact(), "Roll blocks clue.");
        At(run, DungeonRushRun.FirstTrace);
        Require(run.Interact() && run.MessengerQuest == MessengerQuestStage.FollowTrail && run.DialogueText.Contains("망토"), "First clue advances.");
        Vector2 player = run.PlayerPosition, enemy = run.Enemies[0].Position;
        for (int i = 0; i < fps; i++) run.Step(Vector2.right, Vector2.right, true, true, true, 1f / fps);
        Require(run.PlayerPosition == player && run.Enemies[0].Position == enemy && !run.Interact(), "Clue dialogue pauses world and prevents repeat.");
        run.AdvanceDialogue(); Require(!run.Interact(), "First clue cannot count twice.");
        At(run, DungeonRushVillage.ForestGate); run.Interact();
        At(run, DungeonRushVillage.Elder); run.Interact(); run.AdvanceDialogue();
        Require(run.MessengerQuest == MessengerQuestStage.FollowTrail, "Elder revisit preserves progress.");
        At(run, DungeonRushVillage.Gate); run.Interact();
        At(run, DungeonRushRun.SecondTrace); Require(run.Interact(), "Second clue."); run.AdvanceDialogue();
        Require(run.MessengerQuest == MessengerQuestStage.FindCourier, "Both clues lead east.");
        At(run, DungeonRushRun.Courier); Require(run.Interact() && run.MessengerQuest == MessengerQuestStage.CourierFound, "Courier found independently of letter recovery.");
        run.CloseDialogue(); run.SetJournalOpen(true);
        Require(!run.ClaimMainQuestReward(), "Finding courier alone cannot claim reward."); run.SetJournalOpen(false);
        run.Interact();
        typeof(DungeonRushRun).GetProperty("Health").SetValue(run, 0); run.AdvanceDialogue();
        Require(run.MessengerQuest == MessengerQuestStage.CourierFound, "Dead player cannot recover letters.");
        typeof(DungeonRushRun).GetProperty("Health").SetValue(run, run.MaxHealth);
        At(run, DungeonRushRun.Courier + Vector2.left * 70); run.AdvanceDialogue();
        Require(run.MessengerQuest == MessengerQuestStage.CourierFound, "Remote recovery blocked.");
        At(run, DungeonRushRun.Courier); run.AdvanceDialogue();
        Require(run.MessengerQuest == MessengerQuestStage.LetterRecovered && run.DialogueText.Contains("숲 마을") &&
            run.DialogueText.Contains("광산 마을") && run.DialogueText.Contains("구조"), "Recovered letters reveal two distinct rescue requests.");
        run.AdvanceDialogue(); Require(!run.Interact(), "Recovery cannot repeat.");
        At(run, DungeonRushVillage.ForestGate); run.Interact();
        At(run, DungeonRushVillage.Elder); run.Interact();
        Require(run.DialogueText.Contains("구조대"), "Elder acknowledges letters."); run.CloseDialogue();
        run.SetJournalOpen(true); int gold = run.Loot.Gold;
        Require(run.QuestObjective(JournalQuest.Main).Contains("갱도 붕괴") && run.ClaimMainQuestReward() &&
            !run.ClaimMainQuestReward() && run.Loot.Gold == gold + DungeonRushRun.MainQuestGold, "Journal records revelations and pays once.");
        run.Restart(true);
        Require(run.MessengerQuest == MessengerQuestStage.NotAccepted && !run.DialogueOpen && !run.MainQuestRewardClaimed, "Restart resets story.");
        Debug.Log($"Messenger checks passed at {fps} FPS.");
    }
}
#endif

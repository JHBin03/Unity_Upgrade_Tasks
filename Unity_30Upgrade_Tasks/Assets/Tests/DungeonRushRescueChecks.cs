#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEngine;

public static class DungeonRushRescueChecks
{
    private static void Require(bool value, string message)
    { if (!value) throw new InvalidOperationException(message); }
    private static void At(DungeonRushRun run, Vector2 point) => ((DungeonRushMovement)typeof(DungeonRushRun)
        .GetField("movement", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run)).TravelTo(point);
    public static void Run()
    {
        DungeonRushMessengerChecks.Run();
        foreach (int fps in new[] { 15, 30, 60, 144 })
            foreach (var route in new[] { RescueRoute.Forest, RescueRoute.Mine }) Check(fps, route);
        Debug.Log("Rescue checks passed: both routes, delivery gate, explicit choice, pause, unique destinations/dialogue/quests, arrival, old reward once, persistence and restart; full regression.");
    }
    private static void Check(int fps, RescueRoute route)
    {
        var run = new DungeonRushRun(); run.Restart(true);
        Require(!run.ChooseRescueRoute(route), "Choice before letters blocked.");
        At(run, DungeonRushVillage.Elder); run.Interact(); run.AdvanceDialogue();
        At(run, DungeonRushVillage.Gate); run.Interact();
        foreach (var point in new[] { DungeonRushRun.FirstTrace, DungeonRushRun.SecondTrace, DungeonRushRun.Courier })
        { At(run, point); Require(run.Interact(), "Story interaction."); run.AdvanceDialogue(); run.CloseDialogue(); }
        Require(!run.ChooseRescueRoute(route) && !run.LettersDelivered, "Recovery alone does not select or deliver.");
        At(run, DungeonRushVillage.ForestGate); run.Interact();
        At(run, DungeonRushVillage.Elder); run.Interact(); run.CloseDialogue();
        Require(!run.LettersDelivered, "Closing does not deliver.");
        run.Interact(); run.AdvanceDialogue();
        Require(run.CanChooseRescueRoute && run.DialogueText.Contains("주민") &&
            run.DialogueText.Contains("광부") && run.DialogueText.Contains("습격") && run.DialogueText.Contains("갱도"), "Both situations explained before selection.");
        run.AdvanceDialogue(); Require(run.Route == RescueRoute.None, "E does not choose a default route.");
        var pos = run.PlayerPosition;
        for (int i = 0; i < fps; i++) run.Step(Vector2.right, Vector2.right, true, true, true, 1f / fps);
        Require(run.PlayerPosition == pos && !run.Combat.IsSwinging, "Choice pauses movement/combat.");
        run.CloseDialogue(); Require(!run.ChooseRescueRoute(route) && run.Route == RescueRoute.None, "Deferring choice preserves pending state.");
        run.Interact(); Require(run.CanChooseRescueRoute, "Reopen pending choice.");
        At(run, DungeonRushVillage.Elder + Vector2.down * 80);
        Require(!run.ChooseRescueRoute(route), "Remote choice blocked."); At(run, DungeonRushVillage.Elder);
        typeof(DungeonRushRun).GetProperty("Health").SetValue(run, 0);
        Require(!run.ChooseRescueRoute(route), "Death blocks choice.");
        typeof(DungeonRushRun).GetProperty("Health").SetValue(run, run.MaxHealth);
        Require(!run.ChooseRescueRoute((RescueRoute)99) && run.ChooseRescueRoute(route), "Valid explicit choice only.");
        string town = route == RescueRoute.Forest ? "숲 마을" : "광산 마을";
        Require(run.QuestTitle(JournalQuest.Main).Contains(town) && run.TrackedQuestHUD.Contains(run.RescueDestinationName) &&
            run.DialogueText.Contains(run.RescueDestinationName) && run.QuestStatus(JournalQuest.Main) == JournalStatus.InProgress, "Title, HUD, dialogue and objective branch together.");
        Require(!run.ChooseRescueRoute(route == RescueRoute.Forest ? RescueRoute.Mine : RescueRoute.Forest), "Cannot overwrite route.");
        run.CloseDialogue(); run.SetJournalOpen(true); int gold = run.Loot.Gold;
        Require(run.ClaimMainQuestReward() && !run.ClaimMainQuestReward() && run.Loot.Gold == gold + DungeonRushRun.MainQuestGold &&
            run.QuestStatus(JournalQuest.Main) == JournalStatus.InProgress, "Prior reward once, rescue remains in progress.");
        run.SetJournalOpen(false); At(run, DungeonRushVillage.Gate); run.Interact();
        At(run, route == RescueRoute.Forest ? DungeonRushRun.MineRescuePoint : DungeonRushRun.ForestRescuePoint);
        Require(!run.Interact() && !run.RescueArrived, "Other route destination inactive.");
        At(run, run.RescueDestination); run.SetJournalOpen(true); Require(!run.Interact(), "Journal blocks arrival."); run.SetJournalOpen(false);
        Require(run.Interact() && run.RescueArrived && run.SpeakerName.Contains(route == RescueRoute.Forest ? "정찰병" : "구조대장") &&
            run.DialogueText.Contains(route == RescueRoute.Forest ? "대피로" : "진입로") && run.TrackedQuestHUD.Contains("1/1"), "Selected arrival advances objective and dialogue.");
        run.AdvanceDialogue(); At(run, DungeonRushVillage.ForestGate); run.Interact();
        At(run, DungeonRushVillage.Elder); run.Interact();
        Require(run.Route == route && run.RescueArrived && !run.CanChooseRescueRoute && run.DialogueText.Contains(town), "Travel and revisit preserve route.");
        run.Restart(true);
        Require(run.Route == RescueRoute.None && !run.LettersDelivered && !run.RescueArrived && !run.DialogueOpen &&
            run.QuestTitle(JournalQuest.Main) == "실종된 전령", "Restart clears branch and restores main story.");
        Debug.Log($"Rescue route {route} passed at {fps} FPS.");
    }
}
#endif

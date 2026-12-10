#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEngine;

public static class DungeonRushDialogueChecks
{
    private static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }
    public static void Run()
    {
        DungeonRushServiceChecks.Run();
        var sword = ScriptableObject.CreateInstance<DungeonRushSword>();
        try
        {
            foreach (int fps in new[] { 15, 30, 60, 144 })
            {
                var run = new DungeonRushRun();
                run.Restart(true);
                run.EquipSword(sword);
                var move = (DungeonRushMovement)typeof(DungeonRushRun).GetField("movement", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run);
                Require(!run.Interact() && !run.DialogueOpen, "Remote interaction must not open dialogue.");
                move.TravelTo(DungeonRushVillage.Guard + Vector2.left * 63);
                Require(!run.Interact(), "Outside interaction radius must fail.");
                move.TravelTo(DungeonRushVillage.Guard);
                move.TryBeginRoll(Vector2.left, DungeonRushFacing.Down);
                Require(!run.Interact(), "Rolling must block conversations.");
                move.Reset(); move.InVillage = true; move.TravelTo(DungeonRushVillage.Guard);
                // Simulate a pending attack before opening: the modal must cancel it.
                run.Combat.TryBeginSwing(run.PlayerPosition, run.PlayerPosition + Vector2.right * 100, 2, true, true);
                Require(run.Interact() && run.DialogueOpen && run.SpeakerName == "경비병 로완", "Nearby guard shows named dialogue.");
                string offer = run.DialogueText;
                for (int i = 0; i < fps * 6; i++) run.Step(Vector2.right, Vector2.right * 100, true, true, true, 1f / fps);
                Require(run.DialogueOpen && run.DialogueText == offer && !run.Combat.IsSwinging && !run.SwingSoundDue &&
                    run.PlayerPosition == DungeonRushVillage.Guard && !run.IsPlayerRolling, "Dialogue must persist and block attacks, queued attacks, movement and rolling.");
                Require(!run.Interact() && !run.TryEquipWeapon(sword), "Dialogue blocks world interaction and equipment changes.");
                run.CloseDialogue();
                Require(run.ForestQuest == ForestQuestStage.NotAccepted, "Closing offer must not accept quest.");
                run.Interact(); run.AdvanceDialogue();
                Require(run.ForestQuest == ForestQuestStage.InProgress && run.DialogueText != offer && run.DialogueText.Contains("0/3"), "Accepting changes the same NPC's dialogue to progress.");
                run.AdvanceDialogue();
                move.TravelTo(DungeonRushVillage.InnDoor); run.Interact();
                Require(run.SpeakerName == "여관 주인 미라" && run.DialogueText.Contains("로완"), "Innkeeper acknowledges active quest.");
                run.CloseService(); move.TravelTo(DungeonRushVillage.Gate); run.Interact();
                run.Step(Vector2.zero, Vector2.right, false, false, false, 1f / fps);
                Require(!run.Combat.IsSwinging, "Dialogue attacks must not leak into the forest.");
                // Resolve the actual forest groups through the combat path.
                while (run.Enemies.Count > 0)
                {
                    var target = run.Enemies[0];
                    target.Health = 1;
                    run.Combat.Reset();
                    run.Combat.TryBeginSwing(run.PlayerPosition, run.PlayerPosition + Vector2.right * 100, 999, true, false);
                    target.Position = run.Combat.SwingOrigin + run.Combat.Aim * 60;
                    run.Step(Vector2.zero, Vector2.right * 100, false, false, false, .3f);
                }
                Require(run.Cleared, "Forest resolution must come from clearing actual enemies.");
                move.TravelTo(DungeonRushVillage.ForestGate); run.Interact();
                move.TravelTo(DungeonRushVillage.Guard); run.Interact();
                Require(run.DialogueText.Contains("세 마리"), "Resolved incident takes precedence over in-progress dialogue.");
                run.AdvanceDialogue();
                Require(run.ForestQuest == ForestQuestStage.Completed && run.DialogueText.Contains("기록"), "Report completes quest and updates dialogue.");
                run.CloseDialogue(); run.Interact();
                Require(run.DialogueText.Contains("기록"), "Repeat conversation preserves completion.");
                run.SetInventoryOpen(true);
                Require(!run.DialogueOpen && !run.Interact(), "Inventory transition closes dialogue and blocks interactions.");
                run.Restart(true);
                Require(!run.DialogueOpen && run.Dialogue.Length == 0 && run.ForestQuest == ForestQuestStage.NotAccepted, "Restart resets dialogue and quest.");
                move.TravelTo(DungeonRushVillage.Guard);
                typeof(DungeonRushRun).GetProperty("Health").SetValue(run, 0);
                Require(!run.Interact(), "Dead players cannot open dialogue.");
                Debug.Log($"Dialogue checks passed at {fps} FPS.");
            }
            Debug.Log("DungeonRush dialogue checks passed: proximity, named persistent modal, attack/queue lock, quest offer/accept/progress/report, incident resolution, service branches, travel, inventory, death and restart.");
        }
        finally { UnityEngine.Object.DestroyImmediate(sword); }
    }
}
#endif

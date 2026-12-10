#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

public static class DungeonRushQuestChecks
{
    private static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }
    private static DungeonRushMovement Move(DungeonRushRun run) =>
        (DungeonRushMovement)typeof(DungeonRushRun).GetField("movement", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run);
    private static void Guard(DungeonRushRun run)
    {
        run.CloseDialogue();
        Move(run).InVillage = true;
        Move(run).TravelTo(DungeonRushVillage.Guard);
        Require(run.Interact(), "Guard interaction must open.");
    }
    private static int TotalXP(DungeonRushRun run)
    {
        int total = run.Experience;
        for (int level = 1; level < run.Level; level++) total += 100 + (level - 1) * 50;
        return total;
    }
    public static void Run()
    {
        DungeonRushDialogueChecks.Run();
        var sword = ScriptableObject.CreateInstance<DungeonRushSword>();
        try
        {
            foreach (int fps in new[] {15, 30, 60, 144})
            {
                var run = new DungeonRushRun();
                run.Restart(); run.EquipSword(sword);
                var early = run.Enemies.First(e => e.Kind == DungeonRushEnemyKind.Wolf);
                early.Health = 0; run.RewardDefeat(early);
                Require(run.ForestQuestKills == 0, "Pre-accept kills must not count.");
                Guard(run); run.CloseDialogue();
                Require(run.ForestQuest == ForestQuestStage.NotAccepted, "Closing offer must not accept.");
                Guard(run); run.AdvanceDialogue(); run.AdvanceDialogue();
                Move(run).InVillage = false;
                run.RewardDefeat(early);
                var living = run.Enemies.First(e => e.Kind == DungeonRushEnemyKind.Wolf && e != early);
                run.RewardDefeat(living);
                var archer = run.Enemies.First(e => e.Kind == DungeonRushEnemyKind.Archer);
                archer.Health = 0; run.RewardDefeat(archer);
                var boar = run.Enemies.First(e => e.Kind == DungeonRushEnemyKind.Boar);
                boar.Health = 0; run.RewardDefeat(boar);
                Require(run.ForestQuestKills == 0, "Duplicate old deaths, live wolves and other species must not count.");
                foreach (var wolf in run.Enemies.Where(e => e.Kind == DungeonRushEnemyKind.Wolf && e != early))
                {
                    wolf.Health = 0; run.RewardDefeat(wolf); run.RewardDefeat(wolf);
                }
                Require(run.ForestQuestKills == 2 && !run.ForestQuestReady, "Only the two new unique wolf deaths count.");
                Guard(run);
                int gold = run.Loot.Gold, xp = TotalXP(run);
                run.AdvanceDialogue();
                Require(run.ForestQuest == ForestQuestStage.InProgress && run.Loot.Gold == gold && TotalXP(run) == xp,
                    "Incomplete report must not grant rewards even after earlier wolf deaths.");
                // A fresh run exercises all three fixed wolves through real combat, leaving other enemies alive.
                run.Restart(true); run.EquipSword(sword); Guard(run);
                run.AdvanceDialogue(); run.AdvanceDialogue();
                Move(run).TravelTo(DungeonRushVillage.Gate); Require(run.Interact() && !run.InVillage, "Enter forest.");
                var wolves = run.Enemies.Where(e => e.Kind == DungeonRushEnemyKind.Wolf).ToArray();
                foreach (var wolf in wolves)
                {
                    run.Combat.Reset(); wolf.Health = 1;
                    run.Combat.TryBeginSwing(run.PlayerPosition, run.PlayerPosition + Vector2.right * 100, 999, true, false);
                    wolf.Position = run.Combat.SwingOrigin + run.Combat.Aim * 60;
                    for (int i = 0; i < fps / 2 + 1 && wolf.Health > 0; i++)
                        run.Step(Vector2.zero, run.PlayerPosition + Vector2.right * 100, false, false, false, 1f / fps);
                    Require(wolf.Health <= 0, "Real combat must defeat wolf.");
                    run.RewardDefeat(wolf);
                }
                Require(run.ForestQuestReady && run.ForestQuestKills == 3 && !run.Cleared && run.Enemies.Count == 6,
                    "Three wolves must complete objective independently of forest clear.");
                gold = run.Loot.Gold; xp = TotalXP(run);
                run.AdvanceDialogue();
                Require(run.Loot.Gold == gold && TotalXP(run) == xp, "No remote or automatic quest rewards.");
                Move(run).TravelTo(DungeonRushVillage.ForestGate); Require(run.Interact() && run.InVillage, "Return to village.");
                Guard(run); run.CloseDialogue(); Guard(run);
                Require(run.ForestQuestReady && run.Loot.Gold == gold && TotalXP(run) == xp, "Travel and closing ready dialogue preserve unclaimed reward.");
                Move(run).TravelTo(Vector2.zero); run.AdvanceDialogue();
                Require(run.ForestQuestReady && run.Loot.Gold == gold, "Stale remote dialogue cannot pay.");
                Move(run).TravelTo(DungeonRushVillage.Guard);
                typeof(DungeonRushRun).GetProperty("Health").SetValue(run, 0); run.AdvanceDialogue();
                Require(run.ForestQuestReady && run.Loot.Gold == gold, "Death cannot claim.");
                typeof(DungeonRushRun).GetProperty("Health").SetValue(run, 1);
                int materials = run.Loot.Materials, potions = run.Loot.Potions;
                run.AdvanceDialogue();
                Require(run.ForestQuest == ForestQuestStage.Completed && run.Loot.Gold == gold + DungeonRushRun.ForestQuestGold &&
                    TotalXP(run) == xp + DungeonRushRun.ForestQuestExperience && run.Level == 2 && run.LevelUpNoticeRemaining > 0,
                    "Report grants exact gold and XP through normal level-up logic.");
                Require(run.Loot.Materials == materials && run.Loot.Potions == potions, "Quest reward preserves other resources.");
                for (int i = 0; i < 5; i++) { Guard(run); run.AdvanceDialogue(); }
                Require(run.Loot.Gold == gold + DungeonRushRun.ForestQuestGold && TotalXP(run) == xp + DungeonRushRun.ForestQuestExperience,
                    "Repeated dialogue must not duplicate either reward.");
                run.Restart(true);
                Require(run.ForestQuest == ForestQuestStage.NotAccepted && run.ForestQuestKills == 0 && !run.ForestQuestReady &&
                    run.Loot.Gold == 0 && TotalXP(run) == 0, "Restart resets quest and rewards.");
                // Even clearing the whole forest before accepting cannot backfill the objective.
                Move(run).InVillage = false;
                foreach (var enemy in run.Enemies.ToArray()) { enemy.Health = 0; run.RewardDefeat(enemy); }
                typeof(DungeonRushRun).GetProperty("Cleared").SetValue(run, true);
                Guard(run); run.AdvanceDialogue();
                Require(run.ForestQuest == ForestQuestStage.InProgress && run.ForestQuestKills == 0 && !run.ForestQuestReady,
                    "Previously cleared forest cannot grant retroactive quest credit.");
                Debug.Log($"Quest checks passed at {fps} FPS.");
            }
            Debug.Log("DungeonRush quest checks passed: acceptance boundary, wolf-only unique kills, real combat, independent objective, travel, report guards, exact one-time rewards, level-up and restart.");
        }
        finally { UnityEngine.Object.DestroyImmediate(sword); }
    }
}
#endif

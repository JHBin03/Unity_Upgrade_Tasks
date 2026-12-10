#if UNITY_EDITOR
using System;
using System.Reflection;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonRushVillageRequestChecks
{
    private static void Require(bool ok, string text) { if (!ok) throw new InvalidOperationException(text); }
    private static void At(DungeonRushRun r, bool forest, bool village, Vector2 position)
    {
        typeof(DungeonRushRun).GetMethod(forest ? "TravelGrove" : "TravelMine", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(r, new object[] { forest ? (object)(village ? GroveArea.Village : GroveArea.Corrupted) : (object)(village ? MineArea.Village : MineArea.Tunnels), position });
    }
    private static void Accept(DungeonRushRun r, bool forest)
    {
        At(r, forest, true, forest ? DungeonRushRun.SproutKeeper : DungeonRushRun.KeepsakeKeeper);
        Require(r.Interact(), "Request NPC accessible"); r.CloseDialogue();
        Require((forest ? r.SproutQuest : r.KeepsakeQuest) == VillageRequestStage.NotAccepted, "Esc defers acceptance");
        r.Interact(); r.AdvanceDialogue();
        Require((forest ? r.SproutQuest : r.KeepsakeQuest) == VillageRequestStage.Accepted, "Explicit request acceptance");
    }
    public static void Run()
    {
        DungeonRushBossRewardChecks.Run();
        foreach (int fps in new[] { 15, 30, 60, 144 })
        {
            Defense(fps); Exploration(fps);
            Debug.Log($"Village request checks passed at {fps} FPS.");
        }
        Capture();
        Debug.Log("Village request checks passed: distinct defense/exploration, failure/retry, pause/travel, nonretroactive clues, turn-in, unique rewards, actual accessory damage/health, restart.");
    }
    private static void Defense(int fps)
    {
        var r = new DungeonRushRun(); r.Restart();
        var weapon = DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Hammer); r.EquipSword(weapon);
        At(r, true, true, DungeonRushRun.Sprout); r.Interact(); r.AdvanceDialogue();
        Require(r.SproutQuest == VillageRequestStage.NotAccepted && r.SproutRaiders.Count == 0, "Defense needs acceptance");
        Accept(r, true);
        At(r, true, true, DungeonRushRun.Sprout); r.Interact();
        Require(r.SproutQuest == VillageRequestStage.Active && r.SproutRaiders.Count == 2, "Start creates first wave");
        r.SetInventoryOpen(true);
        r.Step(Vector2.zero, Vector2.zero, true, true, false, 30);
        Require(r.SproutHealth == 6 && r.SproutWave == 1, "Inventory pauses defense"); r.SetInventoryOpen(false);
        r.SetJournalOpen(true); r.Step(Vector2.zero, Vector2.zero, false, false, false, 30);
        Require(r.SproutHealth == 6, "Journal pauses defense"); r.SetJournalOpen(false);
        r.Interact(); Require(r.DialogueOpen && r.DialogueAction.Contains("닫기"), "Sprout status only offers close");
        r.Step(Vector2.zero, Vector2.zero, true, true, false, 30);
        Require(r.SproutHealth == 6, "Dialogue pauses defense"); r.CloseDialogue();
        At(r, true, false, Vector2.zero); r.Step(Vector2.zero, Vector2.zero, false, false, false, 30);
        Require(r.SproutHealth == 6, "Away defense pauses");
        At(r, true, true, DungeonRushRun.Sprout + Vector2.up * 90);
        for (int i = 0; i < fps * 15 && r.SproutQuest == VillageRequestStage.Active; i++) r.Step(Vector2.zero, Vector2.zero, false, false, false, 1f / fps);
        Require(r.SproutQuest == VillageRequestStage.Accepted && !r.HasSproutCharm && r.SproutRaiders.Count == 0, "Unprotected sprout fails with no reward"); r.CloseDialogue();
        At(r, true, true, DungeonRushRun.Sprout); r.Interact();
        Require(r.SproutHealth == 6 && r.SproutWave == 1, "Retry resets encounter");
        At(r, true, true, DungeonRushRun.Sprout + Vector2.down * 90);
        for (int i = 0; i < fps * 15 && r.SproutQuest == VillageRequestStage.Active; i++)
        {
            foreach (var e in r.SproutRaiders) e.Position = r.PlayerPosition + new Vector2(70, 17);
            r.Step(Vector2.zero, r.PlayerPosition + Vector2.right * 300, i == 0, true, false, 1f / fps);
        }
        Require(r.SproutQuest == VillageRequestStage.Ready && r.SproutWave == 3 && r.SproutHealth > 0, "Three combat waves complete defense");
        int max = r.MaxHealth, hp = r.Health;
        At(r, true, true, DungeonRushRun.SproutKeeper); r.Interact(); r.AdvanceDialogue();
        Require(r.HasSproutCharm && r.MaxHealth == max + 2 && r.Health == hp, "Charm increases maximum, no free heal");
        Require(r.DialogueText.Contains("목걸이") && r.DialogueText.Contains("고마워요"), "Distinct defense completion dialogue");
        r.AdvanceDialogue(); r.Interact(); r.AdvanceDialogue();
        Require(r.MaxHealth == max + 2 && r.QuestStatus(JournalQuest.SproutRequest) == JournalStatus.RewardClaimed, "No repeated reward");
        r.Restart(); Require(!r.HasSproutCharm && r.MaxHealth == 6 && r.SproutQuest == VillageRequestStage.NotAccepted, "Restart clears charm and request");
        UnityEngine.Object.DestroyImmediate(weapon);
    }
    private static void Exploration(int fps)
    {
        var r = new DungeonRushRun(); r.Restart();
        var sword = DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Sword); r.EquipSword(sword);
        At(r, false, false, DungeonRushRun.KeepsakeClues[0]); r.Interact(); r.AdvanceDialogue();
        Require(r.KeepsakeClueMask == 0, "Preaccept clues do not count"); Accept(r, false);
        At(r, false, false, DungeonRushRun.Keepsake); r.Interact(); r.AdvanceDialogue();
        Require(r.KeepsakeQuest == VillageRequestStage.Accepted, "Chest requires all clues");
        foreach (int index in new[] { 2, 0, 2, 1 })
        {
            At(r, false, false, DungeonRushRun.KeepsakeClues[index]); r.Interact(); r.AdvanceDialogue();
        }
        Require(r.KeepsakeClueMask == 7 && r.KeepsakeClueCount == 3 && r.MinePartCount == 0 && r.MinerCount == 0, "Free clue order, no duplicate or main quest interference");
        At(r, false, false, DungeonRushRun.Keepsake); r.Interact(); r.AdvanceDialogue();
        Require(r.KeepsakeQuest == VillageRequestStage.Ready && !r.HasKeepsakeCharm, "Retrieve then turn in");
        int damage = r.AttackDamage(sword);
        At(r, false, true, DungeonRushRun.KeepsakeKeeper); r.Interact(); r.AdvanceDialogue();
        Require(r.HasKeepsakeCharm && r.AttackDamage(sword) == damage + 1 && r.DialogueText.Contains("마지막 인사"), "Mine-specific completion and attack bonus");
        r.AdvanceDialogue(); r.Interact(); r.AdvanceDialogue();
        Require(r.AttackDamage(sword) == damage + 1, "One unique ring");
        At(r, false, false, Vector2.zero);
        var enemy = new DungeonRushEnemies.Enemy { Position = new Vector2(70, 17), Health = 100, MaxHealth = 100 };
        var targets = new System.Collections.Generic.List<DungeonRushEnemies.Enemy> { enemy };
        r.Combat.TryBeginSwing(Vector2.zero, Vector2.right * 300, r.AttackDamage(sword), true, false);
        for (int i = 0; i < fps; i++) r.Combat.Tick(1f / fps, sword, targets);
        Require(enemy.Health == 100 - damage - 1, "Accessory bonus reaches actual combat damage");
        Require(r.TrackQuest(JournalQuest.KeepsakeRequest) && r.TrackedQuestHUD.Contains("지급"), "Request tracked in journal and HUD");
        r.Restart(); Require(!r.HasKeepsakeCharm && r.AttackDamage(sword) == damage && r.KeepsakeClueMask == 0, "Restart clears exploration and effect");
        UnityEngine.Object.DestroyImmediate(sword);
    }
    public static void Capture()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var game = UnityEngine.Object.FindFirstObjectByType<DungeonRush>(); var settings = new SerializedObject(game); var camera = game.GetComponent<Camera>();
        var sword = (DungeonRushSword)settings.FindProperty("startingSword").objectReferenceValue;
        var view = new DungeonRushWorldView(camera, (Texture2D)settings.FindProperty("playerSpriteSheet").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestGroundAtlas").objectReferenceValue, (Texture2D)settings.FindProperty("forestPropAtlas").objectReferenceValue,
            sword, (DungeonRushAttackArt)settings.FindProperty("playerAttackArt").objectReferenceValue);
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/prompt-27")); Directory.CreateDirectory(directory);
        var target = new RenderTexture(1600, 900, 24); var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
        try
        {
            foreach (bool forest in new[] { true, false })
            {
                var run = new DungeonRushRun(); run.Restart(); run.EquipSword(sword);
                Accept(run, forest);
                At(run, forest, forest, forest ? DungeonRushRun.Sprout : DungeonRushRun.KeepsakeClues[0]);
                if (forest) run.Interact();
                view.Draw(run); Save(forest ? "SproutDefense" : "KeepsakeSearch");
                run.Restart();
            }
        }
        finally { camera.targetTexture = oldTarget; RenderTexture.active = oldActive; target.Release(); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(image); view.Dispose(); }
        void Save(string name)
        {
            camera.targetTexture = target; camera.rect = new Rect(0, 0, 1, 1); camera.orthographicSize = 450;
            camera.transform.position = new Vector3(0, 0, -10); camera.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); image.Apply(); File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
        }
    }

}
#endif

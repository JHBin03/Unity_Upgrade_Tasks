#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonRushGroveChecks
{
    private static void Require(bool result, string message) { if (!result) throw new InvalidOperationException(message); }
    private static void At(DungeonRushRun run, Vector2 point) => ((DungeonRushMovement)typeof(DungeonRushRun).GetField("movement", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run)).TravelTo(point);
    private static void Use(DungeonRushRun run, Vector2 point) { At(run, point); Require(run.Interact(), "Interaction at " + point); }
    private static DungeonRushRun Begin(RescueRoute route)
    {
        var run = new DungeonRushRun(); run.Restart(true);
        Use(run, DungeonRushVillage.Elder); run.AdvanceDialogue();
        Use(run, DungeonRushVillage.Gate);
        foreach (var point in new[] { DungeonRushRun.FirstTrace, DungeonRushRun.SecondTrace, DungeonRushRun.Courier })
        { Use(run, point); run.AdvanceDialogue(); run.CloseDialogue(); }
        Use(run, DungeonRushVillage.ForestGate); Use(run, DungeonRushVillage.Elder);
        run.AdvanceDialogue(); Require(run.ChooseRescueRoute(route), "Choose route via story"); run.CloseDialogue();
        Use(run, DungeonRushVillage.Gate); Use(run, run.RescueDestination); run.AdvanceDialogue();
        return run;
    }
    public static void Run()
    {
        DungeonRushRescueChecks.Run();
        foreach (int fps in new[] { 15, 30, 60, 144 }) Check(fps);
        var mine = Begin(RescueRoute.Mine);
        Require(!mine.CanEnterGrove && !mine.InGrove, "Mine route cannot enter forest village");
        Capture();
        DungeonRushKoreanChecks.CheckFont();
        Debug.Log("Grove checks passed: full previous regression, story entry, ordered clues, locked boss gate, dialogue pause, safe isolated maps, roundtrip state, collision, death/inventory/journal guards, restart, 15/30/60/144 FPS and three rendered areas.");
    }
    private static void Check(int fps)
    {
        var run = Begin(RescueRoute.Forest);
        Require(run.CanEnterGrove && run.Interact(), "Second E enters new village after scout dialogue");
        Require(run.Grove == GroveArea.Village && !run.Interact(), "Spawn beyond return radius");
        Use(run, DungeonRushRun.GroveEast);
        Use(run, DungeonRushRun.HerbJournal); run.AdvanceDialogue();
        Require(run.HerbQuest == HerbQuestStage.NotAccepted, "No progress before resident story");
        Use(run, DungeonRushRun.GroveEast); run.AdvanceDialogue();
        Require(run.Grove == GroveArea.Corrupted, "Boss gate locked before acceptance");
        Use(run, DungeonRushRun.GroveWest); Use(run, DungeonRushRun.GroveResident);
        Require(run.DialogueText.Contains("세린"), "Resident tells missing herbalist story");
        run.CloseDialogue(); Require(run.HerbQuest == HerbQuestStage.NotAccepted, "Esc defers acceptance");
        Use(run, DungeonRushRun.GroveResident); run.AdvanceDialogue();
        Require(run.HerbQuest == HerbQuestStage.Basket && run.TrackedQuestHUD.Contains("바구니"), "Accept starts ordered search");
        Use(run, DungeonRushRun.GroveEast);
        Use(run, DungeonRushRun.CorruptSap); run.AdvanceDialogue();
        Require(run.HerbQuest == HerbQuestStage.Basket, "Second clue cannot skip first");
        Use(run, DungeonRushRun.HerbBasket);
        Require(run.HerbQuest == HerbQuestStage.Sap && run.DialogueText.Contains("중앙"), "Basket directs to sap");
        Vector2 pos = run.PlayerPosition;
        for (int i = 0; i < fps; i++) run.Step(Vector2.right, Vector2.right, true, true, true, 1f / fps);
        Require(run.PlayerPosition == pos && !run.Combat.IsSwinging, "Clue dialogue pauses controls");
        run.AdvanceDialogue(); Use(run, DungeonRushRun.HerbBasket); run.AdvanceDialogue();
        Require(run.HerbQuest == HerbQuestStage.Sap, "Repeated clue cannot advance");
        Use(run, DungeonRushRun.HerbJournal); run.AdvanceDialogue();
        Require(run.HerbQuest == HerbQuestStage.Sap, "Third clue cannot skip sap");
        Use(run, DungeonRushRun.CorruptSap); run.AdvanceDialogue();
        Require(run.HerbQuest == HerbQuestStage.Journal, "Sap directs to journal");
        Use(run, DungeonRushRun.GroveEast); run.AdvanceDialogue();
        Require(run.Grove == GroveArea.Corrupted, "Gate still locked after two clues");
        Use(run, DungeonRushRun.HerbJournal); run.AdvanceDialogue();
        Require(run.HerbQuest == HerbQuestStage.Guardian, "All clues open gate");
        At(run, DungeonRushRun.GroveEast); run.SetInventoryOpen(true); Require(!run.Interact(), "Inventory blocks travel"); run.SetInventoryOpen(false);
        run.SetJournalOpen(true); Require(!run.Interact(), "Journal blocks travel"); run.SetJournalOpen(false);
        typeof(DungeonRushRun).GetProperty("Health").SetValue(run, 0); Require(!run.Interact(), "Death blocks travel");
        typeof(DungeonRushRun).GetProperty("Health").SetValue(run, 3);
        Require(run.Interact() && run.Grove == GroveArea.Clearing && run.HerbQuest == HerbQuestStage.Arrived, "Arrive at guardian boss clearing");
        Require(run.DialogueText.Contains("수호수") && run.TrackedQuestHUD.Contains("도착"), "Arrival updates story and journal"); run.AdvanceDialogue();
        int xp = run.Experience, gold = run.Loot.Gold;
        for (int i = 0; i < fps; i++) run.Step(Vector2.zero, Vector2.right, true, true, false, 1f / fps);
        Require(run.Health == 3 && run.Enemies.Count == 0 && run.Arrows.Count == 0 && (run.EquippedSword == null || run.Combat.IsSwinging), "New maps isolate forest enemies and allow practice swings");
        Use(run, DungeonRushRun.GroveWest); Use(run, DungeonRushRun.GroveWest); Use(run, DungeonRushRun.GroveWest);
        Vector2 beforeReturnMove = run.PlayerPosition;
        run.Step(Vector2.right, Vector2.right, false, false, false, 1f / fps);
        Require(run.PlayerPosition.x > beforeReturnMove.x, "Return spawn is clear of old forest obstacles");
        Require(!run.InGrove && run.HerbQuest == HerbQuestStage.Arrived && run.Health == 3 && run.Experience == xp && run.Loot.Gold == gold, "Return preserves state and health");
        Use(run, DungeonRushRun.ForestRescuePoint);
        Require(run.Grove == GroveArea.Village, "Can revisit village");
        var movement = (DungeonRushMovement)typeof(DungeonRushRun).GetField("movement", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run);
        At(run, new Vector2(-360, 35));
        for (int i = 0; i < fps * 2; i++) movement.Move(Vector2.up, 1f / fps);
        Require(run.PlayerPosition.y < 70, "New village homes block walking");
        At(run, new Vector2(-360, 35)); movement.TryBeginRoll(Vector2.up, DungeonRushFacing.Up); movement.AdvanceRoll(.28f);
        Require(run.PlayerPosition.y < 70, "Homes block rolling");
        run.Restart(true);
        Require(run.Grove == GroveArea.None && movement.Grove == GroveArea.None && run.HerbQuest == HerbQuestStage.NotAccepted && run.InVillage, "Restart resets area and clues");
        Debug.Log($"Grove story checks passed at {fps} FPS.");
    }
    private static void Capture()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var game = UnityEngine.Object.FindFirstObjectByType<DungeonRush>();
        var settings = new SerializedObject(game);
        var camera = game.GetComponent<Camera>();
        var view = new DungeonRushWorldView(camera,
            (Texture2D)settings.FindProperty("playerSpriteSheet").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestGroundAtlas").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestPropAtlas").objectReferenceValue,
            (DungeonRushSword)settings.FindProperty("startingSword").objectReferenceValue,
            (DungeonRushAttackArt)settings.FindProperty("playerAttackArt").objectReferenceValue);
        var run = Begin(RescueRoute.Forest); run.Interact();
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/prompt-22")); Directory.CreateDirectory(directory);
        var target = new RenderTexture(1600, 900, 24); var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
        try
        {
            foreach (var area in new[] { GroveArea.Village, GroveArea.Corrupted, GroveArea.Clearing })
            {
                typeof(DungeonRushRun).GetMethod("TravelGrove", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(run, new object[] { area, new Vector2(-100, -130) });
                view.Draw(run); camera.targetTexture = target; camera.rect = new Rect(0, 0, 1, 1); camera.orthographicSize = 450;
                camera.transform.position = new Vector3(0, 0, -10); camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); image.Apply();
                File.WriteAllBytes(Path.Combine(directory, area + ".png"), image.EncodeToPNG());
            }
        }
        finally
        {
            camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
            target.Release(); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(image); view.Dispose();
        }
    }
}
#endif

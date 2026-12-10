#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class DungeonRushMineChecks
{
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static DungeonRushMovement Move(DungeonRushRun run) => (DungeonRushMovement)typeof(DungeonRushRun).GetField("movement", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run);
    private static void At(DungeonRushRun run, Vector2 point) => Move(run).TravelTo(point);
    private static void Use(DungeonRushRun run, Vector2 point) { At(run, point); Require(run.Interact(), "Interact at " + point); }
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
        DungeonRushGroveChecks.Run();
        foreach (int fps in new[] { 15, 30, 60, 144 }) Check(fps);
        var forest = Begin(RescueRoute.Forest);
        Require(!forest.CanEnterMine, "Forest route cannot enter mine");
        Capture();
        Debug.Log("Mine checks passed: full regression, story route, 3 miners and 3 parts, independent lift requirements, repair, depths arrival, persistence, collisions, pause guards, restart, 15/30/60/144 FPS and three rendered maps.");
    }
    private static void Check(int fps)
    {
        var run = Begin(RescueRoute.Mine);
        Require(run.CanEnterMine && run.Interact(), "Enter mine village after rescue team");
        Require(run.Mine == MineArea.Village && !run.Interact(), "Clear village arrival spawn");
        Use(run, DungeonRushRun.MineForeman);
        Require(run.DialogueText.Contains("세 광부"), "Foreman rescue instructions");
        Vector2 pos = run.PlayerPosition;
        for (int i = 0; i < fps; i++) run.Step(Vector2.right, Vector2.right, true, true, true, 1f / fps);
        Require(run.PlayerPosition == pos && !run.Combat.IsSwinging, "Dialogue pauses controls");
        run.AdvanceDialogue(); Use(run, DungeonRushRun.MineEast);
        Require(run.Mine == MineArea.Tunnels, "Enter underground tunnels");
        Use(run, DungeonRushRun.MineEast); run.AdvanceDialogue();
        Require(!run.LiftRepaired && !run.MineArrived, "Lift initially locked");
        foreach (var part in DungeonRushRun.LiftParts) { Use(run, part); run.AdvanceDialogue(); Use(run, part); run.AdvanceDialogue(); }
        Require(run.MinePartCount == 3 && run.MinerCount == 0, "Unique parts counted once");
        Use(run, DungeonRushRun.MineEast); run.AdvanceDialogue();
        Require(!run.LiftRepaired, "Parts alone do not unlock lift");
        for (int i = 0; i < 3; i++)
        {
            Use(run, DungeonRushRun.TrappedMiners[i]); run.AdvanceDialogue();
            Use(run, DungeonRushRun.TrappedMiners[i]); run.AdvanceDialogue();
            Require(run.MinerCount == i + 1, "Each miner rescued once");
        }
        Require(run.CanRepairLift && run.TrackedQuestHUD.Contains("3/3"), "HUD shows fulfilled requirements");
        At(run, DungeonRushRun.MineEast); run.SetInventoryOpen(true); Require(!run.Interact(), "Inventory blocks lift"); run.SetInventoryOpen(false);
        run.SetJournalOpen(true); Require(!run.Interact(), "Journal blocks lift"); run.SetJournalOpen(false);
        typeof(DungeonRushRun).GetProperty("Health").SetValue(run, 0); Require(!run.Interact(), "Death blocks lift");
        typeof(DungeonRushRun).GetProperty("Health").SetValue(run, 3);
        Require(run.Interact() && run.LiftRepaired && run.Mine == MineArea.Tunnels, "Repair precedes descent"); run.AdvanceDialogue();
        Require(run.Interact() && run.Mine == MineArea.Depths && run.MineArrived, "Repaired lift reaches golem depths");
        Require(run.DialogueText.Contains("광석 골렘") && run.TrackedQuestHUD.Contains("아래층 도착"), "Arrival dialogue and journal"); run.AdvanceDialogue();
        for (int i = 0; i < fps; i++) run.Step(Vector2.zero, Vector2.right, true, true, false, 1f / fps);
        Require(run.Health == 3 && run.Enemies.Count == 0 && run.Arrows.Count == 0 && (run.EquippedSword == null || run.Combat.IsSwinging), "Isolate forest enemies while allowing practice swings");
        int gold = run.Loot.Gold, xp = run.Experience;
        Use(run, DungeonRushRun.MineWest); Use(run, DungeonRushRun.MineWest); Use(run, DungeonRushRun.MineWest);
        Require(!run.InMine && run.Health == 3 && run.Loot.Gold == gold && run.Experience == xp && run.LiftRepaired, "Roundtrip preserves state");
        var position = run.PlayerPosition; run.Step(Vector2.left, Vector2.left, false, false, false, 1f / fps);
        Require(run.PlayerPosition.x < position.x, "Forest return spawn clear");
        Use(run, DungeonRushRun.MineRescuePoint);
        At(run, new Vector2(-370, 55));
        for (int i = 0; i < fps; i++) Move(run).Move(Vector2.up, 1f / fps);
        Require(run.PlayerPosition.y < 90, "Cottage collision");
        At(run, new Vector2(-370, 55)); Move(run).TryBeginRoll(Vector2.up, DungeonRushFacing.Up); Move(run).AdvanceRoll(.28f);
        Require(run.PlayerPosition.y < 90, "Cottage blocks rolls");
        run.Restart(true);
        Require(run.Mine == MineArea.None && Move(run).Mine == MineArea.None && run.MineParts == 0 && run.MinersRescued == 0 && !run.LiftRepaired && !run.MineArrived, "Restart resets mine");
        // Rescue alone must also leave the lift locked.
        run = Begin(RescueRoute.Mine); run.Interact(); Use(run, DungeonRushRun.MineEast);
        foreach (var miner in DungeonRushRun.TrappedMiners) { Use(run, miner); run.AdvanceDialogue(); }
        Use(run, DungeonRushRun.MineEast); run.AdvanceDialogue();
        Require(!run.LiftRepaired && !run.CanRepairLift, "Miners alone do not unlock lift");
        Debug.Log($"Mine checks passed at {fps} FPS.");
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
        var run = Begin(RescueRoute.Mine); run.Interact();
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/prompt-23")); Directory.CreateDirectory(directory);
        var target = new RenderTexture(1600, 900, 24); var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
        try
        {
            foreach (var area in new[] { MineArea.Village, MineArea.Tunnels, MineArea.Depths })
            {
                typeof(DungeonRushRun).GetMethod("TravelMine", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(run, new object[] { area, new Vector2(-100, -130) });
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

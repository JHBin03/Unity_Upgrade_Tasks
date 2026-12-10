#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonRushCitadelChecks
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void Set(DungeonRushRun r, string property, object value) => typeof(DungeonRushRun).GetProperty(property, Flags).SetValue(r, value);
    private static void At(DungeonRushRun r, Vector2 point) => ((DungeonRushMovement)typeof(DungeonRushRun).GetField("movement", Flags).GetValue(r)).TravelTo(point);
    private static DungeonRushRun Prepare(bool forest, bool rescued)
    {
        var r = new DungeonRushRun(); r.Restart(); Set(r, "Route", forest ? RescueRoute.Forest : RescueRoute.Mine);
        typeof(DungeonRushRun).GetMethod(forest ? "TravelGrove" : "TravelMine", Flags).Invoke(r,
            new object[] { forest ? (object)GroveArea.Clearing : MineArea.Depths, DungeonRushRun.CitadelGate });
        if (rescued)
        {
            if (forest) r.Guardian.Body.Health = 0; else r.Golem.Body.Health = 0;
            typeof(DungeonRushRun).GetMethod("GrantBossRewards", Flags).Invoke(r, null);
        }
        return r;
    }
    public static void Run()
    {
        DungeonRushVillageRequestChecks.Run();
        foreach (int fps in new[] { 15, 30, 60, 144 })
        {
            Patterns(fps);
            foreach (bool forest in new[] { true, false })
            foreach (bool request in new[] { true, false })
            foreach (bool wolf in new[] { true, false }) Journey(forest, request, wolf, fps);
            Debug.Log($"Citadel checks passed at {fps} FPS: both routes, 8 ending combinations, combat, pause, roll, restart.");
        }
        Capture();
        Debug.Log("Citadel checks passed: final boss sword and ground explosion, route gates, travel persistence, ending snapshots and freeze.");
    }
    private static void Patterns(int fps)
    {
        float dt = 1f / fps;
        Vector2 player = DungeonRushFinalBoss.Position + Vector2.left * 100 - DungeonRushMovement.PlayerFootOffset;
        var boss = new DungeonRushFinalBoss(); boss.Tick(player, dt);
        Require(boss.Phase == CitadelPhase.SlashWarning, "Sword starts with warning");
        Vector2 aim = boss.Aim;
        boss.Tick(player + Vector2.up * 120, .2f); Require(boss.Aim == aim, "Sword direction stays fixed");
        boss.Reset(); int hits = 0;
        for (int i = 0; i < fps * 2.2f; i++) if (boss.Tick(player, dt)) hits++;
        Require(hits == 1, "Slash damages once per swing at every FPS");
        while (boss.Phase != CitadelPhase.BlastWarning) boss.Tick(player, dt);
        Vector2 point = boss.BlastPoint;
        boss.Tick(player + Vector2.up * 200, .2f); Require(boss.BlastPoint == point, "Explosion target stays fixed");
        hits = 0; for (int i = 0; i < fps * 1.2f; i++) if (boss.Tick(player, dt)) hits++;
        Require(hits == 1, "Explosion damages once");
        boss.Reset(); boss.Tick(player, dt); hits = 0;
        Vector2 safe = DungeonRushFinalBoss.Position + Vector2.right * 300;
        for (int i = 0; i < fps * 2; i++) if (boss.Tick(safe, dt)) hits++;
        Require(hits == 0, "Move outside fixed sword sector to evade");
        boss.Body.Health = 0; Require(!boss.Tick(player, 10) && boss.Phase == CitadelPhase.Defeated, "Dead boss cancels hazards");
        var r = Prepare(true, true); r.Interact(); At(r, player);
        r.Step(Vector2.zero, Vector2.zero, false, false, false, .84f);
        int health = r.Health;
        r.Step(Vector2.right, Vector2.zero, false, false, true, .08f);
        Require(r.Health == health && r.FinalBoss.Phase == CitadelPhase.Slash, "Roll invulnerability avoids actual sword damage");
        r.Restart();
    }
    private static void Journey(bool forest, bool request, bool wolf, int fps)
    {
        var locked = Prepare(forest, false);
        Require(!locked.CanEnterCitadel && !locked.Interact() && !locked.InCitadel, "Regional event must finish before citadel");
        var r = Prepare(forest, true);
        Set(r, forest ? "SproutQuest" : "KeepsakeQuest", request ? VillageRequestStage.Completed : VillageRequestStage.Ready);
        Set(r, "ForestQuest", wolf ? ForestQuestStage.Completed : ForestQuestStage.InProgress);
        var sword = DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Sword); r.EquipSword(sword);
        int hp = r.Health, gold = r.Loot.Gold, level = r.Level;
        r.SetInventoryOpen(true); Require(!r.Interact(), "Inventory blocks travel"); r.SetInventoryOpen(false);
        At(r, Vector2.zero); Require(!r.CanEnterCitadel, "Citadel entrance requires proximity"); At(r, DungeonRushRun.CitadelGate);
        Require(r.Interact() && r.InCitadel && !r.InMine && !r.InGrove, "Both routes converge on citadel");
        Require(r.Health == hp && r.Loot.Gold == gold && r.Level == level && r.EquippedSword == sword, "Travel preserves progression");
        Require(r.QuestStatus(JournalQuest.Main) == JournalStatus.InProgress, "Main story continues after local rescue");
        r.FinalBoss.Body.Health -= 10; At(r, DungeonRushRun.CitadelExit);
        Require(r.Interact() && !r.InCitadel && r.AtCitadelApproach, "Return to selected regional route");
        At(r, DungeonRushRun.CitadelGate); r.Interact(); Require(r.FinalBoss.Health == 130, "Boss health persists across visits");
        At(r, DungeonRushFinalBoss.Position + Vector2.left * 75);
        r.SetJournalOpen(true); r.Step(Vector2.zero, Vector2.zero, true, true, false, 5);
        Require(r.FinalBoss.Phase == CitadelPhase.Dormant, "Journal pauses encounter"); r.SetJournalOpen(false);
        r.SetInventoryOpen(true); r.Step(Vector2.zero, Vector2.zero, true, true, false, 5);
        Require(r.FinalBoss.Phase == CitadelPhase.Dormant, "Inventory pauses encounter"); r.SetInventoryOpen(false);
        r.FinalBoss.Body.Health = 1;
        for (int i = 0; i < fps * 2 && !r.EndingShown; i++)
            r.Step(Vector2.zero, DungeonRushFinalBoss.Position, i == 0, true, false, 1f / fps);
        Require(r.EndingShown && r.FinalBoss.Defeated && r.Health > 0, "Actual weapon kill opens ending immediately");
        Require(r.EndingDialogue.Contains(forest ? "리아" : "도란") && r.EndingEpilogue.Contains(forest ? "잎그늘" : "철등"), "Rescued village changes dialogue and epilogue");
        Require(r.EndingEpilogue.Contains(request ? "선택 의뢰 완료:" : "선택 의뢰 미완료:"), "Only reported side quests count, ready is incomplete");
        Require(r.EndingEpilogue.Contains(wolf ? "늑대 의뢰 완료:" : "늑대 의뢰 미완료:"), "Wolf turn-in affects epilogue");
        string ending = r.EndingEpilogue; Vector2 position = r.PlayerPosition; hp = r.Health;
        r.Step(Vector2.right, Vector2.zero, true, true, true, 20); r.SetInventoryOpen(true); r.SetJournalOpen(true);
        Require(!r.Interact() && !r.InventoryOpen && !r.JournalOpen && r.PlayerPosition == position && r.Health == hp && r.EndingEpilogue == ending, "Ending freezes input and snapshot");
        r.Restart(true);
        Require(!r.InCitadel && !r.EndingShown && r.FinalBoss.Health == DungeonRushFinalBoss.MaxHealth && r.EndingEpilogue == "" && r.InVillage, "Restart clears final encounter and ending");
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
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/prompt-28")); Directory.CreateDirectory(directory);
        var target = new RenderTexture(1600, 900, 24); var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
        try
        {
            var r = Prepare(true, true); r.Interact(); At(r, DungeonRushFinalBoss.Position + Vector2.left * 160); r.EquipSword(sword);
            r.FinalBoss.Tick(r.PlayerPosition, .4f); Save(r, "SlashWarning");
            while (r.FinalBoss.Phase != CitadelPhase.BlastWarning) r.FinalBoss.Tick(r.PlayerPosition, .01f);
            r.FinalBoss.Tick(r.PlayerPosition, .5f); Save(r, "BlastWarning");
            r.Restart();
        }
        finally { camera.targetTexture = oldTarget; RenderTexture.active = oldActive; target.Release(); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(image); view.Dispose(); }
        void Save(DungeonRushRun run, string name)
        {
            view.Draw(run); camera.targetTexture = target; camera.rect = new Rect(0, 0, 1, 1); camera.orthographicSize = 450;
            camera.transform.position = new Vector3(0, 0, -10); camera.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); image.Apply(); File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
        }
    }
}
#endif

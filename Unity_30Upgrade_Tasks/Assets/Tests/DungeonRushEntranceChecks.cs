#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonRushEntranceChecks
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static void Check(bool value, string text) { if (!value) throw new Exception(text); }
    private static DungeonRushMovement Move(DungeonRushRun r) => (DungeonRushMovement)typeof(DungeonRushRun).GetField("movement", Flags).GetValue(r);
    public static void Run()
    {
        DungeonRushRespawnChecks.Run();
        RunEntrance();
    }
    public static void RunEntrance()
    {
        foreach (int fps in new[] { 15, 30, 60, 144 })
        {
            var r = new DungeonRushRun(); r.Restart(true);
            typeof(DungeonRushRun).GetProperty("Route", Flags).SetValue(r, RescueRoute.Forest);
            typeof(DungeonRushRun).GetProperty("LettersDelivered", Flags).SetValue(r, true);
            Move(r).TravelTo(DungeonRushVillage.Gate); Check(r.Interact() && !r.InVillage, "Enter forest at actual west spawn");
            Walk(r, new Vector2(-615, -60), fps); Walk(r, new Vector2(-320, -60), fps);
            Walk(r, DungeonRushRun.ForestRescuePoint + new Vector2(-38, -15), fps);
            Check(r.InteractionHint.Contains("합류") && r.Interact() && r.RescueArrived, "Walkable entrance reaches scout");
            Check(r.DialogueText.Contains("E를 다시") && r.DialogueText.Contains("잎그늘"), "Scout explicitly explains second interaction");
            r.CloseDialogue(); Check(r.CanEnterGrove && r.Interact() && r.Grove == GroveArea.Village, "Second E enters real forest village");
            Move(r).TravelTo(DungeonRushRun.GroveWest); Check(r.Interact() && !r.InGrove, "Return to forest entrance");
            Walk(r, DungeonRushRun.ForestRescuePoint, fps); Check(r.Interact() && r.InGrove, "Revisit works without repeated scout dialogue");
            r.Restart(); Move(r).TravelTo(DungeonRushRun.ForestRescuePoint);
            Check(!r.Interact() && r.InteractionHint.Contains("촌장"), "Visible gate explains route requirement before selection");
            typeof(DungeonRushRun).GetProperty("Route", Flags).SetValue(r, RescueRoute.Mine);
            Check(!r.Interact() && r.InteractionHint.Contains("광산"), "Other route stays locked with clear reason");
            Debug.Log($"ENTRANCE PASS at {fps} FPS: actual movement from forest spawn through north branch, scout, second E, village return/revisit and locked-route hints.");
        }
        for (float y = -60; y <= 200; y += 5)
        {
            Check(DungeonRushForest.IsPath(new Vector2(-320, y)), "North branch is drawn as a continuous dirt trail");
            Vector2 feet = new(-320, y);
            foreach (var p in DungeonRushForest.Props)
                Check(p.Radius <= 0 || Vector2.Distance(feet, p.Position) > p.Radius + DungeonRushMovement.PlayerRadius, "No trunk blocks north branch");
        }
        Capture(); Debug.Log("ENTRANCE ALL CHECKS PASSED.");
    }
    private static void Walk(DungeonRushRun r, Vector2 target, int fps)
    {
        for (int i = 0; i < fps * 10 && Vector2.Distance(r.PlayerPosition, target) > .1f; i++)
        {
            Vector2 delta = target - r.PlayerPosition;
            Move(r).Move(delta, Mathf.Min(1f / fps, delta.magnitude / 220f));
        }
        Check(Vector2.Distance(r.PlayerPosition, target) < .2f, $"Physical path blocked at {r.PlayerPosition} toward {target}");
    }
    public static void Capture()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var game = UnityEngine.Object.FindAnyObjectByType<DungeonRush>(); var settings = new SerializedObject(game); var camera = game.GetComponent<Camera>();
        var view = new DungeonRushWorldView(camera, (Texture2D)settings.FindProperty("playerSpriteSheet").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestGroundAtlas").objectReferenceValue, (Texture2D)settings.FindProperty("forestPropAtlas").objectReferenceValue,
            (DungeonRushSword)settings.FindProperty("startingSword").objectReferenceValue, (DungeonRushAttackArt)settings.FindProperty("playerAttackArt").objectReferenceValue);
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/forest-entrance")); Directory.CreateDirectory(dir);
        var target = new RenderTexture(1280, 720, 24); var pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
        try
        {
            var r = new DungeonRushRun(); r.Restart(); typeof(DungeonRushRun).GetProperty("Route", Flags).SetValue(r, RescueRoute.Forest);
            Move(r).TravelTo(DungeonRushRun.ForestRescuePoint + Vector2.down * 100);
            view.Draw(r); camera.targetTexture = target; camera.rect = new Rect(0, 0, 1, 1); camera.aspect = 16f / 9f;
            camera.orthographicSize = 225; camera.transform.position = new Vector3(-320, 140, -10);
            Save("NorthEntrance");
            camera.orthographicSize = 450; camera.transform.position = new Vector3(0, 0, -10); Save("ForestOverview");
        }
        finally
        {
            camera.targetTexture = oldTarget; RenderTexture.active = oldActive; target.Release();
            UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(pixels); view.Dispose();
        }
        void Save(string name)
        {
            camera.Render(); RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); pixels.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), pixels.EncodeToPNG());
        }
    }
}
#endif

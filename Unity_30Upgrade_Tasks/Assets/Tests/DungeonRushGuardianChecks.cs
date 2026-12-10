#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonRushGuardianChecks
{
    private static void Require(bool ok, string text) { if (!ok) throw new InvalidOperationException(text); }
    private static DungeonRushMovement Movement(DungeonRushRun run) => (DungeonRushMovement)typeof(DungeonRushRun).GetField("movement", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run);
    private static DungeonRushRun Begin(Vector2 point)
    {
        var run = new DungeonRushRun(); run.Restart();
        typeof(DungeonRushRun).GetMethod("TravelGrove", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(run, new object[] { GroveArea.Clearing, point });
        return run;
    }
    private static bool Until(DungeonRushGuardian boss, GuardianPhase phase, Vector2 player, float dt)
    {
        bool hit = false;
        for (int i = 0; i < 1500 && boss.Phase != phase; i++) hit |= boss.Tick(player, dt);
        Require(boss.Phase == phase, "Reach " + phase); return hit;
    }
    public static void Run()
    {
        DungeonRushMineChecks.Run();
        foreach (int fps in new[] { 15, 30, 60, 144 }) Check(fps);
        Capture();
        Debug.Log("Guardian checks passed: previous regression plus roots, fixed fan warning, damage and dodge, recovery, half-health strengthened pattern, real weapon hits, pause/travel/death/restart at 15/30/60/144 FPS; four rendered states.");
    }
    private static void Check(int fps)
    {
        float dt = 1f / fps;
        Vector2 player = DungeonRushGuardian.Position + Vector2.left * 230;
        var boss = new DungeonRushGuardian(); boss.Tick(player, dt);
        Require(boss.Phase == GuardianPhase.RootWarning && boss.Roots.Count == 6 && !boss.RootsActive, "Six warned roots, no immediate collision");
        Vector2 aim = boss.Aim;
        Require(!Until(boss, GuardianPhase.FanWarning, player, dt), "Root warning causes no damage");
        Require(boss.RootsActive && boss.Aim == aim, "Solid roots and fixed fan aim");
        Vector2 root = boss.Roots[0];
        Vector2 start = root + Vector2.left * 65;
        Vector2 blocked = boss.Move(start, Vector2.right * 130, 14);
        Require(blocked.x < root.x - 30, "Root prevents tunneling over long displacement");
        var run = Begin(player); var movement = Movement(run);
        run.Guardian.Tick(player, .95f);
        root = run.Guardian.Roots[0];
        movement.TravelTo(root + Vector2.left * 65 - DungeonRushMovement.PlayerFootOffset);
        movement.TryBeginRoll(Vector2.right, DungeonRushFacing.Right); movement.AdvanceRoll(.28f);
        Require(run.PlayerPosition.x < root.x - 30, "Roots block actual roll");
        Require(Until(boss, GuardianPhase.Firing, player, dt), "Fan damages at release");
        Require(!boss.InFan(DungeonRushGuardian.Position + Vector2.right * 230), "Behind boss is safe");
        Require(!boss.InFan(DungeonRushGuardian.Position + aim * (boss.Range + 40)), "Beyond fan is safe");
        Require(!Until(boss, GuardianPhase.Recovery, player, dt) && !boss.RootsActive && boss.Roots.Count == 0, "Recovery clears roots");
        Require(boss.Duration >= 2.5f, "Normal counterattack window");
        Require(boss.Move(start, Vector2.right * 130, 14).x > root.x, "Root path opens in recovery");
        boss.Body.Health = 41; boss.Leave(); boss.Tick(player, dt); Require(!boss.StrongPattern, "Above half is normal");
        boss.Body.Health = 40; Require(boss.Enraged && !boss.StrongPattern, "Threshold preserves current warning");
        boss.Leave(); boss.Tick(player, dt);
        Require(boss.StrongPattern && boss.Roots.Count == 12 && boss.HalfAngle == 55 && boss.Range == 410, "Half health adds roots and wider longer fan");
        Until(boss, GuardianPhase.FanWarning, player, dt);
        Require(Until(boss, GuardianPhase.Firing, player, dt), "First enhanced eruption");
        Require(Until(boss, GuardianPhase.Recovery, player, dt), "Second enhanced eruption");
        Require(boss.Duration >= 2f, "Enhanced pattern retains counterattack window");
        // Newly solid roots never enclose an actor who stayed in the warning.
        boss.Reset(); boss.Tick(player, dt); root = boss.Roots[0];
        Until(boss, GuardianPhase.FanWarning, root - DungeonRushMovement.PlayerFootOffset, dt);
        foreach (Vector2 p in boss.Roots) Require(Vector2.Distance(p, root) >= 36, "No root spawns on player");
        // Integration: no damage during tells; damage uses common cooldown and roll immunity.
        run = Begin(player); int hp = run.Health;
        run.Guardian.Tick(player, .95f + 1.15f - .06f);
        run.Step(Vector2.zero, Vector2.zero, false, false, false, .1f);
        Require(run.Health == hp - 1, "Actual release damages once");
        run.Step(Vector2.zero, Vector2.zero, false, false, false, .1f);
        Require(run.Health == hp - 1, "No repeated per-frame damage");
        run = Begin(player); run.Guardian.Tick(player, .95f + 1.15f - .06f);
        run.Step(Vector2.left, Vector2.zero, false, false, true, .1f);
        Require(run.Health == run.MaxHealth, "Roll immunity avoids timed eruption");
        run = Begin(player); run.Step(Vector2.zero, player, false, false, false, dt);
        float time = run.Guardian.Time; Vector2 at = run.PlayerPosition;
        run.SetInventoryOpen(true); run.Step(Vector2.right, player, true, true, true, 3); run.SetInventoryOpen(false);
        run.SetJournalOpen(true); run.Step(Vector2.right, player, true, true, true, 3); run.SetJournalOpen(false);
        Require(run.Guardian.Time == time && run.PlayerPosition == at, "Inventory and journal pause boss");
        run.Guardian.Body.Health = 31;
        typeof(DungeonRushRun).GetMethod("TravelGrove", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(run, new object[] { GroveArea.Corrupted, Vector2.zero });
        run.Step(Vector2.zero, player, false, false, false, 3);
        Require(run.Guardian.Health == 31 && run.Guardian.Phase == GuardianPhase.Dormant && run.Guardian.Roots.Count == 0, "Travel preserves health and removes attacks");
        run.Restart(); Require(run.Guardian.Health == 80 && !run.Guardian.Enraged, "Restart resets boss");
        foreach (var kind in new[] { DungeonRushWeaponKind.Sword, DungeonRushWeaponKind.Spear, DungeonRushWeaponKind.Hammer })
        {
            var weapon = kind == DungeonRushWeaponKind.Sword ? AssetDatabase.LoadAssetAtPath<DungeonRushSword>("Assets/IronSword.asset") : DungeonRushSword.CreateTrial(kind);
            run = Begin(DungeonRushGuardian.Position + Vector2.down * 110); run.EquipSword(weapon);
            for (int i = 0; i < fps * 2; i++) run.Step(Vector2.zero, DungeonRushGuardian.Position, i == 0, true, false, dt);
            Require(run.Guardian.Health < 80 && run.Guardian.Body.Position == DungeonRushGuardian.Position, kind + " damages fixed boss");
            run.Guardian.Body.Health = 1; run.HitFeedback.Reset(); run.Combat.CancelSwing();
            for (int i = 0; i < fps * 2 && !run.Guardian.Defeated; i++) run.Step(Vector2.zero, DungeonRushGuardian.Position, i == 0, true, false, dt);
            Require(run.Guardian.Defeated && run.Guardian.Phase == GuardianPhase.Defeated && run.Guardian.Roots.Count == 0 && run.Guardian.Targets.Count == 0, "Death ends all boss hazards");
            if (kind != DungeonRushWeaponKind.Sword) UnityEngine.Object.DestroyImmediate(weapon);
        }
        Debug.Log($"Guardian checks passed at {fps} FPS.");
    }
    private static void Capture()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var game = UnityEngine.Object.FindFirstObjectByType<DungeonRush>(); var settings = new SerializedObject(game); var camera = game.GetComponent<Camera>();
        var view = new DungeonRushWorldView(camera, (Texture2D)settings.FindProperty("playerSpriteSheet").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestGroundAtlas").objectReferenceValue, (Texture2D)settings.FindProperty("forestPropAtlas").objectReferenceValue,
            (DungeonRushSword)settings.FindProperty("startingSword").objectReferenceValue, (DungeonRushAttackArt)settings.FindProperty("playerAttackArt").objectReferenceValue);
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/prompt-24")); Directory.CreateDirectory(directory);
        var target = new RenderTexture(1600, 900, 24); var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
        try
        {
            foreach (string state in new[] { "RootWarning", "FanWarning", "Recovery", "Enraged" })
            {
                var run = Begin(DungeonRushGuardian.Position + Vector2.left * 230);
                if (state == "Enraged") run.Guardian.Body.Health = 40;
                run.Guardian.Tick(run.PlayerPosition, .01f);
                if (state != "RootWarning") Until(run.Guardian, state == "Recovery" ? GuardianPhase.Recovery : GuardianPhase.FanWarning, run.PlayerPosition, 1f / 60);
                view.Draw(run); camera.targetTexture = target; camera.rect = new Rect(0, 0, 1, 1); camera.orthographicSize = 450;
                camera.transform.position = new Vector3(0, 0, -10); camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); image.Apply(); File.WriteAllBytes(Path.Combine(directory, state + ".png"), image.EncodeToPNG());
            }
        }
        finally
        {
            camera.targetTexture = oldTarget; RenderTexture.active = oldActive; target.Release();
            UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(image); view.Dispose();
        }
    }
}
#endif

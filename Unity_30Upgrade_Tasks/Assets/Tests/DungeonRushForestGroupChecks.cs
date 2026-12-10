#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonRushForestGroupChecks
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        DungeonRushEnemyChecks.Run();
        foreach (int fps in new[] { 15, 30, 60, 144 })
        {
            CheckGroups(fps);
            CheckReturn(fps);
            CheckReturnAroundObstacles(fps);
        }
        CheckResetAndClear();
        Capture();
        Debug.Log("DungeonRush forest group checks passed: fixed spawns, safe start, bypass, individual perception, sight blocking, group isolation, hit alert, chase limit, home leash, attack cancellation, obstacle-aware return, no re-aggro during return, reset and clear; 15/30/60/144 FPS.");
    }

    private static void CheckGroups(int fps)
    {
        float dt = 1f / fps;
        var enemies = new DungeonRushEnemies();
        enemies.SpawnForestGroups();
        Require(enemies.Active.Count == 9 && enemies.RemainingGroups == 3, "Three fixed groups must spawn together.");
        foreach (var e in enemies.Active)
        {
            Require(DungeonRushForest.IsPath(e.Home), "Spawn must be on the forest trail.");
            foreach (var prop in DungeonRushForest.Props)
                Require(prop.Radius <= 0 || Vector2.Distance(e.Home, prop.Position) >= prop.Radius + DungeonRushEnemies.EnemyRadius,
                    "Spawn must be outside obstacle footprints.");
            Require(e.DetectionRange < e.ChaseRange, "Detection and chase must have separate thresholds.");
        }
        for (int i = 0; i < fps * 2; i++) enemies.Chase(Vector2.zero, 1, dt);
        foreach (var e in enemies.Active)
            Require(e.Position == e.Home && e.State == DungeonRushEnemyState.Idle, "Start must remain safe without approaching a group.");
        // Cross the map outside the trail without waking any clearing.
        for (float x = -700; x <= 700; x += 220f * dt) enemies.Chase(new Vector2(x, 245), 1, dt);
        foreach (var e in enemies.Active) Require(e.State == DungeonRushEnemyState.Idle, "Northern bypass must avoid all groups.");
        enemies.Chase(new Vector2(-610, -67), 1, dt);
        foreach (var e in enemies.Active)
            Require((e.State != DungeonRushEnemyState.Idle) == (e.GroupId == 0), "Only the detected group must react.");

        enemies.SpawnForestGroups();
        enemies.Active[0].ReactToHit(Vector2.left, false);
        enemies.Chase(new Vector2(-610, -67), 1, dt);
        Require(enemies.Active[1].State != DungeonRushEnemyState.Idle && enemies.Active[3].State == DungeonRushEnemyState.Idle,
            "Sword contact must alert only its own group.");

        // A boulder blocks perception even inside a configured detection radius.
        enemies.Reset();
        var watcher = new DungeonRushEnemies.Enemy { GroupId = 0, Home = new Vector2(20, 64), Position = new Vector2(20, 64),
            Health = 2, State = DungeonRushEnemyState.Idle, DetectionRange = 150 };
        enemies.Active.Add(watcher);
        enemies.Chase(new Vector2(140, 64), 1, dt);
        Require(watcher.State == DungeonRushEnemyState.Idle, "Obstacles must block initial detection.");
        watcher.DetectionRange = 50;
        enemies.Chase(new Vector2(20, -10), 1, dt);
        Require(watcher.State == DungeonRushEnemyState.Idle, "Enemy must respect its own detection range.");
        watcher.DetectionRange = 100;
        enemies.Chase(new Vector2(20, -10), 1, dt);
        Require(watcher.State != DungeonRushEnemyState.Idle, "Increasing individual detection must allow acquisition.");
    }

    private static void CheckReturn(int fps)
    {
        float dt = 1f / fps;
        foreach (DungeonRushEnemyKind kind in Enum.GetValues(typeof(DungeonRushEnemyKind)))
        foreach (DungeonRushEnemyState state in new[] { DungeonRushEnemyState.Moving, DungeonRushEnemyState.Windup, DungeonRushEnemyState.Attacking })
        {
            var enemies = new DungeonRushEnemies();
            var e = new DungeonRushEnemies.Enemy { Kind = kind, GroupId = 0, Home = new Vector2(-490, -45),
                Position = new Vector2(-380, -45), Health = 3, MaxHealth = 4, State = state, StateTime = 0.6f };
            enemies.Active.Add(e);
            enemies.Arrows.Add(new DungeonRushEnemies.Arrow { Owner = e, Position = e.Position, Direction = Vector2.right });
            enemies.Chase(new Vector2(700, -40), 1, dt);
            Require(e.State == DungeonRushEnemyState.Returning && enemies.Arrows.Count == 0 && !enemies.PlayerHit,
                "Leaving chase range must cancel tells, bites, charges and owned arrows.");
            // Crossing its path and hitting it must not restart combat until it reaches home.
            e.ReactToHit(Vector2.right, false);
            for (int i = 0; i < fps * 12 && e.State == DungeonRushEnemyState.Returning; i++)
            {
                enemies.Chase(e.Position + Vector2.up * 20, 1, dt);
                Require(!enemies.PlayerHit, "Returning enemies must never attack.");
                foreach (var prop in DungeonRushForest.Props)
                    Require(prop.Radius <= 0 || Vector2.Distance(e.Position, prop.Position) >= prop.Radius + DungeonRushEnemies.EnemyRadius - 0.01f,
                        "Return must respect obstacles.");
            }
            Require(e.Position == e.Home && e.State == DungeonRushEnemyState.Idle && e.Health == 3,
                "Enemy must return exactly to its own slot and keep damage taken.");
            enemies.Chase(e.Home + Vector2.up * 20, 1, 0.5f);
            Require(e.State == DungeonRushEnemyState.Idle, "Arrival must grant a short re-aggro delay.");
            enemies.Chase(e.Home + Vector2.up * 20, 1, 0.6f);
            Require(e.State != DungeonRushEnemyState.Idle, "Enemy must detect again after reaching home.");
        }
        var leash = new DungeonRushEnemies();
        var runner = new DungeonRushEnemies.Enemy { GroupId = 0, Home = new Vector2(-490, -45),
            Position = new Vector2(-255, -45), Health = 2 };
        leash.Active.Add(runner);
        leash.Chase(runner.Position + Vector2.up * 30, 1, dt);
        Require(runner.State == DungeonRushEnemyState.Returning, "Nearby player must not bypass the home leash.");
    }

    private static void CheckReturnAroundObstacles(int fps)
    {
        // A knockback may leave an enemy exactly against an obstacle footprint.
        Require(DungeonRushNavigation.FindPath(new Vector2(620, 190.01f), new Vector2(676, 25)).Count > 0,
            "Path finding must also work directly beside an obstacle.");
        var enemies = new DungeonRushEnemies();
        enemies.SpawnForestGroups();
        foreach (var e in enemies.Active)
        {
            e.Position = e.Home + new Vector2(-75, 180);
            e.State = DungeonRushEnemyState.Returning;
        }
        for (int i = 0; i < fps * 15; i++)
        {
            enemies.Chase(new Vector2(0, -400), 1, 1f / fps);
            foreach (var e in enemies.Active)
                foreach (var prop in DungeonRushForest.Props)
                    Require(prop.Radius <= 0 || Vector2.Distance(e.Position, prop.Position) >= prop.Radius + DungeonRushEnemies.EnemyRadius - 0.01f,
                        "Detour must not cross a tree or boulder.");
        }
        foreach (var e in enemies.Active)
            Require(e.Position == e.Home && e.State == DungeonRushEnemyState.Idle,
                $"Group {e.GroupId} {e.Kind} must finish obstacle detour; position {e.Position}, home {e.Home}.");
    }

    private static void CheckResetAndClear()
    {
        var run = new DungeonRushRun();
        run.Restart();
        var enemies = (List<DungeonRushEnemies.Enemy>)run.Enemies;
        enemies.RemoveRange(0, 3);
        Require(run.RemainingGroups == 2, "Clearing a group must update group progress.");
        Require(!run.Cleared, "Other groups must remain available in any order.");
        enemies.Clear();
        run.Step(Vector2.zero, Vector2.zero, false, false, false, 0.1f);
        Require(run.Cleared, "Defeating all fixed groups must clear without another wave.");
        run.Restart();
        Require(run.Enemies.Count == 9 && run.RemainingGroups == 3 && !run.Cleared && run.Arrows.Count == 0,
            "Restart must restore all groups and remove projectiles.");
        foreach (var e in run.Enemies) Require(e.Position == e.Home && e.State == DungeonRushEnemyState.Idle && e.Health == e.MaxHealth,
            "Restart must reset home, health and aggro.");
    }

    private static void Capture()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var game = UnityEngine.Object.FindFirstObjectByType<DungeonRush>();
        var settings = new SerializedObject(game);
        var camera = game.GetComponent<Camera>();
        var run = new DungeonRushRun();
        run.Restart();
        var view = new DungeonRushWorldView(camera,
            (Texture2D)settings.FindProperty("playerSpriteSheet").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestGroundAtlas").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestPropAtlas").objectReferenceValue,
            (DungeonRushSword)settings.FindProperty("startingSword").objectReferenceValue,
            (DungeonRushAttackArt)settings.FindProperty("playerAttackArt").objectReferenceValue);
        var target = new RenderTexture(800, 450, 24);
        camera.targetTexture = target;
        view.Draw(run);
        // Show the entire forest and all three fixed clearings in the evidence image.
        camera.orthographicSize = 450f;
        camera.transform.position = new Vector3(0, 0, -10);
        camera.rect = new Rect(0, 0, 1, 1);
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(800, 450, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 800, 450), 0, 0);
        image.Apply();
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/prompt-10"));
        Directory.CreateDirectory(directory);
        File.WriteAllBytes(Path.Combine(directory, "forest-groups.png"), image.EncodeToPNG());
        RenderTexture.active = null;
        camera.targetTexture = null;
        target.Release();
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(target);
        UnityEngine.Object.DestroyImmediate(GameObject.Find("Dungeon Rush World"));
    }
}
#endif

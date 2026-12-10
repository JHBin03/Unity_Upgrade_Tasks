#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class DungeonRushEnemyChecks
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static DungeonRushEnemies Single(DungeonRushEnemyKind kind, Vector2 position)
    {
        var enemies = new DungeonRushEnemies();
        enemies.Active.Add(new DungeonRushEnemies.Enemy { Kind = kind, Position = position, Health = 10 });
        return enemies;
    }

    public static void Run()
    {
        DungeonRushHitFeedbackChecks.Run();
        foreach (int fps in new[] { 15, 30, 60, 144 }) CheckAI(fps);
        CheckCollision();
        CheckDamageAndReset();
        CapturePresentation();
        Debug.Log("DungeonRush enemy checks passed: three types, windups, bite/miss, distance keeping, arrows, locked charge, interruption, obstacles, invulnerability, restart and rendering; 15/30/60/144 FPS.");
    }

    private static void CheckAI(int fps)
    {
        float dt = 1f / fps;
        var wolves = Single(DungeonRushEnemyKind.Wolf, new Vector2(35, 0));
        var wolf = wolves.Active[0];
        wolves.Chase(Vector2.zero, 1, dt);
        Require(wolf.State == DungeonRushEnemyState.Windup && !wolves.PlayerHit, "Wolf must telegraph before biting.");
        bool bite = false;
        for (int i = 0; i < fps; i++) { wolves.Chase(Vector2.zero, 1, dt); bite |= wolves.PlayerHit; }
        Require(bite, "Nearby player must receive a bite after windup.");
        wolves = Single(DungeonRushEnemyKind.Wolf, new Vector2(35, 0));
        wolves.Chase(Vector2.zero, 1, dt);
        for (int i = 0; i < fps / 2; i++)
        {
            wolves.Chase(new Vector2(0, 90), 1, dt);
            Require(!wolves.PlayerHit, "Leaving the bite arc must avoid damage.");
        }
        wolves = Single(DungeonRushEnemyKind.Wolf, Vector2.zero);
        bool overlapBite = false;
        for (int i = 0; i < fps; i++) { wolves.Chase(Vector2.zero, 1, dt); overlapBite |= wolves.PlayerHit; }
        Require(overlapBite, "Overlapping a wolf must not make its bite harmless.");
        var archers = Single(DungeonRushEnemyKind.Archer, new Vector2(100, 0));
        archers.Chase(Vector2.zero, 1, 0.1f);
        Require(archers.Active[0].Position.x > 100, "Close archer must retreat.");
        archers = Single(DungeonRushEnemyKind.Archer, new Vector2(200, 0));
        archers.Chase(Vector2.zero, 1, dt);
        Require(archers.Active[0].State == DungeonRushEnemyState.Windup && archers.Arrows.Count == 0, "Archer must draw before shooting.");
        for (int i = 0; i < Mathf.CeilToInt(0.85f / dt); i++) archers.Chase(Vector2.zero, 1, dt);
        Require(archers.Arrows.Count == 1, "Draw must release one visible arrow.");
        bool arrowHit = false;
        for (int i = 0; i < fps; i++) { archers.Chase(Vector2.zero, 1, dt); arrowHit |= archers.PlayerHit; }
        Require(arrowHit, "Arrow must reach and hit the player.");
        var boars = Single(DungeonRushEnemyKind.Boar, new Vector2(200, 0));
        boars.Chase(Vector2.zero, 1, dt);
        var boar = boars.Active[0];
        Require(boar.State == DungeonRushEnemyState.Windup, "Boar must prepare its charge.");
        Vector2 locked = boar.Facing;
        for (int i = 0; i < fps; i++) boars.Chase(new Vector2(0, -80), 1, dt);
        Require(boar.Facing == locked && boar.Position.x < 170 && Mathf.Abs(boar.Position.y) < 0.01f, "Boar must charge along the telegraphed line without homing.");
        Require(!boars.PlayerHit, "Sidestepping must avoid a charge.");
        boar.ReactToHit(Vector2.right, false);
        boars.Chase(Vector2.zero, 1, 0.1f);
        Require(boar.State != DungeonRushEnemyState.Attacking && !boars.PlayerHit, "Sword must interrupt a charge.");
        boars = Single(DungeonRushEnemyKind.Boar, new Vector2(200, 0));
        bool chargeHit = false;
        for (int i = 0; i < fps * 2; i++) { boars.Chase(Vector2.zero, 1, dt); chargeHit |= boars.PlayerHit; }
        Require(chargeHit, "Remaining in the charge lane must cause damage.");
    }

    private static void CheckCollision()
    {
        var enemies = Single(DungeonRushEnemyKind.Boar, new Vector2(20, 64));
        var boar = enemies.Active[0];
        boar.State = DungeonRushEnemyState.Attacking;
        boar.Facing = Vector2.right;
        enemies.Chase(new Vector2(200, 64), 1, 0.5f);
        Require(boar.Position.x <= 51 && boar.State == DungeonRushEnemyState.Recovery, "Charge must stop at boulder.");
        enemies.Arrows.Add(new DungeonRushEnemies.Arrow { Position = new Vector2(20, 64), Direction = Vector2.right });
        enemies.Active.Clear();
        enemies.Chase(new Vector2(200, 64), 1, 0.5f);
        Require(enemies.Arrows.Count == 0 && !enemies.PlayerHit, "Boulder must block arrows.");
        Require(!DungeonRushEnemies.HasLineOfSight(new Vector2(20, 64), new Vector2(140, 64)), "Archer must not aim through a boulder.");
        enemies.SpawnForestGroups();
        for (int group = 0; group < DungeonRushEnemies.GroupCount; group++)
            foreach (DungeonRushEnemyKind kind in Enum.GetValues(typeof(DungeonRushEnemyKind)))
                Require(enemies.Active.Exists(e => e.GroupId == group && e.Kind == kind), "Every clearing must contain all three types.");
    }

    private static void CheckDamageAndReset()
    {
        var combat = new DungeonRushCombat();
        Require(!combat.TakeEnemyDamage(false), "Idle contact must not deal damage.");
        Require(combat.TakeEnemyDamage(true) && !combat.TakeEnemyDamage(true), "Incoming attacks must share damage cooldown.");
        var run = new DungeonRushRun();
        run.Restart();
        var arrows = (System.Collections.Generic.List<DungeonRushEnemies.Arrow>)run.Arrows;
        arrows.Add(new DungeonRushEnemies.Arrow { Position = new Vector2(10, 0), Direction = Vector2.right });
        int hp = run.Health;
        run.Step(Vector2.right, Vector2.zero, false, false, true, 0.01f);
        Require(run.Health == hp && run.Arrows.Count == 0, "Rolling must consume an arrow without damage.");
        arrows.Add(new DungeonRushEnemies.Arrow { Position = Vector2.zero, Direction = Vector2.left });
        run.Restart();
        Require(run.Arrows.Count == 0 && run.Enemies.Count == 9, "Restart must clear projectiles and restore fixed groups.");
    }

    private static void CapturePresentation()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var game = UnityEngine.Object.FindFirstObjectByType<DungeonRush>();
        var settings = new SerializedObject(game);
        var camera = game.GetComponent<Camera>();
        var run = new DungeonRushRun();
        run.Restart();
        var enemies = (System.Collections.Generic.List<DungeonRushEnemies.Enemy>)run.Enemies;
        enemies.Clear();
        for (int i = 0; i < 3; i++) enemies.Add(new DungeonRushEnemies.Enemy {
            Kind = (DungeonRushEnemyKind)i, Position = new Vector2(-180 + i * 180, 90), Health = 2,
            State = DungeonRushEnemyState.Windup, StateTime = i == 0 ? 0.24f : 0.55f, Facing = Vector2.down });
        var view = new DungeonRushWorldView(camera,
            (Texture2D)settings.FindProperty("playerSpriteSheet").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestGroundAtlas").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestPropAtlas").objectReferenceValue,
            (DungeonRushSword)settings.FindProperty("startingSword").objectReferenceValue,
            (DungeonRushAttackArt)settings.FindProperty("playerAttackArt").objectReferenceValue);
        var target = new RenderTexture(800, 450, 24);
        camera.targetTexture = target;
        view.Draw(run);
        camera.rect = new Rect(0, 0, 1, 1);
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(800, 450, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 800, 450), 0, 0);
        image.Apply();
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/prompt-09"));
        Directory.CreateDirectory(directory);
        File.WriteAllBytes(Path.Combine(directory, "enemy-windups.png"), image.EncodeToPNG());
        RenderTexture.active = null;
        camera.targetTexture = null;
        target.Release();
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(target);
        // This one-shot batch exits immediately; runtime views use play-mode disposal.
        UnityEngine.Object.DestroyImmediate(GameObject.Find("Dungeon Rush World"));
    }
}
#endif

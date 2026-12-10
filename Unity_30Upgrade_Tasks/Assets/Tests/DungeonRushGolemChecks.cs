#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonRushGolemChecks
{
    private static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
    private static DungeonRushRun Begin(Vector2 player)
    {
        var run = new DungeonRushRun(); run.Restart();
        typeof(DungeonRushRun).GetMethod("TravelMine", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(run, new object[] { MineArea.Depths, player }); return run;
    }
    private static bool Until(DungeonRushGolem boss, GolemPhase phase, Vector2 player, float dt)
    {
        bool hit = false;
        for (int i = 0; i < 2000 && boss.Phase != phase; i++) hit |= boss.Tick(player, dt);
        Require(boss.Phase == phase, "Reach " + phase); return hit;
    }
    public static void Run()
    {
        DungeonRushGuardianChecks.Run();
        foreach (int fps in new[] { 15, 30, 60, 144 }) Check(fps);
        Capture();
        Debug.Log("Golem checks passed: prior regression, shockwave sweep, fixed charge, pillar collision, stun and double damage, half-health combo, weapons, pause, travel, defeat and restart; four FPS and rendered states.");
    }
    private static void Check(int fps)
    {
        float dt = 1f / fps; Vector2 player = DungeonRushGolem.Spawn + Vector2.left * 220;
        var boss = new DungeonRushGolem();
        Require(!boss.Tick(player, dt) && boss.Phase == GolemPhase.ShockWarning, "Warning is safe");
        Require(!Until(boss, GolemPhase.Shockwave, player, dt), "No damage before release");
        Require(Until(boss, GolemPhase.Gap, player, dt), "Expanding ring hits standing player");
        Until(boss, GolemPhase.ChargeWarning, player, dt); Vector2 aim = boss.Aim;
        boss.Tick(player + Vector2.up * 100, dt); Require(boss.Aim == aim, "Charge direction stays locked");
        Until(boss, GolemPhase.Stunned, player + Vector2.up * 200, dt);
        Require(boss.Weak && boss.Body.DamageMultiplier == 2 && boss.Time < .1f, "Pillar grants full stun and weak core");
        Vector2 stunnedAt = boss.Position;
        boss.Tick(player, 2.5f); Require(boss.Weak && boss.Position == stunnedAt, "Stun stops movement and attacks");
        Until(boss, GolemPhase.ShockWarning, player, dt); Require(!boss.Weak && boss.Body.DamageMultiplier == 1, "Weakness ends");
        boss.Reset(); boss.Body.Health = 51; boss.Tick(player, dt); boss.Body.Health = 50;
        Require(boss.Enraged && !boss.StrongPattern, "Half threshold preserves current combo");
        boss.Leave(); boss.Tick(player, dt); Require(boss.StrongPattern, "Next combo strengthened at exactly half");
        // Aim diagonally through free space, avoiding the pillars for a complete extended combination.
        boss.Reset(); boss.Body.Health = 50; Vector2 diagonal = boss.Position + new Vector2(-200, -140);
        boss.Tick(diagonal, dt); Until(boss, GolemPhase.Charging, diagonal, dt);
        Until(boss, GolemPhase.Gap, diagonal, dt);
        Require(boss.AttackIndex == 2, "Enhanced combo continues after first charge");
        Until(boss, GolemPhase.ShockWarning, diagonal, dt);
        Require(boss.AttackIndex == 2 && boss.StrongPattern, "Enhanced second shockwave");
        Until(boss, GolemPhase.ChargeWarning, diagonal, dt); Require(boss.AttackIndex == 3, "Enhanced second charge");
        boss.Reset();
        Vector2 pillar = DungeonRushGolem.Pillars[0];
        Require(boss.Move(pillar + Vector2.left * 100, Vector2.right * 200, 14).x < pillar.x - 44, "Pillars block long movement");
        // The wave reaches this actor just after roll begins; use the real shared immunity path.
        var dodge = Begin(DungeonRushGolem.Spawn + Vector2.down * 230);
        dodge.Golem.Tick(dodge.PlayerPosition, 1.42f);
        int health = dodge.Health;
        dodge.Step(Vector2.right, player, false, false, true, .1f);
        Require(dodge.Health == health, "Roll immunity avoids expanding shockwave");
        var standing = Begin(DungeonRushGolem.Spawn + Vector2.down * 230);
        standing.Golem.Tick(standing.PlayerPosition, 1.42f);
        standing.Step(Vector2.zero, player, false, false, false, .2f);
        Require(standing.Health == standing.MaxHealth - 1, "Wave damage uses shared hit cooldown");
        var contact = Begin(player);
        contact.Golem.Tick(player, dt); Until(contact.Golem, GolemPhase.Charging, player, dt);
        contact.Step(Vector2.zero, player, false, false, false, .3f);
        Require(contact.Health == contact.MaxHealth - 1, "Real charge contact damages once");
        boss.Reset(); Vector2 wallAim = boss.Position + new Vector2(200, -180);
        boss.Tick(wallAim, dt); Until(boss, GolemPhase.Charging, wallAim, dt);
        Until(boss, GolemPhase.Recovery, wallAim, dt);
        Require(!boss.Weak && boss.Body.DamageMultiplier == 1, "Wall collision does not expose core");
        var run = Begin(player); run.Step(Vector2.zero, player, false, false, false, dt);
        float time = run.Golem.Time;
        run.SetInventoryOpen(true); run.Step(Vector2.one, player, true, true, true, 3); run.SetInventoryOpen(false);
        run.SetJournalOpen(true); run.Step(Vector2.one, player, true, true, true, 3); run.SetJournalOpen(false);
        Require(run.Golem.Time == time && run.PlayerPosition == player, "Menus pause encounter");
        run.Golem.Body.Health = 37;
        typeof(DungeonRushRun).GetMethod("TravelMine", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(run, new object[] { MineArea.Tunnels, Vector2.zero });
        run.Step(Vector2.zero, player, false, false, false, 2);
        Require(run.Golem.Health == 37 && run.Golem.Phase == GolemPhase.Dormant, "Travel cancels hazards, preserves health");
        run.Restart(); Require(run.Golem.Health == 100 && !run.Golem.Enraged, "Restart resets golem");
        foreach (var kind in new[] { DungeonRushWeaponKind.Sword, DungeonRushWeaponKind.Spear, DungeonRushWeaponKind.Hammer })
        {
            var weapon = kind == DungeonRushWeaponKind.Sword ? AssetDatabase.LoadAssetAtPath<DungeonRushSword>("Assets/IronSword.asset") : DungeonRushSword.CreateTrial(kind);
            int Damage(bool weak)
            {
                var r = Begin(player); r.EquipSword(weapon);
                if (weak) { r.Golem.Tick(player, dt); Until(r.Golem, GolemPhase.Stunned, player, dt); }
                var movement = (DungeonRushMovement)typeof(DungeonRushRun).GetField("movement", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(r);
                movement.TravelTo(r.Golem.Position + Vector2.down * 110);
                for (int i = 0; i < fps && r.Golem.Health == 100; i++) r.Step(Vector2.zero, r.Golem.Position, i == 0, false, false, dt);
                return 100 - r.Golem.Health;
            }
            int normal = Damage(false), weakDamage = Damage(true);
            Require(normal > 0 && weakDamage == normal * 2, kind + " real weak core damage doubles");
            run = Begin(DungeonRushGolem.Spawn + Vector2.down * 110); run.EquipSword(weapon); run.Golem.Body.Health = 1;
            for (int i = 0; i < fps * 2 && !run.Golem.Defeated; i++) run.Step(Vector2.zero, run.Golem.Position, i == 0, true, false, dt);
            Require(run.Golem.Defeated && run.Golem.Phase == GolemPhase.Defeated && run.Golem.Targets.Count == 0, "Defeat clears all hazards");
            if (kind != DungeonRushWeaponKind.Sword) UnityEngine.Object.DestroyImmediate(weapon);
        }
        Debug.Log($"Golem checks passed at {fps} FPS.");
    }
    private static void Capture()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var game = UnityEngine.Object.FindFirstObjectByType<DungeonRush>(); var settings = new SerializedObject(game); var camera = game.GetComponent<Camera>();
        var view = new DungeonRushWorldView(camera, (Texture2D)settings.FindProperty("playerSpriteSheet").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestGroundAtlas").objectReferenceValue, (Texture2D)settings.FindProperty("forestPropAtlas").objectReferenceValue,
            (DungeonRushSword)settings.FindProperty("startingSword").objectReferenceValue, (DungeonRushAttackArt)settings.FindProperty("playerAttackArt").objectReferenceValue);
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/prompt-25")); Directory.CreateDirectory(directory);
        var target = new RenderTexture(1600, 900, 24); var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
        try
        {
            foreach (string state in new[] { "ShockWarning", "Shockwave", "ChargeWarning", "Stunned", "Enraged" })
            {
                Vector2 player = DungeonRushGolem.Spawn + Vector2.left * 220; var run = Begin(player);
                if (state == "Enraged") run.Golem.Body.Health = 50;
                run.Golem.Tick(player, .01f);
                if (state == "Shockwave") { Until(run.Golem, GolemPhase.Shockwave, player, 1f / 144); run.Golem.Tick(player, .45f); }
                if (state == "ChargeWarning" || state == "Stunned") Until(run.Golem, state == "Stunned" ? GolemPhase.Stunned : GolemPhase.ChargeWarning, player, 1f / 144);
                view.Draw(run); camera.targetTexture = target; camera.rect = new Rect(0, 0, 1, 1); camera.orthographicSize = 450;
                camera.transform.position = new Vector3(0, 0, -10); camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); image.Apply(); File.WriteAllBytes(Path.Combine(directory, state + ".png"), image.EncodeToPNG());
            }
        }
        finally { camera.targetTexture = oldTarget; RenderTexture.active = oldActive; target.Release(); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(image); view.Dispose(); }
    }
}
#endif

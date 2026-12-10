#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonRushWeaponChecks
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        DungeonRushForestGroupChecks.Run();
        var sword = ScriptableObject.CreateInstance<DungeonRushSword>();
        var spear = DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Spear);
        var hammer = DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Hammer);
        try
        {
            foreach (int fps in new[] { 15, 30, 60, 144 })
            {
                CheckShape(sword, fps, false, false);
                CheckShape(spear, fps, true, false);
                CheckShape(hammer, fps, false, true);
                CheckRepeat(spear, fps);
                CheckRepeat(hammer, fps);
            }
            var run = new DungeonRushRun();
            run.Restart();
            run.EquipSword(spear);
            run.Step(Vector2.zero, run.PlayerPosition + new Vector2(200, 17), true, false, false, 0.02f);
            Require(run.Combat.IsSpear && run.Combat.IsSwinging, "Equipped spear must start a thrust.");
            run.Step(Vector2.right, Vector2.zero, false, false, true, 0.01f);
            Require(!run.Combat.IsSwinging && run.IsPlayerRolling, "Roll must cancel thrust and buffer.");
            run.EquipSword(hammer);
            Require(!run.Combat.IsSwinging && run.Combat.IsHammer && run.HitFeedback.StopRemaining == 0f,
                "Switching must clear old attack and feedback.");
            run.Restart();
            Require(run.EquippedSword == hammer && run.Combat.IsHammer && !run.Combat.IsSwinging,
                "Restart must keep the selected trial weapon and reset the swing.");
            Capture(sword, spear, hammer);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(sword);
            UnityEngine.Object.DestroyImmediate(spear);
            UnityEngine.Object.DestroyImmediate(hammer);
        }
        Debug.Log("DungeonRush weapon checks passed: sword regression, spear reach/width, hammer delay/arc/damage/heavy reaction, once per swing, repeat, roll cancellation, switching and restart; 15/30/60/144 FPS.");
    }

    private static void CheckShape(DungeonRushSword weapon, int fps, bool longHit, bool sideHit)
    {
        var combat = new DungeonRushCombat();
        combat.SelectWeapon(weapon.Kind);
        var front = new DungeonRushEnemies.Enemy { Position = new Vector2(80, 17), Health = 30 };
        var far = new DungeonRushEnemies.Enemy { Position = new Vector2(145, 17), Health = 30 };
        var side = new DungeonRushEnemies.Enemy { Position = new Vector2(0, 107), Health = 30 };
        var rear = new DungeonRushEnemies.Enemy { Position = new Vector2(-80, 17), Health = 30 };
        var offAxis = new DungeonRushEnemies.Enemy { Position = new Vector2(120, 52), Health = 30 };
        var enemies = new List<DungeonRushEnemies.Enemy> { front, far, side, rear, offAxis };
        combat.TryBeginSwing(Vector2.zero, new Vector2(200, 17), weapon.Damage, true, false);
        combat.Tick(combat.WindupDuration - 0.001f, weapon, enemies);
        Require(front.Health == 30, "Windup must not deal damage.");
        for (int i = 0; i < fps * 2; i++) combat.Tick(1f / fps, weapon, enemies);
        Require(front.Health == 30 - weapon.Damage, "Front target must be hit exactly once.");
        Require((far.Health < 30) == longHit, "Only spear must reach the far target.");
        Require((side.Health < 30) == sideHit, "Only hammer must hit the wide side target.");
        Require(rear.Health == 30, "Attacks must leave the rear safe.");
        if (weapon.Kind == DungeonRushWeaponKind.Spear)
            Require(offAxis.Health == 30, "Spear must miss targets outside its narrow corridor.");
        if (weapon.Kind == DungeonRushWeaponKind.Hammer)
        {
            Require(combat.WindupDuration >= 0.4f && combat.PoseEndTime >= 0.9f, "Hammer must commit to slow preparation and recovery.");
            Require(front.KnockbackTime > 0f && combat.IsHeavyHit, "Hammer must trigger heavy hit reaction.");
        }
    }

    private static void CheckRepeat(DungeonRushSword weapon, int fps)
    {
        var combat = new DungeonRushCombat();
        combat.SelectWeapon(weapon.Kind);
        var enemies = new List<DungeonRushEnemies.Enemy>();
        int count = 0;
        for (int i = 0; i < fps * 4; i++)
        {
            if (combat.TryBeginSwing(Vector2.zero, new Vector2(200, 17), weapon.Damage, false, true))
            {
                count++;
                Require(combat.Attack == DungeonRushAttack.Horizontal, "Trial weapons repeat a single attack, without sword combo stages.");
            }
            combat.Tick(1f / fps, weapon, enemies);
        }
        Require(count >= 4, "Holding must repeat the selected weapon.");
        combat.CancelSwing();
        Require(!combat.TryBeginSwing(Vector2.zero, Vector2.right, weapon.Damage, false, false), "Cancel must clear queued attacks.");
    }

    private static void Capture(params DungeonRushSword[] weapons)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var game = UnityEngine.Object.FindFirstObjectByType<DungeonRush>();
        var settings = new SerializedObject(game);
        var camera = game.GetComponent<Camera>();
        weapons[0] = (DungeonRushSword)settings.FindProperty("startingSword").objectReferenceValue;
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/prompt-11"));
        Directory.CreateDirectory(directory);
        var run = new DungeonRushRun();
        var view = new DungeonRushWorldView(camera,
            (Texture2D)settings.FindProperty("playerSpriteSheet").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestGroundAtlas").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestPropAtlas").objectReferenceValue,
            weapons[0], (DungeonRushAttackArt)settings.FindProperty("playerAttackArt").objectReferenceValue);
        foreach (var weapon in weapons)
        {
            Require(weapon != null, "Trial equipment must survive scene setup for rendering checks.");
            run.Restart();
            run.EquipSword(weapon);
            run.Combat.TryBeginSwing(run.PlayerPosition, run.PlayerPosition + new Vector2(200, 17), weapon.Damage, true, false);
            run.Combat.Tick(run.Combat.WindupDuration + (run.Combat.CutEndTime - run.Combat.WindupDuration) * 0.85f,
                weapon, new List<DungeonRushEnemies.Enemy>());
            view.Draw(run);
            var rendered = GameObject.Find(weapon.ItemName)?.GetComponent<SpriteRenderer>();
            Require(rendered != null && rendered.enabled && rendered.sprite != null,
                "Switching must display the selected weapon sprite.");
            var target = new RenderTexture(800, 450, 24);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(800, 450, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 800, 450), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(directory, weapon.Kind + ".png"), image.EncodeToPNG());
            RenderTexture.active = null;
            camera.targetTexture = null;
            target.Release();
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(target);
        }
        view.Dispose();
    }
}
#endif

#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEngine;

public static class DungeonRushVillageChecks
{
    public static void Capture()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var game = UnityEngine.Object.FindFirstObjectByType<DungeonRush>();
        game.enabled = false;
        var settings = new UnityEditor.SerializedObject(game);
        var camera = game.GetComponent<Camera>();
        var run = new DungeonRushRun();
        run.Restart(true);
        var sword = (DungeonRushSword)settings.FindProperty("startingSword").objectReferenceValue;
        run.EquipSword(sword);
        var view = new DungeonRushWorldView(camera,
            (Texture2D)settings.FindProperty("playerSpriteSheet").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestGroundAtlas").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestPropAtlas").objectReferenceValue,
            sword, (DungeonRushAttackArt)settings.FindProperty("playerAttackArt").objectReferenceValue);
        var target = new RenderTexture(1200, 675, 24);
        camera.targetTexture = target;
        view.Draw(run);
        camera.orthographicSize = 450;
        camera.transform.position = new Vector3(0, 0, -10);
        camera.rect = new Rect(0, 0, 1, 1);
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(1200, 675, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1200, 675), 0, 0);
        image.Apply();
        string directory = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../output/prompt-15"));
        System.IO.Directory.CreateDirectory(directory);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory, "village.png"), image.EncodeToPNG());
        RenderTexture.active = null;
        camera.targetTexture = null;
        target.Release();
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(target);
        view.Dispose();
        Debug.Log("Village presentation captured.");
    }
    private static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }
    public static void Run()
    {
        DungeonRushExperienceChecks.Run();
        var weapon = DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Hammer);
        try
        {
            foreach (int fps in new[] { 15, 30, 60, 144 })
            {
                var run = new DungeonRushRun();
                run.Restart(true);
                run.EquipSword(weapon);
                var movement = (DungeonRushMovement)typeof(DungeonRushRun)
                    .GetField("movement", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
                Require(run.InVillage && run.Enemies.Count == 0 && run.Arrows.Count == 0, "Adventure must begin in a safe village.");
                Require(!run.Interact(), "Remote gate interaction must fail.");
                movement.TravelTo(DungeonRushVillage.InnDoor);
                Require(run.Interact() && run.Dialogue.Contains("여관 주인"), "Inn must have an interaction.");
                run.CloseService();
                movement.TravelTo(DungeonRushVillage.SmithDoor);
                Require(run.Interact() && run.Dialogue.Contains("대장장이"), "Smith must have an interaction.");
                run.CloseService();
                movement.TravelTo(DungeonRushVillage.Guard);
                Require(run.Interact() && run.Dialogue.Contains("경비병"), "Guard must have an interaction.");
                movement.TravelTo(DungeonRushVillage.Gate);
                run.SetInventoryOpen(true);
                Require(!run.Interact() && run.InVillage, "Inventory must block travel.");
                run.SetInventoryOpen(false);
                Require(run.Interact() && !run.InVillage && run.Enemies.Count == 9, "East gate must enter the populated forest.");
                Require(!run.Interact(), "Arrival must be outside the gate radius, preventing immediate bounce.");
                var enemy = run.Enemies[0];
                enemy.Health = 1;
                var reward = new DungeonRushEnemies.Enemy { Kind = DungeonRushEnemyKind.Boar, Health = 0, Position = run.PlayerPosition };
                run.RewardDefeat(reward);
                run.Loot.Tick(run.PlayerPosition, .01f);
                var groundDrop = new DungeonRushEnemies.Enemy { Kind = DungeonRushEnemyKind.Wolf, Health = 0, Position = new Vector2(600, 0) };
                run.RewardDefeat(groundDrop);
                typeof(DungeonRushRun).GetProperty("Health").SetValue(run, 3);
                int gold = run.Loot.Gold, materials = run.Loot.Materials, potions = run.Loot.Potions;
                int xp = run.Experience, drops = run.Loot.Drops.Count;
                for (int trip = 0; trip < 3; trip++)
                {
                    movement.TravelTo(DungeonRushVillage.ForestGate);
                    Require(run.Interact() && run.InVillage, "West gate must return to village.");
                    for (int i = 0; i < fps; i++) run.Step(Vector2.zero, Vector2.zero, true, true, false, 1f / fps);
                    Require(run.Health == 3 && run.Combat.IsSwinging, "Village stays safe while allowing practice attacks.");
                    Require(run.EquippedSword == weapon && run.Weapons.Count == 1 && run.Loot.Gold == gold &&
                        run.Loot.Materials == materials && run.Loot.Potions == potions && run.Experience == xp && run.Loot.Drops.Count == drops,
                        "Travel must preserve equipment, inventory, XP and uncollected forest drops.");
                    movement.TravelTo(DungeonRushVillage.Gate);
                    Require(run.Interact() && run.Enemies[0] == enemy && enemy.Health == 1 && run.Enemies.Count == 9,
                        "Re-entry must preserve enemy identity and damage without duplicating spawns.");
                }
                movement.InVillage = true;
                movement.TravelTo(DungeonRushVillage.InnDoor);
                for (int i = 0; i < fps * 2; i++) movement.Move(Vector2.up, 1f / fps);
                Require(movement.Position.y < DungeonRushVillage.Buildings[0].yMin,
                    "Village buildings must block walking at all frame rates.");
                typeof(DungeonRushRun).GetProperty("Health").SetValue(run, 0);
                movement.TravelTo(DungeonRushVillage.Gate);
                Require(!run.Interact(), "Dead players cannot travel.");
                run.Restart(true);
                Require(run.InVillage && run.Health == run.MaxHealth && run.Loot.Gold == 0, "Explicit restart must reset to village.");
            }
            Debug.Log("DungeonRush village checks passed: safe start, inn/smith/guard, gate range, pause/death guards, repeated round trips, HP/equipment/items/XP/drop/enemy persistence and building collision; 15/30/60/144 FPS.");
        }
        finally { UnityEngine.Object.DestroyImmediate(weapon); }
    }
}
#endif

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonRushBossRewardChecks
{
    private static void Require(bool ok, string text) { if (!ok) throw new InvalidOperationException(text); }
    private static void Travel(DungeonRushRun run, bool forest, bool village, Vector2 at) =>
        typeof(DungeonRushRun).GetMethod(forest ? "TravelGrove" : "TravelMine", BindingFlags.Instance | BindingFlags.NonPublic)
        .Invoke(run, new object[] { forest ? (object)(village ? GroveArea.Village : GroveArea.Clearing) : (object)(village ? MineArea.Village : MineArea.Depths), at });
    public static void Run()
    {
        DungeonRushGolemChecks.Run();
        foreach (int fps in new[] { 15, 30, 60, 144 })
        {
            foreach (bool forest in new[] { true, false }) CheckReward(forest, fps);
            CheckWeapon(true, fps); CheckWeapon(false, fps);
            Debug.Log($"Boss reward checks passed at {fps} FPS.");
        }
        Capture();
        Debug.Log("Boss reward checks passed: one-time actual boss kills, inventory/equip, repeat visits, resolved NPCs, restart, piercing multiple enemies, expanding radial wave and per-swing deduplication.");
    }
    private static void CheckReward(bool forest, int fps)
    {
        var run = new DungeonRushRun(); run.Restart();
        typeof(DungeonRushRun).GetProperty("Route").SetValue(run, forest ? RescueRoute.Forest : RescueRoute.Mine);
        var starter = DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Hammer); run.EquipSword(starter);
        Vector2 boss = forest ? DungeonRushGuardian.Position : DungeonRushGolem.Spawn;
        Travel(run, forest, false, boss + Vector2.down * 110);
        if (forest) run.Guardian.Body.Health = 1; else run.Golem.Body.Health = 1;
        for (int i = 0; i < fps * 2 && !(forest ? run.ForestRewardClaimed : run.MineRewardClaimed); i++)
            run.Step(Vector2.zero, boss, i == 0, true, false, 1f / fps);
        Require((forest ? run.ForestRewardClaimed : run.MineRewardClaimed) && run.Weapons.Count == 2, "Boss drops exactly one reward");
        Require(run.RescuedVillage && run.QuestStatus(JournalQuest.Main) == JournalStatus.InProgress && run.QuestObjective(JournalQuest.Main).Contains("성채"), "Journal continues to citadel after rescue and reward");
        var reward = run.Weapons[1];
        Require(reward.IsBossReward && reward.Kind == (forest ? DungeonRushWeaponKind.Spear : DungeonRushWeaponKind.Hammer), "Correct boss-specific weapon");
        Require(run.TryEquipWeapon(reward), "Reward is equippable");
        for (int visit = 0; visit < 3; visit++)
        {
            Travel(run, forest, true, forest ? DungeonRushRun.GroveResident : DungeonRushRun.MineForeman);
            Require(run.Interact() && run.DialogueText.Contains(forest ? "오염이 걷히고" : "복구"), "Resident acknowledges resolution");
            run.CloseDialogue();
            Travel(run, forest, false, boss + Vector2.down * 110);
            run.Step(Vector2.zero, boss, true, true, false, .2f);
            Require(run.Weapons.Count == 2 && run.EquippedSword == reward, "Travel cannot duplicate reward");
        }
        run.Restart();
        Require(!run.ForestRewardClaimed && !run.MineRewardClaimed && run.Weapons.Count == 1 && run.EquippedSword == starter, "Restart resets rewards with story and restores equipment");
        UnityEngine.Object.DestroyImmediate(starter);
    }
    private static void CheckWeapon(bool forest, int fps)
    {
        var weapon = DungeonRushSword.CreateBossReward(forest);
        var combat = new DungeonRushCombat(); combat.SelectWeapon(weapon.Kind);
        var targets = new List<DungeonRushEnemies.Enemy>();
        Vector2[] positions = forest ? new[] { new Vector2(70, 17), new Vector2(145, 17), new Vector2(225, 17), new Vector2(100, 110) }
            : new[] { new Vector2(210, 17), new Vector2(-210, 17), new Vector2(0, 227), new Vector2(340, 17) };
        foreach (var at in positions) targets.Add(new DungeonRushEnemies.Enemy { Position = at, Health = 100, HitRadius = 10 });
        combat.TryBeginSwing(Vector2.zero, Vector2.right * 400, weapon.Damage, true, false);
        for (int i = 0; i < fps * 2; i++) combat.Tick(1f / fps, weapon, targets);
        for (int i = 0; i < 3; i++) Require(targets[i].Health == 100 - weapon.Damage, "Special attack hits all three targets once");
        Require(targets[3].Health == 100, "Outside special geometry stays safe");
        UnityEngine.Object.DestroyImmediate(weapon);
    }
    public static void Capture()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var game = UnityEngine.Object.FindFirstObjectByType<DungeonRush>(); var settings = new SerializedObject(game); var camera = game.GetComponent<Camera>();
        var sword = (DungeonRushSword)settings.FindProperty("startingSword").objectReferenceValue;
        var view = new DungeonRushWorldView(camera, (Texture2D)settings.FindProperty("playerSpriteSheet").objectReferenceValue,
            (Texture2D)settings.FindProperty("forestGroundAtlas").objectReferenceValue, (Texture2D)settings.FindProperty("forestPropAtlas").objectReferenceValue,
            sword, (DungeonRushAttackArt)settings.FindProperty("playerAttackArt").objectReferenceValue);
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/prompt-26")); Directory.CreateDirectory(directory);
        var target = new RenderTexture(1600, 900, 24); var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
        try
        {
            foreach (bool forest in new[] { true, false })
            {
                var run = new DungeonRushRun(); run.Restart(); run.EquipSword(sword);
                Travel(run, forest, true, new Vector2(0, -70));
                foreach (bool resolved in new[] { false, true })
                {
                    if (resolved)
                    {
                        Travel(run, forest, false, Vector2.zero);
                        if (forest) run.Guardian.Body.Health = 0; else run.Golem.Body.Health = 0;
                        typeof(DungeonRushRun).GetMethod("GrantBossRewards", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(run, null);
                        Travel(run, forest, true, new Vector2(0, -70));
                    }
                    view.Draw(run);
                    var root = GameObject.Find(forest ? "Leafshade village" : "Ironlamp mining village");
                    int shown = 0;
                    foreach (var part in root.GetComponentsInChildren<SpriteRenderer>())
                        if ((part.name == (forest ? "Returned forest resident" : "Reopened mine banner")) && part.enabled) shown++;
                    Require(resolved ? shown > 0 : shown == 0, "Recovered scenery matches story state");
                    Save((forest ? "Forest" : "Mine") + (resolved ? "After" : "Before"));
                }
                if (!forest)
                {
                    Travel(run, false, false, Vector2.zero); run.TryEquipWeapon(run.Weapons[1]);
                    run.Combat.TryBeginSwing(Vector2.zero, Vector2.right * 300, run.AttackDamage(run.EquippedSword), true, false);
                    run.Combat.Tick(.62f, run.EquippedSword, new List<DungeonRushEnemies.Enemy>());
                    view.Draw(run); Save("RewardShockwave");
                }
                run.Restart();
            }
        }
        finally { camera.targetTexture = oldTarget; RenderTexture.active = oldActive; target.Release(); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(image); view.Dispose(); }
        void Save(string name)
        {
            camera.targetTexture = target; camera.rect = new Rect(0, 0, 1, 1); camera.orthographicSize = 450;
            camera.transform.position = new Vector3(0, 0, -10); camera.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); image.Apply(); File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
        }
    }

}
#endif

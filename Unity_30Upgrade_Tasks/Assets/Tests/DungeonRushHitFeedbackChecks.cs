#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

public static class DungeonRushHitFeedbackChecks
{
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        DungeonRushComboChecks.Run();
        var sword = ScriptableObject.CreateInstance<DungeonRushSword>();
        try
        {
            foreach (int fps in new[] { 15, 30, 60, 144 })
                CheckCombat(sword, fps);
            CheckRun(sword);
            CheckPresentation();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(sword);
        }
        Debug.Log("DungeonRush hit feedback checks passed: misses, actual contacts, kills, multi-target, no repeats, finisher, real-time expiry, frozen simulation, buffered inputs, restart, presentation; 15/30/60/144 FPS.");
    }

    private static void CheckCombat(DungeonRushSword sword, int fps)
    {
        var combat = new DungeonRushCombat();
        var feedback = new DungeonRushHitFeedback();
        var enemies = new List<DungeonRushEnemies.Enemy>();
        Vector2 origin = DungeonRushCombat.OriginOffset;
        for (int attack = 0; attack < 3; attack++)
        {
            enemies.Clear();
            // Two contacts include a lethal hit. A target behind us must remain untouched.
            enemies.Add(new DungeonRushEnemies.Enemy { Position = origin + Vector2.right * 60f, Health = 2 });
            enemies.Add(new DungeonRushEnemies.Enemy { Position = origin + Vector2.right * 65f, Health = 20 });
            var behind = new DungeonRushEnemies.Enemy { Position = origin - Vector2.right * 60f, Health = 20 };
            enemies.Add(behind);
            Require(combat.TryBeginSwing(Vector2.zero, origin + Vector2.right * 100f, 2, true, false), "Combo must start.");
            int contacts = 0;
            int kills = 0;
            while (combat.SwingTime < combat.PoseEndTime)
            {
                float step = feedback.Advance(1f / fps);
                if (step <= 0f)
                    continue;
                kills += combat.Tick(step, sword, enemies);
                contacts += combat.Hits.Count;
                feedback.Register(combat.Hits);
                if (combat.Hits.Count > 0)
                {
                    Require(feedback.SoundDue, "Real contact must trigger sound.");
                    Require(feedback.FinisherSound == (attack == 2), "Only overhead uses heavy audio.");
                    Require(Mathf.Approximately(feedback.StopRemaining, attack == 2 ? 0.09f : 0.045f), "Hit stop must match combo strength.");
                    foreach (var hit in combat.Hits)
                        Require(hit.Finisher == (attack == 2), "Every contact must retain its attack strength.");
                }
            }
            Require(contacts == 2 && kills == 1, "Every contacted enemy including a kill must emit once.");
            Require(behind.Health == 20, "A target outside the blade sweep must not be hit.");
        }
        feedback.Advance(1f);
        Require(feedback.Impacts.Count == 0 && !feedback.SoundDue && feedback.StopRemaining == 0f, "Effects must expire in real time.");
        combat.Reset();
        enemies.Clear();
        enemies.Add(new DungeonRushEnemies.Enemy { Position = origin - Vector2.right * 60f, Health = 20 });
        combat.TryBeginSwing(Vector2.zero, origin + Vector2.right * 100f, 2, true, false);
        combat.Tick(combat.CutEndTime, sword, enemies);
        feedback.Register(combat.Hits);
        Require(!feedback.SoundDue && feedback.Impacts.Count == 0 && feedback.StopRemaining == 0f, "A miss must produce no hit feedback.");
    }

    private static void CheckRun(DungeonRushSword sword)
    {
        var run = new DungeonRushRun();
        run.Restart();
        run.EquipSword(sword);
        var enemies = (List<DungeonRushEnemies.Enemy>)run.Enemies;
        enemies.Clear();
        var enemy = new DungeonRushEnemies.Enemy
        {
            Position = run.PlayerPosition + DungeonRushCombat.OriginOffset + Vector2.right * 60f, Health = 20
        };
        enemies.Add(enemy);
        Vector2 aim = enemy.Position + Vector2.right * 40f;
        run.Step(Vector2.zero, aim, true, false, false, 0.16f);
        Require(run.HitFeedback.SoundDue && run.HitFeedback.StopRemaining > 0f, "Run must consume real combat contacts.");
        Vector2 playerPosition = run.PlayerPosition;
        Vector2 enemyPosition = enemy.Position;
        float swingTime = run.Combat.SwingTime;
        float hitStun = enemy.HitStun;
        int health = run.Health;
        run.Step(Vector2.right, aim, true, false, false, 0.02f);
        Require(run.PlayerPosition == playerPosition && enemy.Position == enemyPosition && run.Combat.SwingTime == swingTime && enemy.HitStun == hitStun && run.Health == health,
            "Hit stop must freeze player, enemy, attack, reaction and contact damage.");
        Require(!run.HitFeedback.SoundDue && !run.SwingSoundDue, "Frozen frames must not replay sound cues.");
        for (int i = 0; i < 40 && run.Combat.Attack == DungeonRushAttack.Horizontal; i++)
            run.Step(Vector2.zero, aim, false, false, false, 0.01f);
        Require(run.Combat.Attack == DungeonRushAttack.Return, "A click during hit stop must survive as combo input.");
        run.HitFeedback.Register(new[] { new DungeonRushHitFeedback.Contact(enemy.Position, Vector2.right, true) });
        run.Step(Vector2.right, aim, false, false, true, 0.02f);
        run.Step(Vector2.right, aim, false, false, false, 0.08f);
        Require(run.IsPlayerRolling && !run.Combat.IsSwinging, "A roll during hit stop must execute on resume.");
        run.Restart();
        Require(run.HitFeedback.StopRemaining == 0f && run.HitFeedback.Impacts.Count == 0 && !run.HitFeedback.SoundDue, "Restart must clear pending feedback.");
        run.Step(Vector2.zero, aim, false, false, false, 0.01f);
        Require(!run.IsPlayerRolling && !run.Combat.IsSwinging, "Restart must clear buffered inputs.");
    }

    private static void CheckPresentation()
    {
        var root = new GameObject("Hit presentation check");
        Sprite sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1f);
        var view = new DungeonRushHitView(root.transform, sprite);
        try
        {
            var feedback = new DungeonRushHitFeedback();
            feedback.Register(new[] { new DungeonRushHitFeedback.Contact(Vector2.zero, Vector2.right, false) });
            view.Draw(feedback);
            int lightCount = 0;
            foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>())
                if (renderer.enabled) lightCount++;
            feedback.Reset();
            feedback.Register(new[] { new DungeonRushHitFeedback.Contact(Vector2.zero, Vector2.right, true) });
            view.Draw(feedback);
            int heavyCount = 0;
            foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>())
                if (renderer.enabled) heavyCount++;
            Require(lightCount == 6 && heavyCount == 10, "Finisher must render more rays.");
            feedback.Advance(1f);
            view.Draw(feedback);
            foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>())
                Require(!renderer.enabled, "Expired or reset effects must hide all renderers.");
        }
        finally
        {
            view.Dispose();
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(sprite);
        }
    }
}
#endif

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

// Run with Unity -batchmode -executeMethod DungeonRushComboChecks.Run -quit.
public static class DungeonRushComboChecks
{
    private static readonly Vector2 AimPoint = new(100f, 17f);

    public static void Run()
    {
        var combat = new DungeonRushCombat();
        var enemies = new List<DungeonRushEnemies.Enemy>();
        bool Input(bool pressed = false, bool held = false) =>
            combat.TryBeginSwing(Vector2.zero, AimPoint, 2, pressed, held);
        void Tick(float time) => combat.Tick(time, null, enemies);
        void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }

        Require(!Input(), "Idle input must not attack.");
        Require(Input(true) && combat.Attack == DungeonRushAttack.Horizontal, "First click: horizontal.");
        int firstSweep = combat.SweepDirection;
        Tick(0.1f);
        Require(!Input(true), "An early click must wait for recovery.");
        Require(!Input(true), "Repeated clicks must not interrupt the current hit.");
        Tick(combat.PoseEndTime - combat.SwingTime - 0.001f);
        Require(!Input(), "The next hit must not cut off recovery.");
        Tick(0.002f);
        Require(Input() && combat.Attack == DungeonRushAttack.Return, "Buffered click: return.");
        Require(combat.SweepDirection == -firstSweep, "Return must reverse the horizontal sweep.");
        Tick(combat.PoseEndTime);
        Require(!Input(), "Many clicks during one hit reserve only one following hit.");
        Require(Input(true) && combat.IsOverhead, "Third click: overhead.");
        Tick(combat.PoseEndTime);
        Require(Input(false, true) && combat.Attack == DungeonRushAttack.Horizontal, "After overhead: horizontal.");

        // Holding starts and repeats, but releasing alone never reserves another hit.
        combat.Reset();
        Require(Input(false, true), "Holding must start the first hit.");
        for (int i = 1; i <= 9; i++)
        {
            Tick(combat.PoseEndTime);
            Require(Input(false, true), "Holding must chain at the end of the recovery pose.");
            Require((int)combat.Attack == i % 3, "Holding must repeat the three-hit order.");
        }
        Tick(1f);
        Require(!Input(), "Release must stop automatic attacks.");

        foreach (int frameRate in new[] { 15, 30, 60, 144 })
        {
            combat.Reset();
            int hits = 0;
            for (int frame = 0; frame < frameRate * 4; frame++)
            {
                if (Input(false, true))
                {
                    Require((int)combat.Attack == hits % 3, "Frame-based holding must preserve the combo order.");
                    hits++;
                }
                Tick(1f / frameRate);
                Require(combat.IsSwinging, "Holding must not show an idle frame between attacks.");
            }
            Require(hits >= 9, "Holding must keep attacking at every tested frame rate.");
        }

        // Grace starts after full recovery, independently of the click buffer.
        combat.Reset();
        Input(true);
        Tick(1f);
        Tick(0.21f);
        Require(Input(true) && combat.Attack == DungeonRushAttack.Return, "A click inside grace continues the combo.");
        Tick(1f);
        Tick(0.23f);
        Require(Input(true) && combat.Attack == DungeonRushAttack.Horizontal, "A click after grace restarts the combo.");

        Input(true);
        combat.CancelSwing();
        Require(!Input() && !combat.IsSwinging, "Roll cancellation must clear the buffered click.");
        Require(Input(true) && combat.Attack == DungeonRushAttack.Horizontal, "After cancellation: horizontal.");

        // Each new swing must clear its hit list without damaging twice in one swing.
        var sword = ScriptableObject.CreateInstance<DungeonRushSword>();
        try
        {
            combat.Reset();
            var enemy = new DungeonRushEnemies.Enemy { Position = new Vector2(60f, 17f), Health = 20 };
            enemies.Add(enemy);
            for (int i = 0; i < 3; i++)
            {
                Require(Input(true), "Each hit must start.");
                combat.Tick(combat.CutEndTime, sword, enemies);
                Require(enemy.Health == 20 - 2 * (i + 1), "Every combo hit must deal damage once.");
                combat.Tick(0.01f, sword, enemies);
                Require(enemy.Health == 20 - 2 * (i + 1), "The same swing must not hit twice.");
                Tick(combat.PoseEndTime - combat.SwingTime);
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(sword);
        }

        Debug.Log("DungeonRush combo checks passed: tapping, buffering, holding, release, grace, cancellation, damage.");
        CheckHitReactions();
    }

    private static void CheckHitReactions()
    {
        void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }

        var sword = ScriptableObject.CreateInstance<DungeonRushSword>();
        try
        {
            foreach (int frameRate in new[] { 15, 30, 60, 144 })
            {
                var combat = new DungeonRushCombat();
                var enemies = new DungeonRushEnemies();
                var enemy = new DungeonRushEnemies.Enemy { Position = new Vector2(95f, 17f), Health = 20 };
                enemies.Active.Add(enemy);
                int started = 0;
                float finisherStart = 0f;
                for (int frame = 0; frame < frameRate * 2; frame++)
                {
                    if (started < 3 && combat.TryBeginSwing(Vector2.zero, AimPoint, 2, false, true))
                        started++;
                    combat.Tick(1f / frameRate, sword, enemies.Active);
                    if (enemy.Health == 14 && finisherStart == 0f)
                        finisherStart = enemy.Position.x;
                    enemies.Chase(Vector2.zero, 1, 1f / frameRate);
                    if (finisherStart > 0f && enemy.KnockbackTime == 0f)
                        break;
                }
                Require(enemy.Health == 14, "Both light hits must keep a surviving enemy in combo reach.");
                Require(enemy.Position.x - finisherStart > 90f, "The finisher must push much farther than light hits.");

                enemy.Position = Vector2.zero;
                enemy.ReactToHit(Vector2.right, false);
                Require(enemy.HitFlash > 0f, "A hit must trigger the body flash.");
                enemies.Chase(new Vector2(-100f, 0f), 1, 0.18f);
                Require(Mathf.Abs(enemy.Position.x - 4f) < 0.01f, "Light hit must only nudge and pause pursuit.");
                enemies.Chase(new Vector2(-100f, 0f), 1, 0.02f);
                Require(enemy.Position.x < 4f, "Pursuit must resume after hit stun.");
            }

            // Large single-frame pushes must respect all four walls and prop footprints.
            Rect floor = DungeonRushMovement.FloorBounds;
            foreach (Vector2 direction in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
            {
                var enemy = new DungeonRushEnemies.Enemy
                {
                    Position = new Vector2(direction.x * (floor.xMax - 20f), direction.y * (floor.yMax - 20f))
                };
                enemy.ReactToHit(direction, true);
                enemy.AdvanceReaction(0.36f);
                float radius = DungeonRushEnemies.EnemyRadius;
                Require(enemy.Position.x >= floor.xMin + radius && enemy.Position.x <= floor.xMax - radius &&
                    enemy.Position.y >= floor.yMin + radius && enemy.Position.y <= floor.yMax - radius,
                    "Knockback must keep the full enemy body inside outer walls.");
            }
            var blocked = new DungeonRushEnemies.Enemy { Position = new Vector2(33f, 64f) };
            blocked.ReactToHit(Vector2.right, true);
            blocked.AdvanceReaction(0.36f);
            Require(blocked.Position.x <= 51f, "A long knockback frame must not tunnel through the boulder at (83, 64).");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(sword);
        }
        Debug.Log("DungeonRush hit reaction checks passed: combo reach, stun, flash, finisher, walls, obstacles, frame rates.");
    }
}
#endif

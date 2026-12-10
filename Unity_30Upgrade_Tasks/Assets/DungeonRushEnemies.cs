using System.Collections.Generic;
using UnityEngine;

internal sealed class DungeonRushEnemies
{
    public const float EnemyRadius = 12f;

    internal sealed class Enemy
    {
        public Vector2 Position;
        public int Health;
        public float HitFlash;
    }

    public List<Enemy> Active { get; } = new();

    public void SpawnWave(int wave, Vector2 center)
    {
        int count = wave + 3;
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            Vector2 offset = new(Mathf.Cos(angle) * 295f, -Mathf.Sin(angle) * 150f);
            Active.Add(new Enemy { Position = center + offset, Health = wave + 1 });
        }
    }

    public void Chase(Vector2 player, int wave, float step)
    {
        float distance = (48f + wave * 12f) * step;
        foreach (Enemy enemy in Active)
        {
            Vector2 displacement = DungeonRushForest.GetChaseDisplacement(
                enemy.Position, player, distance, EnemyRadius);
            enemy.Position = DungeonRushForest.Move(enemy.Position, displacement, EnemyRadius);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

// Code-native silhouettes with independent body, jaw, bow and ground-tell parts.
internal sealed class DungeonRushEnemyView
{
    private readonly GameObject root = new("Enemy presentation");
    private readonly Sprite square;
    private readonly List<SpriteRenderer> parts = new();
    private int used;
    private static readonly Color Ink = new Color32(35, 31, 36, 255);
    private static readonly Color Bone = new Color32(246, 228, 185, 255);
    private static readonly Color Warning = new Color32(255, 167, 59, 255);

    public DungeonRushEnemyView(Transform parent, Sprite square)
    {
        root.transform.SetParent(parent, false);
        this.square = square;
    }

    public void Draw(DungeonRushRun run)
    {
        used = 0;
        foreach (var e in run.Enemies)
        {
            int depth = -4 * Mathf.RoundToInt(e.Position.y * 4f) + 1;
            bool preparing = e.State == DungeonRushEnemyState.Windup;
            bool attacking = e.State == DungeonRushEnemyState.Attacking;
            float sign = e.Facing.x < 0f ? -1f : 1f;
            float prep = e.Preparation;
            float gait = (e.State == DungeonRushEnemyState.Moving || e.State == DungeonRushEnemyState.Returning) ? Mathf.Sin(e.AnimationTime * 13f) * 2f : 0f;
            Vector2 origin = e.Position;
            Color fur = e.Kind == DungeonRushEnemyKind.Wolf ? new Color32(137, 161, 183, 255) : new Color32(133, 76, 48, 255);
            if (e.HitFlash > 0f) fur = Bone;
            Box(origin + Vector2.down * 6f, new Vector2(33f, 9f), new Color(0, 0, 0, 0.3f), depth - 1);
            if (preparing || attacking)
            {
                float length = e.Kind == DungeonRushEnemyKind.Wolf ? 54f : e.Kind == DungeonRushEnemyKind.Boar ? 259f : 300f;
                float width = e.Kind == DungeonRushEnemyKind.Wolf ? 30f : e.Kind == DungeonRushEnemyKind.Boar ? 25f : 2f;
                Color tell = Warning;
                tell.a = attacking ? 0.4f : 0.12f + 0.16f * prep;
                Line(origin, origin + e.Facing * length, width, tell, -9990);
                Line(origin + e.Facing * length, origin + e.Facing * length * 0.9f + new Vector2(-e.Facing.y, e.Facing.x) * 7f, 2f, Warning, -9989);
                Line(origin + e.Facing * length, origin + e.Facing * length * 0.9f - new Vector2(-e.Facing.y, e.Facing.x) * 7f, 2f, Warning, -9989);
                Box(origin + Vector2.up * 43f, new Vector2(3, 7), Warning, depth + 8);
                Box(origin + Vector2.up * 37f, new Vector2(3, 2), Warning, depth + 8);
            }
            if (e.Kind == DungeonRushEnemyKind.Archer)
                DrawArcher(e, depth, sign, gait);
            else
            {
                bool wolf = e.Kind == DungeonRushEnemyKind.Wolf;
                float crouch = preparing ? prep * 4f : 0f;
                if (!wolf && preparing)
                {
                    // Alternating hoof scrape and dust during the long charge windup.
                    gait = Mathf.Sin(e.StateTime * 34f) * 3f;
                    Box(origin + new Vector2(-sign * (18f + prep * 7f), -5f), new Vector2(8f, 3f), Warning, depth);
                }
                void Part(float x, float y, float w, float h, Color color, int layer = 0, float angle = 0f)
                    => Box(origin + new Vector2(x * sign, y - crouch), new Vector2(w, h), color, depth + layer, angle * sign);
                Part(-11, 0 + gait, 6, 13, Ink);
                Part(10, 0 - gait, 6, 13, Ink);
                Part(-21, wolf ? 12 : 9, wolf ? 15 : 6, 5, fur, 0, wolf ? -25 : 35);
                Part(-2, 12, wolf ? 31 : 35, wolf ? 17 : 25, Ink);
                Part(-2, 14, wolf ? 29 : 33, wolf ? 16 : 23, fur, 1);
                Part(12, 18, wolf ? 16 : 19, wolf ? 17 : 21, fur, 2);
                Part(12, 29, wolf ? 6 : 9, wolf ? 13 : 7, Ink, 1, -18);
                Part(12, 30, 3, wolf ? 8 : 4, fur, 2, -18);
                Part(21, 14, 13, 9, wolf ? new Color32(193, 207, 214, 255) : new Color32(173, 105, 69, 255), 3);
                Part(27, 15, 4, 5, Ink, 4);
                Part(16, 22, 3, 3, preparing ? Warning : Ink, 4);
                if (wolf)
                {
                    Part(20, attacking ? 4 : 9, 15, 3, Ink, 3, attacking ? -14 : 0);
                    Part(23, attacking ? 8 : 11, 3, 4, Bone, 4);
                    Part(-2, 20, 17, 5, new Color32(176, 193, 204, 255), 2);
                }
                else
                {
                    Part(22, 9, 4, 10, Bone, 4, -25);
                    Part(26, 12, 7, 3, Bone, 5);
                    Part(-8, 28, 16, 4, Ink, 2);
                }
                if (e.State == DungeonRushEnemyState.Recovery)
                    Part(-1, 35, 9, 2, new Color32(174, 193, 219, 255), 5, 12);
            }
            if (e.State == DungeonRushEnemyState.Returning)
            {
                // Blue home marker distinguishes disengagement from an attack tell.
                Color blue = new Color32(125, 207, 239, 255);
                Line(origin + new Vector2(-6, 36), origin + new Vector2(0, 42), 2, blue, depth + 8);
                Line(origin + new Vector2(0, 42), origin + new Vector2(6, 36), 2, blue, depth + 8);
                Box(origin + new Vector2(0, 34), new Vector2(8, 6), blue, depth + 8);
            }
            float hp = 32f * Mathf.Clamp01((float)e.Health / e.MaxHealth);
            Box(origin + new Vector2(0, 49), new Vector2(34, 4), Ink, depth + 9);
            Box(origin + new Vector2(-16 + hp / 2, 49), new Vector2(hp, 2), new Color32(230, 106, 88, 255), depth + 10);
        }
        foreach (var arrow in run.Arrows)
        {
            Vector2 tip = arrow.Position + arrow.Direction * 7f;
            Vector2 side = new(-arrow.Direction.y, arrow.Direction.x);
            Line(arrow.Position - arrow.Direction * 8f, tip, 2, Bone, 8000);
            Line(tip, tip - arrow.Direction * 5f + side * 3f, 2, Bone, 8001);
            Line(tip, tip - arrow.Direction * 5f - side * 3f, 2, Bone, 8001);
        }
        for (int i = used; i < parts.Count; i++) parts[i].enabled = false;
    }

    private void DrawArcher(DungeonRushEnemies.Enemy e, int depth, float sign, float gait)
    {
        Vector2 o = e.Position;
        Color cloak = e.HitFlash > 0 ? Bone : new Color32(62, 131, 94, 255);
        Box(o + new Vector2(-5, gait), new Vector2(7, 15), Ink, depth);
        Box(o + new Vector2(5, -gait), new Vector2(7, 15), Ink, depth);
        Box(o + Vector2.up * 14, new Vector2(22, 25), Ink, depth + 1);
        Box(o + Vector2.up * 16, new Vector2(20, 24), cloak, depth + 2);
        Box(o + Vector2.up * 31, new Vector2(21, 19), cloak, depth + 3);
        Box(o + new Vector2(sign * 3, 30), new Vector2(12, 12), Ink, depth + 4);
        Box(o + new Vector2(sign * 5, 29), new Vector2(8, 8), Bone, depth + 5);
        Box(o + new Vector2(-sign * 10, 20), new Vector2(5, 24), new Color32(111, 70, 44, 255), depth + 3, -sign * 12);
        Vector2 aim = e.Facing;
        Vector2 side = new(-aim.y, aim.x);
        Vector2 grip = o + Vector2.up * 17 + aim * 18;
        Vector2 top = grip + side * 15 - aim * 5;
        Vector2 bottom = grip - side * 15 - aim * 5;
        Vector2 draw = grip - aim * (5 + 12 * e.Preparation);
        Line(o + Vector2.up * 20, grip, 5, Bone, depth + 6);
        Line(top, grip + side * 7, 3, Warning, depth + 7);
        Line(grip + side * 7, grip - side * 7, 3, Warning, depth + 7);
        Line(grip - side * 7, bottom, 3, Warning, depth + 7);
        Line(top, draw, 1, Bone, depth + 8);
        Line(draw, bottom, 1, Bone, depth + 8);
        if (e.State == DungeonRushEnemyState.Windup)
        {
            Line(draw, grip + aim * 11, 2, Bone, depth + 9);
            Box(draw, new Vector2(5, 5), Bone, depth + 10);
        }
    }

    private void Line(Vector2 a, Vector2 b, float width, Color color, int depth)
    {
        Vector2 delta = b - a;
        Box((a + b) / 2, new Vector2(delta.magnitude, width), color, depth, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }

    private void Box(Vector2 position, Vector2 size, Color color, int depth, float angle = 0)
    {
        if (used == parts.Count)
        {
            var go = new GameObject("Enemy silhouette / tell");
            go.transform.SetParent(root.transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = square;
            parts.Add(renderer);
        }
        SpriteRenderer part = parts[used++];
        part.enabled = true;
        part.color = color;
        part.sortingOrder = depth;
        part.transform.SetPositionAndRotation(position, Quaternion.Euler(0, 0, angle));
        part.transform.localScale = new Vector3(size.x, size.y, 1);
    }

    public void Dispose() => DungeonRushWorldView.DestroyOwned(root);
}

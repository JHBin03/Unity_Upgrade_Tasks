using UnityEngine;

// Both areas share one run. Only presentation and local movement change at a gate.
internal static class DungeonRushVillage
{
    public static readonly Vector2 Gate = new(650, 0);
    public static readonly Vector2 ForestGate = new(-700, 0);
    public static readonly Vector2 InnDoor = new(-240, 35);
    public static readonly Vector2 SmithDoor = new(170, 35);
    public static readonly Vector2 Guard = new(520, 65);
    public static readonly Vector2 Elder = new(-40, -120);
    public static readonly Rect[] Buildings = { new(-345, 65, 210, 145), new(65, 65, 210, 145) };
    public const float InteractionRadius = 62f;

    public static Vector2 Move(Vector2 position, Vector2 displacement, float radius)
    {
        int steps = Mathf.CeilToInt(displacement.magnitude / 8f);
        if (steps == 0) return position;
        Vector2 stride = displacement / steps;
        for (int i = 0; i < steps; i++)
        {
            Vector2 next = position + stride;
            if (CanEnter(next, radius)) position = next;
            else
            {
                Vector2 horizontal = new(next.x, position.y);
                if (CanEnter(horizontal, radius)) position = horizontal;
                Vector2 vertical = new(position.x, next.y);
                if (CanEnter(vertical, radius)) position = vertical;
            }
        }
        return position;
    }

    public static bool CanEnter(Vector2 point, float radius)
    {
        foreach (Rect building in Buildings)
            if (new Rect(building.xMin - radius, building.yMin - radius,
                building.width + radius * 2, building.height + radius * 2).Contains(point)) return false;
        return true;
    }
}

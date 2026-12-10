using UnityEngine;

internal static class DungeonRushForest
{
    internal enum PropKind { Oak, Pine, Boulder, Stones, Bush, Fern }

    internal readonly struct Prop
    {
        public readonly PropKind Kind;
        public readonly Vector2 Position;
        public readonly float Radius;
        public readonly bool Flip;

        public Prop(PropKind kind, float x, float y, float radius = 0f, bool flip = false)
        {
            Kind = kind;
            Position = new Vector2(x, y);
            Radius = radius;
            Flip = flip;
        }
    }

    public static readonly Prop[] Props =
    {
        new(PropKind.Oak, -725, 275, 19), new(PropKind.Pine, -631, 311, 16),
        new(PropKind.Oak, -526, 229, 19, true), new(PropKind.Pine, -422, 309, 16, true),
        new(PropKind.Oak, -311, 252, 19), new(PropKind.Pine, -196, 314, 16),
        new(PropKind.Oak, -58, 287, 19, true), new(PropKind.Pine, 63, 324, 16, true),
        new(PropKind.Oak, 193, 270, 19), new(PropKind.Oak, 328, 315, 19, true),
        new(PropKind.Pine, 447, 261, 16), new(PropKind.Oak, 572, 318, 19),
        new(PropKind.Pine, 704, 258, 16, true), new(PropKind.Oak, 756, 342, 19, true),

        new(PropKind.Pine, -747, 85, 16, true), new(PropKind.Oak, -627, 117, 19),
        new(PropKind.Boulder, -540, 70, 20), new(PropKind.Bush, -481, 93),
        new(PropKind.Pine, -436, 87, 16), new(PropKind.Fern, -381, 44),
        new(PropKind.Oak, -490, 140, 19, true), new(PropKind.Stones, -265, 122, 16),
        new(PropKind.Oak, -154, 84, 19), new(PropKind.Fern, -98, 53, flip: true),
        new(PropKind.Boulder, 83, 64, 20), new(PropKind.Bush, 128, 113, flip: true),
        new(PropKind.Pine, 182, 106, 16), new(PropKind.Oak, 317, 99, 19, true),
        new(PropKind.Stones, 398, 100, 16, true), new(PropKind.Fern, 446, 141),
        new(PropKind.Oak, 506, 168, 19), new(PropKind.Boulder, 620, 158, 20, true),
        new(PropKind.Bush, 663, 190), new(PropKind.Oak, 748, 152, 19),

        new(PropKind.Oak, -722, -155, 19, true), new(PropKind.Bush, -649, -171),
        new(PropKind.Stones, -602, -148, 16), new(PropKind.Pine, -541, -193, 16),
        new(PropKind.Fern, -473, -155, flip: true), new(PropKind.Oak, -428, -200, 19),
        new(PropKind.Pine, -318, -201, 16, true), new(PropKind.Bush, -264, -144),
        new(PropKind.Boulder, -206, -116, 20, true), new(PropKind.Fern, -169, -114),
        new(PropKind.Oak, -105, -169, 19, true), new(PropKind.Bush, -50, -128),
        new(PropKind.Stones, 23, -112, 16), new(PropKind.Oak, 118, -177, 19),
        new(PropKind.Fern, 186, -100), new(PropKind.Stones, 243, -124, 16, true),
        new(PropKind.Pine, 332, -153, 16), new(PropKind.Bush, 379, -114, flip: true),
        new(PropKind.Oak, 455, -132, 19, true), new(PropKind.Boulder, 544, -116, 20),
        new(PropKind.Oak, 616, -143, 19), new(PropKind.Pine, 731, -107, 16, true),

        new(PropKind.Pine, -764, -346, 16), new(PropKind.Oak, -651, -386, 19),
        new(PropKind.Oak, -528, -348, 19, true), new(PropKind.Pine, -391, -384, 16, true),
        new(PropKind.Oak, -265, -339, 19), new(PropKind.Pine, -137, -363, 16),
        new(PropKind.Oak, -14, -339, 19, true), new(PropKind.Pine, 103, -378, 16, true),
        new(PropKind.Oak, 236, -327, 19), new(PropKind.Oak, 361, -371, 19, true),
        new(PropKind.Pine, 482, -326, 16), new(PropKind.Oak, 580, -375, 19),
        new(PropKind.Pine, 692, -330, 16), new(PropKind.Oak, 771, -366, 19, true),

        new(PropKind.Bush, -575, 190, flip: true), new(PropKind.Fern, -231, 172),
        new(PropKind.Bush, -89, 202), new(PropKind.Fern, 257, 181, flip: true),
        new(PropKind.Bush, 530, 240), new(PropKind.Bush, -590, -280),
        new(PropKind.Fern, -361, -269), new(PropKind.Fern, -192, -259, flip: true),
        new(PropKind.Bush, 61, -270, flip: true), new(PropKind.Bush, 285, -245),
        new(PropKind.Fern, 528, -252), new(PropKind.Bush, 679, -236, flip: true)
    };

    public static bool IsPath(Vector2 point)
    {
        float pathY = 62f * Mathf.Sin(point.x * 0.0031f) + 20f * Mathf.Sin(point.x * 0.008f);
        float halfWidth = 60f + 45f * Mathf.Exp(-point.x * point.x / 47000f);
        bool northBranch = Mathf.Abs(point.x - DungeonRushRun.ForestRescuePoint.x) < 44 && point.y >= -80 && point.y <= 215;
        bool entranceClearing = Vector2.Distance(point, DungeonRushRun.ForestRescuePoint) < 66;
        return Mathf.Abs(point.y - pathY) < halfWidth || northBranch || entranceClearing;
    }

    public static Vector2 Move(Vector2 position, Vector2 displacement, float radius)
    {
        // Short steps keep the actor from crossing a footprint during a long frame.
        int steps = Mathf.CeilToInt(displacement.magnitude / 8f);
        if (steps == 0)
            return position;

        Vector2 stride = displacement / steps;
        for (int i = 0; i < steps; i++)
        {
            Vector2 next = position + stride;
            if (CanEnter(next, radius))
            {
                position = next;
                continue;
            }

            Vector2 sideways = new(next.x, position.y);
            if (CanEnter(sideways, radius))
                position = sideways;
            Vector2 vertical = new(position.x, next.y);
            if (CanEnter(vertical, radius))
                position = vertical;
        }

        return position;
    }

    public static Vector2 GetChaseDisplacement(Vector2 position, Vector2 target, float distance, float radius)
    {
        Vector2 direct = Vector2.MoveTowards(position, target, distance) - position;
        Vector2 direction = direct.normalized;
        float closest = Mathf.Min(Vector2.Distance(position, target), Mathf.Max(32f, distance));
        Prop? obstacle = null;
        foreach (Prop prop in Props)
        {
            if (prop.Radius == 0f)
                continue;

            Vector2 offset = prop.Position - position;
            float ahead = Vector2.Dot(offset, direction);
            float clearance = radius + prop.Radius + 5f;
            if (ahead > 0f && ahead < closest &&
                (offset - ahead * direction).sqrMagnitude < clearance * clearance)
            {
                obstacle = prop;
                closest = ahead;
            }
        }

        if (!obstacle.HasValue)
            return direct;

        Vector2 outward = (position - obstacle.Value.Position).normalized;
        Vector2 tangent = new(-outward.y, outward.x);
        if (Vector2.Dot(tangent, direction) < 0f)
            tangent = -tangent;
        return (tangent + 0.25f * outward).normalized * distance;
    }

    private static bool CanEnter(Vector2 position, float radius)
    {
        foreach (Prop prop in Props)
        {
            float clearance = radius + prop.Radius;
            if (prop.Radius > 0f && (position - prop.Position).sqrMagnitude < clearance * clearance)
                return false;
        }

        return true;
    }
}

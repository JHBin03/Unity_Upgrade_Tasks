using System.Collections.Generic;
using UnityEngine;

// A shared walkable grid avoids local steering loops between adjacent forest props.
// Routes are calculated only when disengaging (or when a hit displaces a returner).
internal static class DungeonRushNavigation
{
    private const float Cell = 20f;
    private const int Columns = 77;
    private const int Rows = 41;
    private static readonly Vector2 Origin = new(-760f, -400f);
    private static readonly bool[] Walkable = BuildGrid();

    private static Vector2 Point(int index) => Origin + new Vector2(index % Columns, index / Columns) * Cell;

    private static bool[] BuildGrid()
    {
        var cells = new bool[Columns * Rows];
        for (int i = 0; i < cells.Length; i++) cells[i] = CanTravel(Point(i), Point(i));
        return cells;
    }

    internal static bool CanTravel(Vector2 from, Vector2 to)
    {
        const float radius = DungeonRushEnemies.EnemyRadius;
        Rect floor = DungeonRushMovement.FloorBounds;
        if (to.x < floor.xMin + radius || to.x > floor.xMax - radius
            || to.y < floor.yMin + radius || to.y > floor.yMax - radius) return false;
        Vector2 segment = to - from;
        foreach (var prop in DungeonRushForest.Props)
        {
            if (prop.Radius <= 0f) continue;
            float t = segment.sqrMagnitude > 0f
                ? Mathf.Clamp01(Vector2.Dot(prop.Position - from, segment) / segment.sqrMagnitude) : 0f;
            if ((from + segment * t - prop.Position).sqrMagnitude < (prop.Radius + radius) * (prop.Radius + radius))
                return false;
        }
        return true;
    }

    private static int NearestVisible(Vector2 position)
    {
        int nearest = -1;
        float best = float.PositiveInfinity;
        for (int i = 0; i < Walkable.Length; i++)
        {
            if (!Walkable[i]) continue;
            float distance = (Point(i) - position).sqrMagnitude;
            if (distance >= best || !CanTravel(position, Point(i))) continue;
            nearest = i;
            best = distance;
        }
        return nearest;
    }

    internal static List<Vector2> FindPath(Vector2 from, Vector2 home)
    {
        if (CanTravel(from, home)) return new List<Vector2> { home };
        int start = NearestVisible(from);
        int goal = NearestVisible(home);
        var path = new List<Vector2>();
        if (start < 0 || goal < 0) return path;
        var parents = new int[Walkable.Length];
        for (int i = 0; i < parents.Length; i++) parents[i] = -1;
        var queue = new Queue<int>();
        queue.Enqueue(start);
        parents[start] = start;
        while (queue.Count > 0 && parents[goal] < 0)
        {
            int current = queue.Dequeue();
            int x = current % Columns;
            int y = current / Columns;
            Visit(x - 1, y);
            Visit(x + 1, y);
            Visit(x, y - 1);
            Visit(x, y + 1);
            void Visit(int nx, int ny)
            {
                if (nx < 0 || nx >= Columns || ny < 0 || ny >= Rows) return;
                int next = ny * Columns + nx;
                if (parents[next] >= 0 || !Walkable[next] || !CanTravel(Point(current), Point(next))) return;
                parents[next] = current;
                queue.Enqueue(next);
            }
        }
        if (parents[goal] < 0) return path;
        for (int cursor = goal; ; cursor = parents[cursor])
        {
            path.Add(Point(cursor));
            if (cursor == start) break;
        }
        path.Reverse();
        path.Add(home);
        return path;
    }

    internal static Vector2 ReturnDisplacement(DungeonRushEnemies.Enemy enemy, float distance)
    {
        if (enemy.ReturnPath == null)
        {
            enemy.ReturnPath = FindPath(enemy.Position, enemy.Home);
            enemy.ReturnWaypoint = 0;
        }
        var path = enemy.ReturnPath;
        if (path.Count == 0)
            return DungeonRushForest.GetChaseDisplacement(enemy.Position, enemy.Home, distance, DungeonRushEnemies.EnemyRadius);
        // Skip unnecessary grid corners whenever a longer clear segment is available.
        for (int i = path.Count - 1; i > enemy.ReturnWaypoint; i--)
            if (CanTravel(enemy.Position, path[i])) { enemy.ReturnWaypoint = i; break; }
        Vector2 target = path[enemy.ReturnWaypoint];
        Vector2 next = Vector2.MoveTowards(enemy.Position, target, distance);
        if ((next - target).sqrMagnitude < 0.01f && enemy.ReturnWaypoint < path.Count - 1)
            enemy.ReturnWaypoint++;
        return next - enemy.Position;
    }
}

using UnityEngine;

internal sealed partial class DungeonRushWorldView
{
    private void CreateRouteEntrances()
    {
        Entrance(DungeonRushRun.ForestRescuePoint, true);
        Entrance(DungeonRushRun.MineRescuePoint, false);
        void Entrance(Vector2 at, bool forest)
        {
            var timber = new Color32(105, 69, 39, 255);
            var accent = forest ? new Color32(123, 206, 119, 255) : new Color32(235, 176, 80, 255);
            int order = GetDepthOrder(at.y) + 10;
            Part("Entrance threshold", Vector2.down * 9, new(100, 20), new Color32(194, 169, 114, 255), -1);
            Part("Left gateway post", new(-48, 30), new(13, 82), timber);
            Part("Right gateway post", new(48, 30), new(13, 82), timber);
            Part("Gateway lintel", new(0, 68), new(116, 17), timber);
            Part("Entrance sign", new(0, 69), new(82, 10), accent, 1);
            Part("Left lantern", new(-48, 42), new(9, 16), new Color32(255, 222, 133, 255), 1);
            Part("Right lantern", new(48, 42), new(9, 16), new Color32(255, 222, 133, 255), 1);
            Part(forest ? "Forest scout cloak" : "Mine rescue leader coat", new(-38, -15), new(24, 34), accent, 2);
            Part("Rendezvous face", new(-38, 10), new(18, 18), new Color32(239, 200, 158, 255), 3);
            Part("Rendezvous hood", new(-38, 21), new(23, 10), timber, 4);
            Part("Rendezvous staff", new(-56, -4), new(4, 60), timber, 3);
            void Part(string name, Vector2 offset, Vector2 size, Color color, int layer = 0)
            {
                var r = CreateRenderer((forest ? "Forest " : "Mine ") + name, squareSprite, color, order + layer);
                r.transform.SetParent(forestRoot.transform, false); r.transform.position = at + offset; r.transform.localScale = size;
            }
        }
    }
}

public sealed partial class DungeonRush
{
    private bool routeGuideVisible = true;
    private void DrawRescueGuide(Vector3 offset, float scale)
    {
        if (!routeGuideVisible || run.Route == RescueRoute.None || run.MenuOpen || run.InventoryOpen || run.JournalOpen || run.DialogueOpen || run.ServiceOpen || run.Health <= 0) return;
        Vector2 target = run.RescueDestination;
        Vector3 screen = gameCamera.WorldToScreenPoint(target + Vector2.up * 102);
        Vector2 point = new((screen.x - offset.x) / scale, (Screen.height - screen.y - offset.y) / scale);
        Vector2 delta = target - run.PlayerPosition;
        string arrow = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? delta.x > 0 ? ">" : "<" : delta.y > 0 ? "↑" : "↓";
        string name = run.Route == RescueRoute.Forest ? "잎그늘 마을 · 북쪽 입구" : "철등 마을 · 동쪽 입구";
        string action = delta.magnitude <= DungeonRushVillage.InteractionRadius ? run.RescueArrived ? "E: 마을로 들어가기" : "E: 정찰대와 합류" : arrow + " " + name;
        // One compact marker stays on the viewport edge when the actual entrance is off-screen.
        float x = Mathf.Clamp(point.x - 112, 12, 564), y = Mathf.Clamp(point.y - 14, 74, 340);
        GUI.Box(new Rect(x, y, 224, 28), action, new GUIStyle(GUI.skin.box) { fontSize = 12 });
    }
}

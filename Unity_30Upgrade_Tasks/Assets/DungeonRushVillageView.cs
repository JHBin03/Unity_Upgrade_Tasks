using UnityEngine;

internal sealed partial class DungeonRushWorldView
{
    private readonly GameObject forestRoot = new("Forest area");
    private readonly GameObject villageRoot = new("Oakrest village area");

    private void VillageBox(string name, Vector2 position, Vector2 size, Color color, int order, float angle = 0)
    {
        var view = CreateRenderer(name, squareSprite, color, order);
        view.transform.SetParent(villageRoot.transform, false);
        view.transform.position = position;
        view.transform.localScale = size;
        view.transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    private void CreateVillage()
    {
        Color grass = new Color32(77, 107, 65, 255);
        Color path = new Color32(177, 151, 107, 255);
        Color timber = new Color32(73, 49, 39, 255);
        VillageBox("Village meadow", Vector2.zero, new(1600, 900), grass, -10000);
        VillageBox("East road", new(0, -25), new(1500, 90), path, -9999);
        VillageBox("Village square", new(-30, -60), new(320, 240), path, -9999);
        for (int i = 0; i < 25; i++)
        {
            float x = -740 + i * 60;
            foreach (float y in new[] { -290f, 300f })
            {
                VillageBox("Fence post", new(x, y), new(9, 36), timber, GetDepthOrder(y));
                if (i < 24) VillageBox("Fence rail", new(x + 30, y + 6), new(60, 7), timber, GetDepthOrder(y));
            }
        }
        Building("Inn", -240, new Color32(158, 63, 48, 255));
        Building("Blacksmith", 170, new Color32(61, 83, 108, 255));
        VillageBox("Anvil base", new(235, 26), new(18, 20), timber, -400);
        VillageBox("Anvil", new(235, 40), new(38, 12), new Color32(46, 52, 60, 255), -399);
        VillageBox("Forge", new(285, 95), new(35, 42), timber, -402);
        VillageBox("Forge fire", new(285, 98), new(22, 22), new Color32(255, 163, 50, 255), -401);
        Vector2 guard = DungeonRushVillage.Guard;
        int depth = GetDepthOrder(guard.y);
        VillageBox("Guard shadow", guard, new(32, 9), new Color(0, 0, 0, .25f), depth);
        VillageBox("Guard boots", guard + new Vector2(0, 9), new(20, 18), timber, depth + 1);
        VillageBox("Guard blue tunic", guard + new Vector2(0, 27), new(26, 28), new Color32(61, 103, 167, 255), depth + 2);
        VillageBox("Guard face", guard + new Vector2(0, 49), new(19, 17), new Color32(232, 191, 139, 255), depth + 3);
        VillageBox("Guard helmet", guard + new Vector2(0, 59), new(26, 12), Color.gray, depth + 4);
        VillageBox("Guard spear", guard + new Vector2(23, 35), new(4, 72), timber, depth + 5);
        VillageBox("Spear tip", guard + new Vector2(23, 74), new(9, 15), Color.gray, depth + 6);
        foreach (float y in new[] { -62f, 62f })
            VillageBox("East gate post", new(650, y + 35), new(18, 90), timber, GetDepthOrder(y));
        VillageBox("Gate lintel", new(650, 106), new(110, 15), timber, -1000);

        void Building(string name, float x, Color roof)
        {
            VillageBox(name + " shadow", new(x + 8, 105), new(230, 115), new Color(0, 0, 0, .25f), -900);
            VillageBox(name + " walls", new(x, 133), new(210, 135), new Color32(218, 190, 142, 255), -800);
            VillageBox(name + " beam", new(x, 78), new(210, 15), timber, -799);
            VillageBox(name + " roof", new(x, 220), new(240, 65), roof, -798);
            VillageBox(name + " roof trim", new(x, 190), new(250, 10), timber, -797);
            VillageBox(name + " doorway", new(x, 95), new(38, 60), timber, -796);
            foreach (float side in new[] { -65f, 65f })
            {
                VillageBox(name + " window frame", new(x + side, 142), new(34, 34), timber, -796);
                VillageBox(name + " warm window", new(x + side, 142), new(24, 24), new Color32(248, 210, 119, 255), -795);
            }
        }
    }
}

public sealed partial class DungeonRush
{
    private void DrawAreaHUD(Vector3 offset, float scale, float width, float height)
    {
        if (run.InCitadel)
        {
            Label(DungeonRushRun.CitadelExit + Vector2.up * 60, "< 구한 마을로 돌아가기 [E]", 220);
        }
        else if (run.InMine)
        {
            foreach (var marker in run.MineMarkers) Label(marker.position, marker.text, 200);
        }
        else if (run.InGrove)
        {
            foreach (var marker in run.GroveMarkers) Label(marker.position, marker.text, 200);
        }
        else if (run.InVillage)
        {
            Label(DungeonRushVillage.InnDoor, "여관");
            Label(DungeonRushVillage.SmithDoor, "대장간");
            Label(DungeonRushVillage.Guard + Vector2.down * 22, "경비병");
            Label(DungeonRushVillage.Elder + Vector2.down * 22, "촌장 에단 [E]");
            Label(DungeonRushVillage.Gate + Vector2.down * 70, "숲길 >");
        }
        else
        {
            Label(DungeonRushVillage.ForestGate + Vector2.up * 55, "< 마을 [E]");
            if (run.Route != RescueRoute.Forest) Label(DungeonRushRun.ForestRescuePoint, "잎그늘 마을 · 북쪽 입구", 200);
            DrawRescueGuide(offset, scale);
            if (run.MessengerQuest == MessengerQuestStage.SearchTrail) Label(DungeonRushRun.FirstTrace, "! 찢어진 망토 [E]");
            if (run.MessengerQuest == MessengerQuestStage.FollowTrail) Label(DungeonRushRun.SecondTrace, "! 발자국 [E]");
            if (run.MessengerQuest >= MessengerQuestStage.FindCourier) Label(DungeonRushRun.Courier + Vector2.down * 24, "전령 루카 [E]");
        }
        if (run.AtCitadelApproach) Label(DungeonRushRun.CitadelGate + Vector2.up * 55, run.RescuedVillage ? "최후의 성채 > [E]" : "성채 길 · 지역 보스 처치 필요", 230);
        if (!run.InventoryOpen && !run.ServiceOpen && !run.DialogueOpen && !run.JournalOpen)
        {
            if (run.InteractionHint.Length > 0) GUI.Box(new Rect(125, 380, 550, 26), run.InteractionHint);

        }
        void Label(Vector2 position, string text, float labelWidth = 130)
        {
            if (Vector2.Distance(position, run.PlayerPosition) > 180f) return;
            Vector3 screen = gameCamera.WorldToScreenPoint(position);
            Vector2 point = new((screen.x - offset.x) / scale, (Screen.height - screen.y - offset.y) / scale);
            if (screen.z > 0 && point.x > 0 && point.x < width && point.y > 62 && point.y < height - 40)
                GUI.Label(new Rect(Mathf.Clamp(point.x - labelWidth / 2, 8, width - labelWidth - 8), point.y - 12, labelWidth, 24), text, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 11 });
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

internal sealed partial class DungeonRushWorldView
{
    private readonly GameObject[] mineRoots = { new("Ironlamp mining village"), new("Collapsed tunnels"), new("Ore golem depths") };
    private readonly List<SpriteRenderer>[] minerViews = { new(), new(), new() };
    private readonly List<SpriteRenderer>[] partViews = { new(), new(), new() };
    private readonly List<SpriteRenderer> restoredMine = new();
    private SpriteRenderer liftLamp;
    private SpriteRenderer MinePiece(int area, string name, Vector2 at, Vector2 size, Color color, int order = -5000, bool round = false, float angle = 0)
    {
        var part = CreateRenderer(name, round ? groveDisc : squareSprite, color, order);
        part.transform.SetParent(mineRoots[area].transform, false);
        part.transform.position = at; part.transform.localScale = size; part.transform.rotation = Quaternion.Euler(0, 0, angle);
        return part;
    }
    private void CreateMineViews()
    {
        Color stone = new Color32(74, 80, 91, 255), timber = new Color32(105, 71, 48, 255), ore = new Color32(67, 207, 230, 255), lamp = new Color32(255, 202, 100, 255);
        for (int area = 0; area < 3; area++)
        {
            mineRoots[area].transform.SetParent(root.transform, false);
            MinePiece(area, "Rock floor", Vector2.zero, new(1600, 900), area == 0 ? new Color32(97, 88, 76, 255) : new Color32(30, 36, 47, 255), -10000);
            MinePiece(area, "Walkable tunnel", new(0, -15), new(1500, 260), area == 0 ? new Color32(131, 116, 90, 255) : new Color32(60, 62, 68, 255), -9999);
            for (int i = 0; i < 90; i++)
            {
                Vector2 at = new(-750 + i * 137 % 1500, -400 + i * 193 % 800);
                if (Mathf.Abs(at.y) < 230) continue;
                MinePiece(area, "Jagged rock wall", at, new(60 + i % 4 * 17, 45 + i % 5 * 14), i % 2 == 0 ? stone : new Color32(52, 57, 68, 255), -9900, true, i * 31);
                if (i % 6 == 0) MinePiece(area, "Ore vein", at + Vector2.up * 18, new(12, 28), ore, -9899, false, 24);
            }
            for (int i = 0; i < 28; i++) MinePiece(area, "Rail sleeper", new(-700 + i * 50, -20), new(12, 70), timber, -9800);
            foreach (float y in new[] { -42f, 2f }) MinePiece(area, "Steel track", new(0, y), new(1450, 5), new Color32(151, 153, 153, 255), -9799);
            foreach (float x in new[] { -570f, -230f, 230f, 570f })
            {
                foreach (float y in new[] { -245f, 245f })
                {
                    MinePiece(area, "Lantern glow", new(x, y), new(130, 100), new Color(1, .65f, .2f, .09f), -9700, true);
                    MinePiece(area, "Lantern post", new(x, y), new(10, 53), timber, -9699);
                    MinePiece(area, "Lantern", new(x, y + 27), new(20, 24), lamp, -9698);
                }
            }
        }
        foreach (Rect house in DungeonRushRun.MineHouses)
        {
            MinePiece(0, "Miner cottage", house.center, house.size, timber, -5000);
            MinePiece(0, "Slate roof", house.center + Vector2.up * house.height * .5f, new(house.width + 24, 50), stone, -4999);
            MinePiece(0, "Door", new(house.center.x, house.yMin + 28), new(33, 56), new Color32(38, 35, 35, 255), -4998);
            foreach (float side in new[] { -1f, 1f }) MinePiece(0, "Warm cottage window", house.center + new Vector2(side * 53, 5), new(24, 26), lamp, -4998);
        }
        MinePiece(0, "Mine mouth shadow", new(690, 20), new(160, 190), new Color32(14, 18, 25, 255), -4000, true);
        foreach (float x in new[] { 620f, 760f }) MinePiece(0, "Mine entrance beam", new(x, 30), new(20, 170), timber, -3999);
        MinePiece(0, "Mine entrance lintel", new(690, 115), new(170, 23), timber, -3998);
        Person(0, DungeonRushRun.MineForeman, null);
        // Supply crates, coal cart, and a warning barricade at the abandoned entrance.
        for (int i = 0; i < 3; i++)
        {
            MinePiece(0, "Supply crate", new(-560 + i * 48, -175), new(40, 38), timber, 2000);
            MinePiece(0, "Crate brace", new(-560 + i * 48, -175), new(45, 5), lamp, 2001, false, 40);
        }
        MinePiece(0, "Coal cart", new(330, -25), new(70, 42), stone, 1000);
        foreach (float x in new[] { 309f, 351f }) MinePiece(0, "Cart wheel", new(x, -51), new(18, 18), Color.black, 1001, true);
        for (int i = 0; i < 3; i++)
        {
            var at = DungeonRushRun.TrappedMiners[i];
            for (int r = 0; r < 5; r++) minerViews[i].Add(MinePiece(1, "Collapsed rubble", at + new Vector2(-40 + r * 20, -9), new(27, 26 + r % 2 * 10), stone, GetDepthOrder(at.y) + 8, true));
            Person(1, at, minerViews[i]);
            var part = DungeonRushRun.LiftParts[i];
            partViews[i].Add(MinePiece(1, "Part glow", part, new(75, 48), new Color(.1f, .8f, 1, .2f), -9600, true));
            if (i == 0)
            {
                for (int a = 0; a < 8; a++) partViews[i].Add(MinePiece(1, "Gear teeth", part, new(42, 9), lamp, 3000, false, a * 45));
                partViews[i].Add(MinePiece(1, "Gear hub", part, new(20, 20), stone, 3001, true));
            }
            else if (i == 1)
            {
                partViews[i].Add(MinePiece(1, "Cable coil", part, new(42, 33), Color.gray, 3000, true));
                partViews[i].Add(MinePiece(1, "Coil hollow", part, new(23, 17), new Color32(60, 62, 68, 255), 3001, true));
            }
            else partViews[i].Add(MinePiece(1, "Power crystal", part, new(23, 42), ore, 3000, false, 25));
        }
        foreach (int area in new[] { 1, 2 })
        {
            float x = area == 1 ? 690 : -690;
            MinePiece(area, "Lift shaft", new(x, 0), new(120, 150), new Color32(10, 13, 21, 255), -4500);
            for (int i = -2; i <= 2; i++) MinePiece(area, "Lift platform planks", new(x, i * 15), new(108, 12), timber, -4499);
            foreach (float side in new[] { -1f, 1f }) MinePiece(area, "Lift cable", new(x + side * 50, 100), new(5, 150), Color.gray, -4498);
            var light = MinePiece(area, "Lift signal", new(x, 190), new(22, 22), Color.red, -4497, true);
            if (area == 1) liftLamp = light;
        }
        Vector2 golem = new(180, 65);
        MinePiece(2, "Golem arena", new(180, 0), new(730, 480), new Color32(53, 66, 79, 255), -9800, true);
        MinePiece(2, "Golem shadow", golem, new(230, 70), new Color(0, 0, 0, .35f), -4000, true);
        foreach (float side in new[] { -1f, 1f })
        {
            MinePiece(2, "Golem leg", golem + new Vector2(side * 43, 25), new(55, 78), stone, -3999, true);
            MinePiece(2, "Golem arm", golem + new Vector2(side * 96, 90), new(64, 112), stone, -3998, true, side * 18);
            MinePiece(2, "Shoulder crystal", golem + new Vector2(side * 87, 150), new(26, 59), ore, -3997, false, side * 30);
        }
        MinePiece(2, "Golem body", golem + Vector2.up * 102, new(135, 145), stone, -3996, true);
        MinePiece(2, "Golem head", golem + Vector2.up * 197, new(93, 80), stone, -3995, true);
        MinePiece(2, "Ore heart", golem + Vector2.up * 102, new(36, 54), ore, -3994, false, 25);
        foreach (float side in new[] { -1f, 1f }) MinePiece(2, "Golem eye", golem + new Vector2(side * 22, 200), new(16, 9), lamp, -3994);
        CreateGolemViews();
        for (int i = 0; i < 3; i++) Person(0, new Vector2(-330 + i * 250, -175), restoredMine);
        for (int i = 0; i < 5; i++)
            restoredMine.Add(MinePiece(0, "Restored entrance lamp", new(610 + i * 40, 140), new(18, 22), lamp, 2100, true));
        restoredMine.Add(MinePiece(0, "Reopened mine banner", new(680, 180), new(180, 24), Color.green, 2100));
        void Person(int area, Vector2 at, List<SpriteRenderer> list)
        {
            int d = GetDepthOrder(at.y);
            var body = MinePiece(area, "Miner overalls", at + Vector2.up * 20, new(28, 36), new Color32(154, 107, 65, 255), d + 1);
            var face = MinePiece(area, "Miner face", at + Vector2.up * 46, new(22, 21), new Color32(232, 188, 142, 255), d + 2, true);
            var hat = MinePiece(area, "Safety helmet", at + Vector2.up * 58, new(31, 15), lamp, d + 3, true);
            var light = MinePiece(area, "Head lamp", at + new Vector2(0, 58), new(9, 9), Color.white, d + 4, true);
            if (list != null) { list.Add(body); list.Add(face); list.Add(hat); list.Add(light); }
        }
    }
    private void DrawMineViews(DungeonRushRun run)
    {
        for (int i = 0; i < 3; i++)
        {
            mineRoots[i].SetActive((int)run.Mine == i + 1);
            foreach (var piece in minerViews[i]) piece.enabled = (run.MinersRescued & (1 << i)) == 0;
            foreach (var piece in partViews[i]) piece.enabled = (run.MineParts & (1 << i)) == 0;
        }
        foreach (var piece in restoredMine) piece.enabled = run.MineRewardClaimed;
        DrawGolemViews(run);
        liftLamp.color = run.LiftRepaired ? Color.green : Color.red;
    }
}

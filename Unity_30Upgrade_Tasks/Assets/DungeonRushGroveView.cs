using UnityEngine;

internal sealed partial class DungeonRushWorldView
{
    private readonly GameObject[] groveRoots = { new("Leafshade village"), new("Corrupted forest"), new("Guardian boss clearing") };
    private readonly System.Collections.Generic.List<SpriteRenderer> restoredForest = new();
    private readonly System.Collections.Generic.List<SpriteRenderer> forestRecoveryPieces = new();
    private Sprite groveDisc;
    private SpriteRenderer rootSeal;
    private readonly SpriteRenderer[] clueLights = new SpriteRenderer[3];

    private SpriteRenderer GrovePiece(int area, string name, Vector2 at, Vector2 size, Color color, int order, bool round = false, float angle = 0)
    {
        var part = CreateRenderer(name, round ? groveDisc : squareSprite, color, order);
        part.transform.SetParent(groveRoots[area].transform, false);
        part.transform.position = at; part.transform.localScale = size;
        part.transform.rotation = Quaternion.Euler(0, 0, angle);
        return part;
    }
    private void CreateGroveViews()
    {
        var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var pixels = new Color32[4096];
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            pixels[y * 64 + x] = new Color32(255, 255, 255, (byte)((new Vector2(x - 31.5f, y - 31.5f)).sqrMagnitude < 1000 ? 255 : 0));
        texture.SetPixels32(pixels); texture.Apply();
        groveDisc = Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64);
        forestAssets.Add(texture); forestAssets.Add(groveDisc);
        Color bark = new Color32(79, 57, 47, 255), moss = new Color32(72, 117, 69, 255);
        for (int area = 0; area < 3; area++)
        {
            groveRoots[area].transform.SetParent(root.transform, false);
            GrovePiece(area, "Ground", Vector2.zero, new(1600, 900), area == 0 ? new Color32(47, 82, 60, 255) : new Color32(34, 40, 49, 255), -10000);
            GrovePiece(area, "Winding road", new(0, -10), new(1470, 110), area == 0 ? new Color32(158, 145, 103, 255) : new Color32(76, 64, 79, 255), -9999);
            GrovePiece(area, "Open glade", new(0, -10), new(520, 330), area == 0 ? new Color32(158, 145, 103, 255) : new Color32(76, 64, 79, 255), -9999, true);
            for (int i = 0; i < 160; i++)
            {
                float x = -760 + (i * 157 % 1500), y = -400 + (i * 113 % 800);
                if (Mathf.Abs(y) < 90) continue;
                GrovePiece(area, "Grass / fallen leaves", new(x, y), new(5 + i % 6, 3), area == 0 ? moss : new Color32(84, 66, 93, 255), -9998, true);
            }
            for (int i = 0; i < 24; i++)
            {
                float x = -755 + i % 12 * 137, y = i < 12 ? 330 : -340;
                Tree(area, new(x, y), area == 0 ? moss : new Color32(56, 50, 68, 255), .85f);
            }
            foreach (float x in new[] { -690f, 690f })
            {
                GrovePiece(area, "Gate stone", new(x, -61), new(20, 50), bark, 1000);
                GrovePiece(area, "Gate stone", new(x, 61), new(20, 50), bark, -1000);
                GrovePiece(area, "Gate rune", new(x, -40), new(9, 15), new Color32(130, 218, 173, 255), 1001);
            }
        }
        // The great tree rises behind the homes. Broad roots hold the settlement.
        GrovePiece(0, "Great tree shadow", new(0, 140), new(560, 180), new Color(0, 0, 0, .2f), -9997, true);
        for (int i = -2; i <= 2; i++)
            GrovePiece(0, "Great tree roots", new(i * 55, 140), new(160, 24), bark, -3000, false, i * 23);
        GrovePiece(0, "Ancient trunk", new(0, 260), new(125, 255), bark, -4000);
        GrovePiece(0, "Trunk light", new(-22, 260), new(18, 240), new Color32(116, 90, 56, 255), -3999);
        for (int i = -2; i <= 2; i++)
            GrovePiece(0, "Great canopy", new(i * 135, 375 + (i % 2) * 25), new(330, 190), i % 2 == 0 ? new Color32(62, 114, 72, 255) : new Color32(78, 134, 76, 255), -3900 + i, true);
        foreach (Rect home in DungeonRushRun.GroveHouses)
        {
            Vector2 at = home.center;
            GrovePiece(0, "Root house shadow", at + new Vector2(10, -40), home.size + new Vector2(20, -50), new Color(0, 0, 0, .22f), -3500, true);
            GrovePiece(0, "Root house wall", at, home.size, new Color32(166, 136, 87, 255), -3400);
            GrovePiece(0, "Moss roof", at + Vector2.up * home.height * .5f, new(home.width + 30, 75), new Color32(89, 123, 73, 255), -3399, true);
            GrovePiece(0, "House door", new(at.x, home.yMin + 22), new(32, 46), bark, -3398);
            foreach (float side in new[] { -1f, 1f })
                GrovePiece(0, "Warm window", at + new Vector2(side * home.width * .3f, 0), new(20, 25), new Color32(255, 216, 131, 255), -3398);
        }
        GrovePiece(0, "Sprout keeper", DungeonRushRun.SproutKeeper + Vector2.up * 16, new(24, 38), new Color32(231, 190, 116, 255), 3000);
        GrovePiece(0, "Sprout keeper face", DungeonRushRun.SproutKeeper + Vector2.up * 43, new(19, 19), new Color32(234, 193, 150, 255), 3001, true);
        GrovePiece(0, "Sprout keeper hat", DungeonRushRun.SproutKeeper + Vector2.up * 55, new(34, 9), new Color32(83, 144, 80, 255), 3002, true);
        GrovePiece(0, "Sprout stem", DungeonRushRun.Sprout + Vector2.up * 12, new(6, 30), Color.green, 3000);
        GrovePiece(0, "Sprout leaves", DungeonRushRun.Sprout + new Vector2(6, 24), new(29, 12), Color.green, 3001, true, 25);
        Vector2 resident = DungeonRushRun.GroveResident;
        int depth = GetDepthOrder(resident.y);
        GrovePiece(0, "Lia shadow", resident, new(33, 10), new Color(0, 0, 0, .3f), depth, true);
        GrovePiece(0, "Lia robe", resident + Vector2.up * 20, new(27, 37), new Color32(194, 156, 86, 255), depth + 1);
        GrovePiece(0, "Lia face", resident + Vector2.up * 46, new(20, 20), new Color32(234, 193, 150, 255), depth + 2, true);
        GrovePiece(0, "Lia hood", resident + Vector2.up * 57, new(30, 13), moss, depth + 3, true);
        // Pollution intensifies toward the eastern root gate.
        for (int i = 0; i < 20; i++)
        {
            Vector2 at = new(-580 + i * 65, (i % 2 == 0 ? 1 : -1) * (120 + i % 4 * 28));
            GrovePiece(1, "Black sap pool", at, new(95 + i % 4 * 16, 45), new Color32(52, 27, 65, 255), -9997, true);
            GrovePiece(1, "Violet spores", at + new Vector2(15, 12), new(5, 7), new Color32(186, 108, 215, 255), -9996, true);
        }
        for (int i = 0; i < 6; i++) Tree(1, new(-560 + i * 220, i % 2 == 0 ? 180 : -190), new Color32(66, 49, 73, 255), 1.1f);
        Vector2[] clues = { DungeonRushRun.HerbBasket, DungeonRushRun.CorruptSap, DungeonRushRun.HerbJournal };
        for (int i = 0; i < 3; i++)
            clueLights[i] = GrovePiece(1, "Clue halo", clues[i], new(76, 42), new Color(1, .8f, .3f, .3f), -9995, true);
        GrovePiece(1, "Herb basket", clues[0], new(35, 22), new Color32(169, 123, 73, 255), 1200);
        for (int i = 0; i < 4; i++) GrovePiece(1, "Dried herbs", clues[0] + new Vector2(-12 + i * 8, 14), new(6, 20), moss, 1201, false, i * 12);
        GrovePiece(1, "Sap clue", clues[1], new(50, 30), new Color32(140, 66, 168, 255), 100, true);
        GrovePiece(1, "Herbalist journal", clues[2], new(29, 22), new Color32(243, 223, 172, 255), 1000, false, -14);
        GrovePiece(1, "Journal writing", clues[2], new(16, 3), bark, 1001, false, -14);
        rootSeal = GrovePiece(1, "Sealed root passage", new(690, 0), new(35, 115), bark, 1500, false, 20);
        // The guardian occupies the far side of a large, ringed boss glade.
        GrovePiece(2, "Boss glade rim", new(150, 0), new(720, 530), new Color32(92, 78, 96, 255), -9996, true);
        GrovePiece(2, "Boss glade floor", new(150, 0), new(650, 470), new Color32(61, 53, 66, 255), -9995, true);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI / 6;
            GrovePiece(2, "Ancient standing stone", new(150 + Mathf.Cos(a) * 330, Mathf.Sin(a) * 240), new(22, 35), new Color32(132, 136, 131, 255), -9994, true);
        }
        Vector2 guardian = new(150, 80);
        for (int i = -2; i <= 2; i++)
            GrovePiece(2, "Corrupted guardian root", guardian + new Vector2(i * 45, -20), new(190, 23), bark, -1400, false, i * 19);
        GrovePiece(2, "Guardian trunk", guardian + Vector2.up * 80, new(135, 195), bark, -1300);
        for (int i = -2; i <= 2; i++)
        {
            GrovePiece(2, "Guardian branch", guardian + new Vector2(i * 55, 170), new(25, 160), bark, -1300, false, i * -24);
            GrovePiece(2, "Dying guardian crown", guardian + new Vector2(i * 67, 240 - Mathf.Abs(i) * 22), new(150, 100), new Color32(79, 57, 91, 255), -1299, true);
        }
        foreach (float side in new[] { -1f, 1f })
            GrovePiece(2, "Guardian glowing eye", guardian + new Vector2(side * 27, 105), new(19, 10), new Color32(226, 123, 241, 255), -1298, false, side * -17);
        GrovePiece(2, "Guardian sap heart", guardian + Vector2.up * 50, new(30, 44), new Color32(153, 64, 171, 255), -1298, true);
        CreateGuardianViews();
        for (int i = 0; i < 3; i++)
        {
            Vector2 at = new(-310 + i * 260, -190);
            var body = GrovePiece(0, "Returned forest resident", at + Vector2.up * 20, new(24, 36), moss, 2200);
            var face = GrovePiece(0, "Returned forest resident face", at + Vector2.up * 46, new(20, 20), new Color32(234, 193, 150, 255), 2201, true);
            restoredForest.Add(body); restoredForest.Add(face);
        }
        for (int i = 0; i < 24; i++)
            restoredForest.Add(GrovePiece(0, "Restored flower garden", new(-580 + i * 50, -245 + i % 2 * 24), new(12, 12), i % 2 == 0 ? Color.yellow : Color.white, -9990, true));

        foreach (var area in groveRoots)
        foreach (var part in area.GetComponentsInChildren<SpriteRenderer>(true))
            if (part.name == "Black sap pool" || part.name == "Violet spores" || part.name == "Tree crown" || part.name == "Dying guardian crown") forestRecoveryPieces.Add(part);

        void Tree(int area, Vector2 at, Color leaves, float scale)
        {
            int d = GetDepthOrder(at.y);
            GrovePiece(area, "Tree shadow", at, new Vector2(90, 28) * scale, new Color(0, 0, 0, .2f), -9997, true);
            GrovePiece(area, "Tree trunk", at + Vector2.up * 37 * scale, new Vector2(20, 85) * scale, bark, d);
            GrovePiece(area, "Tree crown", at + Vector2.up * 95 * scale, new Vector2(115, 95) * scale, leaves, d + 1, true);
        }
    }
    private void DrawGroveViews(DungeonRushRun run)
    {
        DrawGuardianViews(run);
        foreach (var part in restoredForest) part.enabled = run.ForestRewardClaimed;
        foreach (var part in forestRecoveryPieces)
        {
            if (part.name == "Black sap pool" || part.name == "Violet spores") part.enabled = !run.ForestRewardClaimed;
            if (part.name == "Tree crown" || part.name == "Dying guardian crown")
                part.color = run.ForestRewardClaimed ? new Color32(78, 145, 78, 255) : part.transform.parent == groveRoots[0].transform ? new Color32(72, 117, 69, 255) : new Color32(66, 49, 73, 255);
        }
        for (int i = 0; i < groveRoots.Length; i++) groveRoots[i].SetActive((int)run.Grove == i + 1);
        rootSeal.enabled = run.HerbQuest < HerbQuestStage.Guardian;
        for (int i = 0; i < clueLights.Length; i++)
            clueLights[i].color = (int)run.HerbQuest == i + 1 ? new Color(1, .82f, .25f, .65f) : new Color(.5f, .4f, .5f, .15f);
    }
}

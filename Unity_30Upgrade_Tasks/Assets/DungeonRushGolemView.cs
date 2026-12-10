using System.Collections.Generic;
using UnityEngine;

internal sealed partial class DungeonRushWorldView
{
    private Transform golemModel;
    private readonly List<SpriteRenderer> golemPieces = new();
    private SpriteRenderer golemCore, golemWave, golemWarning, golemCharge, golemHealth;
    private void CreateGolemViews()
    {
        golemModel = new GameObject("Moving ore golem").transform;
        golemModel.SetParent(mineRoots[2].transform, false); golemModel.position = DungeonRushGolem.Spawn;
        foreach (var piece in mineRoots[2].GetComponentsInChildren<SpriteRenderer>())
        {
            string n = piece.name;
            if (!(n.StartsWith("Golem ") && n != "Golem arena") && n != "Ore heart" && n != "Shoulder crystal") continue;
            piece.transform.SetParent(golemModel, true); golemPieces.Add(piece);
            if (n == "Ore heart") golemCore = piece;
        }
        foreach (Vector2 at in DungeonRushGolem.Pillars)
        {
            MinePiece(2, "Charge pillar base", at, new(64, 64), new Color(.32f, .35f, .4f), -1300, true);
            MinePiece(2, "Charge pillar shaft", at + Vector2.up * 30, new(48, 88), new Color(.52f, .55f, .59f), -1299);
            MinePiece(2, "Charge pillar cap", at + Vector2.up * 75, new(66, 22), new Color(.7f, .73f, .76f), -1298, true);
        }
        var texture = new Texture2D(256, 256, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var pixels = new Color[256 * 256];
        for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
        { float r = new Vector2(x - 127.5f, y - 127.5f).magnitude; pixels[y * 256 + x] = new Color(1, 1, 1, r > 116 && r < 126 ? 1 : 0); }
        texture.SetPixels(pixels); texture.Apply();
        var ring = Sprite.Create(texture, new Rect(0, 0, 256, 256), new Vector2(.5f, .5f), 256);
        forestAssets.Add(texture); forestAssets.Add(ring);
        golemWave = MinePiece(2, "Expanding damaging shockwave", Vector2.zero, Vector2.one, new Color(1, .4f, .12f), -1250);
        golemWave.sprite = ring;
        rewardWave = CreateRenderer("Player hammer shockwave", ring, Color.cyan, 3000);
        rewardWave.transform.SetParent(root.transform, false);
        golemWarning = MinePiece(2, "Shockwave warning range", Vector2.zero, Vector2.one * 680, new Color(1, .7f, .15f, .18f), -1400, true);
        golemCharge = MinePiece(2, "Fixed charge lane", Vector2.zero, new(713, 188), new Color(1, .6f, .1f, .3f), -1390);
        MinePiece(2, "Golem health background", new(180, 397), new(250, 14), Color.black, 5000);
        golemHealth = MinePiece(2, "Golem health bar", new(180, 397), new(250, 10), Color.cyan, 5001);
    }
    private void DrawGolemViews(DungeonRushRun run)
    {
        var boss = run.Golem;
        golemModel.position = boss.Position;
        golemModel.localScale = new Vector3(1, boss.Weak ? .76f : 1, 1);
        foreach (var part in golemPieces)
        {
            part.enabled = !boss.Defeated;
            if (part.name == "Golem body") part.color = boss.Body.HitFlash > 0 ? Color.white : boss.Weak ? new Color(.32f, .4f, .5f) : new Color(.29f, .31f, .36f);
        }
        golemCore.color = boss.Body.HitFlash > 0 ? Color.white : boss.Weak ? new Color(.4f, 1, 1) : boss.Enraged ? new Color(1, .25f, .12f) : new Color(.2f, .6f, .7f);
        golemCore.transform.localScale = boss.Weak ? new Vector3(64, 80, 1) : new Vector3(36, 54, 1);
        golemWarning.enabled = boss.Phase == GolemPhase.ShockWarning;
        golemWarning.transform.position = boss.Origin;
        golemWave.enabled = boss.Phase == GolemPhase.Shockwave;
        golemWave.transform.position = boss.Origin;
        golemWave.transform.localScale = Vector2.one * Mathf.Max(4, boss.WaveRadius * 2 * 256 / 252);
        golemCharge.enabled = boss.Phase == GolemPhase.ChargeWarning || boss.Phase == GolemPhase.Charging;
        golemCharge.transform.position = boss.Origin + boss.Aim * 356.5f;
        golemCharge.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(boss.Aim.y, boss.Aim.x) * Mathf.Rad2Deg);
        float fraction = boss.Health / (float)DungeonRushGolem.MaxHealth;
        golemHealth.transform.localScale = new Vector2(250 * fraction, 10);
        golemHealth.transform.position = new Vector2(55 + 125 * fraction, 397);
        golemHealth.color = boss.Enraged ? new Color(1, .25f, .12f) : Color.cyan;
    }
}

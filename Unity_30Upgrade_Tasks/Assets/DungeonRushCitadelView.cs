using UnityEngine;

internal sealed partial class DungeonRushWorldView
{
    private readonly GameObject citadelRoot = new("Last citadel");
    private SpriteRenderer finalBody, finalSword, finalSlash, finalBlast;
    private SpriteRenderer CitadelPiece(string name, Vector2 at, Vector2 size, Color color, int order, Sprite sprite = null)
    {
        var piece = CreateRenderer(name, sprite != null ? sprite : squareSprite, color, order);
        piece.transform.SetParent(citadelRoot.transform, false); piece.transform.position = at; piece.transform.localScale = size;
        return piece;
    }
    private void CreateCitadelViews()
    {
        citadelRoot.transform.SetParent(root.transform, false);
        CitadelPiece("Obsidian floor", Vector2.zero, new(1600, 900), new Color32(31, 32, 46, 255), -10000);
        for (int x = -7; x <= 7; x++) for (int y = -4; y <= 4; y++)
            CitadelPiece("Stone tile", new(x * 105, y * 100), new(100, 95), new Color32((byte)(48 + (x + y + 12) % 2 * 6), 48, 64, 255), -9999);
        CitadelPiece("Royal carpet", new(0, 0), new(1480, 150), new Color32(102, 31, 49, 255), -9998);
        foreach (float y in new[] { -80f, 80f }) CitadelPiece("Carpet gold trim", new(0, y), new(1480, 5), new Color32(191, 151, 74, 255), -9997);
        foreach (float x in new[] { -650f, -320f, 320f, 650f }) foreach (float y in new[] { -310f, 310f })
        {
            CitadelPiece("Fortress column", new(x, y), new(48, 120), new Color32(91, 90, 113, 255), -2000);
            CitadelPiece("Brazier", new(x, y + 70), new(26, 36), new Color32(255, 119, 55, 255), -1999, groveDisc);
        }
        CitadelPiece("Return arch", DungeonRushRun.CitadelExit, new(45, 95), new Color32(211, 178, 106, 255), -1990);
        Vector2 at = DungeonRushFinalBoss.Position;
        CitadelPiece("Lord shadow", at + Vector2.down * 14, new(80, 28), new Color(0, 0, 0, .45f), -10, groveDisc);
        CitadelPiece("Lord cloak", at + Vector2.up * 12, new(80, 90), new Color32(125, 29, 55, 255), -5);
        finalBody = CitadelPiece("Lord dark armour", at + Vector2.up * 18, new(56, 66), new Color32(115, 122, 145, 255), -4);
        CitadelPiece("Lord helmet", at + Vector2.up * 62, new(43, 36), new Color32(64, 65, 84, 255), -3);
        CitadelPiece("Lord visor", at + Vector2.up * 63, new(31, 5), new Color32(255, 92, 90, 255), -2);
        CitadelPiece("Lord crown", at + Vector2.up * 86, new(54, 13), new Color32(223, 178, 81, 255), -1);
        finalSword = CitadelPiece("Lord greatsword", at + new Vector2(-55, 20), new(12, 115), new Color32(217, 226, 244, 255), 1);
        var texture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        var pixels = new Color[128 * 128];
        for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
        {
            Vector2 p = new((x - 63.5f) / 63.5f, (y - 63.5f) / 63.5f);
            pixels[y * 128 + x] = p.magnitude <= 1 && Vector2.Angle(Vector2.right, p) <= 65 ? Color.white : Color.clear;
        }
        texture.SetPixels(pixels); texture.Apply();
        var sector = Sprite.Create(texture, new Rect(0, 0, 128, 128), new(.5f, .5f), 128);
        forestAssets.Add(texture); forestAssets.Add(sector);
        finalSlash = CitadelPiece("Sword sector warning", at, Vector2.one * DungeonRushFinalBoss.SlashRange * 2, Color.red, -100, sector);
        finalBlast = CitadelPiece("Ground explosion warning", Vector2.zero, Vector2.one * DungeonRushFinalBoss.BlastRadius * 2, Color.yellow, -90, groveDisc);
    }
    private void DrawCitadelViews(DungeonRushRun run)
    {
        citadelRoot.SetActive(run.InCitadel); if (!run.InCitadel) return;
        var boss = run.FinalBoss;
        finalBody.color = boss.Body.HitFlash > 0 ? Color.white : new Color32(115, 122, 145, 255);
        finalSword.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(boss.Aim.y, boss.Aim.x) * Mathf.Rad2Deg - 90 + (boss.Phase == CitadelPhase.Slash ? boss.Time / .18f * 130 - 65 : 0));
        finalSlash.enabled = boss.Phase == CitadelPhase.SlashWarning || boss.Phase == CitadelPhase.Slash;
        finalSlash.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(boss.Aim.y, boss.Aim.x) * Mathf.Rad2Deg);
        finalSlash.color = boss.Phase == CitadelPhase.Slash ? new Color(1, .25f, .2f, .85f) : new Color(1, .25f, .2f, .28f);
        finalBlast.enabled = boss.Phase == CitadelPhase.BlastWarning || boss.Phase == CitadelPhase.Blast;
        finalBlast.transform.position = boss.BlastPoint;
        finalBlast.color = boss.Phase == CitadelPhase.Blast ? new Color(1, .4f, .05f, .95f) : new Color(1, .7f, .1f, .25f + .2f * boss.Time / 1.1f);
    }
}

public sealed partial class DungeonRush
{
    private void DrawCitadelHUD()
    {
        if (!run.EndingShown) return;
        Color old = GUI.color; GUI.color = new Color32(13, 18, 29, 255);
        GUI.DrawTexture(new Rect(36, 30, 728, 390), Texture2D.whiteTexture); GUI.color = old;
        GUI.Box(new Rect(36, 30, 728, 390), "여정의 끝 · 성채에 찾아온 새벽");
        var wrap = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 15 };
        GUI.Label(new Rect(58, 62, 684, 116), run.EndingDialogue, wrap);
        GUI.Label(new Rect(58, 186, 684, 184), run.EndingEpilogue, wrap);
        if (GUI.Button(new Rect(280, 378, 240, 30), "새로운 여정 시작 (R)")) { run.RequestNewGame(); suppressInventoryClick = true; }
    }
}

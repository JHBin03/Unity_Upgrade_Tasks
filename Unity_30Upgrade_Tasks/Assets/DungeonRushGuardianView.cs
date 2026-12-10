using UnityEngine;

internal sealed partial class DungeonRushWorldView
{
    private readonly SpriteRenderer[] guardianRoots = new SpriteRenderer[12];
    private readonly SpriteRenderer[] guardianThorns = new SpriteRenderer[11];
    private SpriteRenderer guardianFan, guardianHealth, guardianHeart;
    private readonly Sprite[] guardianFans = new Sprite[2];
    private void CreateGuardianViews()
    {
        for (int variant = 0; variant < 2; variant++)
        {
            var texture = new Texture2D(256, 256, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[256 * 256];
            float half = variant == 0 ? 40 : 55;
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
            {
                Vector2 v = new(x - 127.5f, y - 127.5f);
                float angle = Mathf.Abs(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
                bool inside = v.magnitude <= 126 && angle <= half;
                bool border = v.magnitude > 122 || angle > half - 1.8f;
                pixels[y * 256 + x] = new Color(1, 1, 1, inside ? border ? .9f : .24f : 0);
            }
            texture.SetPixels(pixels); texture.Apply();
            guardianFans[variant] = Sprite.Create(texture, new Rect(0, 0, 256, 256), new Vector2(.5f, .5f), 256);
            forestAssets.Add(texture); forestAssets.Add(guardianFans[variant]);
        }
        guardianFan = GrovePiece(2, "Guardian fan telegraph", DungeonRushGuardian.Position, Vector2.one, Color.white, -1450);
        for (int i = 0; i < guardianRoots.Length; i++)
            guardianRoots[i] = GrovePiece(2, "Guardian blocking root / warning", Vector2.zero, Vector2.one * 40, Color.white, -1400, true);
        // Each thorn follows a ray inside exactly the same sector used by damage checks.
        var thornTexture = new Texture2D(16, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var thornPixels = new Color[512];
        for (int y = 0; y < 32; y++) for (int x = 0; x < 16; x++)
            thornPixels[y * 16 + x] = new Color(1, 1, 1, Mathf.Abs(x - 7.5f) <= (31 - y) * .24f ? 1 : 0);
        thornTexture.SetPixels(thornPixels); thornTexture.Apply();
        var thorn = Sprite.Create(thornTexture, new Rect(0, 0, 16, 32), new Vector2(.5f, 0), 32);
        forestAssets.Add(thornTexture); forestAssets.Add(thorn);
        for (int i = 0; i < guardianThorns.Length; i++)
        {
            guardianThorns[i] = GrovePiece(2, "Guardian erupting thorn", Vector2.zero, new(38, 90), new Color(1, .4f, .6f), -1390);
            guardianThorns[i].sprite = thorn;
        }
        GrovePiece(2, "Guardian health background", new(150, 394), new(240, 14), new Color(.12f, .08f, .15f), 5000);
        guardianHealth = GrovePiece(2, "Guardian health", new(150, 394), new(240, 10), Color.red, 5001);
        guardianHeart = GrovePiece(2, "Guardian combat heart", DungeonRushGuardian.Position + Vector2.up * 50, new(33, 47), Color.white, -1297, true);
    }
    private void DrawGuardianViews(DungeonRushRun run)
    {
        var boss = run.Guardian;
        bool warning = boss.Phase == GuardianPhase.RootWarning || boss.Phase == GuardianPhase.FanWarning;
        bool firing = boss.Phase == GuardianPhase.Firing;
        guardianFan.enabled = warning || firing;
        guardianFan.sprite = guardianFans[boss.StrongPattern ? 1 : 0];
        guardianFan.transform.localScale = Vector2.one * (boss.Range * 2 * 256f / 252f);
        guardianFan.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(boss.Aim.y, boss.Aim.x) * Mathf.Rad2Deg);
        guardianFan.color = firing ? new Color(1, .15f, .35f) : new Color(1, .65f, .15f);
        for (int i = 0; i < guardianRoots.Length; i++)
        {
            var renderer = guardianRoots[i];
            renderer.enabled = i < boss.Roots.Count;
            if (!renderer.enabled) continue;
            renderer.transform.position = boss.Roots[i];
            renderer.transform.localScale = Vector2.one * (boss.RootsActive ? 40 : 46);
            renderer.color = boss.RootsActive ? new Color(.38f, .19f, .32f) : new Color(1, .8f, .18f, .65f);
        }
        for (int i = 0; i < guardianThorns.Length; i++)
        {
            var renderer = guardianThorns[i]; renderer.enabled = firing;
            Vector2 ray = DungeonRushCombat.DirectionAt(boss.Aim, Mathf.Lerp(-boss.HalfAngle, boss.HalfAngle, i / 10f));
            float pulse = boss.StrongPattern && boss.Time >= .45f ? (boss.Time - .45f) / .25f : boss.Time / .25f;
            renderer.transform.position = DungeonRushGuardian.Position + ray * Mathf.Lerp(95, boss.Range - 20, Mathf.Clamp01(pulse));
            renderer.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(ray.y, ray.x) * Mathf.Rad2Deg - 90);
        }
        float fraction = boss.Health / (float)DungeonRushGuardian.MaxHealth;
        guardianHealth.transform.localScale = new Vector2(240 * fraction, 10);
        guardianHealth.transform.position = new Vector2(30 + 120 * fraction, 394);
        guardianHealth.color = boss.Enraged ? new Color(1, .2f, .3f) : new Color(.7f, .35f, .9f);
        guardianHeart.color = boss.Defeated ? new Color(.3f, .65f, .4f) : boss.Body.HitFlash > 0 ? Color.white : boss.Phase == GuardianPhase.Recovery ? new Color(.4f, 1, .8f) : boss.Enraged ? new Color(1, .15f, .3f) : new Color(.7f, .3f, .8f);
    }
}

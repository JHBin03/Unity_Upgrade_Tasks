using UnityEngine;

internal sealed class DungeonRushSwordView
{
    private const float SpriteGripX = 3.5f;
    private const float SpriteBladeLength = 41.5f;

    private readonly DungeonRushSword sword;
    private readonly SpriteRenderer blade;
    private readonly Sprite bladeSprite;
    private readonly DungeonRushAttackAnimation animation;
    private readonly DungeonRushSlashEffect slash;
    private readonly Texture2D generatedTexture;

    public DungeonRushSwordView(Transform parent, DungeonRushSword sword, DungeonRushAttackArt attackArt)
    {
        this.sword = sword;
        Texture2D texture = sword.BladeTexture;
        if (texture == null)
        {
            generatedTexture = CreateTrialTexture(sword.Kind);
            texture = generatedTexture;
        }
        bladeSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(SpriteGripX / texture.width, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        blade = CreateRenderer(parent, sword.ItemName, bladeSprite);
        animation = new DungeonRushAttackAnimation(attackArt);
        slash = new DungeonRushSlashEffect(parent, sword.Reach);
    }

    public void Draw(DungeonRushRun run, SpriteRenderer player)
    {
        DungeonRushCombat combat = run.Combat;
        blade.enabled = !run.IsPlayerRolling;
        blade.color = sword.IsBossReward ? (sword.CreatesShockwave ? Color.cyan : new Color(.55f, 1f, .55f)) : Color.white;
        slash.Draw(combat, combat.GetHalfArc(sword));
        if (!blade.enabled)
            return;

        bool left = run.PlayerFacing >= DungeonRushFacing.UpLeft;
        float side = left ? -1f : 1f;
        Vector2 grip = run.PlayerPosition + new Vector2(side * 10f, 9f);
        float angle = AngleOf(new Vector2(side * 0.57f, -0.82f));
        float fullLength = sword.Reach - DungeonRushCombat.GripRadius;
        float length = fullLength * 0.48f;
        float bladeWidthScale = 0.82f;
        Vector2 frameGrip;
        bool isAttackPose;
        if (combat.IsSpear)
        {
            // Keep the hand on the thrust axis instead of following sword slash frames.
            isAttackPose = combat.IsSwinging;
            frameGrip = run.PlayerPosition + DungeonRushCombat.OriginOffset + combat.Aim * 8f;
        }
        else
            isAttackPose = animation.Apply(run, player, out frameGrip);
        if (isAttackPose)
        {
            grip = frameGrip;
            float windupProgress = Mathf.Clamp01(combat.SwingTime / combat.WindupDuration);
            float windup = Mathf.SmoothStep(0f, 1f, windupProgress);
            float recovery = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(combat.CutEndTime, combat.PoseEndTime, combat.SwingTime));
            float angleWeight = windup * (1f - recovery);
            float cutAngle = combat.GetSlashAngle(sword, combat.SlashProgress);
            Vector2 cutDirection = DungeonRushCombat.DirectionAt(combat.Aim, cutAngle);
            float extension = combat.IsSpear
                ? Mathf.Lerp(0.40f, 1f, combat.SlashProgress) : 1f;
            Vector2 bladeAxis = combat.SwingOrigin + cutDirection * (sword.Reach * extension) - grip;
            angle = Mathf.LerpAngle(angle, AngleOf(bladeAxis), angleWeight);
            length = Mathf.Lerp(length, bladeAxis.magnitude, angleWeight);
            bladeWidthScale = Mathf.Lerp(bladeWidthScale, 1f, angleWeight);
            if (combat.IsHeavyHit && windupProgress < 1f)
            {
                float raise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.55f, windupProgress));
                float lower = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1f, windupProgress));
                float raisedWeight = raise * (1f - lower);
                angle = Mathf.LerpAngle(angle, AngleOf(Vector2.up - combat.Aim * 0.3f), raisedWeight);
                length = Mathf.Lerp(length, fullLength * 0.68f, raisedWeight);
            }
        }

        // The palm in the character sprite covers the part of the grip it holds.
        blade.sortingOrder = player.sortingOrder + (isAttackPose ? -1 : 2);
        blade.transform.position = grip;
        blade.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        blade.transform.localScale = new Vector3(length / SpriteBladeLength,
            bladeWidthScale * fullLength / SpriteBladeLength, 1f);
    }

    public void Dispose()
    {
        DungeonRushWorldView.DestroyOwned(bladeSprite);
        DungeonRushWorldView.DestroyOwned(blade.gameObject);
        if (generatedTexture != null) DungeonRushWorldView.DestroyOwned(generatedTexture);
        animation.Dispose();
        slash.Dispose();
    }

    private static Texture2D CreateTrialTexture(DungeonRushWeaponKind kind)
    {
        // Match the sword's 45px horizontal axis and grip pivot, with distinct silhouettes.
        var texture = new Texture2D(48, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var pixels = new Color32[48 * 16];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 48; x++)
            {
                bool shaft = x >= 2 && x <= 40 && y >= 7 && y <= 8;
                bool head = kind == DungeonRushWeaponKind.Spear
                    ? x >= 33 && x <= 45 && Mathf.Abs(y - 7.5f) <= (46 - x) * 0.27f
                    : x >= 34 && x <= 44 && y >= 1 && y <= 14;
                if (shaft) pixels[y * 48 + x] = new Color32(131, 85, 45, 255);
                if (head) pixels[y * 48 + x] = y < 8
                    ? new Color32(111, 140, 159, 255) : new Color32(211, 230, 238, 255);
            }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    internal static float AngleOf(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

    internal static SpriteRenderer CreateRenderer(Transform parent, string name, Sprite sprite)
    {
        GameObject child = new(name);
        child.transform.SetParent(parent, false);
        SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        return renderer;
    }
}

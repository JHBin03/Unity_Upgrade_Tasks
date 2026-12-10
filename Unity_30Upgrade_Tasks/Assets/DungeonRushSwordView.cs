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

    public DungeonRushSwordView(Transform parent, DungeonRushSword sword, DungeonRushAttackArt attackArt)
    {
        this.sword = sword;
        Texture2D texture = sword.BladeTexture;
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
        bool isAttackPose = animation.Apply(run, player, out Vector2 frameGrip);
        if (isAttackPose)
        {
            grip = frameGrip;
            float windupProgress = Mathf.Clamp01(combat.SwingTime / combat.WindupDuration);
            float windup = Mathf.SmoothStep(0f, 1f, windupProgress);
            float recovery = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(combat.CutEndTime, combat.PoseEndTime, combat.SwingTime));
            float angleWeight = windup * (1f - recovery);
            float cutAngle = combat.GetSlashAngle(sword, combat.SlashProgress);
            Vector2 cutDirection = DungeonRushCombat.DirectionAt(combat.Aim, cutAngle);
            Vector2 bladeAxis = combat.SwingOrigin + cutDirection * sword.Reach - grip;
            angle = Mathf.LerpAngle(angle, AngleOf(bladeAxis), angleWeight);
            length = Mathf.Lerp(length, bladeAxis.magnitude, angleWeight);
            bladeWidthScale = Mathf.Lerp(bladeWidthScale, 1f, angleWeight);
            if (combat.IsOverhead && windupProgress < 1f)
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
        Object.Destroy(bladeSprite);
        animation.Dispose();
        slash.Dispose();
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

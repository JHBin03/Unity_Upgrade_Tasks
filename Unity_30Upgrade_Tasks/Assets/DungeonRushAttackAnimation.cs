using UnityEngine;

internal sealed class DungeonRushAttackAnimation
{
    private const int DirectionCount = 5;
    private const int AttackCount = 3;
    private const int PoseCount = 6;
    private const float PixelsPerUnit = 1.05f;
    private const float PivotX = 44f;
    private const float PivotYFromTop = 64f;
    private readonly (Sprite Sprite, Vector2 Grip)[] frames = new (Sprite, Vector2)[DirectionCount * AttackCount * PoseCount];

    public DungeonRushAttackAnimation(DungeonRushAttackArt art)
    {
        if (art == null || art.Frames?.Length != frames.Length)
            return;

        for (int i = 0; i < frames.Length; i++)
        {
            DungeonRushAttackArt.Frame data = art.Frames[i];
            Texture2D texture = data.texture;
            if (texture == null)
                continue;

            Vector2 pivot = new(PivotX / texture.width, 1f - PivotYFromTop / texture.height);
            Sprite pose = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                pivot, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            pose.name = texture.name;
            frames[i] = (pose, new Vector2(data.gripX - PivotX, PivotYFromTop - data.gripY) / PixelsPerUnit);
        }
    }

    public bool Apply(DungeonRushRun run, SpriteRenderer player, out Vector2 grip)
    {
        grip = default;
        DungeonRushCombat combat = run.Combat;
        if (!combat.IsSwinging || combat.SwingTime >= combat.PoseEndTime ||
            (run.IsPlayerRunning && combat.SwingTime >= combat.CutEndTime + 0.05f))
            return false;

        int row = (int)run.PlayerFacing;
        bool mirror = row >= (int)DungeonRushFacing.UpLeft;
        int artDirection = mirror ? 8 - row : row;
        int pose = SelectPose(combat);
        var frame = frames[(artDirection * AttackCount + (int)combat.Attack) * PoseCount + pose];
        if (frame.Sprite == null)
            return false;

        player.sprite = frame.Sprite;
        player.flipX = mirror;
        frame.Grip.x *= mirror ? -1f : 1f;
        grip = run.PlayerPosition + frame.Grip;
        return true;
    }

    private static int SelectPose(DungeonRushCombat combat)
    {
        if (combat.SwingTime < combat.WindupDuration)
            return combat.SwingTime < combat.WindupDuration * 0.5f ? 0 : 1;
        if (combat.SlashProgress < 0.31f)
            return 2;
        if (combat.SlashProgress < 0.70f)
            return 3;

        return combat.SwingTime < combat.CutEndTime + 0.05f ? 4 : 5;
    }

    public void Dispose()
    {
        foreach (var frame in frames)
            Object.Destroy(frame.Sprite);
    }
}

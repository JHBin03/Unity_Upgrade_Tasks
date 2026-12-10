using UnityEngine;

// Ordered from the top row of the player sprite sheet.
internal enum DungeonRushFacing
{
    Down,
    DownRight,
    Right,
    UpRight,
    Up,
    UpLeft,
    Left,
    DownLeft
}

internal sealed class DungeonRushMovement
{
    public const float PlayerRadius = 14f;
    public static readonly Vector2 PlayerFootOffset = Vector2.down * PlayerRadius;
    public static readonly Rect MapBounds = new(-800f, -450f, 1600f, 900f);
    private const float WallWidth = 16f;
    private const float Speed = 220f;
    private const float RollDuration = 0.28f;
    private const float RollDistance = 104f;
    private const float RollInvulnerabilityDuration = 0.15f;
    private const float RollCooldown = 0.55f;

    private Vector2 rollDirection;
    private float rollTime = RollCooldown;

    public Vector2 Position { get; private set; } = MapBounds.center;
    public DungeonRushFacing Facing { get; private set; } = DungeonRushFacing.Down;
    public bool IsMoving { get; private set; }
    public float AnimationTime { get; private set; }
    public bool IsRolling => rollTime < RollDuration;
    public bool HasRollInvulnerability => rollTime < RollInvulnerabilityDuration;
    public float RollProgress => Mathf.Clamp01(rollTime / RollDuration);

    public static Rect FloorBounds => new(MapBounds.xMin + WallWidth, MapBounds.yMin + WallWidth,
        MapBounds.width - 2f * WallWidth, MapBounds.height - 2f * WallWidth);

    public void Reset()
    {
        Position = MapBounds.center;
        Facing = DungeonRushFacing.Down;
        IsMoving = false;
        AnimationTime = 0f;
        rollTime = RollCooldown;
    }

    public bool TryBeginRoll(Vector2 direction, DungeonRushFacing fallbackFacing)
    {
        if (rollTime < RollCooldown)
            return false;

        if (direction == Vector2.zero)
        {
            float angle = (int)fallbackFacing * Mathf.PI / 4f;
            direction = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
        }

        rollDirection = direction.normalized;
        rollTime = 0f;
        IsMoving = false;
        AnimationTime = 0f;
        Face(rollDirection);
        return true;
    }

    public void Move(Vector2 direction, float step)
    {
        Vector2 previousPosition = Position;
        MoveBy(direction.normalized * (Speed * step));
        Vector2 displacement = Position - previousPosition;
        bool wasMoving = IsMoving;
        IsMoving = displacement != Vector2.zero;
        AnimationTime = IsMoving == wasMoving ? AnimationTime + step : 0f;
        Face(IsMoving ? displacement : direction);
    }

    public float AdvanceRoll(float step)
    {
        float rollStep = Mathf.Min(step, Mathf.Max(0f, RollDuration - rollTime));
        if (rollStep > 0f)
            MoveBy(rollDirection * (RollDistance / RollDuration * rollStep));

        rollTime = Mathf.Min(rollTime + step, RollCooldown);
        return step - rollStep;
    }

    private void MoveBy(Vector2 displacement)
    {
        Vector2 next = Position + displacement;
        Rect floor = FloorBounds;
        next = new Vector2(
            Mathf.Clamp(next.x, floor.xMin + PlayerRadius, floor.xMax - PlayerRadius),
            Mathf.Clamp(next.y, floor.yMin + PlayerRadius, floor.yMax - PlayerRadius));

        Vector2 feet = Position + PlayerFootOffset;
        Position = DungeonRushForest.Move(feet, next - Position, PlayerRadius) - PlayerFootOffset;
    }

    public void Face(Vector2 facingDirection)
    {
        if (facingDirection != Vector2.zero)
            Facing = FacingFor(facingDirection);
    }

    public static DungeonRushFacing FacingFor(Vector2 facingDirection)
    {

        // The atlas starts at down and proceeds counterclockwise in 45-degree steps.
        float angle = Mathf.Atan2(facingDirection.x, -facingDirection.y);
        int octant = Mathf.RoundToInt(angle * (4f / Mathf.PI));
        return (DungeonRushFacing)((octant + 8) % 8);
    }
}

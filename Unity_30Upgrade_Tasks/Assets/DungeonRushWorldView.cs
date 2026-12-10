using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

internal sealed class DungeonRushWorldView
{
    public const float ViewWidth = 800f;
    public const float ViewHeight = 450f;

    private const int PlayerDirections = 8;
    private const int IdleFrameCount = 3;
    private const int RunFrameCount = 8;
    private const int PlayerFrameWidth = 60;
    private const int PlayerFrameHeight = 84;
    private const float RunFramesPerSecond = 18f;
    private const float BreathDuration = 2.6f;

    private readonly Camera camera;
    private readonly GameObject root = new("Dungeon Rush World");
    private readonly Sprite squareSprite;
    private readonly SpriteRenderer player;
    private readonly DungeonRushSwordView swordView;
    private readonly AudioSource swingAudio;
    private readonly Sprite[,] playerFrames;
    private readonly List<(SpriteRenderer Body, SpriteRenderer Health)> enemyViews = new();
    private readonly List<Object> forestAssets = new();

    private static readonly Color32 EnemyColor = new(220, 85, 76, 255);
    private static readonly Color32 EnemyHealthColor = new(255, 190, 177, 255);
    private static readonly Color32 HurtPlayerColor = new(255, 215, 192, 255);
    private static readonly Color32 DodgingPlayerColor = new(179, 237, 255, 255);

    public DungeonRushWorldView(Camera camera, Texture2D playerSpriteSheet,
        Texture2D forestGroundAtlas, Texture2D forestPropAtlas, DungeonRushSword sword, DungeonRushAttackArt attackArt)
    {
        this.camera = camera;
        camera.orthographic = true;
        camera.orthographicSize = ViewHeight / 2f;
        camera.aspect = ViewWidth / ViewHeight;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(41, 57, 45, 255);

        Texture2D white = Texture2D.whiteTexture;
        squareSprite = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height),
            new Vector2(0.5f, 0.5f), white.width);

        if (forestGroundAtlas != null)
            CreateForestGround(forestGroundAtlas);
        if (forestPropAtlas != null)
            CreateForestProps(forestPropAtlas);

        playerFrames = CreatePlayerFrames(playerSpriteSheet);
        player = CreateRenderer("Player", playerFrames[(int)DungeonRushFacing.Down, 0], Color.white, 3);

        if (sword != null && sword.BladeTexture != null)
            swordView = new DungeonRushSwordView(root.transform, sword, attackArt);
        swingAudio = root.AddComponent<AudioSource>();
        swingAudio.playOnAwake = false;
    }

    public void Draw(DungeonRushRun run)
    {
        FollowPlayer(run.PlayerPosition);

        player.transform.position = run.PlayerPosition;
        player.sortingOrder = GetDepthOrder(run.PlayerPosition.y + DungeonRushMovement.PlayerFootOffset.y) + 2;
        int frame = GetPlayerFrame(run.IsPlayerRunning, run.PlayerAnimationTime);
        player.sprite = playerFrames[(int)run.PlayerFacing, frame];
        player.color = run.HasRollInvulnerability ? DodgingPlayerColor
            : run.IsPlayerFlashing ? HurtPlayerColor : Color.white;
        player.flipX = false;
        player.transform.rotation = Quaternion.identity;
        player.transform.localScale = Vector3.one;
        if (run.IsPlayerRolling)
            DrawRoll(run);
        swordView?.Draw(run, player);

        const float enemyRadius = DungeonRushEnemies.EnemyRadius;
        const float enemySize = 2f * enemyRadius;
        int enemyCount = run.Enemies.Count;
        while (enemyViews.Count < enemyCount)
        {
            SpriteRenderer body = CreateRenderer("Enemy", squareSprite, EnemyColor, 2);
            body.transform.localScale = new Vector3(enemySize, enemySize, 1f);
            enemyViews.Add((body, CreateRenderer("Enemy Health", squareSprite, EnemyHealthColor, 4)));
        }

        for (int i = 0; i < enemyViews.Count; i++)
        {
            var (body, health) = enemyViews[i];
            body.enabled = health.enabled = i < enemyCount;
            if (!body.enabled)
                continue;

            var enemy = run.Enemies[i];
            float healthWidth = enemySize * enemy.Health / (run.Wave + 1);
            body.transform.position = enemy.Position;
            body.color = enemy.HitFlash > 0f ? new Color32(255, 237, 192, 255) : EnemyColor;
            body.sortingOrder = GetDepthOrder(enemy.Position.y) + 1;
            health.sortingOrder = body.sortingOrder + 1;
            health.transform.position = enemy.Position + new Vector2(-enemyRadius + healthWidth / 2f, 16.5f);
            health.transform.localScale = new Vector3(healthWidth, 3f, 1f);
        }
    }

    private void DrawRoll(DungeonRushRun run)
    {
        float progress = run.RollProgress;
        float tuck = Mathf.Sin(progress * Mathf.PI);
        float turn = run.PlayerFacing >= DungeonRushFacing.UpLeft ? 360f : -360f;
        Quaternion rotation = Quaternion.Euler(0f, 0f, turn * Mathf.SmoothStep(0f, 1f, progress));
        float scale = 1f - 0.48f * tuck;
        Vector3 pivot = player.sprite.bounds.center;
        Vector3 center = (Vector3)run.PlayerPosition + pivot - Vector3.up * (13f * tuck);
        player.transform.SetPositionAndRotation(center - rotation * (pivot * scale), rotation);
        player.transform.localScale = new Vector3(scale, scale, 1f);
    }

    public void PlaySwing(AudioClip clip)
    {
        if (clip != null)
            swingAudio.PlayOneShot(clip, 0.7f);
    }

    public static float GetScreenScale()
    {
        return Mathf.Min(Screen.width / ViewWidth, Screen.height / ViewHeight);
    }

    private void FollowPlayer(Vector2 playerPosition)
    {
        float scale = GetScreenScale();
        float viewportWidth = ViewWidth * scale / Screen.width;
        float viewportHeight = ViewHeight * scale / Screen.height;
        camera.rect = new Rect((1f - viewportWidth) / 2f, (1f - viewportHeight) / 2f,
            viewportWidth, viewportHeight);

        Rect map = DungeonRushMovement.MapBounds;
        float halfWidth = ViewWidth / 2f;
        float halfHeight = ViewHeight / 2f;
        camera.transform.position = new Vector3(
            Mathf.Clamp(playerPosition.x, map.xMin + halfWidth, map.xMax - halfWidth),
            Mathf.Clamp(playerPosition.y, map.yMin + halfHeight, map.yMax - halfHeight),
            camera.transform.position.z);
    }

    public void Dispose()
    {
        Object.Destroy(root);
        Object.Destroy(squareSprite);
        swordView?.Dispose();
        foreach (Object asset in forestAssets)
            Object.Destroy(asset);
        foreach (Sprite frame in playerFrames)
            Object.Destroy(frame);
    }

    private SpriteRenderer CreateRenderer(string name, Sprite sprite, Color color, int order)
    {
        GameObject obj = new(name);
        obj.transform.SetParent(root.transform, false);
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = order;
        return renderer;
    }

    private static int GetPlayerFrame(bool running, float time)
    {
        if (running)
            return IdleFrameCount + Mathf.FloorToInt(time * RunFramesPerSecond) % RunFrameCount;

        float breathAngle = (2f * Mathf.PI / BreathDuration) * time;
        float inhale = (1f - Mathf.Cos(breathAngle)) * 0.5f;
        return Mathf.RoundToInt(inhale * (IdleFrameCount - 1));
    }

    private static Sprite[,] CreatePlayerFrames(Texture2D sheet)
    {
        const int columns = IdleFrameCount + RunFrameCount;
        const float pixelsPerUnit = 1.05f;
        const float groundPixel = PlayerFrameHeight - 78.5f;
        float pivotY = (groundPixel + DungeonRushMovement.PlayerRadius * pixelsPerUnit) / PlayerFrameHeight;
        Vector2 pivot = new(0.5f, pivotY);
        Sprite[,] frames = new Sprite[PlayerDirections, columns];
        for (int row = 0; row < PlayerDirections; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                Rect rect = new(column * PlayerFrameWidth, (PlayerDirections - 1 - row) * PlayerFrameHeight,
                    PlayerFrameWidth, PlayerFrameHeight);
                Sprite frame = Sprite.Create(sheet, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
                frame.name = $"Elf {(DungeonRushFacing)row} {column}";
                frames[row, column] = frame;
            }
        }

        return frames;
    }

    private void CreateForestGround(Texture2D atlas)
    {
        const int tileSize = 40;
        const int masks = 16;
        const int variants = 3;
        Rect map = DungeonRushMovement.MapBounds;

        GameObject grid = new("Forest Grid");
        grid.transform.SetParent(root.transform, false);
        grid.transform.localPosition = map.min;
        grid.AddComponent<Grid>().cellSize = new Vector3(tileSize, tileSize, 1f);
        GameObject ground = new("Forest Ground");
        ground.transform.SetParent(grid.transform, false);
        Tilemap tilemap = ground.AddComponent<Tilemap>();
        ground.AddComponent<TilemapRenderer>().sortingOrder = -10000;

        Tile[] tiles = new Tile[masks * variants];
        for (int variant = 0; variant < variants; variant++)
        {
            for (int mask = 0; mask < masks; mask++)
            {
                Rect rect = new((mask % 8) * tileSize, (variant * 2 + mask / 8) * tileSize, tileSize, tileSize);
                Tile tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = Sprite.Create(atlas, rect, new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
                tile.colliderType = Tile.ColliderType.None;
                tiles[variant * masks + mask] = tile;
                forestAssets.Add(tile);
                forestAssets.Add(tile.sprite);
            }
        }

        Vector3Int size = new(Mathf.CeilToInt(map.width / tileSize), Mathf.CeilToInt(map.height / tileSize), 1);
        TileBase[] layout = new TileBase[size.x * size.y];
        System.Random random = new(237);
        Vector2 right = Vector2.right * tileSize;
        Vector2 up = Vector2.up * tileSize;
        for (int y = 0; y < size.y; y++)
        {
            for (int x = 0; x < size.x; x++)
            {
                Vector2 corner = map.min + new Vector2(x * tileSize, y * tileSize);
                int mask = (DungeonRushForest.IsPath(corner) ? 1 : 0)
                    | (DungeonRushForest.IsPath(corner + right) ? 2 : 0)
                    | (DungeonRushForest.IsPath(corner + up) ? 4 : 0)
                    | (DungeonRushForest.IsPath(corner + right + up) ? 8 : 0);
                layout[y * size.x + x] = tiles[random.Next(variants) * masks + mask];
            }
        }

        tilemap.SetTilesBlock(new BoundsInt(Vector3Int.zero, size), layout);
    }

    private void CreateForestProps(Texture2D atlas)
    {
        // The atlas frames share their horizontal center with the ground contact point.
        (Rect Rect, int PivotY)[] frames =
        {
            (new Rect(0, 0, 144, 164), 16), (new Rect(144, 0, 144, 164), 16),
            (new Rect(288, 0, 76, 60), 13), (new Rect(364, 0, 64, 48), 10),
            (new Rect(288, 60, 84, 54), 12), (new Rect(372, 60, 64, 47), 9)
        };
        Sprite[] sprites = new Sprite[frames.Length];
        for (int i = 0; i < frames.Length; i++)
        {
            var (rect, pivotY) = frames[i];
            sprites[i] = Sprite.Create(atlas, rect, new Vector2(0.5f, pivotY / rect.height),
                1.05f, 0, SpriteMeshType.FullRect);
            forestAssets.Add(sprites[i]);
        }

        foreach (DungeonRushForest.Prop prop in DungeonRushForest.Props)
        {
            SpriteRenderer view = CreateRenderer(prop.Kind.ToString(), sprites[(int)prop.Kind],
                Color.white, GetDepthOrder(prop.Position.y));
            view.transform.position = prop.Position;
            view.flipX = prop.Flip;
        }
    }

    private static int GetDepthOrder(float groundY) => -4 * Mathf.RoundToInt(groundY * 4f);
}

using System;
using UnityEngine;
using Object = UnityEngine.Object;

internal sealed class DungeonRushSlashEffect
{
    private const int ArcSize = 104;
    private const int ArcSteps = 20;
    private const float OuterRadius = 1.03f;
    private const float TrailThickness = 0.065f;
    private const float FadeDuration = 0.085f;
    private const float Opacity = 0.38f;

    private readonly float pixelSize;
    private readonly Texture2D arcTexture;
    private readonly Sprite arcSprite;
    private readonly SpriteRenderer arc;
    private readonly float[] angles = new float[ArcSize * ArcSize];
    private readonly float[] radii = new float[ArcSize * ArcSize];
    private readonly Color32[] pixels = new Color32[ArcSize * ArcSize];
    private int drawnStep;
    private int drawnSweep;
    private Vector2 drawnAim;
    private float drawnHalfArc;

    public DungeonRushSlashEffect(Transform parent, float reach)
    {
        pixelSize = (2f * OuterRadius * reach) / ArcSize;
        arcTexture = new Texture2D(ArcSize, ArcSize, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        arcSprite = Sprite.Create(arcTexture, new Rect(0f, 0f, ArcSize, ArcSize),
            new Vector2(0.5f, 0.5f), 1f / pixelSize, 0, SpriteMeshType.FullRect);
        arc = DungeonRushSwordView.CreateRenderer(parent, "Sword Arc", arcSprite);
        arc.sortingOrder = 10000;
        arc.enabled = false;

        for (int y = 0; y < ArcSize; y++)
        {
            for (int x = 0; x < ArcSize; x++)
            {
                Vector2 offset = new(x + 0.5f - ArcSize / 2f, y + 0.5f - ArcSize / 2f);
                int index = y * ArcSize + x;
                angles[index] = DungeonRushSwordView.AngleOf(offset);
                radii[index] = offset.magnitude * (2f * OuterRadius / ArcSize);
            }
        }
    }

    public void Draw(DungeonRushCombat combat, float halfArc)
    {
        float cutEnd = combat.CutEndTime;
        float fade = Mathf.InverseLerp(cutEnd, cutEnd + FadeDuration, combat.SwingTime);
        int step = Mathf.FloorToInt(combat.SlashProgress * ArcSteps);
        arc.enabled = combat.IsSwinging && step > 0 && fade < 1f;
        if (!arc.enabled)
            return;

        if (drawnStep != step || drawnSweep != combat.SweepDirection || drawnAim != combat.Aim || drawnHalfArc != halfArc)
            PaintArc(combat, halfArc, step);

        Vector2 origin = combat.SwingOrigin / pixelSize;
        arc.transform.position = new Vector2(Mathf.Round(origin.x), Mathf.Round(origin.y)) * pixelSize;
        arc.color = new Color(0.87f, 0.89f, 0.90f, Opacity * (1f - fade));
        if (combat.IsHammer) arc.color = new Color(1f, 0.72f, 0.32f, 0.65f * (1f - fade));
    }

    private void PaintArc(DungeonRushCombat combat, float halfArc, int step)
    {
        drawnStep = step;
        drawnSweep = combat.SweepDirection;
        drawnAim = combat.Aim;
        drawnHalfArc = halfArc;
        float progress = step / (float)ArcSteps;
        float aimAngle = DungeonRushSwordView.AngleOf(combat.Aim);
        Array.Clear(pixels, 0, pixels.Length);

        for (int i = 0; i < pixels.Length; i++)
        {
            if (combat.IsSpear)
            {
                Vector2 offset = new(i % ArcSize + 0.5f - ArcSize / 2f,
                    i / ArcSize + 0.5f - ArcSize / 2f);
                offset *= 2f * OuterRadius / ArcSize;
                float alongAim = Vector2.Dot(offset, combat.Aim);
                float across = Mathf.Abs(offset.x * combat.Aim.y - offset.y * combat.Aim.x);
                if (alongAim > 0.15f && alongAim < Mathf.Lerp(0.15f, 1f, progress) && across < 0.025f)
                    pixels[i] = Color.white;
                continue;
            }
            float depth = 1f - radii[i];
            if (depth < 0f || depth > TrailThickness)
                continue;

            float angle = Mathf.DeltaAngle(aimAngle, angles[i]) * combat.SweepDirection;
            float along = (angle + halfArc) / (2f * halfArc);
            if (along <= 0f || along >= progress)
                continue;

            float taper = Mathf.Clamp01(Mathf.Min(along, progress - along) * 7f);
            if (depth <= TrailThickness * taper)
                pixels[i] = Color.white;
        }

        arcTexture.SetPixels32(pixels);
        arcTexture.Apply(false);
    }

    public void Dispose()
    {
        DungeonRushWorldView.DestroyOwned(arcSprite);
        DungeonRushWorldView.DestroyOwned(arcTexture);
        DungeonRushWorldView.DestroyOwned(arc.gameObject);
    }
}

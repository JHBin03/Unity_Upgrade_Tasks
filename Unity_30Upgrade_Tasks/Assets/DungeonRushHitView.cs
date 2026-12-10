using System.Collections.Generic;
using UnityEngine;

internal sealed class DungeonRushHitView
{
    private const int Rays = 10;
    private readonly Transform parent;
    private readonly Sprite sprite;
    private readonly List<SpriteRenderer[]> bursts = new();
    private readonly AudioSource audio;
    private readonly AudioClip lightClip;
    private readonly AudioClip finisherClip;

    public DungeonRushHitView(Transform parent, Sprite sprite)
    {
        this.parent = parent;
        this.sprite = sprite;
        audio = parent.gameObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 0f;
        lightClip = CreateImpactSound(false);
        finisherClip = CreateImpactSound(true);
    }

    public void StopAudio() => audio.Stop();

    public void PlayHit(bool finisher)
    {
        // One sound per damage tick, including multi-target hits.
        audio.PlayOneShot(finisher ? finisherClip : lightClip, (finisher ? 0.20f : 0.14f) * DungeonRushAudio.EffectsVolume);
    }

    public void Draw(DungeonRushHitFeedback feedback)
    {
        while (bursts.Count < feedback.Impacts.Count)
        {
            var rays = new SpriteRenderer[Rays];
            for (int j = 0; j < Rays; j++)
            {
                GameObject obj = new("Hit Spark");
                obj.transform.SetParent(parent, false);
                rays[j] = obj.AddComponent<SpriteRenderer>();
                rays[j].sprite = sprite;
                rays[j].sortingOrder = 10010;
            }
            bursts.Add(rays);
        }
        for (int i = 0; i < bursts.Count; i++)
        {
            bool active = i < feedback.Impacts.Count;
            var impact = active ? feedback.Impacts[i] : null;
            for (int j = 0; j < Rays; j++)
            {
                SpriteRenderer ray = bursts[i][j];
                bool strong = active && impact.Contact.Finisher;
                ray.enabled = active && (strong || j < 6);
                if (!ray.enabled)
                    continue;
                float progress = impact.Age / impact.Duration;
                float strength = strong ? 1.65f : 1f;
                float angle = Vector2.SignedAngle(Vector2.right, impact.Contact.Direction) + j * 137.5f;
                Vector2 direction = DungeonRushCombat.DirectionAt(Vector2.right, angle);
                float distance = (3f + 25f * progress) * strength;
                float length = (j % 2 == 0 ? 18f : 11f) * strength * (1f - progress);
                ray.transform.SetPositionAndRotation(impact.Contact.Position + direction * distance,
                    Quaternion.Euler(0f, 0f, angle));
                ray.transform.localScale = new Vector3(length, (strong ? 3.5f : 2.5f) * (1f - progress), 1f);
                ray.color = Color.Lerp(Color.white, strong ? new Color(1f, 0.55f, 0.12f) : new Color(1f, 0.85f, 0.4f),
                    Mathf.Clamp01(progress * 3f));
                Color color = ray.color;
                color.a = 1f - progress;
                ray.color = color;
            }
        }
    }

    private static AudioClip CreateImpactSound(bool strong)
    {
        const int sampleRate = 44100;
        float duration = strong ? 0.21f : 0.12f;
        float[] samples = new float[Mathf.CeilToInt(sampleRate * duration)];
        var noise = new System.Random(strong ? 813 : 128);
        float filteredNoise = 0f;
        float phase = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float time = i / (float)sampleRate;
            float progress = time / duration;
            filteredNoise = Mathf.Lerp(filteredNoise, (float)noise.NextDouble() * 2f - 1f, strong ? 0.22f : 0.48f);
            phase += 2f * Mathf.PI * Mathf.Lerp(strong ? 165f : 330f, strong ? 48f : 120f, progress) / sampleRate;
            float body = Mathf.Sin(phase) * Mathf.Exp(-time * (strong ? 23f : 40f));
            float snap = filteredNoise * Mathf.Exp(-time * 65f);
            float envelope = Mathf.Min(1f, time / 0.0015f) * (1f - progress);
            samples[i] = (body * 0.58f + snap * 0.42f) * envelope;
        }
        AudioClip clip = AudioClip.Create(strong ? "Sword Finisher Impact" : "Sword Impact", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    public void Dispose()
    {
        if (audio != null) audio.Stop();
        if (Application.isPlaying)
        {
            UnityEngine.Object.Destroy(lightClip);
            UnityEngine.Object.Destroy(finisherClip);
        }
        else
        {
            UnityEngine.Object.DestroyImmediate(lightClip);
            UnityEngine.Object.DestroyImmediate(finisherClip);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

// Uses real elapsed time without changing Unity's global time scale.
internal sealed class DungeonRushHitFeedback
{
    public const float LightStop = 0.045f;
    public const float FinisherStop = 0.09f;

    internal readonly struct Contact
    {
        public readonly Vector2 Position;
        public readonly Vector2 Direction;
        public readonly bool Finisher;

        public Contact(Vector2 position, Vector2 direction, bool finisher)
        {
            Position = position;
            Direction = direction;
            Finisher = finisher;
        }
    }

    internal sealed class Impact
    {
        public Contact Contact;
        public float Age;
        public float Duration => Contact.Finisher ? 0.26f : 0.18f;
    }

    private readonly List<Impact> impacts = new();
    public IReadOnlyList<Impact> Impacts => impacts;
    public float StopRemaining { get; private set; }
    public bool SoundDue { get; private set; }
    public bool FinisherSound { get; private set; }

    public void Reset()
    {
        impacts.Clear();
        StopRemaining = 0f;
        SoundDue = FinisherSound = false;
    }

    public float Advance(float elapsed)
    {
        SoundDue = FinisherSound = false;
        elapsed = Mathf.Max(0f, elapsed);
        for (int i = impacts.Count - 1; i >= 0; i--)
        {
            impacts[i].Age += elapsed;
            if (impacts[i].Age >= impacts[i].Duration)
                impacts.RemoveAt(i);
        }
        float paused = Mathf.Min(elapsed, StopRemaining);
        StopRemaining -= paused;
        return elapsed - paused;
    }

    public void Register(IReadOnlyList<Contact> contacts)
    {
        foreach (Contact contact in contacts)
        {
            // Bound renderer and object counts even when hitting a large group.
            if (impacts.Count == 32)
                impacts.RemoveAt(0);
            impacts.Add(new Impact { Contact = contact });
            StopRemaining = Mathf.Max(StopRemaining, contact.Finisher ? FinisherStop : LightStop);
            SoundDue = true;
            FinisherSound |= contact.Finisher;
        }
    }
}

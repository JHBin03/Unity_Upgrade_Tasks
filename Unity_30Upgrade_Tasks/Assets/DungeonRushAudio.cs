using System.Collections.Generic;
using UnityEngine;

internal enum JourneySound { Footstep, Roll, WolfBite, BowShot, BoarCharge, RootThorns, StoneAttack, LordSlash, DarkBlast }

// Event serials survive brief phases so low frame rates cannot skip attack sounds.
internal sealed class DungeonRushAudioCues
{
    public readonly List<JourneySound> Due = new();
    private readonly Dictionary<DungeonRushEnemies.Enemy, int> attacks = new();
    private readonly HashSet<DungeonRushEnemies.Enemy> alive = new();
    private readonly List<DungeonRushEnemies.Enemy> removed = new();
    private Vector2 position;
    private string area;
    private int roll, guardian, golem, lord;
    private float stride, enemyCooldown;
    private bool initialized, suspended;
    public static bool Suspended(DungeonRushRun r) => r.MenuOpen || r.InventoryOpen || r.JournalOpen || r.DialogueOpen || r.ServiceOpen || r.EndingShown || r.Health <= 0;
    public void Collect(DungeonRushRun r, float dt)
    {
        Due.Clear();
        bool blocked = Suspended(r);
        bool synchronize = !initialized || blocked || suspended || area != r.AreaName;
        float distance = Vector2.Distance(position, r.PlayerPosition);
        if (!synchronize)
        {
            if (r.RollSerial > roll) Due.Add(JourneySound.Roll);
            if (!r.IsPlayerRolling && r.RollSerial == roll && r.IsPlayerRunning && distance < 60)
            {
                stride += distance;
                if (stride >= 54) { Due.Add(JourneySound.Footstep); stride %= 54; }
            }
            else stride = 0;
        }
        else stride = 0;
        enemyCooldown = Mathf.Max(0, enemyCooldown - Mathf.Max(0, dt));
        int enemySounds = 0;
        alive.Clear();
        foreach (var e in r.Enemies)
        {
            alive.Add(e); attacks.TryGetValue(e, out int before);
            if (!synchronize && e.Health > 0 && e.AttackSerial > before && enemyCooldown <= 0 &&
                Vector2.Distance(e.Position, r.PlayerPosition) < 480 && enemySounds < 2)
            {
                Due.Add(e.Kind == DungeonRushEnemyKind.Wolf ? JourneySound.WolfBite : e.Kind == DungeonRushEnemyKind.Archer ? JourneySound.BowShot : JourneySound.BoarCharge);
                enemySounds++;
            }
            attacks[e] = e.AttackSerial;
        }
        if (enemySounds > 0) enemyCooldown = .10f;
        removed.Clear(); foreach (var e in attacks.Keys) if (!alive.Contains(e)) removed.Add(e);
        foreach (var e in removed) attacks.Remove(e);
        if (!synchronize)
        {
            if (r.Grove == GroveArea.Clearing && !r.Guardian.Defeated && r.Guardian.AttackSerial > guardian) Due.Add(JourneySound.RootThorns);
            if (r.Mine == MineArea.Depths && !r.Golem.Defeated && r.Golem.AttackSerial > golem) Due.Add(JourneySound.StoneAttack);
            if (r.InCitadel && !r.FinalBoss.Defeated && r.FinalBoss.AttackSerial > lord)
                Due.Add(r.FinalBoss.Phase == CitadelPhase.Slash ? JourneySound.LordSlash : JourneySound.DarkBlast);
        }
        position = r.PlayerPosition; area = r.AreaName; roll = r.RollSerial;
        guardian = r.Guardian.AttackSerial; golem = r.Golem.AttackSerial; lord = r.FinalBoss.AttackSerial;
        initialized = true; suspended = blocked;
    }
}

internal sealed class DungeonRushAudio : System.IDisposable
{
    public const string MasterKey = "DungeonRush.Volume", MusicKey = "DungeonRush.Music", EffectsKey = "DungeonRush.Effects";
    public const float DefaultMaster = .45f, DefaultMusic = .60f, DefaultEffects = .65f;
    public static float MusicVolume { get; private set; } = DefaultMusic;
    public static float EffectsVolume { get; private set; } = DefaultEffects;
    private readonly GameObject root = new("Journey audio");
    private readonly AudioSource music, effects;
    private readonly AudioClip[] clips;
    private readonly DungeonRushAudioCues cues = new();
    public static void LoadVolumes()
    {
        float master = PlayerPrefs.GetFloat(MasterKey, DefaultMaster);
        if (!PlayerPrefs.HasKey("DungeonRush.SoftMixV1"))
        {
            master = Mathf.Min(master, DefaultMaster);
            PlayerPrefs.SetFloat(MasterKey, master);
            PlayerPrefs.SetInt("DungeonRush.SoftMixV1", 1); PlayerPrefs.Save();
        }
        AudioListener.volume = Mathf.Clamp01(master);
        MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, DefaultMusic));
        EffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, DefaultEffects));
    }
    public static void SetVolume(string key, float value)
    {
        value = Mathf.Clamp01(value);
        if (key == MasterKey) AudioListener.volume = value;
        else if (key == MusicKey) MusicVolume = value;
        else if (key == EffectsKey) EffectsVolume = value;
        else return;
        PlayerPrefs.SetFloat(key, value); PlayerPrefs.Save();
    }
    public DungeonRushAudio()
    {
        music = root.AddComponent<AudioSource>(); effects = root.AddComponent<AudioSource>();
        music.playOnAwake = effects.playOnAwake = false;
        music.spatialBlend = effects.spatialBlend = 0;
        music.loop = true; music.clip = Resources.Load<AudioClip>("Audio/CrossroadsTheme");
        music.volume = 0;
        if (music.clip != null && Application.isPlaying) music.Play();
        var names = System.Enum.GetNames(typeof(JourneySound)); clips = new AudioClip[names.Length];
        for (int i = 0; i < names.Length; i++) clips[i] = Resources.Load<AudioClip>("Audio/" + names[i]);
    }
    public void Tick(DungeonRushRun r, float dt)
    {
        cues.Collect(r, dt);
        bool blocked = DungeonRushAudioCues.Suspended(r);
        music.volume = Mathf.MoveTowards(music.volume, MusicVolume * (blocked ? .18f : .34f), Mathf.Max(0, dt) * .3f);
        effects.volume = EffectsVolume;
        if (blocked) { effects.Stop(); return; }
        foreach (var cue in cues.Due)
        {
            var clip = clips[(int)cue];
            if (clip != null) effects.PlayOneShot(clip, cue == JourneySound.Footstep ? .18f : cue == JourneySound.Roll ? .23f : .28f);
        }
    }
    public void Dispose() => DungeonRushWorldView.DestroyOwned(root);
}

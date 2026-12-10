#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class DungeonRushHudAudioChecks
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    private static void At(DungeonRushRun r, Vector2 p) => ((DungeonRushMovement)typeof(DungeonRushRun).GetField("movement", Flags).GetValue(r)).TravelTo(p);
    private static DungeonRushRun Create()
    { var r = new DungeonRushRun(); r.Restart(true); r.EquipSword(DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Sword)); return r; }
    public static void Run()
    {
        DungeonRushMenuChecks.Run();
        foreach (int fps in new[] { 15, 30, 60, 144 })
        {
            Movement(fps); Enemies(fps); Bosses(fps);
            Debug.Log($"HUD AUDIO PASS at {fps} FPS: F1 modal freeze, footsteps, one roll sound, every enemy kind, all boss attacks, no stale events after pause/travel.");
        }
        foreach (string name in Enum.GetNames(typeof(JourneySound))) Clip(name, false);
        Clip("CrossroadsTheme", true);
        Check(DungeonRushAudio.DefaultMaster <= .45f && DungeonRushAudio.DefaultEffects <= .65f, "Quiet defaults");
        Debug.Log("HUD AUDIO ALL CHECKS PASSED. Full prior story/menu/save regression also passed.");
    }
    private static void Movement(int fps)
    {
        var r = Create(); var cues = new DungeonRushAudioCues(); cues.Collect(r, 0);
        r.ToggleInfo(); Check(r.Menu == JourneyMenu.Info && !r.Interact(), "F1 info modal");
        Vector2 p = r.PlayerPosition;
        for (int i = 0; i < fps; i++) { r.Step(Vector2.right, Vector2.right, true, true, true, 1f / fps); cues.Collect(r, 1f / fps); Check(cues.Due.Count == 0, "No action sounds in info"); }
        Check(r.PlayerPosition == p, "Info freezes movement"); r.ToggleInfo(); Check(!r.MenuOpen, "F1 closes info"); cues.Collect(r, 0);
        int steps = 0, rolls = 0;
        for (int i = 0; i < fps; i++)
        {
            r.Step(Vector2.right, Vector2.right, false, false, false, 1f / fps); cues.Collect(r, 1f / fps);
            foreach (var s in cues.Due) if (s == JourneySound.Footstep) steps++;
        }
        Check(steps >= 3 && steps <= 5, "Distance-based footstep cadence");
        for (int i = 0; i < fps; i++)
        {
            r.Step(Vector2.down, Vector2.down, false, false, i == 0, 1f / fps); cues.Collect(r, 1f / fps);
            foreach (var s in cues.Due) if (s == JourneySound.Roll) rolls++;
        }
        Check(rolls == 1, "Exactly one roll sound per accepted roll");
        At(r, new Vector2(-600, -230)); cues.Collect(r, .1f); Check(!cues.Due.Contains(JourneySound.Footstep), "Teleport cannot make footstep");
        r.ToggleInfo(); r.BackFromMenu(); Check(!r.MenuOpen, "Esc closes info");
    }
    private static void Enemies(int fps)
    {
        foreach (DungeonRushEnemyKind kind in Enum.GetValues(typeof(DungeonRushEnemyKind)))
        {
            var r = Create(); r.Restart(); At(r, new Vector2(-600, -270));
            var enemies = (DungeonRushEnemies)typeof(DungeonRushRun).GetField("enemies", Flags).GetValue(r); enemies.Active.Clear();
            var e = new DungeonRushEnemies.Enemy { Kind = kind, Position = new Vector2(-650, -270), Health = 20, State = DungeonRushEnemyState.Windup, Facing = Vector2.right };
            enemies.Active.Add(e); var cues = new DungeonRushAudioCues(); cues.Collect(r, 0);
            e.StateTime = e.WindupDuration; r.Step(Vector2.zero, Vector2.zero, false, false, false, 1f / fps); cues.Collect(r, 1f / fps);
            var expected = kind == DungeonRushEnemyKind.Wolf ? JourneySound.WolfBite : kind == DungeonRushEnemyKind.Archer ? JourneySound.BowShot : JourneySound.BoarCharge;
            Check(cues.Due.Contains(expected), "Actual enemy attack produces sound: " + kind);
            cues.Collect(r, .01f); Check(cues.Due.Count == 0, "Attack event cannot repeat");
            r.OpenPause(); e.AttackSerial++; cues.Collect(r, .1f); Check(cues.Due.Count == 0, "Pause suppresses sounds");
            r.BackFromMenu(); cues.Collect(r, .1f); Check(cues.Due.Count == 0, "Resume cannot replay stale sound");
        }
    }
    private static void Bosses(int fps)
    {
        var r = Create(); var cues = new DungeonRushAudioCues();
        typeof(DungeonRushRun).GetMethod("TravelGrove", Flags).Invoke(r, new object[] { GroveArea.Clearing, Vector2.zero }); cues.Collect(r, 0);
        r.Guardian.Tick(Vector2.zero, 2.11f); cues.Collect(r, 1f / fps); Check(cues.Due.Contains(JourneySound.RootThorns), "Thorn attack cue");
        typeof(DungeonRushRun).GetMethod("TravelGrove", Flags).Invoke(r, new object[] { GroveArea.None, Vector2.zero });
        typeof(DungeonRushRun).GetMethod("TravelMine", Flags).Invoke(r, new object[] { MineArea.Depths, Vector2.zero }); cues.Collect(r, 0);
        r.Golem.Tick(Vector2.zero, 1.01f); cues.Collect(r, 1f / fps); Check(cues.Due.Contains(JourneySound.StoneAttack), "Golem shockwave cue");
        r.Golem.Tick(Vector2.zero, 2.35f); cues.Collect(r, 1f / fps); Check(cues.Due.Contains(JourneySound.StoneAttack), "Golem charge cue");
        typeof(DungeonRushRun).GetMethod("TravelMine", Flags).Invoke(r, new object[] { MineArea.None, Vector2.zero });
        typeof(DungeonRushRun).GetProperty("InCitadel", Flags).SetValue(r, true); cues.Collect(r, 0);
        r.FinalBoss.Tick(Vector2.zero, .86f); cues.Collect(r, 1f / fps); Check(cues.Due.Contains(JourneySound.LordSlash), "Final slash cue");
        r.FinalBoss.Tick(Vector2.zero, 2.54f); cues.Collect(r, 1f / fps); Check(cues.Due.Contains(JourneySound.DarkBlast), "Final blast cue");
    }
    private static void Clip(string name, bool music)
    {
        var clip = Resources.Load<AudioClip>("Audio/" + name); Check(clip != null && clip.samples > 0, "Imported clip exists: " + name);
        var samples = new float[clip.samples * clip.channels]; Check(clip.GetData(samples, 0), "Readable clip: " + name);
        float peak = 0; double energy = 0;
        foreach (float v in samples) { Check(!float.IsNaN(v) && !float.IsInfinity(v), "Finite audio"); peak = Mathf.Max(peak, Mathf.Abs(v)); energy += v * v; }
        Check(peak <= .46f && energy > .001, "Quiet, non-silent audio: " + name);
        if (music) Check(clip.length > 30 && Mathf.Abs(samples[0] - samples[samples.Length - 1]) < .02f, "Long music loop has continuous seam");
        Debug.Log($"Audio asset PASS: {name}, {clip.length:0.00}s, peak {peak:0.000}, RMS {Math.Sqrt(energy / samples.Length):0.000}");
    }
}
#endif

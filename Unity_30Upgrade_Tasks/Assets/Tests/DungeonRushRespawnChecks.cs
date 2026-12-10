#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

public static class DungeonRushRespawnChecks
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static void Check(bool ok, string text) { if (!ok) throw new Exception(text); }
    private static DungeonRushMovement Move(DungeonRushRun r) => (DungeonRushMovement)typeof(DungeonRushRun).GetField("movement", Flags).GetValue(r);
    private static DungeonRushEnemies Enemies(DungeonRushRun r) => (DungeonRushEnemies)typeof(DungeonRushRun).GetField("enemies", Flags).GetValue(r);
    private static DungeonRushRun Create(string path = null)
    {
        var r = new DungeonRushRun(); r.Restart(); r.EquipSword(DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Sword));
        r.AddWeapon(DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Spear));
        r.AddWeapon(DungeonRushSword.CreateTrial(DungeonRushWeaponKind.Hammer));
        if (path != null) r.EnablePersistence(path);
        return r;
    }
    private static void Tick(DungeonRushRun r, float seconds, int fps)
    {
        while (seconds > .00001f)
        { float dt = Mathf.Min(seconds, 1f / fps); r.Step(Vector2.zero, Vector2.right, false, false, false, dt); seconds -= dt; }
    }
    public static void Run()
    {
        DungeonRushHudAudioChecks.Run();
        RunFeatures();
        Debug.Log("Previous HUD/audio/story/menu/save regression also passed.");
    }
    public static void RunFeatures()
    {
        foreach (int fps in new[] { 15, 30, 60, 144 })
        {
            Practice(fps); Rolling(fps); Respawns(fps);
            Debug.Log($"RESPAWN ACTION PASS at {fps} FPS: village/empty swings, roll direction snapshots, cooldown, wall stop, timed safe respawn, pause, new-life rewards and persistence.");
        }
        LongLoot();
        Debug.Log("RESPAWN ACTION ALL CHECKS PASSED.");
    }
    private static void Practice(int fps)
    {
        var r = Create();
        foreach (int area in new[] { 0, 1, 2, 3, 4, 5, 6 })
        {
            r.Restart(area == 0);
            if (area == 1) Enemies(r).Active.Clear();
            if (area >= 2 && area <= 4) typeof(DungeonRushRun).GetMethod("TravelGrove", Flags).Invoke(r, new object[] { (GroveArea)(area - 1), new Vector2(-600, -200) });
            if (area >= 5) typeof(DungeonRushRun).GetMethod("TravelMine", Flags).Invoke(r, new object[] { (MineArea)(area - 4), new Vector2(-600, -200) });
            bool sound = false, swing = false;
            for (int i = 0; i < fps; i++)
            {
                r.Step(Vector2.zero, r.PlayerPosition + Vector2.right * 200, i == 0, true, false, 1f / fps);
                sound |= r.SwingSoundDue; swing |= r.Combat.IsSwinging;
            }
            Check(swing && sound && r.Health == r.MaxHealth, "Empty/safe area accepts visible audible attacks: " + area);
            r.SetInventoryOpen(true); r.Step(Vector2.zero, Vector2.zero, true, true, true, 1);
            r.SetInventoryOpen(false); r.OpenPause(); Vector2 before = r.PlayerPosition;
            r.Step(Vector2.right, Vector2.zero, true, true, true, 1); Check(r.PlayerPosition == before, "Menus still block actions"); r.BackFromMenu();
        }
    }
    private static void Rolling(int fps)
    {
        var r = Create(); r.Restart(true);
        r.HitFeedback.Register(new[] { new DungeonRushHitFeedback.Contact(Vector2.zero, Vector2.right, false) });
        r.Step(Vector2.right, Vector2.left, false, false, true, .01f);
        Check(!r.IsPlayerRolling, "Roll waits for hit stop");
        r.Step(Vector2.up, Vector2.left, false, false, false, .10f);
        Check(r.IsPlayerRolling && r.PlayerPosition.x > 10 && Mathf.Abs(r.PlayerPosition.y) < .01f, "Buffered roll retains keypress direction, not later input");
        r.Restart(true); Move(r).Face(Vector2.up);
        r.Combat.TryBeginSwing(Vector2.zero, Vector2.left * 300, 2, true, true);
        r.Step(Vector2.zero, Vector2.left, false, false, true, 1f / fps);
        Check(r.PlayerPosition.y > 0 && Mathf.Abs(r.PlayerPosition.x) < .01f && !r.Combat.IsSwinging, "Stationary roll uses facing and cancels attack");
        var m = Move(r); var diagonalStart = new Vector2(0, -200); m.TravelTo(diagonalStart);
        Check(m.TryBeginRoll(Vector2.one, DungeonRushFacing.Down), "Start diagonal roll");
        for (int i = 0; i < fps; i++) m.AdvanceRoll(.28f / fps);
        Check(Mathf.Abs((m.Position - diagonalStart).magnitude - 104) < .05f && Mathf.Abs((m.Position - diagonalStart).x - (m.Position - diagonalStart).y) < .01f, "Normalized diagonal roll distance");
        Check(!m.TryBeginRoll(Vector2.right, DungeonRushFacing.Right), "Cooldown blocks spam"); m.AdvanceRoll(.3f);
        Check(m.TryBeginRoll(Vector2.right, DungeonRushFacing.Right), "Cooldown permits next press");
        m.TravelTo(new Vector2(-360, 35));
        Vector2 origin = m.Position;
        m.TryBeginRoll(Vector2.one, DungeonRushFacing.UpRight);
        for (int i = 0; i < fps; i++) m.AdvanceRoll(.28f / fps);
        Vector2 delta = m.Position - origin;
        Check(Mathf.Abs(delta.x - delta.y) < .02f && delta.magnitude < 104, "Wall collision stops roll without sideways sliding");
    }
    private static void Respawns(int fps)
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/respawn-actions")); Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, $"respawn-{fps}.json");
        foreach (string suffix in new[] { "", ".bak", ".tmp" }) if (File.Exists(path + suffix)) File.Delete(path + suffix);
        var r = Create(path);
        foreach (var enemy in r.Enemies) Check(enemy.MaxHealth == 3 + enemy.GroupId, "Forest enemies gain one HP");
        r.EquipSword(r.Weapons[1]);
        var first = r.Enemies[0]; Vector2 home = first.Home;
        foreach (var e in r.Enemies) if (e.GroupId == 0 && e != first) e.Position = e.Home + Vector2.up * 320;
        // Isolate the target from the spear corridor; kill through the actual combat path.
        for (int i = 0; i < fps * 5 && first.Health > 0; i++)
        {
            Move(r).TravelTo(first.Position - Vector2.right * 60 - DungeonRushCombat.OriginOffset);
            r.Step(Vector2.zero, first.Position, i == 0, true, false, 1f / fps);
        }
        Check(first.Health <= 0 && r.Enemies.Count == 8, $"Actual kill schedules a missing forest slot: hp={first.Health}, count={r.Enemies.Count}, playerHP={r.Health}");
        int xp = r.Experience; int level = r.Level;
        r.RewardDefeat(first); Check(r.Experience == xp && r.Level == level, "Same corpse cannot award XP twice");
        r.HitFeedback.Reset(); Move(r).TravelTo(new Vector2(-700, -300)); r.Combat.CancelSwing();
        Tick(r, 5, fps); float timer = Enemies(r).CaptureRespawns()[0];
        r.ToggleInfo(); Tick(r, 25, fps); Check(Mathf.Approximately(Enemies(r).CaptureRespawns()[0], timer), "Info pauses respawn timer"); r.BackFromMenu();
        Check(r.SaveProgress("respawn timer"), "Save timer");
        var loaded = Create(path); Check(loaded.Enemies.Count == 8 && Mathf.Abs(Enemies(loaded).CaptureRespawns()[0] - timer) < .01f, "Continue restores respawn countdown");
        Tick(loaded, timer - .1f, fps); Check(loaded.Enemies.Count == 8, "No early respawn");
        Move(loaded).TravelTo(home); Tick(loaded, .2f, fps); Check(loaded.Enemies.Count == 8, "Respawn waits while player stands on spawn");
        Move(loaded).TravelTo(new Vector2(-700, -300)); Tick(loaded, .1f, fps);
        Check(loaded.Enemies.Count == 9 && !loaded.Cleared, "Moving away permits timed respawn");
        DungeonRushEnemies.Enemy next = null; foreach (var e in loaded.Enemies) if (e.GroupId == 0 && e.Kind == first.Kind) next = e;
        Check(next != null && next != first && next.Health == next.MaxHealth && next.Position == home, "New life restores full health and home");
        next.Health = 0; Enemies(loaded).Active.Remove(next); loaded.RewardDefeat(next);
        Check(loaded.Experience == xp + next.ExperienceReward, "Fresh kill earns new-life XP");
        loaded.RewardDefeat(next); Check(loaded.Experience == xp + next.ExperienceReward, "Fresh corpse still awards once");
        Check(loaded.SaveProgress("second life"), "Save after repeated kill");
        Legacy(path); var legacy = Create(path); Check(legacy.Enemies.Count == 8 && Enemies(legacy).CaptureRespawns()[0] == DungeonRushEnemies.RespawnDelay, "Old version saves restore missing enemies with fresh timer");
    }
    [Serializable] private sealed class Envelope { public string payload, checksum; }
    private static void Legacy(string path)
    {
        var e = JsonUtility.FromJson<Envelope>(File.ReadAllText(path)); var d = JsonUtility.FromJson<DungeonRushRun.ProgressSave>(e.payload);
        d.version = 1; d.forestRespawns = null; e.payload = JsonUtility.ToJson(d);
        using (var sha = SHA256.Create()) e.checksum = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(e.payload)));
        File.WriteAllText(path, JsonUtility.ToJson(e));
    }
    private static void LongLoot()
    {
        var r = Create();
        for (int i = 0; i < 120; i++) r.RewardDefeat(new DungeonRushEnemies.Enemy { Health = 0, Position = new Vector2(-700 + (i % 30) * 45, -300 + (i / 30) * 100) });
        int total = r.Loot.Gold; foreach (var d in r.Loot.Drops) if (d.Kind == DungeonRushLootKind.Gold) total += d.Quantity;
        Check(r.Loot.Drops.Count <= DungeonRushLoot.MaxGroundDrops && total == 360, "Long farming bounds drop count without losing or duplicating loot");
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/respawn-actions/farming.json"));
        typeof(DungeonRushRun).GetField("savePath", Flags).SetValue(r, path); Check(r.SaveProgress("long farming"), "Large farming save writes");
        var loaded = Create(path); Check(loaded.Loot.Drops.Count == r.Loot.Drops.Count && loaded.Loot.Gold == r.Loot.Gold, "More than 27 ground drops can continue");
    }
}
#endif

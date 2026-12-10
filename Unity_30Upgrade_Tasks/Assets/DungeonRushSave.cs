using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

// Stable item IDs deliberately avoid Unity instance IDs, which change between launches.
internal sealed partial class DungeonRushRun
{
    [Serializable] internal sealed class WeaponSave { public string id; public int upgrade; }
    [Serializable] internal sealed class ProgressSave
    {
        public int version = 2, health, safeArea, area;
        public Vector2 position, safePosition;
        public int gold, materials, potions;
        public int guardianHealth, golemHealth, finalHealth;
        public string equipped;
        public List<WeaponSave> weapons = new();
        public int[] forestHealth;
        public float[] forestRespawns;
        public List<DungeonRushLoot.SavedDrop> drops;
        public int Level, Experience, MainQuestKills, ForestQuestKills, MinersRescued, MineParts, SproutHealth, SproutWave, KeepsakeClueMask;
        public bool MainQuestRewardClaimed, LettersDelivered, RescueArrived, LiftRepaired, MineArrived, ForestRewardClaimed, MineRewardClaimed, EndingShown;
        public ForestQuestStage ForestQuest;
        public MessengerQuestStage MessengerQuest;
        public RescueRoute Route;
        public HerbQuestStage HerbQuest;
        public VillageRequestStage SproutQuest, KeepsakeQuest;
        public JournalQuest TrackedQuest;
        public string EndingDialogue, EndingEpilogue;
    }
    [Serializable] private sealed class SaveEnvelope { public string payload, checksum; }
    private string savePath;
    private ProgressSave checkpoint;
    private int safeArea;
    private Vector2 safePosition;
    public string SaveStatus { get; private set; } = "";
    private int CurrentArea => InCitadel ? 8 : InGrove ? (int)Grove + 1 : InMine ? (int)Mine + 4 : InVillage ? 0 : 1;
    private string WeaponId(DungeonRushSword w) => w.IsBossReward ? "boss:" + (int)w.Kind : (shopWeapons.Contains(w) ? "forged:" : "base:") + (int)w.Kind;
    public void EnablePersistence(string path)
    {
        savePath = path;
        if (!LoadProgress(false)) { safeArea = 0; safePosition = Vector2.zero; }
    }
    public void NewJourney()
    {
        Restart(true); safeArea = 0; safePosition = Vector2.zero;
        // Replace both primary and backup so an old journey cannot return via recovery.
        if (SaveProgress("새 여정")) SaveProgress("새 여정");
    }
    public bool RetryFromSafety()
    {
        if (Health > 0 || EndingShown) return false;
        if (checkpoint != null) { ApplyProgress(checkpoint, true); SaveStatus = "마지막 안전 지점에서 재도전합니다."; }
        else if (!LoadProgress(true)) { Restart(true); SaveStatus = "저장 기록이 없어 시작 마을에서 재도전합니다."; }
        return Health > 0;
    }
    private void SaveVillageArrival()
    {
        if (!(InVillage || Grove == GroveArea.Village || Mine == MineArea.Village)) return;
        safeArea = CurrentArea; safePosition = PlayerPosition;
        SaveProgress("마을 도착");
    }
    public bool SaveProgress(string reason)
    {
        if (string.IsNullOrEmpty(savePath) || Health <= 0) return false;
        var d = new ProgressSave { health = Health, area = CurrentArea, position = PlayerPosition,
            safeArea = safeArea, safePosition = safePosition, gold = Loot.Gold, materials = Loot.Materials, potions = Loot.Potions,
            guardianHealth = Guardian.Health, golemHealth = Golem.Health, finalHealth = FinalBoss.Health,
            equipped = EquippedSword == null ? "" : WeaponId(EquippedSword), drops = Loot.CaptureDrops() };
        d.Level = Level;
        d.Experience = Experience;
        d.MainQuestKills = MainQuestKills;
        d.ForestQuestKills = ForestQuestKills;
        d.MinersRescued = MinersRescued;
        d.MineParts = MineParts;
        d.SproutHealth = SproutHealth;
        d.SproutWave = SproutWave;
        d.KeepsakeClueMask = KeepsakeClueMask;
        d.MainQuestRewardClaimed = MainQuestRewardClaimed;
        d.LettersDelivered = LettersDelivered;
        d.RescueArrived = RescueArrived;
        d.LiftRepaired = LiftRepaired;
        d.MineArrived = MineArrived;
        d.ForestRewardClaimed = ForestRewardClaimed;
        d.MineRewardClaimed = MineRewardClaimed;
        d.EndingShown = EndingShown;
        d.ForestQuest = ForestQuest;
        d.MessengerQuest = MessengerQuest;
        d.Route = Route;
        d.HerbQuest = HerbQuest;
        d.SproutQuest = SproutQuest;
        d.KeepsakeQuest = KeepsakeQuest;
        d.TrackedQuest = TrackedQuest;
        d.EndingDialogue = EndingDialogue;
        d.EndingEpilogue = EndingEpilogue;
        foreach (var w in weapons) d.weapons.Add(new WeaponSave { id = WeaponId(w), upgrade = UpgradeLevel(w) });
        d.forestHealth = new int[DungeonRushEnemies.GroupCount * 3];
        foreach (var e in enemies.Active) if (e.GroupId >= 0 && e.GroupId < DungeonRushEnemies.GroupCount) d.forestHealth[e.GroupId * 3 + (int)e.Kind] = Mathf.Max(0, e.Health);
        d.forestRespawns = enemies.CaptureRespawns();
        // A defence in progress restarts from its accepted state at a safe village.
        if (d.SproutQuest == VillageRequestStage.Active) { d.SproutQuest = VillageRequestStage.Accepted; d.SproutWave = 0; d.SproutHealth = 6; }
        checkpoint = d;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(savePath)));
            string payload = JsonUtility.ToJson(d);
            string json = JsonUtility.ToJson(new SaveEnvelope { payload = payload, checksum = Hash(payload) });
            string temp = savePath + ".tmp";
            File.WriteAllText(temp, json, Encoding.UTF8);
            // Antivirus/indexing may briefly hold a recently replaced file on Windows.
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    if (File.Exists(savePath)) File.Replace(temp, savePath, savePath + ".bak");
                    else File.Move(temp, savePath);
                    break;
                }
                catch (IOException) when (attempt < 4)
                { System.Threading.Thread.Sleep(25); }
            }
            SaveStatus = reason + " · 저장 완료";
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        { SaveStatus = "저장 실패 · 현재 세션의 재도전 기록은 유지됩니다."; Debug.LogWarning(SaveStatus + " " + e.Message); return false; }
    }
    private static string Hash(string value)
    {
        using var sha = SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
    }
    public bool LoadProgress(bool retry)
    {
        if (string.IsNullOrEmpty(savePath)) return false;
        foreach (string path in new[] { savePath, savePath + ".bak" })
        {
            if (!File.Exists(path)) continue;
            try
            {
                var envelope = JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(path));
                if (envelope == null || envelope.payload == null || envelope.checksum != Hash(envelope.payload)) continue;
                var d = JsonUtility.FromJson<ProgressSave>(envelope.payload);
                if (!Valid(d)) continue;
                ApplyProgress(d, retry); checkpoint = d;
                SaveStatus = (path.EndsWith(".bak") ? "백업에서 " : "") + (retry ? "안전 지점 재도전" : "진행 복원 완료");
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { Debug.LogWarning("저장 기록 읽기 실패: " + e.Message); }
        }
        return false;
    }
    private bool Valid(ProgressSave d)
    {
        if (d == null || (d.version != 1 && d.version != 2) || d.Level < 1 || d.Level > 10000 || d.Experience < 0 || d.Experience >= 100 + (d.Level - 1) * 50 ||
            d.health < 1 || d.health > 6 + d.Level + 2 || d.gold < 0 || d.materials < 0 || d.potions < 0 ||
            d.area < 0 || d.area > 8 || (d.safeArea != 0 && d.safeArea != 2 && d.safeArea != 5) ||
            !Finite(d.position) || !Finite(d.safePosition) || d.weapons == null || d.weapons.Count > 8 ||
            d.forestHealth == null || d.forestHealth.Length != 9 || d.drops == null || d.drops.Count > DungeonRushLoot.MaxGroundDrops ||
            d.guardianHealth < 0 || d.guardianHealth > DungeonRushGuardian.MaxHealth || d.golemHealth < 0 || d.golemHealth > DungeonRushGolem.MaxHealth || d.finalHealth < 0 || d.finalHealth > DungeonRushFinalBoss.MaxHealth) return false;
        if (!Enum.IsDefined(typeof(ForestQuestStage), d.ForestQuest) || !Enum.IsDefined(typeof(MessengerQuestStage), d.MessengerQuest) ||
            !Enum.IsDefined(typeof(RescueRoute), d.Route) || !Enum.IsDefined(typeof(HerbQuestStage), d.HerbQuest) ||
            !Enum.IsDefined(typeof(VillageRequestStage), d.SproutQuest) || !Enum.IsDefined(typeof(VillageRequestStage), d.KeepsakeQuest) ||
            !Enum.IsDefined(typeof(JournalQuest), d.TrackedQuest) || d.MainQuestKills < 0 || d.MainQuestKills > 9 || d.ForestQuestKills < 0 || d.ForestQuestKills > 3 ||
            d.MinersRescued < 0 || d.MinersRescued > 7 || d.MineParts < 0 || d.MineParts > 7 || d.KeepsakeClueMask < 0 || d.KeepsakeClueMask > 7 ||
            d.SproutHealth < 0 || d.SproutHealth > 6 || d.SproutWave < 0 || d.SproutWave > 3) return false;
        if (d.version >= 2)
        {
            if (d.forestRespawns == null || d.forestRespawns.Length != 9) return false;
            foreach (float t in d.forestRespawns)
                if (float.IsNaN(t) || float.IsInfinity(t) || t < -1 || t > DungeonRushEnemies.RespawnDelay) return false;
        }
        var ids = new HashSet<string>();
        foreach (var w in d.weapons)
            if (w == null || !ids.Add(w.id) || w.upgrade < 0 || w.upgrade > MaxUpgradeLevel || ResolveWeapon(w.id, false) == null && w.id != "boss:1" && w.id != "boss:2") return false;
        foreach (var hp in d.forestHealth) if (hp < 0 || hp > 100) return false;
        foreach (var drop in d.drops) if (drop == null || drop.quantity < 1 || drop.quantity > 100 || drop.kind < 0 || drop.kind > 2 || !Finite(drop.position)) return false;
        return string.IsNullOrEmpty(d.equipped) || ids.Contains(d.equipped);
    }
    private static bool Finite(Vector2 p) => !float.IsNaN(p.x) && !float.IsInfinity(p.x) && !float.IsNaN(p.y) && !float.IsInfinity(p.y) && Mathf.Abs(p.x) < 800 && Mathf.Abs(p.y) < 450;
    private DungeonRushSword ResolveWeapon(string id, bool create)
    {
        foreach (var w in weapons) if (WeaponId(w) == id) return w;
        foreach (var w in shopWeapons) if (WeaponId(w) == id) return w;
        if (!create || (id != "boss:1" && id != "boss:2")) return null;
        bool forest = id == "boss:1";
        var reward = DungeonRushSword.CreateBossReward(forest, EquippedSword != null ? EquippedSword.SwingSound : null);
        if (forest) forestReward = reward; else mineReward = reward;
        return reward;
    }
    private void ApplyProgress(ProgressSave d, bool retry)
    {
        Restart(true);
        Level = d.Level;
        Experience = d.Experience;
        MainQuestKills = d.MainQuestKills;
        ForestQuestKills = d.ForestQuestKills;
        MinersRescued = d.MinersRescued;
        MineParts = d.MineParts;
        SproutHealth = d.SproutHealth;
        SproutWave = d.SproutWave;
        KeepsakeClueMask = d.KeepsakeClueMask;
        MainQuestRewardClaimed = d.MainQuestRewardClaimed;
        LettersDelivered = d.LettersDelivered;
        RescueArrived = d.RescueArrived;
        LiftRepaired = d.LiftRepaired;
        MineArrived = d.MineArrived;
        ForestRewardClaimed = d.ForestRewardClaimed;
        MineRewardClaimed = d.MineRewardClaimed;
        EndingShown = d.EndingShown;
        ForestQuest = d.ForestQuest;
        MessengerQuest = d.MessengerQuest;
        Route = d.Route;
        HerbQuest = d.HerbQuest;
        SproutQuest = d.SproutQuest;
        KeepsakeQuest = d.KeepsakeQuest;
        TrackedQuest = d.TrackedQuest;
        EndingDialogue = d.EndingDialogue;
        EndingEpilogue = d.EndingEpilogue;
        foreach (var w in d.weapons)
        {
            var weapon = ResolveWeapon(w.id, true); AddWeapon(weapon);
            if (shopWeapons.Contains(weapon)) purchasedWeapons.Add(weapon);
            upgrades[weapon] = w.upgrade;
        }
        EquipSword(ResolveWeapon(d.equipped, false));
        Loot.Restore(d.gold, d.materials, d.potions, d.drops);
        Guardian.Body.Health = d.guardianHealth; Golem.Body.Health = d.golemHealth; FinalBoss.Body.Health = d.finalHealth;
        Guardian.Leave(); Golem.Leave(); FinalBoss.Leave();
        enemies.RestoreForest(d.forestHealth, d.version >= 2 ? d.forestRespawns : null);
        Cleared = enemies.Active.Count == 0;
        safeArea = d.safeArea; safePosition = d.safePosition;
        int area = retry ? safeArea : d.area;
        InCitadel = movement.InCitadel = area == 8;
        Grove = movement.Grove = area >= 2 && area <= 4 ? (GroveArea)(area - 1) : GroveArea.None;
        Mine = movement.Mine = area >= 5 && area <= 7 ? (MineArea)(area - 4) : MineArea.None;
        movement.InVillage = area == 0;
        movement.TravelTo(retry ? safePosition : d.position);
        Health = retry ? MaxHealth : Mathf.Min(d.health, MaxHealth);
        if (retry) { EndingShown = false; EndingDialogue = EndingEpilogue = ""; }
    }
}

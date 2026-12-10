using System.Collections.Generic;
using UnityEngine;

internal sealed partial class DungeonRushRun
{
    private static readonly DungeonRushEnemies.Enemy[] NoEnemies = new DungeonRushEnemies.Enemy[0];
    private static readonly DungeonRushEnemies.Arrow[] NoArrows = new DungeonRushEnemies.Arrow[0];
    public bool InVillage => movement.InVillage;
    public string AreaName => InCitadel ? "최후의 성채" : InMine ? MineAreaName : InGrove ? GroveAreaName : InVillage ? "오크레스트 마을" : "속삭이는 숲";

    public string InteractionHint
    {
        get
        {
            if (MenuOpen || EndingShown || Health <= 0 || InventoryOpen || ServiceOpen || DialogueOpen || JournalOpen) return "";
            if (InCitadel) return Near(CitadelExit) ? "E: 구한 마을의 보스 구역으로 돌아가기" : "";
            if (AtCitadelApproach && Near(CitadelGate)) return RescuedVillage ? "E: 최후의 성채로 이동" : "지역 보스를 처치하면 성채 길이 열립니다";
            if (RequestHint.Length > 0) return RequestHint;
            if (InMine) return MineInteractionHint;
            if (CanEnterMine) return "E: 폐광 입구 광산 마을로 이동";
            if (InGrove) return GroveInteractionHint;
            if (Near(InVillage ? DungeonRushVillage.Gate : DungeonRushVillage.ForestGate))
                return InVillage ? "E: 숲길로 이동" : "E: 마을로 돌아가기";
            if (CanEnterGrove) return "E: 거목 아래 숲 마을로 이동";
            if (!InVillage && Near(ForestRescuePoint) && Route != RescueRoute.Forest)
                return Route == RescueRoute.Mine ? "숲 마을 입구 · 이번 여정은 광산 마을 경로입니다" : "숲 마을 입구 · 촌장에게 편지를 전달하고 숲 경로를 선택하세요";
            if (!InVillage) return Route != RescueRoute.None && Near(RescueDestination) ? "E: " + RescueDestinationName + "에서 합류" : MessengerInteractionHint;
            if (Near(DungeonRushVillage.InnDoor)) return "E: 여관 이용";
            if (Near(DungeonRushVillage.SmithDoor)) return "E: 대장간 이용";
            if (Near(DungeonRushVillage.Elder)) return "E: 촌장과 대화 · 실종된 전령";
            return Near(DungeonRushVillage.Guard) ? "E: 경비병과 대화" : "";
        }
    }
    private bool Near(Vector2 point) => Vector2.Distance(PlayerPosition, point) <= DungeonRushVillage.InteractionRadius;
    public bool Interact()
    {
        if (MenuOpen || EndingShown || Health <= 0 || InventoryOpen || ServiceOpen || DialogueOpen || JournalOpen || movement.IsRolling) return false;
        if (InCitadel || CanEnterCitadel) return InteractCitadel();
        if (InteractRequest()) return true;
        if (InMine) return InteractMine();
        if (CanEnterMine) { TravelMine(MineArea.Village, MineWest + Vector2.right * 90); return true; }
        if (InGrove) return InteractGrove();
        if (CanEnterGrove) { TravelGrove(GroveArea.Village, GroveWest + Vector2.right * 90); return true; }
        if (Near(InVillage ? DungeonRushVillage.Gate : DungeonRushVillage.ForestGate))
        {
            movement.InVillage = !InVillage;
            movement.TravelTo(InVillage ? DungeonRushVillage.Gate + Vector2.left * 85
                : DungeonRushVillage.ForestGate + Vector2.right * 85);
            combat.Reset();
            HitFeedback.Reset();
            SwingSoundDue = false;
            pausedAttackPressed = pausedRollPressed = false;
            CloseDialogue();
            if (InVillage) SaveVillageArrival();
            return true;
        }
        if (!InVillage) return InteractRescueDestination() || InteractMessenger();
        if (Near(DungeonRushVillage.InnDoor)) Service = VillageService.Inn;
        else if (Near(DungeonRushVillage.SmithDoor)) Service = VillageService.Blacksmith;
        else if (Near(DungeonRushVillage.Guard)) { ActiveSpeaker = QuestSpeaker.Guard; DialogueOpen = true; }
        else if (Near(DungeonRushVillage.Elder)) { ActiveSpeaker = QuestSpeaker.Elder; DialogueOpen = true; }
        else return false;
        combat.Reset();
        HitFeedback.Reset();
        SwingSoundDue = false;
        pausedAttackPressed = pausedRollPressed = false;
        return true;
    }
    public int ExperienceToNextLevel => 100 + (Level - 1) * 50;
    public float ExperienceProgress => Mathf.Clamp01((float)Experience / ExperienceToNextLevel);
    public int AttackBonus => Level - 1;
    public const float LevelUpNoticeDuration = 5f;
    public float LevelUpNoticeRemaining { get; private set; }
    public string LevelUpNotice { get; private set; } = "";
    private int noticeStartLevel, noticeStartAttack, noticeStartMaxHealth;
    private readonly HashSet<DungeonRushEnemies.Enemy> rewardedEnemies = new();
    public const int PotionHealing = 3;
    private readonly List<DungeonRushSword> weapons = new();
    public IReadOnlyList<DungeonRushSword> Weapons => weapons;
    public bool InventoryOpen { get; private set; }
    public bool CanChangeWeapon => !EndingShown && Health > 0 && !DialogueOpen && !JournalOpen && !combat.IsSwinging && !movement.IsRolling;

    public void AddWeapon(DungeonRushSword weapon)
    {
        if (weapon != null && !weapons.Contains(weapon)) weapons.Add(weapon);
    }

    public void SetInventoryOpen(bool open)
    {
        if (open && EndingShown) return;
        if (open) { SetJournalOpen(false); CloseService(); CloseDialogue(); }
        InventoryOpen = open;
        SwingSoundDue = false;
        pausedAttackPressed = pausedRollPressed = false;
    }

    public bool TryEquipWeapon(DungeonRushSword weapon)
    {
        if (!CanChangeWeapon || weapon == null || !weapons.Contains(weapon) || weapon == EquippedSword) return false;
        EquipSword(weapon);
        return true;
    }

    public int UsePotions(int requested)
    {
        if (EndingShown || Health <= 0 || requested <= 0) return 0;
        int used = 0;
        while (used < requested && Health < MaxHealth && Loot.TryConsumePotion())
        {
            Health = Mathf.Min(MaxHealth, Health + PotionHealing);
            used++;
        }
        return used;
    }

    public int AttackDamage(DungeonRushSword weapon) => weapon == null ? 0 : weapon.Damage + AttackBonus + (HasKeepsakeCharm ? 1 : 0) + UpgradeLevel(weapon) * UpgradeDamage;
    // Sustained attacks per second; sword averages all three combo recovery times.
    public static float AttackSpeed(DungeonRushSword weapon) => weapon == null ? 0f :
        weapon.Kind == DungeonRushWeaponKind.Sword
            ? 3f / (2f * DungeonRushCombat.RecoveryTime(weapon.Kind) + DungeonRushCombat.RecoveryTime(weapon.Kind, true))
            : 1f / DungeonRushCombat.RecoveryTime(weapon.Kind);

    private readonly DungeonRushMovement movement = new();
    private readonly DungeonRushCombat combat = new();
    private readonly DungeonRushEnemies enemies = new();
    private bool pausedAttackPressed;
    private bool pausedRollPressed;
    public DungeonRushHitFeedback HitFeedback { get; } = new();
    public DungeonRushLoot Loot { get; } = new();
    public bool SwingSoundDue { get; private set; }

    public Vector2 PlayerPosition => movement.Position;
    public DungeonRushFacing PlayerFacing => combat.IsSwinging
        ? DungeonRushMovement.FacingFor(combat.Aim)
        : movement.Facing;
    public bool IsPlayerRunning => Health > 0 && !combat.LocksMovement && movement.IsMoving;
    public float PlayerAnimationTime => Health <= 0 || combat.LocksMovement ? 0f : movement.AnimationTime;
    public IReadOnlyList<DungeonRushEnemies.Enemy> Enemies => Grove == GroveArea.Village && SproutQuest == VillageRequestStage.Active ? SproutRaiders : InCitadel || InVillage || InGrove || InMine ? NoEnemies : enemies.Active;
    public IReadOnlyList<DungeonRushEnemies.Arrow> Arrows => InCitadel || InVillage || InGrove || InMine ? NoArrows : enemies.Arrows;
    public int Health { get; private set; }
    public int Level { get; private set; }
    public int MaxHealth => 5 + Level + (HasSproutCharm ? 2 : 0);
    public int Experience { get; private set; }
    public bool Initialized { get; private set; }
    public int RemainingGroups => enemies.RemainingGroups;
    public bool Cleared { get; private set; }
    public bool IsFinished => EndingShown || Health <= 0;
    public DungeonRushSword EquippedSword { get; private set; }
    public DungeonRushCombat Combat => combat;
    public bool IsPlayerFlashing => combat.IsPlayerFlashing;
    public bool IsPlayerRolling => !EndingShown && Health > 0 && movement.IsRolling;
    public bool HasRollInvulnerability => movement.HasRollInvulnerability;
    public int RollSerial => movement.RollSerial;
    public float RollProgress => movement.RollProgress;

    public void EquipSword(DungeonRushSword sword)
    {
        AddWeapon(sword);
        EquippedSword = sword;
        combat.SelectWeapon(sword != null ? sword.Kind : DungeonRushWeaponKind.Sword);
        HitFeedback.Reset();
        SwingSoundDue = false;
        pausedAttackPressed = pausedRollPressed = false;
    }

    public void Restart(bool startInVillage = false)
    {
        InCitadel = movement.InCitadel = EndingShown = false;
        EndingDialogue = EndingEpilogue = ""; FinalBoss.Reset();
        ResetVillageRequests();
        ResetServices();
        ResetBossRewards();
        Level = 1;
        Health = MaxHealth;
        Experience = 0;
        rewardedEnemies.Clear();
        LevelUpNotice = "";
        LevelUpNoticeRemaining = 0f;
        Initialized = true;
        Cleared = false;
        InventoryOpen = false;
        JournalOpen = false;
        TrackedQuest = JournalQuest.Main;
        MainQuestKills = 0;
        MainQuestRewardClaimed = false;
        MessengerQuest = MessengerQuestStage.NotAccepted;
        LettersDelivered = false;
        Route = RescueRoute.None;
        RescueArrived = false;
        Mine = MineArea.None; movement.Mine = MineArea.None;
        MinersRescued = 0; MineParts = 0; LiftRepaired = false; MineArrived = false; mineDialogue = "";
        Grove = GroveArea.None;
        Guardian.Reset(); movement.Guardian = Guardian;
        Golem.Reset(); movement.Golem = Golem;
        HerbQuest = HerbQuestStage.NotAccepted;
        groveDialogue = "";
        movement.Grove = GroveArea.None;
        ActiveSpeaker = QuestSpeaker.Guard;
        movement.Reset();
        movement.InVillage = startInVillage;
        CloseDialogue();
        ForestQuest = ForestQuestStage.NotAccepted;
        ForestQuestKills = 0;
        combat.Reset();
        HitFeedback.Reset();
        pausedAttackPressed = pausedRollPressed = false;
        Loot.Reset();
        enemies.Reset();
        enemies.SpawnForestGroups();
        // Combat removes defeated enemies before RewardDefeat; retain the original target identities.
        mainQuestTargets.Clear();
        foreach (var enemy in enemies.Active) mainQuestTargets.Add(enemy);
    }

    public void Step(Vector2 direction, Vector2 aimPoint, bool attackPressed, bool attackHeld, bool rolling, float step)
    {
        SwingSoundDue = false;
        if (MenuOpen || EndingShown || InventoryOpen || ServiceOpen || DialogueOpen || JournalOpen) return;
        if (InCitadel && Health > 0) { StepCitadel(direction, aimPoint, attackPressed, attackHeld, rolling, step); return; }
        if (Grove == GroveArea.Village && SproutQuest == VillageRequestStage.Active && Health > 0)
        { StepSprout(direction, aimPoint, attackPressed, attackHeld, rolling, step); return; }
        if ((InGrove || InMine) && Health > 0)
        {
            if (Mine == MineArea.Depths && !Golem.Defeated && (Golem.Engaged || Vector2.Distance(PlayerPosition, Golem.Position) < 440))
            { StepGolem(direction, aimPoint, attackPressed, attackHeld, rolling, step); return; }
            if (Grove == GroveArea.Clearing && (Guardian.Engaged || Vector2.Distance(PlayerPosition, DungeonRushGuardian.Position) < 390f) && !Guardian.Defeated)
            { StepGuardian(direction, aimPoint, attackPressed, attackHeld, rolling, step); return; }
            StepExploration(direction, aimPoint, attackPressed, attackHeld, rolling, step, false);
            return;
        }
        StepExploration(direction, aimPoint, attackPressed, attackHeld, rolling, step, !InVillage);
    }

    private Vector2 queuedRollDirection;
    private static readonly List<DungeonRushEnemies.Enemy> EmptyTargets = new();
    private void QueueActions(Vector2 direction, bool pressed, bool rolling)
    {
        pausedAttackPressed |= pressed;
        if (rolling && !pausedRollPressed)
            queuedRollDirection = direction.sqrMagnitude > .001f ? direction.normalized : DungeonRushMovement.DirectionFor(movement.Facing);
        pausedRollPressed |= rolling;
    }
    private void StepExploration(Vector2 direction, Vector2 aim, bool pressed, bool held, bool rolling, float step, bool forest)
    {
        if (Health <= 0) return;
        QueueActions(direction, pressed, rolling);
        step = HitFeedback.Advance(Mathf.Max(0, step));
        if (step <= 0) return;
        pressed = pausedAttackPressed; rolling = pausedRollPressed;
        pausedAttackPressed = pausedRollPressed = false;
        LevelUpNoticeRemaining = Mathf.Max(0, LevelUpNoticeRemaining - step);
        if (LevelUpNoticeRemaining <= 0) LevelUpNotice = "";
        if (forest) enemies.TickRespawns(PlayerPosition, step);
        while (step > 0 && Health > 0)
        {
            float slice = Mathf.Min(step, 1f / 144f); step -= slice;
            if (rolling && movement.TryBeginRoll(queuedRollDirection, movement.Facing)) combat.CancelSwing();
            rolling = false;
            if (!movement.IsRolling && EquippedSword != null && combat.TryBeginSwing(PlayerPosition, aim, AttackDamage(EquippedSword), pressed, held))
                movement.Face(combat.Aim);
            pressed = false;
            float walk = movement.AdvanceRoll(slice);
            if (!combat.LocksMovement && walk > 0) movement.Move(direction, walk);
            var targets = forest ? enemies.Active : EmptyTargets;
            foreach (var enemy in targets) enemy.HitFlash = Mathf.Max(0, enemy.HitFlash - slice);
            combat.Tick(slice, EquippedSword, targets);
            if (forest) foreach (var enemy in combat.DefeatedEnemies) RewardDefeat(enemy);
            SwingSoundDue |= combat.IsSwingSoundDue;
            HitFeedback.Register(combat.Hits);
            if (forest)
            {
                Loot.Tick(PlayerPosition, slice);
                enemies.Chase(PlayerPosition, 1, slice);
                if (!HasRollInvulnerability && combat.TakeEnemyDamage(enemies.PlayerHit)) Health--;
            }
        }
        if (forest)
        {
            Cleared = enemies.Active.Count == 0;
            if (Cleared) enemies.Arrows.Clear();
        }
    }

    public void RewardDefeat(DungeonRushEnemies.Enemy enemy)
    {
        if (Health <= 0 || enemy == null || enemy.Health > 0 || !rewardedEnemies.Add(enemy)) return;
        if (!InVillage && mainQuestTargets.Contains(enemy))
            MainQuestKills = Mathf.Min(MainQuestTarget, MainQuestKills + 1);
        if (!InVillage && ForestQuest == ForestQuestStage.InProgress && enemy.Kind == DungeonRushEnemyKind.Wolf)
            ForestQuestKills = Mathf.Min(ForestQuestTarget, ForestQuestKills + 1);
        enemies.ScheduleRespawn(enemy);
        Loot.Spawn(enemy);
        GainExperience(enemy.ExperienceReward);
    }

    private void GainExperience(int amount)
    {
        int previousLevel = Level;
        int previousAttack = AttackDamage(EquippedSword);
        int previousMaxHealth = MaxHealth;
        Experience += amount;
        while (Experience >= ExperienceToNextLevel)
        {
            Experience -= ExperienceToNextLevel;
            Level++;
            Health = Mathf.Min(MaxHealth, Health + 2);
        }
        if (Level == previousLevel) return;
        if (LevelUpNoticeRemaining <= 0f || previousAttack != noticeStartAttack + previousLevel - noticeStartLevel)
        {
            noticeStartLevel = previousLevel;
            noticeStartAttack = previousAttack;
            noticeStartMaxHealth = previousMaxHealth;
        }
        int gained = Level - noticeStartLevel;
        LevelUpNotice = $"레벨 상승!  레벨 {noticeStartLevel} -> {Level}\n" +
            $"공격력 +{gained} ({noticeStartAttack} -> {noticeStartAttack + gained})    최대 체력 +{gained} ({noticeStartMaxHealth} -> {MaxHealth})";
        LevelUpNoticeRemaining = LevelUpNoticeDuration;
    }
}

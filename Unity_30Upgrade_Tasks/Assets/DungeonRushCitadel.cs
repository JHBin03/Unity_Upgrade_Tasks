using System.Collections.Generic;
using UnityEngine;

internal enum CitadelPhase { Dormant, SlashWarning, Slash, BlastWarning, Blast, Recovery, Defeated }

internal sealed class DungeonRushFinalBoss
{
    public static readonly Vector2 Position = new(170, 0);
    public const int MaxHealth = 140;
    public const float SlashRange = 210, BlastRadius = 105;
    public readonly DungeonRushEnemies.Enemy Body = new();
    public readonly List<DungeonRushEnemies.Enemy> Targets = new();
    public int AttackSerial { get; private set; }
    public CitadelPhase Phase { get; private set; }
    public float Time { get; private set; }
    public Vector2 Aim { get; private set; }
    public Vector2 BlastPoint { get; private set; }
    private bool blastNext, damageSpent;
    public int Health => Mathf.Max(0, Body.Health);
    public bool Defeated => Health == 0;
    public bool Engaged => Phase != CitadelPhase.Dormant && !Defeated;
    public float Duration => Phase switch {
        CitadelPhase.SlashWarning => .85f, CitadelPhase.Slash => .18f,
        CitadelPhase.BlastWarning => 1.1f, CitadelPhase.Blast => .28f,
        CitadelPhase.Recovery => 1.25f, _ => 0 };
    public string Status => Phase switch {
        CitadelPhase.SlashWarning => "검격 예고 · 붉은 부채꼴 밖이나 뒤로 피하세요",
        CitadelPhase.Slash => "검격!", CitadelPhase.BlastWarning => "지면 폭발 예고 · 고정된 원에서 벗어나세요",
        CitadelPhase.Blast => "지면 폭발!", CitadelPhase.Recovery => "반격 기회!",
        CitadelPhase.Defeated => "성채 군주 격파", _ => "성채 군주 · 다가가면 최후의 전투 시작" };
    public DungeonRushFinalBoss() { Reset(); }
    public void Reset()
    {
        Body.Position = Position; Body.Health = Body.MaxHealth = MaxHealth;
        Body.Immovable = true; Body.HitRadius = 38; Body.DamageMultiplier = 1; Body.HitFlash = 0;
        Targets.Clear(); Targets.Add(Body); blastNext = false; Leave();
    }
    public void Leave() { Phase = Defeated ? CitadelPhase.Defeated : CitadelPhase.Dormant; Time = 0; damageSpent = false; }
    public void CheckDefeat() { if (Defeated) { Phase = CitadelPhase.Defeated; Time = 0; Targets.Clear(); } }
    private void Set(CitadelPhase phase) { if (phase == CitadelPhase.Slash || phase == CitadelPhase.Blast) AttackSerial++; Phase = phase; Time = 0; damageSpent = false; }
    private void Begin(Vector2 player)
    {
        Aim = (player - Position).sqrMagnitude > 1 ? (player - Position).normalized : Vector2.left;
        BlastPoint = player + DungeonRushMovement.PlayerFootOffset;
        Set(blastNext ? CitadelPhase.BlastWarning : CitadelPhase.SlashWarning);
        blastNext = !blastNext;
    }
    public bool Tick(Vector2 player, float step)
    {
        CheckDefeat(); if (Defeated || step <= 0) return false;
        if (!Engaged) Begin(player);
        Body.HitFlash = Mathf.Max(0, Body.HitFlash - step);
        bool hit = false;
        while (step > .000001f)
        {
            float slice = Mathf.Min(step, Mathf.Min(1f / 144, Duration - Time));
            Time += slice; step -= slice;
            Vector2 offset = player + DungeonRushMovement.PlayerFootOffset - Position;
            bool inside = Phase == CitadelPhase.Slash
                ? offset.magnitude <= SlashRange + 14 && Vector2.Angle(Aim, offset) <= 65
                : Phase == CitadelPhase.Blast && Vector2.Distance(player + DungeonRushMovement.PlayerFootOffset, BlastPoint) <= BlastRadius + 14;
            if (inside && !damageSpent) { hit = true; damageSpent = true; }
            if (Time + .00001f < Duration) continue;
            switch (Phase)
            {
                case CitadelPhase.SlashWarning: Set(CitadelPhase.Slash); break;
                case CitadelPhase.BlastWarning: Set(CitadelPhase.Blast); break;
                case CitadelPhase.Slash:
                case CitadelPhase.Blast: Set(CitadelPhase.Recovery); break;
                default: Begin(player); break;
            }
        }
        return hit;
    }
}

internal sealed partial class DungeonRushRun
{
    public DungeonRushFinalBoss FinalBoss { get; } = new();
    public bool InCitadel { get; private set; }
    public bool EndingShown { get; private set; }
    public string EndingDialogue { get; private set; } = "";
    public string EndingEpilogue { get; private set; } = "";
    public static readonly Vector2 CitadelGate = new(690, 0), CitadelExit = new(-690, 0);
    public bool AtCitadelApproach => Grove == GroveArea.Clearing || Mine == MineArea.Depths;
    public bool CanEnterCitadel => !InCitadel && RescuedVillage && AtCitadelApproach && Near(CitadelGate);
    public string CitadelObjective => EndingShown ? "성채 군주 격파 · 여정 완료" : InCitadel
        ? "최후의 성채 · 성채 군주를 쓰러뜨리세요\n검격의 부채꼴과 지면 폭발의 원을 피하고 반격"
        : "마을 구출 완료 · 보스 구역 동쪽 성채 길로 이동 (E)\n출발 전 선택 의뢰를 마저 완료할 수 있습니다";
    private bool InteractCitadel()
    {
        if (InCitadel)
        {
            if (!Near(CitadelExit)) return false;
            FinalBoss.Leave(); InCitadel = movement.InCitadel = false;
            if (Route == RescueRoute.Forest) TravelGrove(GroveArea.Clearing, CitadelGate + Vector2.left * 85);
            else TravelMine(MineArea.Depths, CitadelGate + Vector2.left * 85);
            return true;
        }
        if (!CanEnterCitadel) return false;
        Guardian.Leave(); Golem.Leave();
        Grove = movement.Grove = GroveArea.None; Mine = movement.Mine = MineArea.None;
        movement.InVillage = false; InCitadel = movement.InCitadel = true;
        movement.TravelTo(CitadelExit + Vector2.right * 85);
        combat.Reset(); HitFeedback.Reset(); SwingSoundDue = false;
        pausedAttackPressed = pausedRollPressed = false; TrackedQuest = JournalQuest.Main;
        return true;
    }
    private void FinishJourney()
    {
        if (EndingShown || Health <= 0 || !FinalBoss.Defeated) return;
        bool forest = Route == RescueRoute.Forest;
        bool request = forest ? HasSproutCharm : HasKeepsakeCharm;
        EndingDialogue = forest
            ? "리아: 당신이 오염된 뿌리를 정화하고 성채의 어둠까지 끝냈어요. 잎그늘 마을의 모든 불빛이 당신을 기다려요."
            : "도란: 광부들을 구조하고 골렘과 성채 군주까지 쓰러뜨렸군요. 철등 마을의 종을 당신을 위해 울리겠습니다.";
        EndingDialogue += forest
            ? request ? "\n나리: 작은 새싹까지 지켜 주셨지요. 다음 봄에는 당신의 이름을 딴 나무가 자랄 거예요." : "\n나리: 성채는 잠잠해졌어요. 아직 어린 새싹은 우리의 손으로 지켜 가겠습니다."
            : request ? "\n하나: 아버지의 유품을 돌려주셔서 고마워요. 이제 편안한 마음으로 새 아침을 맞을 수 있어요." : "\n하나: 평화가 돌아왔네요. 아버지의 흔적은 제가 계속 찾아보겠습니다.";
        EndingEpilogue = forest
            ? "구한 마을: 잎그늘. 맑아진 거목 아래 주민들이 돌아왔고, 약초꾼들은 안전한 숲길을 다시 열었다."
            : "구한 마을: 철등. 구조된 광부들이 승강기와 갱도를 복구했고, 광산의 불빛은 밤마다 다시 켜졌다.";
        EndingEpilogue += forest
            ? request ? "\n선택 의뢰 완료: 살아남은 새싹이 자라 마을의 새로운 수호수가 되었다." : "\n선택 의뢰 미완료: 정원사들은 새싹을 돌보며 숲의 다음 수호자를 기다렸다."
            : request ? "\n선택 의뢰 완료: 하나는 유품을 가족의 묘에 바치고 광부들을 위한 작은 기념관을 열었다." : "\n선택 의뢰 미완료: 유족들은 남겨진 유품을 찾기 위해 복구된 갱도를 다시 살폈다.";
        EndingEpilogue += ForestQuest == ForestQuestStage.Completed
            ? "\n로완의 늑대 의뢰 완료: 늑대가 사라진 길로 상인과 여행자가 돌아왔다."
            : "\n로완의 늑대 의뢰 미완료: 경비대는 숲길 순찰을 계속하며 여행자를 호위했다.";
        EndingEpilogue += forest ? "\n다른 마을: 철등으로 향하는 다음 구조대가 새벽에 출발했다." : "\n다른 마을: 잎그늘로 향하는 다음 구조대가 새벽에 출발했다.";
        EndingShown = true; SaveProgress("성채 군주 처치 및 엔딩"); combat.Reset(); HitFeedback.Reset(); SwingSoundDue = false;
        pausedAttackPressed = pausedRollPressed = false;
    }
    private void StepCitadel(Vector2 direction, Vector2 aim, bool pressed, bool held, bool rolling, float step)
    {
        QueueActions(direction, pressed, rolling);
        step = HitFeedback.Advance(Mathf.Max(0, step)); if (step <= 0) return;
        pressed = pausedAttackPressed; rolling = pausedRollPressed;
        pausedAttackPressed = pausedRollPressed = false;
        while (step > 0 && Health > 0 && !EndingShown)
        {
            float slice = Mathf.Min(step, 1f / 144); step -= slice;
            if (rolling && movement.TryBeginRoll(queuedRollDirection, movement.Facing)) combat.CancelSwing();
            rolling = false;
            if (!movement.IsRolling && EquippedSword != null && combat.TryBeginSwing(PlayerPosition, aim, AttackDamage(EquippedSword), pressed, held)) movement.Face(combat.Aim);
            pressed = false;
            float walk = movement.AdvanceRoll(slice);
            if (walk > 0 && !combat.LocksMovement) movement.Move(direction, walk);
            combat.Tick(slice, EquippedSword, FinalBoss.Targets); SwingSoundDue |= combat.IsSwingSoundDue;
            HitFeedback.Register(combat.Hits); FinalBoss.CheckDefeat();
            if (FinalBoss.Defeated) { FinishJourney(); break; }
            bool hit = (FinalBoss.Engaged || Vector2.Distance(PlayerPosition, DungeonRushFinalBoss.Position) < 420) && FinalBoss.Tick(PlayerPosition, slice);
            if (!HasRollInvulnerability && combat.TakeEnemyDamage(hit)) Health--;
        }
        if (Health <= 0) { FinalBoss.Leave(); combat.CancelSwing(); }
    }
}

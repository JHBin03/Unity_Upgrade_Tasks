using System.Collections.Generic;
using UnityEngine;

internal enum VillageRequestStage { NotAccepted, Accepted, Active, Ready, Completed }
internal sealed partial class DungeonRushRun
{
    public VillageRequestStage SproutQuest { get; private set; }
    public VillageRequestStage KeepsakeQuest { get; private set; }
    public static readonly Vector2 SproutKeeper = new(-450, -210), Sprout = new(150, -230), KeepsakeKeeper = new(-310, -220), Keepsake = new(540, -270);
    public static readonly Vector2[] KeepsakeClues = { new(-500, -280), new(-80, -280), new(300, -280) };
    public int SproutHealth { get; private set; } = 6;
    public int SproutWave { get; private set; }
    public int KeepsakeClueMask { get; private set; }
    public int KeepsakeClueCount => ((KeepsakeClueMask & 1) != 0 ? 1 : 0) + ((KeepsakeClueMask & 2) != 0 ? 1 : 0) + ((KeepsakeClueMask & 4) != 0 ? 1 : 0);
    public bool HasSproutCharm => SproutQuest == VillageRequestStage.Completed;
    public bool HasKeepsakeCharm => KeepsakeQuest == VillageRequestStage.Completed;
    public string AccessoryStatus => "자동 장착 장신구: " + (HasSproutCharm ? "새싹의 이슬 목걸이 [최대 체력 +2]  " : "") + (HasKeepsakeCharm ? "광부의 기억 반지 [공격력 +1]" : "") + (!HasSproutCharm && !HasKeepsakeCharm ? "없음" : "");
    public readonly List<DungeonRushEnemies.Enemy> SproutRaiders = new();
    private bool requestDialogue;
    private bool requestForest;
    private float raidAttackTime;
    public string RequestObjective(bool forest) => forest
        ? SproutQuest == VillageRequestStage.NotAccepted ? "잎그늘 마을 남서쪽 정원사 나리에게 수락 (E)"
            : SproutQuest == VillageRequestStage.Completed ? "새싹 방어 완료 · 새싹의 이슬 목걸이 지급 / 자동 장착"
            : SproutQuest == VillageRequestStage.Ready ? "새싹 생존! 정원사 나리에게 완료 보고 (E)"
            : SproutQuest == VillageRequestStage.Active ? $"새싹 체력 {SproutHealth}/6 · 습격 {SproutWave}/3 · 남은 몬스터 {SproutRaiders.Count}"
            : "마을 남동쪽 새싹에서 E: 방어 시작 / 재도전 (세 차례 습격)"
        : KeepsakeQuest == VillageRequestStage.NotAccepted ? "철등 마을 남서쪽 유족 하나에게 수락 (E)"
            : KeepsakeQuest == VillageRequestStage.Completed ? "유품 전달 완료 · 광부의 기억 반지 지급 / 자동 장착"
            : KeepsakeQuest == VillageRequestStage.Ready ? "유품 회수! 철등 마을 유족 하나에게 전달 (E)"
            : $"붕괴 갱도 남쪽 흔적 {KeepsakeClueCount}/3 조사 (순서 자유, E) → 동쪽 유품 회수 (E)";
    private void ResetVillageRequests()
    {
        SproutQuest = KeepsakeQuest = VillageRequestStage.NotAccepted;
        SproutHealth = 6; SproutWave = KeepsakeClueMask = 0;
        SproutRaiders.Clear(); requestDialogue = false; raidAttackTime = 0;
    }
    public string RequestHint
    {
        get
        {
            if (Grove == GroveArea.Village)
            {
                if (Near(SproutKeeper)) return "E: 정원사 나리 · 새싹 방어 의뢰";
                if (Near(Sprout)) return "E: 새싹 방어 시작 / 상태 확인";
            }
            if (Mine == MineArea.Village && Near(KeepsakeKeeper)) return "E: 유족 하나 · 유품 탐색 의뢰";
            if (Mine == MineArea.Tunnels)
            {
                foreach (var clue in KeepsakeClues) if (Near(clue)) return "E: 유품의 흔적 조사";
                if (Near(Keepsake)) return "E: 낡은 유품 상자 조사";
            }
            return "";
        }
    }
    private void OpenRequest(bool forest, string text)
    {
        if (forest) OpenGroveDialogue(text); else OpenMineDialogue(text);
        requestDialogue = true; requestForest = forest;
        TrackedQuest = forest ? JournalQuest.SproutRequest : JournalQuest.KeepsakeRequest;
    }
    private bool InteractRequest()
    {
        if (Grove == GroveArea.Village && Near(SproutKeeper))
        {
            OpenRequest(true, SproutQuest == VillageRequestStage.Completed ? "새싹이 튼튼하게 자라고 있어요. 숲의 내일을 지켜 주셔서 고마워요! 새싹의 이슬 목걸이가 당신의 생명력을 지켜 줄 거예요."
                : SproutQuest == VillageRequestStage.Ready ? "세 번의 습격을 모두 막았군요! 새싹이 살아 있어요. 완료 보고를 하면 새싹의 이슬 목걸이를 드릴게요. 최대 체력이 2 증가해요."
                : "남동쪽 새싹을 노리는 몬스터를 막아 주세요. 새싹에서 E로 시작하면 두 마리씩 세 차례 습격해요. 모두 처치하고 새싹을 살려 돌아오세요. 실패해도 다시 도전할 수 있어요. 보상: 새싹의 이슬 목걸이 (최대 체력 +2).\n" + RequestObjective(true)); return true;
        }
        if (Grove == GroveArea.Village && Near(Sprout))
        {
            if (SproutQuest == VillageRequestStage.Accepted)
            { SproutQuest = VillageRequestStage.Active; SproutHealth = 6; SproutWave = 0; SpawnSproutWave(); }
            else OpenRequest(true, RequestObjective(true));
            return true;
        }
        if (Mine == MineArea.Village && Near(KeepsakeKeeper))
        {
            OpenRequest(false, KeepsakeQuest == VillageRequestStage.Completed ? "이 상자는 아버지의 것이 맞아요. 이제 마지막 인사를 전할 수 있겠어요. 고마워요. 광부의 기억 반지가 당신의 길에 힘이 되길 바라요."
                : KeepsakeQuest == VillageRequestStage.Ready ? "아버지의 이름이 새겨진 상자를 찾았군요! 유품을 전달해 주시면 광부의 기억 반지를 드릴게요. 모든 무기의 공격력이 1 증가해요."
                : "무너진 갱도에 아버지의 유품이 남아 있어요. 갱도 남쪽의 이름표, 발자국, 천 조각을 순서에 상관없이 조사하고 동쪽 상자를 찾아 주세요. 보상: 광부의 기억 반지 (공격력 +1).\n" + RequestObjective(false)); return true;
        }
        if (Mine == MineArea.Tunnels)
        {
            for (int i = 0; i < 3; i++) if (Near(KeepsakeClues[i]))
            {
                bool seen = (KeepsakeClueMask & (1 << i)) != 0;
                if (KeepsakeQuest == VillageRequestStage.Accepted) KeepsakeClueMask |= 1 << i;
                OpenRequest(false, KeepsakeQuest == VillageRequestStage.NotAccepted ? "먼저 철등 마을 유족 하나에게 의뢰를 수락하세요." : seen ? "이미 조사한 흔적입니다.\n" + RequestObjective(false)
                    : new[] { "광부의 이름표: ‘하나에게 돌려주세요.’", "잔해를 우회한 발자국이 동쪽으로 이어진다.", "찢어진 천 조각이 동쪽 유품 상자를 가리킨다." }[i] + "\n" + RequestObjective(false)); return true;
            }
            if (Near(Keepsake))
            {
                bool ready = KeepsakeQuest == VillageRequestStage.Accepted && KeepsakeClueMask == 7;
                if (ready) KeepsakeQuest = VillageRequestStage.Ready;
                OpenRequest(false, ready ? "흔적과 일치하는 이름이 새겨져 있다. 유품 상자를 회수했다! 유족 하나에게 돌아가자."
                    : KeepsakeQuest >= VillageRequestStage.Ready ? "유품은 이미 회수했습니다." : "주인을 확인할 수 없다. 의뢰를 수락하고 세 흔적을 모두 조사하자."); return true;
            }
        }
        return false;
    }
    private bool AtRequestNpc => requestForest ? Grove == GroveArea.Village && Near(SproutKeeper) : Mine == MineArea.Village && Near(KeepsakeKeeper);
    private void AdvanceRequestDialogue()
    {
        if (!AtRequestNpc) { CloseDialogue(); return; }
        var state = requestForest ? SproutQuest : KeepsakeQuest;
        if (state == VillageRequestStage.NotAccepted)
        { if (requestForest) SproutQuest = VillageRequestStage.Accepted; else KeepsakeQuest = VillageRequestStage.Accepted; CloseDialogue(); }
        else if (state == VillageRequestStage.Ready)
        {
            if (requestForest) { SproutQuest = VillageRequestStage.Completed; groveDialogue = "새싹을 지켜 주셔서 고마워요! 숲의 내일이 살아났어요. 새싹의 이슬 목걸이 지급 / 자동 장착: 최대 체력 +2."; }
            else { KeepsakeQuest = VillageRequestStage.Completed; mineDialogue = "아버지의 유품을 되찾아 주셨군요. 이제 마지막 인사를 전할 수 있겠어요. 광부의 기억 반지 지급 / 자동 장착: 모든 무기 공격력 +1."; }
        }
        else CloseDialogue();
        if (state == VillageRequestStage.Ready) SaveProgress("선택 의뢰 보상");
    }
    public string RequestDialogueAction => !AtRequestNpc ? "확인 / 닫기 (E)" : (requestForest ? SproutQuest : KeepsakeQuest) switch
    {
        VillageRequestStage.NotAccepted => "의뢰 수락 (E)",
        VillageRequestStage.Ready => "완료 보고 / 장신구 받기 (E)",
        _ => "확인 / 닫기 (E)"
    };
    private void SpawnSproutWave()
    {
        SproutWave++; raidAttackTime = 0;
        for (int i = 0; i < 2; i++) SproutRaiders.Add(new DungeonRushEnemies.Enemy
        { Kind = DungeonRushEnemyKind.Wolf, Health = 3, MaxHealth = 3, Position = Sprout + new Vector2(i == 0 ? -260 : 260, -25), State = DungeonRushEnemyState.Moving });
    }
    private void StepSprout(Vector2 direction, Vector2 aim, bool pressed, bool held, bool rolling, float step)
    {
        QueueActions(direction, pressed, rolling);
        step = HitFeedback.Advance(Mathf.Max(0, step));
        if (step <= 0) return;
        pressed = pausedAttackPressed; rolling = pausedRollPressed;
        pausedAttackPressed = pausedRollPressed = false;
        while (step > 0 && SproutQuest == VillageRequestStage.Active && Health > 0)
        {
            float slice = Mathf.Min(step, 1f / 144f); step -= slice;
            if (rolling && movement.TryBeginRoll(queuedRollDirection, movement.Facing)) combat.CancelSwing();
            rolling = false;
            if (!movement.IsRolling && EquippedSword != null && combat.TryBeginSwing(PlayerPosition, aim, AttackDamage(EquippedSword), pressed, held)) movement.Face(combat.Aim);
            pressed = false;
            float walk = movement.AdvanceRoll(slice);
            if (!combat.LocksMovement && walk > 0) movement.Move(direction, walk);
            combat.Tick(slice, EquippedSword, SproutRaiders);
            SwingSoundDue |= combat.IsSwingSoundDue; HitFeedback.Register(combat.Hits);
            bool biting = false;
            foreach (var enemy in SproutRaiders)
            {
                enemy.HitFlash = Mathf.Max(0, enemy.HitFlash - slice);
                float move = enemy.AdvanceReaction(slice);
                Vector2 delta = Sprout - enemy.Position; enemy.Facing = delta.normalized;
                enemy.AnimationTime += slice;
                if (delta.magnitude > 28.05f) enemy.Position += delta.normalized * Mathf.Min(65 * move, delta.magnitude - 28);
                else if (move > 0) biting = true;
            }
            raidAttackTime = biting ? raidAttackTime + slice : 0;
            if (raidAttackTime >= 1) { raidAttackTime -= 1; SproutHealth--; foreach (var enemy in SproutRaiders) if (Vector2.Distance(enemy.Position, Sprout) <= 29) enemy.AttackSerial++; }
            if (SproutHealth <= 0)
            {
                SproutQuest = VillageRequestStage.Accepted; SproutRaiders.Clear(); combat.Reset();
                OpenRequest(true, "새싹이 쓰러져 방어에 실패했어요. 새싹에서 E로 다시 도전할 수 있어요. 보상은 아직 지급되지 않았어요.");
            }
            else if (SproutRaiders.Count == 0)
            {
                if (SproutWave < 3) SpawnSproutWave();
                else { SproutQuest = VillageRequestStage.Ready; combat.Reset(); }
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

internal enum MineArea { None, Village, Tunnels, Depths }
internal sealed partial class DungeonRushRun
{
    public MineArea Mine { get; private set; }
    public bool InMine => Mine != MineArea.None;
    public bool CanEnterMine => !InVillage && !InGrove && !InMine && Route == RescueRoute.Mine && RescueArrived && Near(MineRescuePoint);
    public int MinersRescued { get; private set; }
    public int MineParts { get; private set; }
    public bool LiftRepaired { get; private set; }
    public bool MineArrived { get; private set; }
    public int MinePartCount => ((MineParts & 1) != 0 ? 1 : 0) + ((MineParts & 2) != 0 ? 1 : 0) + ((MineParts & 4) != 0 ? 1 : 0);
    public bool CanRepairLift => MinersRescued == 7 && MineParts == 7;
    private string mineDialogue = "";
    public static readonly Vector2 MineWest = new(-690, 0), MineEast = new(690, 0), MineForeman = new(-100, -110);
    public static readonly Vector2[] TrappedMiners = { new(-410, 110), new(50, -170), new(400, 120) };
    public static readonly Vector2[] LiftParts = { new(-400, -150), new(20, 130), new(410, -150) };
    public static readonly string[] LiftPartNames = { "승강기 톱니바퀴", "강철 케이블", "동력 수정" };
    public static readonly Rect[] MineHouses = { new(-470, 90, 190, 130), new(-70, 170, 170, 130), new(210, 100, 170, 130) };
    public string MineAreaName => Mine == MineArea.Village ? "폐광 입구 · 철등 광산 마을" : Mine == MineArea.Tunnels ? "지하 갱도 · 붕괴 구역" : "갱도 아래층 · 광석 골렘의 공동";
    public string MineSpeakerName => Mine == MineArea.Village ? "광산 감독 · 도란" : Mine == MineArea.Depths ? "광석 골렘" : "갱도 구조 기록";
    public string MineObjective => MineArrived ? "광부 구조 3/3 · 부품 3/3 · 승강기 수리 완료\n갱도 아래층 도착 · " + (Golem.Defeated ? "광석 골렘 제압 완료" : "광석 골렘 발견 · 돌진을 기둥으로 유도해 핵 공격")
        : LiftRepaired ? "승강기 수리 완료 · 동쪽 승강기로 아래층 이동 (E)"
        : $"광부 구조 {MinerCount}/3 · 승강기 부품 {MinePartCount}/3\n" + (CanRepairLift ? "동쪽 승강기를 수리하세요 (E)" : InMine ? "지하 갱도에서 고립된 광부 구조와 부품 수집 (E)" : "숲길 동쪽 입구에서 E: 광산 마을 진입");
    public int MinerCount => ((MinersRescued & 1) != 0 ? 1 : 0) + ((MinersRescued & 2) != 0 ? 1 : 0) + ((MinersRescued & 4) != 0 ? 1 : 0);
    public string MineInteractionHint
    {
        get
        {
            if (Near(MineWest)) return Mine == MineArea.Village ? "E: 숲길로 돌아가기" : Mine == MineArea.Tunnels ? "E: 광산 마을로 돌아가기" : "E: 승강기로 윗층 이동";
            if (Mine == MineArea.Village && Near(MineForeman)) return "E: 감독 도란 · 광부 구조 안내";
            if (Mine == MineArea.Tunnels)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (Near(TrappedMiners[i])) return (MinersRescued & (1 << i)) == 0 ? "E: 잔해를 치우고 광부 구조" : "E: 구조 완료 지점 조사";
                    if (Near(LiftParts[i])) return (MineParts & (1 << i)) == 0 ? "E: " + LiftPartNames[i] + " 수집" : "E: 부품 회수 지점 조사";
                }
            }
            if (Near(MineEast) && Mine != MineArea.Depths) return Mine == MineArea.Village ? "E: 폐광 지하 갱도 진입" : LiftRepaired ? "E: 승강기로 아래층 이동" : "E: 승강기 수리 조건 확인 / 수리";
            return "";
        }
    }
    public IEnumerable<(Vector2 position, string text)> MineMarkers
    {
        get
        {
            yield return (MineWest + Vector2.up * 60, Mine == MineArea.Depths ? "< 승강기 · 윗층 [E]" : "< 돌아가기 [E]");
            if (Mine == MineArea.Village)
            {
                yield return (KeepsakeKeeper + Vector2.down * 28, "유족 하나 · 탐색 의뢰 [E]");
                yield return (MineForeman + Vector2.down * 25, "감독 도란 [E]");
                if (MineRewardClaimed) yield return (new Vector2(650, 205), "철등 마을 · 광산 복구 중");
                yield return (MineEast, "폐광 입구 > [E]");
            }
            else if (Mine == MineArea.Tunnels)
            {
                for (int i = 0; i < 3; i++)
                {
                    yield return (TrappedMiners[i] + Vector2.down * 25, (MinersRescued & (1 << i)) == 0 ? "! 고립된 광부 [E]" : "광부 대피 완료");
                    yield return (LiftParts[i] + Vector2.down * 28, (MineParts & (1 << i)) == 0 ? LiftPartNames[i] + " [E]" : "부품 회수 완료");
                }
                for (int clue = 0; clue < 3; clue++) yield return (KeepsakeClues[clue] + Vector2.down * 28, ((KeepsakeClueMask & (1 << clue)) != 0 ? "조사 완료 · " : "[E] ") + new[] { "이름표", "발자국", "천 조각" }[clue]);
                yield return (Keepsake + Vector2.down * 28, KeepsakeQuest >= VillageRequestStage.Ready ? "유품 회수 완료" : "유품 상자 [E]");
                yield return (MineEast, LiftRepaired ? "승강기 · 아래층 > [E]" : "고장 난 승강기 [E]");
            }
            else { yield return (Golem.Position + Vector2.down * 100, Golem.Defeated ? "광석 골렘 제압 완료" : "보스 · 광석 골렘");
                foreach (Vector2 pillar in DungeonRushGolem.Pillars) yield return (pillar + Vector2.down * 45, "돌진 유도 · 돌기둥"); }
        }
    }
    private void TravelMine(MineArea area, Vector2 spawn)
    {
        Golem.Leave();
        Mine = area; movement.Mine = area; movement.InVillage = false; movement.TravelTo(spawn);
        CloseDialogue(); combat.Reset(); HitFeedback.Reset(); SwingSoundDue = false;
        pausedAttackPressed = pausedRollPressed = false;
        SaveVillageArrival();
    }
    private void OpenMineDialogue(string text)
    {
        mineDialogue = text; DialogueOpen = true; TrackedQuest = JournalQuest.Main;
        combat.Reset(); HitFeedback.Reset(); SwingSoundDue = false; pausedAttackPressed = pausedRollPressed = false;
    }
    private bool InteractMine()
    {
        if (Near(MineWest))
        {
            if (Mine == MineArea.Village) TravelMine(MineArea.None, MineRescuePoint + Vector2.left * 85);
            else TravelMine(Mine == MineArea.Depths ? MineArea.Tunnels : MineArea.Village, MineEast + Vector2.left * 85);
            return true;
        }
        if (Mine == MineArea.Village && Near(MineForeman))
        {
            OpenMineDialogue(MineRewardClaimed ? "광석 골렘을 제압했군요! 광부들이 모두 돌아와 갱도를 복구하고 있습니다. 불을 다시 밝히고 보급을 시작했어요. 골렘의 충격파 망치는 인벤토리에 있습니다. 강타하면 충격파가 퍼집니다. 골렘 공동 동쪽에 최후의 성채로 가는 길이 열렸습니다. 떠나기 전에 하나의 선택 의뢰도 살펴주세요." : "폐광 붕괴로 세 광부가 갱도에 고립됐습니다. 동쪽 입구로 들어가 잔해를 치워 구조해 주세요. 톱니바퀴, 강철 케이블, 동력 수정도 모아 주세요. 모두 구하면 광부들이 승강기 수리를 도울 겁니다. 아래층에는 광석 골렘이 있습니다.\n" + MineObjective); return true;
        }
        if (Mine == MineArea.Tunnels)
        {
            for (int i = 0; i < 3; i++)
            {
                int bit = 1 << i;
                if (Near(TrappedMiners[i]))
                {
                    bool rescued = (MinersRescued & bit) != 0; MinersRescued |= bit;
                    OpenMineDialogue(rescued ? "이 광부는 이미 안전한 마을로 대피했다." : "잔해를 치우고 고립된 광부를 구했다! 광부가 밝혀진 서쪽 통로로 마을에 대피했다. ‘고맙습니다! 모두 구하면 승강기 수리를 돕겠습니다.’\n" + MineObjective); return true;
                }
                if (Near(LiftParts[i]))
                {
                    bool collected = (MineParts & bit) != 0; MineParts |= bit;
                    OpenMineDialogue(collected ? "이미 회수한 부품이다.\n" + MineObjective : LiftPartNames[i] + " 회수!\n" + MineObjective); return true;
                }
            }
        }
        if (Near(MineEast) && Mine != MineArea.Depths)
        {
            if (Mine == MineArea.Village) TravelMine(MineArea.Tunnels, MineWest + Vector2.right * 85);
            else if (LiftRepaired)
            {
                TravelMine(MineArea.Depths, MineWest + Vector2.right * 85); MineArrived = true;
                OpenMineDialogue(MineRewardClaimed ? "골렘이 사라진 안전한 공동이다. 충격파 망치 보상은 이미 받았다. 마을은 복구 중이다." : "수리한 승강기를 타고 갱도 아래층에 도착했다. 푸른 광석이 박힌 거대한 광석 골렘이 공동을 지키고 있다! 충격파는 구르기로 피하고 직선 돌진을 돌기둥으로 유도하자. 충돌하면 3초간 기절하며 핵이 드러나 피해를 2배로 받는다. 체력 절반 이하에서는 공격 조합이 길어진다.");
            }
            else if (CanRepairLift)
            {
                LiftRepaired = true;
                OpenMineDialogue("구조된 광부들과 함께 톱니바퀴, 강철 케이블, 동력 수정을 설치했다. 승강기 수리 완료! 대화를 닫고 다시 E를 누르면 아래층으로 내려간다.");
            }
            else OpenMineDialogue("승강기가 고장 나 있다. 광부 세 명을 모두 구조하고 부품 세 개를 모아야 안전하게 수리할 수 있다.\n" + MineObjective);
            return true;
        }
        return false;
    }
    public static Vector2 MoveMine(MineArea area, Vector2 position, Vector2 displacement, float radius)
    {
        int steps = Mathf.CeilToInt(displacement.magnitude / 8f);
        if (steps == 0) return position;
        Vector2 stride = displacement / steps;
        bool Clear(Vector2 point)
        {
            if (area == MineArea.Village) foreach (Rect house in MineHouses)
                if (new Rect(house.x - radius, house.y - radius, house.width + radius * 2, house.height + radius * 2).Contains(point)) return false;
            if (area == MineArea.Depths && Vector2.Distance(point, new Vector2(180, 65)) < 80 + radius) return false;
            return true;
        }
        for (int i = 0; i < steps; i++)
        {
            Vector2 next = position + stride;
            if (Clear(next)) position = next;
            else
            {
                Vector2 x = new(next.x, position.y); if (Clear(x)) position = x;
                Vector2 y = new(position.x, next.y); if (Clear(y)) position = y;
            }
        }
        return position;
    }
}


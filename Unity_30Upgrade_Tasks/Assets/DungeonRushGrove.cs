using System.Collections.Generic;
using UnityEngine;

internal enum GroveArea { None, Village, Corrupted, Clearing }
internal enum HerbQuestStage { NotAccepted, Basket, Sap, Journal, Guardian, Arrived }

internal sealed partial class DungeonRushRun
{
    public GroveArea Grove { get; private set; }
    public HerbQuestStage HerbQuest { get; private set; }
    public bool InGrove => Grove != GroveArea.None;
    public bool CanEnterGrove => !InVillage && !InGrove && !InMine && Route == RescueRoute.Forest && RescueArrived && Near(ForestRescuePoint);
    public string GroveAreaName => Grove == GroveArea.Village ? "거목 아래 · 잎그늘 마을" : Grove == GroveArea.Corrupted ? "오염된 숲 · 검은 수액 지대" : "수호수의 공터 · 보스 구역";
    public static readonly Vector2 GroveWest = new(-690, 0), GroveEast = new(690, 0);
    public static readonly Vector2 GroveResident = new(-100, -100), HerbBasket = new(-430, -70), CorruptSap = new(30, 0), HerbJournal = new(420, -50);
    public static readonly Rect[] GroveHouses = { new(-450, 70, 180, 130), new(130, 70, 180, 130), new(-60, 195, 120, 145) };
    private string groveDialogue = "";
    public string GroveSpeakerName => Grove == GroveArea.Village ? "숲 마을 주민 · 리아" : Grove == GroveArea.Clearing ? "오염된 수호수" : "약초꾼의 흔적";
    public string HerbObjective => HerbQuest switch
    {
        HerbQuestStage.NotAccepted => "거목 아래 숲 마을 · 주민 리아에게 이야기 듣기 (E)",
        HerbQuestStage.Basket => "흔적 0/3 · 오염된 숲 서쪽의 약초 바구니 조사 (E)",
        HerbQuestStage.Sap => "흔적 1/3 · 숲 중앙의 검은 수액 조사 (E)",
        HerbQuestStage.Journal => "흔적 2/3 · 숲 동쪽의 약초꾼 기록 조사 (E)",
        HerbQuestStage.Guardian => "흔적 3/3 · 동쪽 뿌리길을 통해 수호수의 공터로 이동 (E)",
        _ => Guardian.Defeated ? "오염된 수호수 제압 완료 · 뿌리의 오염을 잠재웠다" : "수호수의 보스 공터 도착 · 오염된 수호수 발견\n뿌리와 부채꼴 예고를 피하고 공격 뒤 빈틈에 반격하세요"
    };
    public string GroveInteractionHint
    {
        get
        {
            if (Near(GroveWest)) return Grove == GroveArea.Village ? "E: 정찰병이 있는 숲길로 돌아가기" : Grove == GroveArea.Corrupted ? "E: 잎그늘 마을로 돌아가기" : "E: 오염된 숲으로 돌아가기";
            if (Grove == GroveArea.Village && Near(GroveResident)) return "E: 주민 리아 · 사라진 약초꾼";
            if (Grove == GroveArea.Corrupted)
            {
                if (Near(HerbBasket)) return "E: 버려진 약초 바구니 조사";
                if (Near(CorruptSap)) return "E: 검은 수액 조사";
                if (Near(HerbJournal)) return "E: 약초꾼의 기록 조사";
            }
            if (Near(GroveEast) && Grove != GroveArea.Clearing)
                return Grove == GroveArea.Village ? "E: 오염된 숲으로 이동" : HerbQuest >= HerbQuestStage.Guardian ? "E: 수호수의 보스 공터로 이동" : "E: 뿌리길 조사 · 먼저 흔적을 순서대로 찾으세요";
            return "";
        }
    }
    public IEnumerable<(Vector2 position, string text)> GroveMarkers
    {
        get
        {
            yield return (GroveWest + Vector2.up * 60, "< 돌아가기 [E]");
            if (Grove == GroveArea.Village)
            {
                yield return (new Vector2(0, 100), ForestRewardClaimed ? "잎그늘 마을 · 오염 정화 완료" : "잎그늘 마을 · 생명의 거목");
                yield return (SproutKeeper + Vector2.down * 28, "정원사 나리 · 방어 의뢰 [E]");
                yield return (Sprout + Vector2.down * 26, $"새싹 {SproutHealth}/6 · 방어 [E]");
                yield return (GroveResident + Vector2.down * 24, "주민 리아 [E]");
                yield return (GroveEast, "오염된 숲 > [E]");
            }
            else if (Grove == GroveArea.Corrupted)
            {
                yield return (HerbBasket, (HerbQuest == HerbQuestStage.Basket ? "! " : "") + "1. 약초 바구니 [E]");
                yield return (CorruptSap, (HerbQuest == HerbQuestStage.Sap ? "! " : "") + "2. 검은 수액 [E]");
                yield return (HerbJournal, (HerbQuest == HerbQuestStage.Journal ? "! " : "") + "3. 약초꾼의 기록 [E]");
                yield return (GroveEast, HerbQuest >= HerbQuestStage.Guardian ? "수호수의 공터 > [E]" : "뿌리로 막힌 길 [E]");
            }
            else yield return (new Vector2(150, -95), "보스 · 오염된 수호수");
        }
    }
    private void TravelGrove(GroveArea area, Vector2 spawn)
    {
        Guardian.Leave();
        Grove = area;
        movement.Grove = area;
        movement.InVillage = false;
        movement.TravelTo(spawn);
        CloseDialogue(); combat.Reset(); HitFeedback.Reset(); SwingSoundDue = false;
        pausedAttackPressed = pausedRollPressed = false;
        SaveVillageArrival();
    }
    private void OpenGroveDialogue(string text)
    {
        groveDialogue = text; DialogueOpen = true;
        combat.Reset(); HitFeedback.Reset(); SwingSoundDue = false;
        pausedAttackPressed = pausedRollPressed = false;
    }
    private bool InteractGrove()
    {
        if (Near(GroveWest))
        {
            if (Grove == GroveArea.Village) TravelGrove(GroveArea.None, ForestRescuePoint + Vector2.right * 85);
            else TravelGrove(Grove == GroveArea.Corrupted ? GroveArea.Village : GroveArea.Corrupted, GroveEast + Vector2.left * 85);
            return true;
        }
        if (Grove == GroveArea.Village && Near(GroveResident))
        {
            OpenGroveDialogue(ForestRewardClaimed ? "수호수의 오염이 걷히고 마을의 뿌리가 다시 살아났어요! 주민들도 집 밖으로 나왔어요. 고마워요. 수호수의 가시 창은 인벤토리에 있어요. 일직선의 적들을 관통한답니다. 수호수 공터 동쪽에 최후의 성채로 가는 길이 열렸어요. 떠나기 전에 나리의 선택 의뢰도 살펴주세요." : HerbQuest == HerbQuestStage.NotAccepted
                ? "약초꾼 세린이 검은 수액의 원인을 찾으러 동쪽 숲에 간 뒤 돌아오지 않았어요. 서쪽 바구니, 중앙 수액, 동쪽 기록 순서로 흔적을 찾아주세요. 거목의 뿌리도 시들고 있어요."
                : "세린의 바구니에서 시작해 검은 수액과 기록을 따라가세요. 수호수의 공터로 가는 길을 찾을 수 있을 거예요.");
            return true;
        }
        if (Grove == GroveArea.Corrupted)
        {
            int clue = Near(HerbBasket) ? 0 : Near(CorruptSap) ? 1 : Near(HerbJournal) ? 2 : -1;
            if (clue >= 0)
            {
                var required = (HerbQuestStage)(clue + 1);
                if (HerbQuest == required)
                {
                    HerbQuest = (HerbQuestStage)((int)HerbQuest + 1);
                    OpenGroveDialogue(clue == 0 ? "세린의 약초 바구니다. 말라 버린 정화초와 검은 얼룩이 남아 있다. 끌린 발자국이 숲 중앙의 검은 수액으로 이어진다."
                        : clue == 1 ? "검은 수액에서 약초 바구니와 같은 냄새가 난다. 병든 뿌리를 타고 오염이 퍼지고 있다. 동쪽에 세린이 남긴 종이가 보인다."
                        : "세린의 기록: ‘오염은 수호수의 뿌리에서 시작됐다. 정화초로 뿌리의 봉인을 풀었다. 나는 동쪽 공터로 간다.’ 기록의 표식대로 뿌리길이 열렸다!");
                }
                else OpenGroveDialogue(HerbQuest < required ? "아직 이 흔적의 의미를 알 수 없다. " + HerbObjective : "이미 조사한 흔적이다. " + HerbObjective);
                return true;
            }
        }
        if (Near(GroveEast) && Grove != GroveArea.Clearing)
        {
            if (Grove == GroveArea.Village) TravelGrove(GroveArea.Corrupted, GroveWest + Vector2.right * 85);
            else if (HerbQuest >= HerbQuestStage.Guardian)
            {
                TravelGrove(GroveArea.Clearing, GroveWest + Vector2.right * 85);
                HerbQuest = HerbQuestStage.Arrived;
                OpenGroveDialogue(ForestRewardClaimed ? "오염이 걷힌 수호수의 공터다. 가시 창 보상은 이미 받았다. 마을에 생명이 돌아오고 있다." : "보스 공터에 도착했다. 숲을 지키던 수호수의 몸을 검은 수액이 뒤덮고 있다. 세린의 흔적은 그 뿌리 앞까지 이어진다. 오염의 근원을 찾았다!");
            }
            else OpenGroveDialogue("뒤엉킨 뿌리가 공터로 가는 길을 막고 있다. 주민의 이야기와 세 흔적을 차례로 조사해 길을 찾아야 한다.");
            return true;
        }
        return false;
    }
    private void AdvanceGroveDialogue()
    {
        if (Grove == GroveArea.Village && Near(GroveResident) && HerbQuest == HerbQuestStage.NotAccepted)
        { HerbQuest = HerbQuestStage.Basket; TrackedQuest = JournalQuest.Main; }
        CloseDialogue();
    }
    public static Vector2 MoveGrove(GroveArea area, Vector2 position, Vector2 displacement, float radius)
    {
        int steps = Mathf.CeilToInt(displacement.magnitude / 8f);
        if (steps == 0) return position;
        Vector2 stride = displacement / steps;
        bool CanEnter(Vector2 point)
        {
            if (area == GroveArea.Village)
            {
                foreach (Rect house in GroveHouses)
                    if (new Rect(house.x - radius, house.y - radius, house.width + radius * 2, house.height + radius * 2).Contains(point)) return false;
                if (Vector2.Distance(point, new Vector2(0, 150)) < 64 + radius) return false;
            }
            if (area == GroveArea.Clearing && Vector2.Distance(point, new Vector2(150, 80)) < 68 + radius) return false;
            return true;
        }
        for (int i = 0; i < steps; i++)
        {
            Vector2 next = position + stride;
            if (CanEnter(next)) position = next;
            else
            {
                Vector2 x = new(next.x, position.y); if (CanEnter(x)) position = x;
                Vector2 y = new(position.x, next.y); if (CanEnter(y)) position = y;
            }
        }
        return position;
    }
}

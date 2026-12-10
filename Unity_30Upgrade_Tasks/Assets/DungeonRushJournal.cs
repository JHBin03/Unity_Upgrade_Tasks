using UnityEngine;

internal enum JournalQuest { Main, WolfRequest, SproutRequest, KeepsakeRequest }
internal enum JournalStatus { NotAccepted, InProgress, Completed, RewardClaimed }

internal sealed partial class DungeonRushRun
{
    public const int MainQuestTarget = DungeonRushEnemies.GroupCount * 3;
    public const int MainQuestGold = 30, MainQuestExperience = 150;
    public bool JournalOpen { get; private set; }
    public JournalQuest TrackedQuest { get; private set; }
    public int MainQuestKills { get; private set; }
    public bool MainQuestRewardClaimed { get; private set; }
    private readonly System.Collections.Generic.HashSet<DungeonRushEnemies.Enemy> mainQuestTargets = new();
    public JournalStatus QuestStatus(JournalQuest quest) => quest == JournalQuest.SproutRequest || quest == JournalQuest.KeepsakeRequest
        ? RequestJournalStatus(quest) : quest == JournalQuest.Main
        ? EndingShown ? JournalStatus.RewardClaimed : RescuedVillage ? JournalStatus.InProgress
            : LettersDelivered ? JournalStatus.InProgress
            : MainQuestRewardClaimed ? JournalStatus.RewardClaimed
            : MessengerQuest == MessengerQuestStage.LetterRecovered ? JournalStatus.Completed
            : MessengerQuest == MessengerQuestStage.NotAccepted ? JournalStatus.NotAccepted : JournalStatus.InProgress
        : ForestQuest == ForestQuestStage.NotAccepted ? JournalStatus.NotAccepted
            : ForestQuest == ForestQuestStage.Completed ? JournalStatus.RewardClaimed
            : ForestQuestReady ? JournalStatus.Completed : JournalStatus.InProgress;
    private JournalStatus RequestJournalStatus(JournalQuest quest)
    {
        var state = quest == JournalQuest.SproutRequest ? SproutQuest : KeepsakeQuest;
        return state == VillageRequestStage.NotAccepted ? JournalStatus.NotAccepted : state == VillageRequestStage.Completed ? JournalStatus.RewardClaimed : state == VillageRequestStage.Ready ? JournalStatus.Completed : JournalStatus.InProgress;
    }
    public string QuestTitle(JournalQuest quest) => quest == JournalQuest.SproutRequest ? "새싹을 지켜라" : quest == JournalQuest.KeepsakeRequest ? "무너진 갱도의 유품" : quest == JournalQuest.Main
        ? RescuedVillage ? "최후의 성채" : Route == RescueRoute.Forest ? "숲 마을을 구하라" : Route == RescueRoute.Mine ? "광산 마을을 구하라"
            : LettersDelivered ? "두 마을의 구조 요청" : "실종된 전령" : "로완의 늑대 의뢰";
    public static string QuestCategory(JournalQuest quest) => quest == JournalQuest.Main ? "메인 퀘스트" : "선택 의뢰";
    public string QuestStatusText(JournalQuest quest) => QuestStatus(quest) switch
    {
        JournalStatus.NotAccepted => "미수락",
        JournalStatus.InProgress => "진행 중",
        JournalStatus.Completed => "완료 · 보상 미수령",
        _ => "보상 수령"
    };
    public string QuestObjective(JournalQuest quest)
    {
        if (quest == JournalQuest.SproutRequest || quest == JournalQuest.KeepsakeRequest) return RequestObjective(quest == JournalQuest.SproutRequest);
        if (quest == JournalQuest.Main && RescuedVillage) return CitadelObjective;
        if (quest == JournalQuest.Main)
            return RescuedVillage ? (Route == RescueRoute.Forest
                ? "숲 마을 구출 완료 · 수호수의 가시 창 지급 완료\n인벤토리(I)에서 장착 · 리아에게 돌아가 소식 듣기"
                : "광산 마을 구출 완료 · 골렘의 충격파 망치 지급 완료\n인벤토리(I)에서 장착 · 도란에게 돌아가 소식 듣기") : MessengerObjective;
        return $"늑대 처치 {ForestQuestKills}/{ForestQuestTarget}" + (QuestStatus(quest) switch
        {
            JournalStatus.NotAccepted => "\n마을 경비병 로완에게 E로 수락",
            JournalStatus.Completed => "\n로완에게 돌아가 완료 보고 (E)",
            JournalStatus.RewardClaimed => "\n로완에게 보고 · 보상 수령 완료",
            _ => "\n수락한 이후 처치한 늑대만 집계"
        });
    }
    public string TrackedQuestHUD => $"[{QuestCategory(TrackedQuest)}] {QuestTitle(TrackedQuest)}\n{QuestStatusText(TrackedQuest)} · {QuestObjective(TrackedQuest)}";
    public bool TrackQuest(JournalQuest quest)
    {
        if (quest != JournalQuest.Main && quest != JournalQuest.WolfRequest && quest != JournalQuest.SproutRequest && quest != JournalQuest.KeepsakeRequest) return false;
        TrackedQuest = quest;
        return true;
    }
    public void SetJournalOpen(bool open)
    {
        if (open && (Health <= 0 || EndingShown)) return;
        if (open)
        {
            SetInventoryOpen(false);
            CloseService();
            CloseDialogue();
            combat.Reset();
            HitFeedback.Reset();
        }
        JournalOpen = open;
        SwingSoundDue = false;
        pausedAttackPressed = pausedRollPressed = false;
    }
    public bool ClaimMainQuestReward()
    {
        if (!JournalOpen || Health <= 0 || MessengerQuest != MessengerQuestStage.LetterRecovered || MainQuestRewardClaimed) return false;
        MainQuestRewardClaimed = true;
        Loot.GrantGold(MainQuestGold);
        GainExperience(MainQuestExperience);
        SaveProgress("메인 퀘스트 보상");
        return true;
    }
}

public sealed partial class DungeonRush
{
    private bool journalMainTab = true;
    private JournalQuest journalSideQuest = JournalQuest.WolfRequest;
    private void ToggleJournal()
    {
        run.SetJournalOpen(!run.JournalOpen);
        suppressInventoryClick = true;
        if (run.JournalOpen) { journalMainTab = run.TrackedQuest == JournalQuest.Main; if (!journalMainTab) journalSideQuest = run.TrackedQuest; }
    }
    private void DrawTrackedQuest()
    {
        var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 13,
            padding = new RectOffset(10, 8, 5, 4), wordWrap = true };
        GUI.Box(new Rect(16, 128, 390, 102), run.TrackedQuestHUD, style);
    }
    private void DrawJournal()
    {
        Color previous = GUI.color;
        GUI.color = new Color32(15, 22, 32, 255);
        GUI.DrawTexture(new Rect(50, 74, 700, 328), Texture2D.whiteTexture);
        GUI.color = previous;
        GUI.Box(new Rect(50, 74, 700, 328), "퀘스트 일지 - 일시 정지");
        if (GUI.Button(new Rect(622, 82, 116, 26), "닫기 (J / Esc)")) ToggleJournal();
        if (GUI.Button(new Rect(68, 118, 154, 30), (journalMainTab ? "● " : "") + "메인 퀘스트")) journalMainTab = true;
        if (GUI.Button(new Rect(232, 118, 154, 30), (!journalMainTab ? "● " : "") + "선택 의뢰")) { journalMainTab = false; journalSideQuest = JournalQuest.WolfRequest; }
        if (GUI.Button(new Rect(396, 118, 154, 30), "새싹 방어 의뢰")) { journalMainTab = false; journalSideQuest = JournalQuest.SproutRequest; }
        if (GUI.Button(new Rect(560, 118, 154, 30), "광산 유품 의뢰")) { journalMainTab = false; journalSideQuest = JournalQuest.KeepsakeRequest; }
        JournalQuest quest = journalMainTab ? JournalQuest.Main : journalSideQuest;
        var wrap = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 13 };
        GUI.Box(new Rect(68, 160, 224, 108), "");
        GUI.Label(new Rect(80, 168, 204, 24), run.QuestTitle(quest));
        GUI.Label(new Rect(80, 196, 204, 24), run.QuestStatusText(quest));
        GUI.Label(new Rect(80, 228, 204, 24), run.TrackedQuest == quest ? "현재 플레이 화면에 표시 중" : "아래 버튼으로 추적 선택");
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && run.TrackedQuest != quest;
        if (GUI.Button(new Rect(68, 280, 224, 32), "이 퀘스트를 플레이 화면에 표시"))
        {
            run.TrackQuest(quest);
            suppressInventoryClick = true;
        }
        GUI.enabled = enabled;
        GUI.Label(new Rect(316, 164, 410, 26), $"[{DungeonRushRun.QuestCategory(quest)}] {run.QuestTitle(quest)}");
        GUI.Label(new Rect(316, 198, 410, 86), run.QuestObjective(quest), wrap);
        GUI.Label(new Rect(316, 280, 410, 24), quest == JournalQuest.Main
            ? $"전령 회수 보상: 골드 {DungeonRushRun.MainQuestGold} + 경험치 {DungeonRushRun.MainQuestExperience}"
            : quest == JournalQuest.SproutRequest ? "보상: 새싹의 이슬 목걸이 · 최대 체력 +2"
            : quest == JournalQuest.KeepsakeRequest ? "보상: 광부의 기억 반지 · 공격력 +1"
            : $"보상: 골드 {DungeonRushRun.ForestQuestGold} + 경험치 {DungeonRushRun.ForestQuestExperience}");
        if (quest == JournalQuest.Main)
        {
            GUI.enabled = enabled && run.MessengerQuest == MessengerQuestStage.LetterRecovered && !run.MainQuestRewardClaimed;
            if (GUI.Button(new Rect(316, 310, 410, 32), run.MainQuestRewardClaimed ? "전령 퀘스트 보상 수령 완료" : "전령 퀘스트 보상 받기"))
            {
                run.ClaimMainQuestReward();
                suppressInventoryClick = true;
            }
            GUI.enabled = enabled;
        }
        else if (quest == JournalQuest.SproutRequest || quest == JournalQuest.KeepsakeRequest) GUI.Label(new Rect(316, 310, 410, 36), "의뢰인에게 E로 수락과 완료 보고 · 장신구 자동 장착", wrap);
        else GUI.Label(new Rect(316, 292, 410, 50), "의뢰 수락과 보상 수령은 마을의 로완에게서 합니다.\n숲 사냥 전에 수락하세요. 이전 처치는 소급하지 않습니다.", wrap);
        GUI.Label(new Rect(68, 352, 660, 46), quest == JournalQuest.Main && run.LettersDelivered
            ? "편지 기록: " + DungeonRushRun.RescueLetters
            : "탭에서 퀘스트를 확인하고 추적을 선택하세요. 구역을 이동해도 선택과 진행도를 유지합니다.", wrap);
    }
}

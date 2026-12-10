using UnityEngine;

internal enum MessengerQuestStage { NotAccepted, SearchTrail, FollowTrail, FindCourier, CourierFound, LetterRecovered }
internal enum QuestSpeaker { Guard, Elder, Trace, Courier, Rescue }

internal sealed partial class DungeonRushRun
{
    public static readonly Vector2 FirstTrace = new(-480, -40);
    public static readonly Vector2 SecondTrace = new(0, -15);
    public static readonly Vector2 Courier = new(660, 10);
    public MessengerQuestStage MessengerQuest { get; private set; }
    public QuestSpeaker ActiveSpeaker { get; private set; }
    public const string RescueLetters = "숲 마을: 숲의 습격으로 주민들이 고립되었습니다. 구조대를 보내 주세요.\n광산 마을: 갱도가 무너져 광부들이 갇혔습니다. 구조가 시급합니다.";
    public string MessengerObjective => LettersDelivered ? RescueObjective : MessengerQuest switch
    {
        MessengerQuestStage.NotAccepted => "마을 광장의 촌장 에단에게 의뢰 받기 (E)",
        MessengerQuestStage.SearchTrail => "흔적 조사 0/2 · 숲길 서쪽의 찢어진 망토 조사 (E)",
        MessengerQuestStage.FollowTrail => "흔적 조사 1/2 · 숲길 중앙의 발자국 조사 (E)",
        MessengerQuestStage.FindCourier => "흔적 조사 2/2 · 숲길 동쪽의 실종된 전령 찾기 (E)",
        MessengerQuestStage.CourierFound => "전령 발견 · 전령과 대화해 편지 회수 (E)",
        _ => "편지 회수 1/1 · 두 마을의 구조 요청\n숲 마을: 습격으로 주민 고립\n광산 마을: 갱도 붕괴로 광부 고립\n" +
            (MainQuestRewardClaimed ? "보상 수령 완료 · 촌장 에단에게 편지 전달 (E)" : "촌장 에단에게 편지 전달 (E) · 일지(J)에서 보상 받기")
    };
    public string MessengerInteractionHint => MessengerQuest switch
    {
        MessengerQuestStage.SearchTrail when Near(FirstTrace) => "E: 찢어진 망토 조사",
        MessengerQuestStage.FollowTrail when Near(SecondTrace) => "E: 발자국 조사",
        MessengerQuestStage.FindCourier or MessengerQuestStage.CourierFound when Near(Courier) => "E: 쓰러진 전령과 대화 · 편지 회수",
        _ => ""
    };
    public string MessengerSpeakerName => ActiveSpeaker switch
    {
        QuestSpeaker.Elder => "촌장 에단",
        QuestSpeaker.Trace => "숲길의 흔적",
        QuestSpeaker.Rescue => Route == RescueRoute.Forest ? "숲 마을 정찰병" : "광산 마을 구조대장",
        _ => "전령 루카"
    };
    public string MessengerDialogueText => ActiveSpeaker switch
    {
        QuestSpeaker.Rescue => RescueArrivalDialogue,
        QuestSpeaker.Elder when LettersDelivered => RescueElderDialogue,
        QuestSpeaker.Elder => MessengerQuest == MessengerQuestStage.NotAccepted
            ? "두 마을을 다녀오던 전령 루카가 실종됐네. 숲길 서쪽의 찢어진 망토부터 흔적을 따라 전령을 찾고, 그가 지닌 편지를 회수해 주게."
            : MessengerQuest == MessengerQuestStage.LetterRecovered
                ? "숲 마을과 광산 마을이 각각 구조를 요청했군! 구조대를 준비하겠네. 편지를 전달하면 두 마을의 상황과 경로를 설명해 주겠네."
                : "전령의 흔적은 숲길 서쪽에서 시작하네. 망토와 발자국을 차례로 조사하고 동쪽으로 가 보게.",
        QuestSpeaker.Trace => MessengerQuest == MessengerQuestStage.FollowTrail
            ? "전령의 찢어진 망토다. 진흙 묻은 발자국이 숲길 중앙으로 이어진다. 동쪽으로 따라가 보자."
            : "흐트러진 발자국과 끌린 자국이 숲길 동쪽으로 이어진다. 저쪽에 쓰러진 사람이 보인다!",
        _ => MessengerQuest == MessengerQuestStage.LetterRecovered
            ? "편지를 회수해 펼쳤다. " + RescueLetters.Replace("\n", " ")
            : "살아 있는 사람을 만나 다행이군요… 다리를 다쳐 돌아가지 못했습니다. 제 가방의 편지 두 통을 가져가 주세요."
    };
    public string MessengerDialogueAction => ActiveSpeaker == QuestSpeaker.Elder && MessengerQuest == MessengerQuestStage.LetterRecovered && !LettersDelivered
        ? "촌장에게 편지 전달 (E)" : ActiveSpeaker == QuestSpeaker.Elder && MessengerQuest == MessengerQuestStage.NotAccepted
        ? "메인 퀘스트 수락 (E)" : ActiveSpeaker == QuestSpeaker.Courier && MessengerQuest == MessengerQuestStage.CourierFound
        ? "편지 두 통 회수 / 읽기 (E)" : "확인 / 닫기 (E)";

    private bool InteractMessenger()
    {
        if (MessengerInteractionHint.Length == 0) return false;
        if (MessengerQuest == MessengerQuestStage.SearchTrail)
        { MessengerQuest = MessengerQuestStage.FollowTrail; ActiveSpeaker = QuestSpeaker.Trace; }
        else if (MessengerQuest == MessengerQuestStage.FollowTrail)
        { MessengerQuest = MessengerQuestStage.FindCourier; ActiveSpeaker = QuestSpeaker.Trace; }
        else
        { MessengerQuest = MessengerQuestStage.CourierFound; ActiveSpeaker = QuestSpeaker.Courier; }
        DialogueOpen = true;
        combat.Reset();
        HitFeedback.Reset();
        SwingSoundDue = false;
        pausedAttackPressed = pausedRollPressed = false;
        return true;
    }
    private void AdvanceMessengerDialogue()
    {
        if (ActiveSpeaker == QuestSpeaker.Elder)
        {
            if (!InVillage || !Near(DungeonRushVillage.Elder)) return;
            if (CanChooseRescueRoute) return;
            if (MessengerQuest == MessengerQuestStage.LetterRecovered && !LettersDelivered)
            { LettersDelivered = true; TrackedQuest = JournalQuest.Main; return; }
            if (MessengerQuest == MessengerQuestStage.NotAccepted)
            { MessengerQuest = MessengerQuestStage.SearchTrail; TrackedQuest = JournalQuest.Main; }
            CloseDialogue();
        }
        else if (ActiveSpeaker == QuestSpeaker.Courier)
        {
            if (InVillage || !Near(Courier)) return;
            if (MessengerQuest == MessengerQuestStage.CourierFound)
                MessengerQuest = MessengerQuestStage.LetterRecovered;
            else CloseDialogue();
        }
        else CloseDialogue();
    }
}

internal sealed partial class DungeonRushWorldView
{
    private SpriteRenderer firstTraceView, secondTraceView, letterView, rescuePointView;
    private void CreateMessengerViews()
    {
        Vector2 elder = DungeonRushVillage.Elder;
        int depth = GetDepthOrder(elder.y);
        VillageBox("Elder shadow", elder, new(36, 10), new Color(0, 0, 0, .25f), depth);
        VillageBox("Elder robe", elder + Vector2.up * 22, new(28, 38), new Color32(128, 76, 150, 255), depth + 1);
        VillageBox("Elder face", elder + Vector2.up * 49, new(21, 21), new Color32(232, 191, 139, 255), depth + 2);
        VillageBox("Elder beard", elder + Vector2.up * 39, new(17, 14), Color.white, depth + 3);
        VillageBox("Elder staff", elder + new Vector2(24, 27), new(5, 66), new Color32(97, 65, 36, 255), depth + 4);
        firstTraceView = Piece("Torn courier cloak", DungeonRushRun.FirstTrace, new(29, 17), new Color32(65, 154, 185, 255));
        secondTraceView = Piece("Courier footprints", DungeonRushRun.SecondTrace, new(10, 22), new Color32(85, 55, 36, 255));
        Piece("Courier footprints 2", DungeonRushRun.SecondTrace + new Vector2(15, 7), new(10, 22), new Color32(85, 55, 36, 255));
        Piece("Injured courier cloak", DungeonRushRun.Courier + new Vector2(0, 10), new(48, 22), new Color32(65, 154, 185, 255));
        Piece("Courier face", DungeonRushRun.Courier + new Vector2(25, 12), new(17, 19), new Color32(232, 191, 139, 255));
        letterView = Piece("Two rescue letters", DungeonRushRun.Courier + new Vector2(-25, 22), new(18, 13), new Color32(255, 238, 183, 255));
        CreateRouteEntrances();
        rescuePointView = Piece("Rescue rendezvous", DungeonRushRun.ForestRescuePoint + Vector2.up * 94, new(22, 12), Color.cyan);
        SpriteRenderer Piece(string name, Vector2 position, Vector2 size, Color color)
        {
            var renderer = CreateRenderer(name, squareSprite, color, GetDepthOrder(position.y) + 5);
            renderer.transform.SetParent(forestRoot.transform, false);
            renderer.transform.position = position;
            renderer.transform.localScale = size;
            return renderer;
        }
    }
    private void DrawMessengerViews(DungeonRushRun run)
    {
        rescuePointView.enabled = run.Route != RescueRoute.None;
        rescuePointView.transform.position = run.RescueDestination + Vector2.up * 94;
        rescuePointView.sortingOrder = GetDepthOrder(run.RescueDestination.y) + 20;
        rescuePointView.color = run.Route == RescueRoute.Forest ? Color.green : new Color(1f, .65f, .2f);
        firstTraceView.color = run.MessengerQuest == MessengerQuestStage.SearchTrail ? Color.cyan : new Color32(65, 154, 185, 255);
        secondTraceView.color = run.MessengerQuest == MessengerQuestStage.FollowTrail ? Color.yellow : new Color32(85, 55, 36, 255);
        letterView.enabled = run.MessengerQuest != MessengerQuestStage.LetterRecovered;
    }
}

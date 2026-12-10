using UnityEngine;

internal enum RescueRoute { None, Forest, Mine }

internal sealed partial class DungeonRushRun
{
    public bool LettersDelivered { get; private set; }
    public RescueRoute Route { get; private set; }
    public bool RescueArrived { get; private set; }
    public static readonly Vector2 ForestRescuePoint = new(-320, 200);
    public static readonly Vector2 MineRescuePoint = new(700, 40);
    public Vector2 RescueDestination => Route == RescueRoute.Forest ? ForestRescuePoint : MineRescuePoint;
    public string RescueDestinationName => Route == RescueRoute.Forest ? "북쪽 숲 입구" : "동쪽 광산 입구";
    public bool CanChooseRescueRoute => DialogueOpen && ActiveSpeaker == QuestSpeaker.Elder &&
        LettersDelivered && Route == RescueRoute.None;
    public string RescueObjective => Route == RescueRoute.Mine && RescueArrived ? "구조대 합류 1/1 · " + MineObjective : Route == RescueRoute.Forest && (InGrove || HerbQuest != HerbQuestStage.NotAccepted) ? HerbObjective : Route == RescueRoute.None
        ? "편지 전달 완료 · 촌장 에단에게 구조 경로 선택 (E)\n" + RescueLetters
        : $"다음 목적지: {RescueDestinationName} · " + (InVillage ? "동쪽 출구로 숲길 진입\n" : "숲길에서 이동\n") +
            (RescueArrived
                ? Route == RescueRoute.Forest ? "정찰병 합류 1/1 · 같은 입구에서 E: 거목 아래 숲 마을 진입" : "구조대 합류 1/1 · 같은 입구에서 E: 광산 마을 진입"
                : Route == RescueRoute.Forest ? "정찰병 합류 0/1 · 숲길 북쪽에서 E" : "구조대 합류 0/1 · 숲길 동쪽 끝에서 E");
    public string RescueElderDialogue => RescuedVillage ? "마을을 구해 주었군! 주민들이 돌아와 복구를 시작했다네. 보스가 남긴 무기도 잘 써 주게. 다른 마을의 요청은 계속 기록해 두겠네." : Route == RescueRoute.None
        ? "편지를 받았네. " + RescueLetters + "\n어느 마을로 먼저 갈지 직접 선택해 주게. 선택한 경로는 이번 여정에서 바꿀 수 없네."
        : Route == RescueRoute.Forest
            ? "숲 마을을 구하기로 했군. 숲길의 북쪽 숲 입구에서 정찰병과 합류해 습격을 막고 주민 대피로를 확보하게. 광산 마을의 요청도 기록해 두겠네."
            : "광산 마을을 구하기로 했군. 숲길의 동쪽 광산 입구에서 구조대장과 합류해 붕괴 갱도 진입로를 확보하게. 숲 마을의 요청도 기록해 두겠네.";
    public string RescueArrivalDialogue => Route == RescueRoute.Forest
        ? "숲 마을을 도우러 오셨군요! 주민들이 습격을 피해 안쪽에 고립돼 있습니다. 여기 북쪽 숲 입구에서 합류합니다. 대화를 닫은 뒤 이 문 앞에서 E를 다시 누르면 잎그늘 마을로 들어갑니다. 주민 대피로를 확보해 주세요."
        : "광산 마을의 구조 요청을 받고 오셨군요! 붕괴한 갱도 안에 광부들이 갇혀 있습니다. 여기 동쪽 광산 입구에서 합류합니다. 대화를 닫은 뒤 이 입구에서 E를 다시 누르면 철등 광산 마을로 들어갑니다. 갱도 진입로를 확보해 주세요.";
    public bool ChooseRescueRoute(RescueRoute route)
    {
        if (!CanChooseRescueRoute || Health <= 0 || !InVillage || !Near(DungeonRushVillage.Elder) ||
            InventoryOpen || JournalOpen || ServiceOpen || movement.IsRolling ||
            (route != RescueRoute.Forest && route != RescueRoute.Mine)) return false;
        Route = route;
        SaveProgress("구조 경로 선택");
        TrackedQuest = JournalQuest.Main;
        // Keep the dialogue open so the chosen destination can be read before departure.
        return true;
    }
    private bool InteractRescueDestination()
    {
        if (Route == RescueRoute.None || !Near(RescueDestination)) return false;
        RescueArrived = true;
        ActiveSpeaker = QuestSpeaker.Rescue;
        DialogueOpen = true;
        combat.Reset();
        HitFeedback.Reset();
        SwingSoundDue = false;
        pausedAttackPressed = pausedRollPressed = false;
        return true;
    }
}

public sealed partial class DungeonRush
{
    private void DrawRescueChoice()
    {
        Color previous = GUI.color;
        GUI.color = new Color32(18, 25, 35, 255);
        GUI.DrawTexture(new Rect(50, 130, 700, 272), Texture2D.whiteTexture);
        GUI.color = previous;
        GUI.Box(new Rect(50, 130, 700, 272), "촌장 에단 · 구조 경로 선택 - 일시 정지");
        var wrap = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 16 };
        GUI.Label(new Rect(70, 162, 650, 112), run.RescueElderDialogue, wrap);
        GUI.Label(new Rect(70, 280, 650, 44), "숲 경로: 북쪽 숲 입구 · 정찰병과 주민 대피로 확보\n광산 경로: 동쪽 광산 입구 · 구조대와 갱도 진입로 확보");
        if (GUI.Button(new Rect(70, 332, 315, 30), "숲 마을을 구한다"))
        { run.ChooseRescueRoute(RescueRoute.Forest); suppressInventoryClick = true; }
        if (GUI.Button(new Rect(405, 332, 315, 30), "광산 마을을 구한다"))
        { run.ChooseRescueRoute(RescueRoute.Mine); suppressInventoryClick = true; }
        if (GUI.Button(new Rect(540, 370, 180, 24), "나중에 선택 / 닫기 (Esc)"))
        { run.CloseDialogue(); suppressInventoryClick = true; }
    }
}

using UnityEngine;

internal enum ForestQuestStage { NotAccepted, InProgress, Completed }

internal sealed partial class DungeonRushRun
{
    public const int ForestQuestTarget = 3;
    public const int ForestQuestGold = 20;
    public const int ForestQuestExperience = 100;
    public int ForestQuestKills { get; private set; }
    public bool ForestQuestReady => ForestQuest == ForestQuestStage.InProgress && ForestQuestKills >= ForestQuestTarget;
    public string ForestQuestStatus => ForestQuest == ForestQuestStage.NotAccepted ? ""
        : ForestQuest == ForestQuestStage.Completed ? "늑대 의뢰: 보상 수령 완료"
        : $"늑대 의뢰: {ForestQuestKills}/{ForestQuestTarget}" + (ForestQuestReady ? " - 로완에게 돌아가기" : "");
    public bool DialogueOpen { get; private set; }
    public ForestQuestStage ForestQuest { get; private set; }
    public string SpeakerName => requestDialogue ? (requestForest ? "정원사 나리" : "유족 하나 · 탐색 기록") : DialogueOpen && InMine ? MineSpeakerName : DialogueOpen && InGrove ? GroveSpeakerName : DialogueOpen ? ActiveSpeaker == QuestSpeaker.Guard ? "경비병 로완" : MessengerSpeakerName : Service == VillageService.Inn
        ? "여관 주인 미라" : Service == VillageService.Blacksmith ? "대장장이 브램" : "";
    public string DialogueText
    {
        get
        {
            if (DialogueOpen)
            {
                if (InMine) return mineDialogue;
                if (InGrove) return groveDialogue;
                if (ActiveSpeaker != QuestSpeaker.Guard) return MessengerDialogueText;
                if (ForestQuest == ForestQuestStage.Completed)
                    return $"보고를 기록했습니다. 골드 {ForestQuestGold}와 경험치 {ForestQuestExperience}을 받았습니다. 고맙습니다!";
                if (ForestQuestReady)
                    return $"늑대 세 마리를 모두 처치했군요! 보고하면 골드 {ForestQuestGold}와 경험치 {ForestQuestExperience}을 드리겠습니다.";
                if (ForestQuest == ForestQuestStage.NotAccepted)
                    return $"숲길의 늑대 3마리를 처치해 주세요. 수락 후 처치만 셉니다. 보상: 골드 {ForestQuestGold} + 경험치 {ForestQuestExperience}.";
                return $"늑대 처치: {ForestQuestKills}/{ForestQuestTarget}. 수락 후 처치만 셉니다. 모두 처치하면 돌아와 주세요.";
            }
            if (Service == VillageService.Inn)
                return RescuedVillage ? "마을을 구해 주셔서 감사합니다! 주민들이 일상을 되찾고 복구를 시작했어요." : Route != RescueRoute.None ? (Route == RescueRoute.Forest ? "숲 마을 주민들이 기다리고 있어요. 북쪽 숲 입구로 가기 전에 쉬세요." : "갇힌 광부들을 구하러 동쪽 광산 입구로 가시는군요. 먼저 쉬세요.")
                    : Cleared ? "숲길이 안전해졌군요! 편히 쉬었다 가세요."
                    : ForestQuest == ForestQuestStage.InProgress ? "로완이 기다리고 있어요. 다시 떠나기 전에 쉬세요."
                    : "오크레스트에 오신 걸 환영해요. 푹 쉬면 체력이 모두 회복됩니다.";
            if (Service == VillageService.Blacksmith)
                return RescuedVillage ? "마을을 구해 주셔서 감사합니다! 주민들이 일상을 되찾고 복구를 시작했어요." : Route != RescueRoute.None ? (Route == RescueRoute.Forest ? "숲 마을 대피로를 확보하려면 무기를 준비하게." : "광산 붕괴 현장으로 가는군. 구조대를 지킬 무기를 준비하게.")
                    : Cleared ? "승리 소식을 들었네! 무기를 손봐 주겠네."
                    : ForestQuest == ForestQuestStage.InProgress ? "로완의 의뢰를 수행하려면 무기를 잘 준비하게."
                    : "제련 무기를 사거나 보유 무기를 강화해 보게.";
            return "";
        }
    }
    public string Dialogue => SpeakerName.Length == 0 ? "" : $"{SpeakerName}: {DialogueText}";
    public string DialogueAction => requestDialogue ? RequestDialogueAction : InMine ? "확인 / 닫기 (E)" : InGrove ? (Grove == GroveArea.Village && HerbQuest == HerbQuestStage.NotAccepted ? "약초꾼 수색 수락 (E)" : "확인 / 닫기 (E)") : ActiveSpeaker != QuestSpeaker.Guard ? MessengerDialogueAction : ForestQuest == ForestQuestStage.Completed ? "닫기 (E)"
        : ForestQuestReady ? "완료 보고 / 보상 받기 (E)" : ForestQuest == ForestQuestStage.NotAccepted
        ? "의뢰 수락 (E)" : "계속 모험하기 (E)";

    public void AdvanceDialogue()
    {
        if (!DialogueOpen || Health <= 0) return;
        if (requestDialogue) { AdvanceRequestDialogue(); return; }
        if (InMine) { CloseDialogue(); return; }
        if (InGrove) { AdvanceGroveDialogue(); return; }
        if (ActiveSpeaker != QuestSpeaker.Guard) { AdvanceMessengerDialogue(); return; }
        if (!InVillage || !Near(DungeonRushVillage.Guard)) return;
        if (ForestQuestReady)
        {
            // Commit completion before granting either reward; repeated input cannot pay twice.
            ForestQuest = ForestQuestStage.Completed;
            Loot.GrantGold(ForestQuestGold);
            GainExperience(ForestQuestExperience);
            SaveProgress("늑대 의뢰 보상");
        }
        else if (ForestQuest == ForestQuestStage.NotAccepted)
            ForestQuest = ForestQuestStage.InProgress;
        else CloseDialogue();
    }

    public void CloseDialogue()
    {
        DialogueOpen = false;
        requestDialogue = false;
        SwingSoundDue = false;
        pausedAttackPressed = pausedRollPressed = false;
    }
}

public sealed partial class DungeonRush
{
    private void DrawDialogue()
    {
        if (run.CanChooseRescueRoute) { DrawRescueChoice(); return; }
        Color color = GUI.color;
        GUI.color = new Color32(18, 25, 35, 255);
        GUI.DrawTexture(new Rect(50, 222, 700, 180), Texture2D.whiteTexture);
        GUI.color = color;
        GUI.Box(new Rect(50, 222, 700, 180), "대화 중 - 일시 정지");
        GUI.Label(new Rect(70, 248, 640, 25), run.SpeakerName);
        var text = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 16 };
        GUI.Label(new Rect(70, 278, 650, 82), run.DialogueText, text);
        if (GUI.Button(new Rect(70, 366, 360, 26), run.DialogueAction))
        {
            run.AdvanceDialogue();
            suppressInventoryClick = true;
        }
        if (GUI.Button(new Rect(540, 366, 190, 26), "닫기 (Esc)"))
        {
            run.CloseDialogue();
            suppressInventoryClick = true;
        }
    }
}

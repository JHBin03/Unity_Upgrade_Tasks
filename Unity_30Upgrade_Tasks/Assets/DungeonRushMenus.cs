using UnityEngine;

internal enum JourneyMenu { None, Title, Pause, Volume, ConfirmNew, Info }

internal sealed partial class DungeonRushRun
{
    public JourneyMenu Menu { get; private set; }
    private JourneyMenu previousMenu;
    public bool MenuOpen => Menu != JourneyMenu.None;
    public bool CanContinue => checkpoint != null;
    private void EnterMenu(JourneyMenu menu)
    {
        SetInventoryOpen(false); SetJournalOpen(false); CloseDialogue(); CloseService();
        combat.Reset(); HitFeedback.Reset(); SwingSoundDue = false;
        pausedAttackPressed = pausedRollPressed = false;
        Menu = menu;
    }
    public void ShowTitle(bool save = true)
    {
        if (save && Health > 0) SaveProgress("타이틀로 돌아가기");
        EnterMenu(JourneyMenu.Title);
    }
    public void ToggleInfo()
    {
        if (Menu == JourneyMenu.Info) { Menu = JourneyMenu.None; return; }
        if (Menu == JourneyMenu.None && Health > 0 && !EndingShown) EnterMenu(JourneyMenu.Info);
    }
    public void OpenPause() => EnterMenu(JourneyMenu.Pause);
    public void OpenVolume() { if (Menu == JourneyMenu.Pause) Menu = JourneyMenu.Volume; }
    public void BackFromMenu()
    {
        if (Menu == JourneyMenu.Info) Menu = JourneyMenu.None;
        else if (Menu == JourneyMenu.ConfirmNew) Menu = previousMenu;
        else if (Menu == JourneyMenu.Volume) Menu = JourneyMenu.Pause;
        else if (Menu == JourneyMenu.Pause) Menu = JourneyMenu.None;
    }
    public void RequestNewGame()
    {
        previousMenu = Menu;
        EnterMenu(JourneyMenu.ConfirmNew);
    }
    public void ConfirmNewGame()
    {
        if (Menu != JourneyMenu.ConfirmNew) return;
        NewJourney(); Menu = JourneyMenu.None;
    }
    public bool ContinueJourney()
    {
        if (Menu != JourneyMenu.Title || checkpoint == null) return false;
        // Keep a valid in-memory checkpoint usable after a disk write failure.
        if (!LoadProgress(false)) ApplyProgress(checkpoint, false);
        Menu = JourneyMenu.None;
        return true;
    }
}

public sealed partial class DungeonRush
{
    private void DrawMenus()
    {
        if (run.Menu == JourneyMenu.Info) { DrawInformationPanel(); return; }
        var old = GUI.color; GUI.color = new Color32(13, 20, 32, 255);
        GUI.DrawTexture(new Rect(0, 0, 800, 450), Texture2D.whiteTexture); GUI.color = old;
        GUI.Box(new Rect(170, 45, 460, 360), run.Menu == JourneyMenu.Title ? "DUNGEON RUSH · 두 마을의 여정" : "일시정지");
        if (run.Menu == JourneyMenu.Title)
        {
            if (GUI.Button(new Rect(260, 130, 280, 48), "새 게임")) run.RequestNewGame();
            GUI.enabled = run.CanContinue;
            if (GUI.Button(new Rect(260, 192, 280, 48), "이어하기")) { run.ContinueJourney(); selectedWeapon = run.EquippedSword; }
            GUI.enabled = true;
            if (GUI.Button(new Rect(260, 254, 280, 48), "종료")) QuitGame();
            GUI.Label(new Rect(200, 323, 400, 60), run.CanContinue ? run.SaveStatus : "저장된 여정이 없습니다. 새 게임을 시작하세요.");
        }
        else if (run.Menu == JourneyMenu.ConfirmNew)
        {
            GUI.Label(new Rect(205, 105, 390, 90), "새 게임을 시작하면 기존 진행과 보상이 초기화됩니다.\n저장 내용을 지우고 새 여정을 시작할까요?", new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 16 });
            if (GUI.Button(new Rect(220, 240, 170, 48), "취소 (Esc)")) run.BackFromMenu();
            if (GUI.Button(new Rect(410, 240, 170, 48), "초기화하고 새 게임")) { run.ConfirmNewGame(); selectedWeapon = run.EquippedSword; }
        }
        else if (run.Menu == JourneyMenu.Volume)
        {
            DrawVolumeSlider("전체 음량", 110, DungeonRushAudio.MasterKey, AudioListener.volume);
            DrawVolumeSlider("배경 음악", 175, DungeonRushAudio.MusicKey, DungeonRushAudio.MusicVolume);
            DrawVolumeSlider("효과음", 240, DungeonRushAudio.EffectsKey, DungeonRushAudio.EffectsVolume);
            if (GUI.Button(new Rect(260, 325, 280, 38), "뒤로 (Esc)")) run.BackFromMenu();
        }
        else
        {
            if (GUI.Button(new Rect(260, 130, 280, 48), "계속하기 (Esc)")) run.BackFromMenu();
            if (GUI.Button(new Rect(260, 192, 280, 48), "음량 설정")) run.OpenVolume();
            if (GUI.Button(new Rect(260, 254, 280, 48), "타이틀로 돌아가기")) run.ShowTitle();
            GUI.Label(new Rect(200, 324, 400, 50), "살아 있다면 현재 진행을 저장합니다.\n패배 시 마지막 저장 지점부터 이어집니다.");
        }
        suppressInventoryClick = true;
    }
    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

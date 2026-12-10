using UnityEngine;

public sealed partial class DungeonRush
{
    private void DrawCompactHUD()
    {
        GUI.Box(new Rect(12, 12, 136, 26), $"체력 {run.Health}/{run.MaxHealth} · Lv.{run.Level}");
        Color old = GUI.color; GUI.color = new Color32(68, 157, 179, 255);
        GUI.DrawTexture(new Rect(14, 39, 132 * run.ExperienceProgress, 3), Texture2D.whiteTexture); GUI.color = old;
        if (GUI.Button(new Rect(648, 12, 140, 26), "정보 / 조작 (F1)")) { run.ToggleInfo(); suppressInventoryClick = true; }
        GUI.Label(new Rect(12, 420, 500, 22), "I 장비    J 퀘스트    F1 정보    G 길 안내    Esc 메뉴", new GUIStyle(GUI.skin.label) { fontSize = 11 });
        string boss = run.InCitadel ? $"성채 군주 {run.FinalBoss.Health}/{DungeonRushFinalBoss.MaxHealth}\n{run.FinalBoss.Status}"
            : run.Mine == MineArea.Depths ? $"광석 골렘 {run.Golem.Health}/{DungeonRushGolem.MaxHealth}\n{run.Golem.Status}"
            : run.Grove == GroveArea.Clearing ? $"수호수 {run.Guardian.Health}/{DungeonRushGuardian.MaxHealth}\n{run.Guardian.Status}" : "";
        if (boss.Length > 0) GUI.Box(new Rect(164, 8, 468, 44), boss, new GUIStyle(GUI.skin.box) { fontSize = 12, wordWrap = true });
        if (run.Grove == GroveArea.Village && run.SproutQuest == VillageRequestStage.Active)
            GUI.Box(new Rect(180, 12, 450, 30), $"새싹 {run.SproutHealth}/6 · 습격 {run.SproutWave}/3 · 남은 적 {run.SproutRaiders.Count}");
    }

    private void DrawInformationPanel()
    {
        Color old = GUI.color; GUI.color = new Color32(17, 25, 37, 255);
        GUI.DrawTexture(new Rect(40, 40, 720, 370), Texture2D.whiteTexture); GUI.color = old;
        GUI.Box(new Rect(40, 40, 720, 370), "여정 정보 · 일시정지");
        var wrap = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 14 };
        GUI.Label(new Rect(64, 80, 332, 230),
            $"{run.AreaName}\n\n체력 {run.Health}/{run.MaxHealth}    레벨 {run.Level}\n경험치 {run.Experience}/{run.ExperienceToNextLevel}\n골드 {run.Loot.Gold}  재료 {run.Loot.Materials}  회복약 {run.Loot.Potions}\n\n" +
            (run.EquippedSword == null ? "장착 무기 없음" : $"{run.EquippedSword.ItemName}\n공격력 {run.AttackDamage(run.EquippedSword)} · 사거리 {run.EquippedSword.Reach:0}") +
            $"\n\n{run.SaveStatus}", wrap);
        GUI.Label(new Rect(420, 80, 310, 230),
            "이동  WASD / 방향키\n조준  마우스 · 공격  좌클릭\n구르기  Space · 상호작용  E\n\n장비 / 자원  I\n퀘스트 목표 / 보상  J\n무기 비교  1 / 2 / 3\n일시정지 / 음량  Esc\n정보 창 열기 / 닫기  F1\n목적지 안내 켜기 / 끄기  G\n패배 후 재도전  R", wrap);
        GUI.Label(new Rect(64, 318, 660, 42), $"추적 중: {run.QuestTitle(run.TrackedQuest)} · {run.QuestStatusText(run.TrackedQuest)}\n자세한 목표는 J 퀘스트 일지에서 확인하세요.", wrap);
        if (GUI.Button(new Rect(530, 368, 200, 28), "닫기 (F1 / Esc)")) { run.BackFromMenu(); suppressInventoryClick = true; }
    }

    private void DrawVolumeSlider(string label, float y, string key, float current)
    {
        GUI.Label(new Rect(220, y, 360, 24), $"{label} {current * 100:0}%");
        float value = GUI.HorizontalSlider(new Rect(220, y + 32, 360, 20), current, 0, 1);
        if (!Mathf.Approximately(value, current)) DungeonRushAudio.SetVolume(key, value);
    }
}

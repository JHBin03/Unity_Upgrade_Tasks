using UnityEngine;

public sealed partial class DungeonRush
{
    private DungeonRushSword selectedWeapon;
    private Vector2 inventoryScroll;
    private bool suppressInventoryClick;
    private string inventoryMessage = "무기를 선택해 비교한 뒤 장착하세요.";

    private void ToggleInventory()
    {
        run.SetInventoryOpen(!run.InventoryOpen);
        suppressInventoryClick = true;
        if (run.InventoryOpen)
        {
            selectedWeapon = run.EquippedSword;
            inventoryMessage = "무기를 선택해 비교한 뒤 장착하세요.";
        }
    }

    private void SelectWeapon(DungeonRushSword weapon)
    {
        if (weapon == null) return;
        if (!run.InventoryOpen) ToggleInventory();
        selectedWeapon = weapon;
    }

    private void DrawInventory()
    {
        Color previous = GUI.color;
        GUI.color = new Color32(15, 22, 32, 255);
        GUI.DrawTexture(new Rect(70, 70, 660, 366), Texture2D.whiteTexture);
        GUI.color = previous;
        GUI.Box(new Rect(70, 70, 660, 366), "인벤토리 - 일시 정지");
        if (GUI.Button(new Rect(622, 80, 96, 24), "닫기 (I / Esc)")) ToggleInventory();
        GUI.Label(new Rect(90, 108, 590, 24), $"골드: {run.Loot.Gold}     재료: {run.Loot.Materials}     체력: {run.Health}/{run.MaxHealth}");
        GUI.Label(new Rect(90, 140, 345, 24), $"회복약 x{run.Loot.Potions}   (개당 체력 +{DungeonRushRun.PotionHealing})");
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && run.Health > 0 && run.Health < run.MaxHealth && run.Loot.Potions > 0;
        if (GUI.Button(new Rect(460, 138, 112, 26), "회복약 1개 사용")) UseInventoryPotions(1);
        if (GUI.Button(new Rect(582, 138, 126, 26), "최대까지 회복")) UseInventoryPotions(run.Loot.Potions);
        GUI.enabled = enabled;
        GUI.Label(new Rect(90, 178, 210, 22), "보유 무기 (+강화 단계)");
        inventoryScroll = GUI.BeginScrollView(new Rect(86, 202, 225, 130), inventoryScroll, new Rect(0, 0, 205, run.Weapons.Count * 34));
        for (int i = 0; i < run.Weapons.Count; i++)
        {
            var weapon = run.Weapons[i];
            if (weapon == null) continue;
            string mark = weapon == run.EquippedSword ? " [장착 중]" : "";
            if (GUI.Button(new Rect(0, i * 34, 200, 28), weapon.ItemName + $" +{run.UpgradeLevel(weapon)}" + mark)) selectedWeapon = weapon;
        }
        GUI.EndScrollView();
        var current = run.EquippedSword;
        if (selectedWeapon != null)
        {
            int damage = run.AttackDamage(selectedWeapon);
            float speed = DungeonRushRun.AttackSpeed(selectedWeapon);
            GUI.Label(new Rect(320, 178, 390, 24), $"현재: {(current != null ? current.ItemName : "없음")} -> {selectedWeapon.ItemName}");
            GUI.Label(new Rect(320, 208, 390, 24), $"공격력: {run.AttackDamage(current)} -> {damage}   ({damage - run.AttackDamage(current):+0;-0;0})");
            GUI.Label(new Rect(320, 238, 390, 24), $"공격 속도: {DungeonRushRun.AttackSpeed(current):0.00} -> {speed:0.00} 회/초   ({speed - DungeonRushRun.AttackSpeed(current):+0.00;-0.00;0.00})");
            GUI.Label(new Rect(320, 266, 390, 24), selectedWeapon.SpecialEffect);
            GUI.enabled = enabled && run.CanChangeWeapon && selectedWeapon != current;
            if (GUI.Button(new Rect(320, 298, 388, 30), selectedWeapon == current ? "장착 중" : "선택한 무기 장착"))
                inventoryMessage = run.TryEquipWeapon(selectedWeapon) ? $"{selectedWeapon.ItemName} 장착 완료." : "이 무기를 장착할 수 없습니다.";
            GUI.enabled = enabled;
        }
        GUI.Label(new Rect(90, 338, 620, 24), !run.CanChangeWeapon && run.Health > 0
            ? "인벤토리를 닫고 공격이나 구르기를 마친 뒤 장착하세요." : inventoryMessage);
        GUI.Label(new Rect(90, 402, 620, 26), run.AccessoryStatus);
        GUI.Label(new Rect(90, 368, 620, 22), "체력이 가득 차거나 회복약이 없으면 사용하지 않습니다. 필요한 수량만 사용합니다.");
    }

    private void UseInventoryPotions(int requested)
    {
        int before = run.Health;
        int used = run.UsePotions(requested);
        inventoryMessage = used > 0 ? $"회복약 {used}개 사용. 체력 {run.Health - before} 회복."
            : "회복약을 사용하지 않았습니다.";
    }
}

using UnityEngine;

public sealed partial class DungeonRush
{
    private bool buying = true;
    private Vector2 serviceScroll;
    private void DrawService()
    {
        bool inn = run.Service == VillageService.Inn;
        Color color = GUI.color;
        GUI.color = new Color32(18, 25, 35, 255);
        GUI.DrawTexture(new Rect(60, 75, 680, 330), Texture2D.whiteTexture);
        GUI.color = color;
        GUI.Box(new Rect(60, 75, 680, 330), inn ? "여관 - 일시 정지" : "대장간 - 일시 정지");
        if (GUI.Button(new Rect(620, 83, 108, 25), "닫기 (E / Esc)"))
        {
            run.CloseService();
            suppressInventoryClick = true;
            return;
        }
        GUI.Label(new Rect(80, 137, 640, 24), run.Dialogue);
        GUI.Label(new Rect(80, 112, 620, 24), $"골드: {run.Loot.Gold}    재료: {run.Loot.Materials}    체력: {run.Health}/{run.MaxHealth}");
        bool enabled = GUI.enabled;
        if (inn)
        {
            GUI.Label(new Rect(90, 165, 610, 26), $"휴식: 골드 {DungeonRushRun.InnGold} / 재료 0    체력 {run.Health} -> {run.MaxHealth} (+{run.MaxHealth - run.Health})");
            GUI.Label(new Rect(90, 202, 610, 26), "체력을 모두 회복합니다. 최대 체력일 때는 지불하지 않으며 회복약은 보존합니다.");
            GUI.enabled = enabled && run.CanRest;
            if (GUI.Button(new Rect(90, 250, 610, 36), "골드 5 지불하고 쉬기")) run.TryRest();
            GUI.enabled = enabled;
            GUI.Label(new Rect(90, 300, 610, 26), run.Health == run.MaxHealth ? "이미 최대 체력입니다." : run.Loot.Gold < DungeonRushRun.InnGold ? "골드가 부족합니다." : "휴식할 수 있습니다.");
        }
        else
        {
            if (GUI.Button(new Rect(80, 164, 305, 27), buying ? "[무기 구매]" : "무기 구매")) buying = true;
            if (GUI.Button(new Rect(395, 164, 325, 27), !buying ? "[보유 무기 강화]" : "보유 무기 강화")) buying = false;
            var items = buying ? run.ShopWeapons : run.Weapons;
            serviceScroll = GUI.BeginScrollView(new Rect(78, 194, 646, 138), serviceScroll, new Rect(0, 0, 625, items.Count * 86));
            for (int i = 0; i < items.Count; i++)
            {
                var weapon = items[i];
                if (weapon == null) continue;
                int level = run.UpgradeLevel(weapon);
                bool owned = false;
                foreach (var item in run.Weapons) if (item == weapon) owned = true;
                string preview = buying ? $"공격력 {run.AttackDamage(run.EquippedSword)} (장착 중) -> {run.AttackDamage(weapon)} | 속도 {DungeonRushRun.AttackSpeed(weapon):0.00}회/초"
                    : $"공격력 {run.AttackDamage(weapon)} -> {run.AttackDamage(weapon) + (level < DungeonRushRun.MaxUpgradeLevel ? DungeonRushRun.UpgradeDamage : 0)} | +{level}/{DungeonRushRun.MaxUpgradeLevel}";
                int gold = buying ? DungeonRushRun.PurchaseGold : run.UpgradeGold(weapon);
                int materials = buying ? DungeonRushRun.PurchaseMaterials : run.UpgradeMaterials(weapon);
                bool capped = !buying && level >= DungeonRushRun.MaxUpgradeLevel;
                GUI.Label(new Rect(4, i * 86, 490, 22), weapon.ItemName);
                GUI.Label(new Rect(4, i * 86 + 23, 500, 22), preview);
                GUI.Label(new Rect(4, i * 86 + 46, 480, 22), capped ? "최대 강화 단계입니다." : $"비용: 골드 {gold} + 재료 {materials}" + (!run.Loot.CanAfford(gold, materials) ? " - 자원 부족" : ""));
                GUI.enabled = enabled && (buying ? run.CanBuy(weapon) : run.CanUpgrade(weapon));
                if (GUI.Button(new Rect(510, i * 86 + 15, 108, 34), buying ? (owned ? "보유 중" : "구매") : (capped ? "최대" : "강화")))
                {
                    if (buying) run.TryBuy(weapon); else run.TryUpgrade(weapon);
                }
                GUI.enabled = enabled;
            }
            GUI.EndScrollView();
        }
        GUI.Label(new Rect(80, 346, 640, 24), run.ServiceMessage);
        GUI.Label(new Rect(80, 375, 640, 22), inn ? "살아 있고 체력이 부족할 때만 휴식할 수 있습니다." : "강화 단계마다 공격력 +2, 최대 +5. 공격 속도와 사거리는 유지됩니다.");
    }
}

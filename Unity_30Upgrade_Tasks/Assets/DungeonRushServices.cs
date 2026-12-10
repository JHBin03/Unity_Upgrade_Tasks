using System.Collections.Generic;
using UnityEngine;

internal enum VillageService { None, Inn, Blacksmith }

internal sealed partial class DungeonRushRun
{
    public const int InnGold = 5, PurchaseGold = 12, PurchaseMaterials = 3;
    public const int UpgradeDamage = 2, MaxUpgradeLevel = 5;
    public VillageService Service { get; private set; }
    public bool ServiceOpen => Service != VillageService.None;
    public string ServiceMessage { get; private set; } = "";
    private readonly List<DungeonRushSword> shopWeapons = new();
    private readonly HashSet<DungeonRushSword> purchasedWeapons = new();
    private readonly Dictionary<DungeonRushSword, int> upgrades = new();
    public IReadOnlyList<DungeonRushSword> ShopWeapons => shopWeapons;
    public void RegisterShopWeapon(DungeonRushSword weapon)
    {
        if (weapon != null && !shopWeapons.Contains(weapon)) shopWeapons.Add(weapon);
    }
    public int UpgradeLevel(DungeonRushSword weapon) => weapon != null && upgrades.TryGetValue(weapon, out int level) ? level : 0;
    public int UpgradeGold(DungeonRushSword weapon) => 6 * (UpgradeLevel(weapon) + 1);
    public int UpgradeMaterials(DungeonRushSword weapon) => 2 * (UpgradeLevel(weapon) + 1);
    private bool AtService(VillageService service) => Service == service && InVillage && Health > 0 &&
        !InventoryOpen && !movement.IsRolling && Near(service == VillageService.Inn ? DungeonRushVillage.InnDoor : DungeonRushVillage.SmithDoor);
    public bool CanRest => AtService(VillageService.Inn) && Health < MaxHealth && Loot.CanAfford(InnGold, 0);
    public bool CanBuy(DungeonRushSword weapon) => AtService(VillageService.Blacksmith) && weapon != null &&
        shopWeapons.Contains(weapon) && !weapons.Contains(weapon) && Loot.CanAfford(PurchaseGold, PurchaseMaterials);
    public bool CanUpgrade(DungeonRushSword weapon) => AtService(VillageService.Blacksmith) && weapon != null &&
        weapons.Contains(weapon) && UpgradeLevel(weapon) < MaxUpgradeLevel && Loot.CanAfford(UpgradeGold(weapon), UpgradeMaterials(weapon));
    public bool TryRest()
    {
        if (!CanRest) { ServiceMessage = "여관에서 체력이 부족할 때 골드 5로 쉴 수 있습니다."; return false; }
        if (!Loot.TrySpend(InnGold, 0)) return false;
        int healed = MaxHealth - Health;
        Health = MaxHealth;
        ServiceMessage = $"체력 {healed} 회복. 골드 {InnGold} 지불.";
        return true;
    }
    public bool TryBuy(DungeonRushSword weapon)
    {
        if (!CanBuy(weapon)) { ServiceMessage = "구매할 수 없습니다. 자원, 보유 여부와 위치를 확인하세요."; return false; }
        if (!Loot.TrySpend(PurchaseGold, PurchaseMaterials)) return false;
        AddWeapon(weapon);
        purchasedWeapons.Add(weapon);
        ServiceMessage = $"{weapon.ItemName} 구매 완료. 인벤토리(I)에서 장착하세요.";
        return true;
    }
    public bool TryUpgrade(DungeonRushSword weapon)
    {
        if (!CanUpgrade(weapon)) { ServiceMessage = "강화할 수 없습니다. 자원, 보유 여부와 강화 한도를 확인하세요."; return false; }
        if (!Loot.TrySpend(UpgradeGold(weapon), UpgradeMaterials(weapon))) return false;
        upgrades[weapon] = UpgradeLevel(weapon) + 1;
        ServiceMessage = $"{weapon.ItemName} +{UpgradeLevel(weapon)}: 공격력 +{UpgradeDamage}.";
        return true;
    }
    public void CloseService()
    {
        Service = VillageService.None;
        ServiceMessage = "";
        SwingSoundDue = false;
        pausedAttackPressed = pausedRollPressed = false;
    }
    private void ResetServices()
    {
        CloseService();
        bool replaceEquipped = EquippedSword != null && purchasedWeapons.Contains(EquippedSword);
        weapons.RemoveAll(weapon => purchasedWeapons.Contains(weapon));
        purchasedWeapons.Clear();
        upgrades.Clear();
        if (replaceEquipped) EquipSword(weapons.Count > 0 ? weapons[0] : null);
    }
}

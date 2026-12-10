using UnityEngine;

internal sealed partial class DungeonRushRun
{
    public bool ForestRewardClaimed { get; private set; }
    public bool MineRewardClaimed { get; private set; }
    private DungeonRushSword forestReward, mineReward;
    public bool RescuedVillage => Route == RescueRoute.Forest ? ForestRewardClaimed : Route == RescueRoute.Mine && MineRewardClaimed;
    private void GrantBossRewards()
    {
        if (Health <= 0) return;
        if (Grove == GroveArea.Clearing && Guardian.Defeated && !ForestRewardClaimed)
        {
            forestReward = DungeonRushSword.CreateBossReward(true, EquippedSword != null ? EquippedSword.SwingSound : null);
            AddWeapon(forestReward); ForestRewardClaimed = true; TrackedQuest = JournalQuest.Main;
            SaveProgress("수호수 처치 및 보상");
        }
        if (Mine == MineArea.Depths && Golem.Defeated && !MineRewardClaimed)
        {
            mineReward = DungeonRushSword.CreateBossReward(false, EquippedSword != null ? EquippedSword.SwingSound : null);
            AddWeapon(mineReward); MineRewardClaimed = true; TrackedQuest = JournalQuest.Main;
            SaveProgress("골렘 처치 및 보상");
        }
    }
    private void ResetBossRewards()
    {
        bool equipped = EquippedSword != null && EquippedSword.IsBossReward;
        weapons.RemoveAll(w => w != null && w.IsBossReward);
        if (equipped) EquipSword(weapons.Count > 0 ? weapons[0] : null);
        if (forestReward != null) DungeonRushWorldView.DestroyOwned(forestReward);
        if (mineReward != null) DungeonRushWorldView.DestroyOwned(mineReward);
        forestReward = mineReward = null;
        ForestRewardClaimed = MineRewardClaimed = false;
    }
}

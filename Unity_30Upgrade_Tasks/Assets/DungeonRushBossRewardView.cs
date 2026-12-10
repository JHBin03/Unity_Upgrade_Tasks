using UnityEngine;

internal sealed partial class DungeonRushWorldView
{
    private SpriteRenderer rewardWave;
    private void DrawRewardWave(DungeonRushRun run)
    {
        var combat = run.Combat;
        rewardWave.enabled = run.EquippedSword != null && run.EquippedSword.CreatesShockwave &&
            combat.IsSwinging && combat.SwingTime >= combat.WindupDuration && combat.SwingTime < combat.WindupDuration + .4f;
        rewardWave.transform.position = combat.SwingOrigin;
        rewardWave.transform.localScale = Vector2.one * Mathf.Max(4, combat.ShockwaveRadius * 2 * 256 / 252);
    }
}

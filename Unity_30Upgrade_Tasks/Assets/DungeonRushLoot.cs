using System.Collections.Generic;
using UnityEngine;

internal enum DungeonRushLootKind { Gold, Material, Potion }

internal sealed class DungeonRushLoot
{
    public const int MaxGroundDrops = 270;
    public const float PickupRadius = 38f;
    internal sealed class Drop
    {
        public DungeonRushLootKind Kind { get; }
        public int Quantity { get; private set; }
        public Vector2 Position { get; }
        public string Label => $"{Name(Kind)} x{Quantity}";
        public bool Collected { get; private set; }
        internal Drop(DungeonRushLootKind kind, int quantity, Vector2 position)
        { Kind = kind; Quantity = quantity; Position = position; }
        internal void Stack(int quantity) => Quantity += quantity;
        internal bool Claim()
        {
            if (Collected) return false;
            Collected = true;
            return true;
        }
    }

    internal sealed class Notice
    {
        public string Text;
        public float Remaining = 3f;
    }

    private readonly List<Drop> drops = new();
    private readonly List<Notice> notices = new();
    // Death reporting and pickup are both idempotent for the lifetime of a run.
    private readonly HashSet<DungeonRushEnemies.Enemy> rewardedEnemies = new();
    private readonly int[] counts = new int[3];
    public IReadOnlyList<Drop> Drops => drops;
    public IReadOnlyList<Notice> Notices => notices;
    public int Gold => counts[(int)DungeonRushLootKind.Gold];
    public int Materials => counts[(int)DungeonRushLootKind.Material];
    public int Potions => counts[(int)DungeonRushLootKind.Potion];
    public bool CanAfford(int gold, int materials) => gold >= 0 && materials >= 0 && Gold >= gold && Materials >= materials;
    public bool TrySpend(int gold, int materials)
    {
        if (!CanAfford(gold, materials)) return false;
        counts[(int)DungeonRushLootKind.Gold] -= gold;
        counts[(int)DungeonRushLootKind.Material] -= materials;
        return true;
    }
    public void GrantGold(int amount)
    {
        if (amount <= 0) return;
        counts[(int)DungeonRushLootKind.Gold] += amount;
        if (notices.Count == 5) notices.RemoveAt(0);
        notices.Add(new Notice { Text = $"의뢰 보상: 골드 +{amount}" });
    }
    public bool TryConsumePotion()
    {
        if (Potions <= 0) return false;
        counts[(int)DungeonRushLootKind.Potion]--;
        return true;
    }
    public static string Name(DungeonRushLootKind kind) => kind switch
    {
        DungeonRushLootKind.Gold => "골드",
        DungeonRushLootKind.Material => "재료",
        _ => "회복약"
    };

    [System.Serializable] internal sealed class SavedDrop { public int kind, quantity; public Vector2 position; }
    public List<SavedDrop> CaptureDrops()
    {
        var result = new List<SavedDrop>();
        foreach (var d in drops) if (!d.Collected) result.Add(new SavedDrop { kind = (int)d.Kind, quantity = d.Quantity, position = d.Position });
        return result;
    }
    public void Restore(int gold, int materials, int potions, List<SavedDrop> saved)
    {
        Reset(); counts[0] = gold; counts[1] = materials; counts[2] = potions;
        foreach (var d in saved) drops.Add(new Drop((DungeonRushLootKind)d.kind, d.quantity, d.position));
    }
    public void Reset()
    {
        drops.Clear();
        notices.Clear();
        rewardedEnemies.Clear();
        System.Array.Clear(counts, 0, counts.Length);
    }

    public void Spawn(DungeonRushEnemies.Enemy enemy)
    {
        if (enemy.Health > 0 || !rewardedEnemies.Add(enemy)) return;
        int gold = enemy.Kind == DungeonRushEnemyKind.Wolf ? 3 : enemy.Kind == DungeonRushEnemyKind.Archer ? 5 : 8;
        int material = enemy.Kind == DungeonRushEnemyKind.Boar ? 3 : enemy.Kind == DungeonRushEnemyKind.Wolf ? 2 : 1;
        Add(DungeonRushLootKind.Gold, gold, new Vector2(-16, -8));
        Add(DungeonRushLootKind.Material, material, new Vector2(0, 8));
        Add(DungeonRushLootKind.Potion, enemy.Kind == DungeonRushEnemyKind.Archer ? 2 : 1, new Vector2(16, -8));
        void Add(DungeonRushLootKind kind, int quantity, Vector2 offset)
        {
            Vector2 position = enemy.Position + offset;
            if (!DungeonRushNavigation.CanTravel(enemy.Position, position)) position = enemy.Position;
            if (enemy.GroupId >= 0) foreach (var existing in drops)
                if (existing.Kind == kind && existing.Quantity + quantity <= 100 && (existing.Position - position).sqrMagnitude < 64)
                { existing.Stack(quantity); return; }
            // Bound long farming sessions without discarding earned loot.
            if (drops.Count >= MaxGroundDrops)
            {
                var oldest = drops[0];
                if (oldest.Claim()) counts[(int)oldest.Kind] += oldest.Quantity;
                drops.RemoveAt(0);
            }
            drops.Add(new Drop(kind, quantity, position));
        }
    }

    public void Tick(Vector2 player, float step)
    {
        for (int i = notices.Count - 1; i >= 0; i--)
        {
            notices[i].Remaining -= step;
            if (notices[i].Remaining <= 0f) notices.RemoveAt(i);
        }
        for (int i = drops.Count - 1; i >= 0; i--)
        {
            Drop drop = drops[i];
            if ((drop.Position - player).sqrMagnitude > PickupRadius * PickupRadius ||
                !DungeonRushNavigation.CanTravel(player, drop.Position)) continue;
            if (drop.Claim())
            {
                counts[(int)drop.Kind] += drop.Quantity;
                if (notices.Count == 5) notices.RemoveAt(0);
                notices.Add(new Notice { Text = $"+ {drop.Label}" });
            }
            drops.RemoveAt(i);
        }
    }
}

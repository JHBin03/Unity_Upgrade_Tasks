using UnityEngine;

public enum DungeonRushWeaponKind { Sword, Spear, Hammer }

[CreateAssetMenu(menuName = "Dungeon Rush/Sword")]
public sealed class DungeonRushSword : ScriptableObject
{
    [SerializeField] private DungeonRushWeaponKind kind;
    [SerializeField] private string itemName = "철검";
    [SerializeField] private Texture2D bladeTexture;
    [SerializeField] private AudioClip swingSound;
    [SerializeField, Min(30f)] private float reach = 105f;
    [SerializeField, Range(45f, 170f)] private float swingArc = 136f;
    [SerializeField, Min(1)] private int damage = 2;

    public string ItemName => itemName switch
    {
        "Iron Sword" => "철검",
        "Long Spear" => "장창",
        "War Hammer" => "전투 망치",
        _ => itemName
    };
    public bool IsBossReward { get; private set; }
    public bool CreatesShockwave => IsBossReward && Kind == DungeonRushWeaponKind.Hammer;
    public string SpecialEffect => CreatesShockwave ? "강타 시 반경 260 충격파 · 적마다 1회 피해" : IsBossReward ? "일직선의 모든 적을 관통 · 사거리 240" : "기본 공격";
    public static DungeonRushSword CreateBossReward(bool forest, AudioClip sound = null)
    {
        var weapon = CreateTrial(forest ? DungeonRushWeaponKind.Spear : DungeonRushWeaponKind.Hammer, sound);
        weapon.IsBossReward = true;
        weapon.itemName = forest ? "수호수의 가시 창" : "골렘의 충격파 망치";
        weapon.reach = forest ? 240 : 115;
        weapon.damage = forest ? 5 : 8;
        return weapon;
    }
    public Texture2D BladeTexture => bladeTexture;
    public AudioClip SwingSound => swingSound;
    public float Reach => reach;
    public float HalfArc => swingArc * 0.5f;
    public int Damage => damage;
    public DungeonRushWeaponKind Kind => kind;

    public static DungeonRushSword CreateForged(DungeonRushSword source)
    {
        var weapon = Instantiate(source);
        weapon.hideFlags = HideFlags.HideAndDontSave;
        weapon.itemName = "제련 " + source.ItemName;
        weapon.damage = source.Damage + 2;
        return weapon;
    }

    // Temporary equipment for testing; the scene's existing sword asset stays intact.
    public static DungeonRushSword CreateTrial(DungeonRushWeaponKind kind, AudioClip sound = null)
    {
        var weapon = CreateInstance<DungeonRushSword>();
        weapon.hideFlags = HideFlags.HideAndDontSave;
        weapon.kind = kind;
        weapon.itemName = kind == DungeonRushWeaponKind.Spear ? "장창" : "전투 망치";
        weapon.reach = kind == DungeonRushWeaponKind.Spear ? 165f : 115f;
        weapon.swingArc = kind == DungeonRushWeaponKind.Spear ? 0f : 210f;
        weapon.damage = kind == DungeonRushWeaponKind.Spear ? 3 : 6;
        weapon.swingSound = sound;
        return weapon;
    }
}

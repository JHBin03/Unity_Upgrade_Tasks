using UnityEngine;

[CreateAssetMenu(menuName = "Dungeon Rush/Sword")]
public sealed class DungeonRushSword : ScriptableObject
{
    [SerializeField] private string itemName = "Iron Sword";
    [SerializeField] private Texture2D bladeTexture;
    [SerializeField] private AudioClip swingSound;
    [SerializeField, Min(30f)] private float reach = 105f;
    [SerializeField, Range(45f, 170f)] private float swingArc = 136f;
    [SerializeField, Min(1)] private int damage = 2;

    public string ItemName => itemName;
    public Texture2D BladeTexture => bladeTexture;
    public AudioClip SwingSound => swingSound;
    public float Reach => reach;
    public float HalfArc => swingArc * 0.5f;
    public int Damage => damage;
}

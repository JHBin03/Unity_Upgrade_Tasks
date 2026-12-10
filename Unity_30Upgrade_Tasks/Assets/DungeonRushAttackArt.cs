using UnityEngine;

[CreateAssetMenu(menuName = "Dungeon Rush/Elf Sword Attack Art")]
public sealed class DungeonRushAttackArt : ScriptableObject
{
    [System.Serializable]
    internal struct Frame
    {
        public Texture2D texture;
        public int gripX;
        public int gripY;
    }

    [SerializeField] private Frame[] frames;

    internal Frame[] Frames => frames;
}

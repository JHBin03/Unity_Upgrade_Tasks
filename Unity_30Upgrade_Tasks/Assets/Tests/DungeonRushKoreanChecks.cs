#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEngine;

public static class DungeonRushKoreanChecks
{
    public static void Run()
    {
        DungeonRushQuestChecks.Run();
        CheckFont();
    }
    public static void CheckFont()
    {
        var font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "NanumGothic" }, 14);
        try
        {
            string characters = new string(Directory.GetFiles(Application.dataPath, "DungeonRush*.cs")
                .SelectMany(File.ReadAllText).Where(c => c >= '\uac00' && c <= '\ud7a3').Distinct().ToArray());
            foreach (int size in new[] { 13, 16 })
            {
                font.RequestCharactersInTexture(characters, size);
                foreach (char c in characters)
                    if (!font.GetCharacterInfo(c, out var glyph, size) || glyph.advance <= 0)
                        throw new InvalidOperationException($"Missing Korean glyph: {c} at {size}px");
            }
            var sword = UnityEditor.AssetDatabase.LoadAssetAtPath<DungeonRushSword>("Assets/IronSword.asset");
            if (sword.ItemName != "철검") throw new InvalidOperationException("Serialized sword name must display in Korean.");
            Debug.Log($"Korean display checks passed: {characters.Length} Hangul glyphs at 13/16px, font {font.fontNames[0]}, serialized weapon name and full regression.");
        }
        finally { UnityEngine.Object.DestroyImmediate(font); }
    }
}
#endif

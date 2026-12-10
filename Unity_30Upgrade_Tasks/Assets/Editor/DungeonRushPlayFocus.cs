#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Route keyboard input to this game's viewport when Play is pressed from another tab.
[InitializeOnLoad]
internal static class DungeonRushPlayFocus
{
    static DungeonRushPlayFocus()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || Application.isBatchMode)
            return;
        EditorApplication.delayCall += FocusGame;
    }

    private static void FocusGame()
    {
        if (!EditorApplication.isPlaying || Object.FindFirstObjectByType<DungeonRush>() == null)
            return;
        var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        if (gameViewType != null)
            EditorWindow.GetWindow(gameViewType).Focus();
    }
}
#endif

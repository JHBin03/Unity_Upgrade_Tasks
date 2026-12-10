#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Exercises the real MonoBehaviour Update and Input System in Play Mode.
public sealed class DungeonRushMovementChecks : MonoBehaviour
{
    private const string Running = "DungeonRushMovementChecks.Running";
    private Keyboard keyboard;
    private DungeonRushRun run;
    private DungeonRush game;
    private MethodInfo update;
    private int direction;
    private int frames;
    private Vector2 start;
    private static readonly Key[] Keys = { Key.W, Key.A, Key.S, Key.D };
    private static readonly Vector2[] Directions = { Vector2.up, Vector2.left, Vector2.down, Vector2.right };

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SessionState.SetBool(Running, true);
        Restore();
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    private static void Restore()
    {
        if (SessionState.GetBool(Running, false))
        {
            EditorApplication.update -= AwaitPlay;
            EditorApplication.update += AwaitPlay;
        }
    }

    private static double readyAt;

    private static void AwaitPlay()
    {
        if (!EditorApplication.isPlaying)
        {
            readyAt = 0;
            if (!EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying = true;
            return;
        }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { readyAt = 0; return; }
        if (readyAt == 0) readyAt = EditorApplication.timeSinceStartup + 2;
        if (EditorApplication.timeSinceStartup < readyAt) return;
        if (FindFirstObjectByType<DungeonRush>() == null) return;
        EditorApplication.update -= AwaitPlay;
        Debug.Log("Movement integration checks entered Play Mode.");
        new GameObject("Movement integration checks").AddComponent<DungeonRushMovementChecks>();
    }

    private void Start()
    {
        game = FindFirstObjectByType<DungeonRush>();
        update = typeof(DungeonRush).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
        run = (DungeonRushRun)typeof(DungeonRush).GetField("run", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(game);
        Debug.Log($"INPUT focus={Application.isFocused} window={EditorWindow.focusedWindow} update={InputSystem.settings.updateMode} editorBehavior={InputSystem.settings.editorInputBehaviorInPlayMode}");
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
        run.Restart();
        keyboard = InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();

        start = run.PlayerPosition;
    }

    private void LateUpdate()
    {
        if (run == null) return;
        // Inject held state directly: headless editors intentionally discard OS keyboard events.
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Keys[direction]));
        InputSystem.Update();
        keyboard.MakeCurrent();
        update.Invoke(game, null);
        if (++frames < 8) return;
        Vector2 delta = run.PlayerPosition - start;
        Debug.Log($"MOVEMENT {Keys[direction]} enabled={keyboard.enabled} current={Keyboard.current == keyboard} pressed={keyboard[Keys[direction]].isPressed} start={start} end={run.PlayerPosition} delta={delta} lock={run.Combat.LocksMovement} finished={run.IsFinished}");
        if (Vector2.Dot(delta, Directions[direction]) <= 0.1f)
        {
            Finish(1);
            return;
        }
        direction++;
        if (direction == Keys.Length)
        {
            Debug.Log("DungeonRush movement Play Mode checks passed: injected W/A/S/D held state through Update to player position.");
            Finish(0);
            return;
        }
        run.Restart();
        start = run.PlayerPosition;
        frames = 0;
    }

    private void Finish(int code)
    {
        enabled = false;
        InputSystem.RemoveDevice(keyboard);
        SessionState.SetBool(Running, false);
        EditorApplication.Exit(code);
    }
}
#endif

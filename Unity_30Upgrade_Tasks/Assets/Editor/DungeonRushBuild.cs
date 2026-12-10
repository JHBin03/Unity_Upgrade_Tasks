using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonRushBuild
{
    public static void Windows()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-gameBuildDir");
        if (index < 0 || index + 1 >= args.Length) throw new ArgumentException("Supply -gameBuildDir with the output folder.");
        string directory = Path.GetFullPath(args[index + 1]); Directory.CreateDirectory(directory);
        if (Array.IndexOf(args, "-verifyEntrance") >= 0) DungeonRushEntranceChecks.RunEntrance();
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        // Keep company/product IDs unchanged so editor saves are available to the player.
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true;
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/SampleScene.unity" },
            locationPathName = Path.Combine(directory, "DungeonRush.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (result.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Windows build failed: {result.summary.result}, errors={result.summary.totalErrors}");
        Debug.Log($"WINDOWS BUILD PASSED: {directory}, {result.summary.totalSize} bytes, {result.summary.totalTime}");
    }
}

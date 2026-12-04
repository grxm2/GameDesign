using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>Debug > "Capture launch intro frames": plays the main menu and grabs the cinematic at key moments.</summary>
    [InitializeOnLoad]
    public static class LaunchIntroShots
    {
        const string Key = "SkyIsle.IntroShots";
        static readonly float[] Times = { 1.6f, 3.45f, 4.05f, 4.7f, 5.8f, 7.6f, 9.5f, 12.5f };
        static double start;
        static int next;

        static LaunchIntroShots()
        {
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key, false)) { start = EditorApplication.timeSinceStartup; next = 0; EditorApplication.update += Tick; }
            };
        }

        [MenuItem("Tools/Puzzle Game/Debug/Capture launch intro frames", priority = 224)]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[IntroShots] stop Play mode first"); return; }
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            EditorSceneManager.OpenScene(AssetIO.Root + "/Scenes/MainMenu.unity");
            Directory.CreateDirectory("Reports/Intro");
            SessionState.SetBool(Key, true);
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
            double t = EditorApplication.timeSinceStartup - start;
            if (next < Times.Length && t >= Times[next])
            {
                ScreenCapture.CaptureScreenshot($"Reports/Intro/intro_{next}_{Times[next]:0.0}s.png");
                next++;
            }
            if (next >= Times.Length && t > Times[Times.Length - 1] + 1.5f)
            {
                SessionState.SetBool(Key, false);
                EditorApplication.update -= Tick;
                EditorApplication.ExitPlaymode();
                Debug.Log("[IntroShots] done");
            }
        }
    }
}

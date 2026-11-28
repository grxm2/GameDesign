using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SkyIsle.Testing;

namespace SkyIsle.EditorTools
{
    [InitializeOnLoad]
    public static class WaygateReview
    {
        const string CaptureKey = "WaygateReview.Capture";
        static double nextFrame;
        static RenderTexture buffer;
        static Texture2D pixels;
        static int previousStage, frame, logged;
        static WaygateReview()
        {
            EditorApplication.update += Capture;
        }

        [MenuItem("Tools/Puzzle Game/Build and record review")]
        public static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            TrailKeeperArt.BakePlayer();
            if (!PuzzleGameValidator.ValidateAll()) throw new System.Exception("Check Reports/ValidationReport.md");
            ScreenshotTool.CaptureAll();
            WaygateBuild.BuildMac();
            SessionState.SetBool(CaptureKey, true);
            PlaytestRunner.Run();
        }

        static void Capture()
        {
            if (!SessionState.GetBool(CaptureKey, false)) return;
            if (!EditorApplication.isPlaying)
            {
                if (AutoPlaytest.Finished && AutoPlaytest.Stage == 3) SessionState.SetBool(CaptureKey, false);
                return;
            }
            if (Camera.main == null || EditorApplication.timeSinceStartup < nextFrame) return;
            nextFrame = EditorApplication.timeSinceStartup + 0.1;
            int stage = GameFlow.CurrentStage;
            if (stage < 1) return;
            string folder = $"Temp/ReviewFrames/Stage{stage}";
            if (stage != previousStage || !Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
                previousStage = stage;
                frame = 0;
                logged = 0;
                File.WriteAllText(Path.Combine(folder, "events.tsv"), "");
            }
            while (logged < AutoPlaytest.Log.Count)
                File.AppendAllText(Path.Combine(folder, "events.tsv"), frame + "\t" + AutoPlaytest.Log[logged++] + "\n");
            if (!buffer) buffer = new RenderTexture(960, 540, 24);
            if (!pixels) pixels = new Texture2D(960, 540, TextureFormat.RGB24, false);
            var cam = Camera.main;
            var previousTarget = cam.targetTexture;
            var previousActive = RenderTexture.active;
            float aspect = cam.aspect;
            try
            {
                cam.targetTexture = buffer;
                cam.aspect = 16f / 9;
                cam.Render();
                RenderTexture.active = buffer;
                pixels.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(Path.Combine(folder, $"{frame++:D5}.jpg"), pixels.EncodeToJPG(83));
            }
            finally
            {
                cam.targetTexture = previousTarget;
                cam.aspect = aspect;
                RenderTexture.active = previousActive;
            }
        }
    }
}

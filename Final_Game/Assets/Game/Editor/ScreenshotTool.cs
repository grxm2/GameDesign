using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>Renders gameplay-view and overview screenshots of every generated scene into Reports/Screenshots.</summary>
    public static class ScreenshotTool
    {
        [MenuItem("Tools/Puzzle Game/Capture Scene Screenshots", priority = 82)]
        public static void CaptureAll()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "Screenshots"));
            Directory.CreateDirectory(dir);
            var scenes = new System.Collections.Generic.List<string> { GameFlow.MainMenuScene };
            scenes.AddRange(GameFlow.StageScenes);
            foreach (var s in scenes)
            {
                EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(s), OpenSceneMode.Single);
                DynamicGI.UpdateEnvironment();
                var cam = Camera.main;
                if (cam == null) continue;
                Render(cam, Path.Combine(dir, s + "_Gameplay.png"));

                // overview of the whole level from the same isometric direction
                var level = GameObject.Find("Level");
                if (level == null) continue;
                var bounds = new Bounds(level.transform.position, Vector3.zero);
                foreach (var r in level.GetComponentsInChildren<Renderer>())
                {
                    if (r.transform.IsChildOf(level.transform.Find("DistantIslets") ?? level.transform) && r.transform != level.transform && level.transform.Find("DistantIslets") != null && r.transform.IsChildOf(level.transform.Find("DistantIslets"))) continue;
                    bounds.Encapsulate(r.bounds);
                }
                var go = new GameObject("OverviewCam");
                var oc = go.AddComponent<Camera>();
                oc.CopyFrom(cam);
                go.transform.rotation = cam.transform.rotation;
                go.transform.position = bounds.center - go.transform.forward * 60f;
                oc.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.62f + 2f;
                oc.farClipPlane = 200f;
                Render(oc, Path.Combine(dir, s + "_Overview.png"));
                Object.DestroyImmediate(go);
            }
            Debug.Log("[PuzzleGame] Screenshots written to " + dir);
        }

        static void Render(Camera cam, string path)
        {
            const int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var prev = cam.targetTexture;
            float prevAspect = cam.aspect;
            cam.targetTexture = rt;
            cam.aspect = (float)w / h;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = prev;
            cam.aspect = prevAspect;
            RenderTexture.active = null;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}

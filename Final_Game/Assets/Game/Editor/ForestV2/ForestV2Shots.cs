using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>Overview + per-island screenshots of the Forest V2 scene into Reports/Forest_V2.</summary>
    public static class ForestV2Shots
    {
        [MenuItem("Tools/Puzzle Game/Forest V2/Capture screenshots", priority = 90)]
        public static void Capture() => CaptureStage(0, "Forest_V2");

        [MenuItem("Tools/Puzzle Game/Forest V2/Capture Ruins screenshots", priority = 93)]
        public static void CaptureRuins() => CaptureStage(1, "Ruins_V2");

        [MenuItem("Tools/Puzzle Game/Forest V2/Capture Sanctuary screenshots", priority = 95)]
        public static void CaptureSanctuary() => CaptureStage(2, "Sanctuary_V2");

        /// <summary>Close-ups (game camera angle) of the Starlight pieces into Reports/Sanctuary_V2/Closeups.</summary>
        [MenuItem("Tools/Puzzle Game/Forest V2/Capture Sanctuary close-ups", priority = 96)]
        public static void CaptureSanctuaryCloseups()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "Sanctuary_V2", "Closeups"));
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[2]), OpenSceneMode.Single);
            DynamicGI.UpdateEnvironment();
            var cam = Camera.main;
            var level = GameObject.Find("Level").transform;
            var go = new GameObject("ShotCam");
            var oc = go.AddComponent<Camera>();
            oc.CopyFrom(cam);
            oc.farClipPlane = 300f;
            go.transform.rotation = cam.transform.rotation;
            var shots = new (string path, float size)[]
            {
                ("Environment/ArrivalWaygate", 3.6f), ("Puzzle/WindHarp", 3.4f), ("Environment/Ruins/MoonLedge", 8f),
                ("Puzzle/ShadeBridge", 5f), ("Puzzle/MoonCrystal", 5.5f), ("Puzzle/Mirrors/Mirror_Crescent", 3.4f),
                ("Puzzle/Mirrors/Mirror_Star", 3.4f), ("Puzzle/Mirrors/SunPerch", 4f), ("Puzzle/VentPlate", 3f),
                ("Puzzle/StarChart", 3.4f), ("Puzzle/BeamReceiver", 2.6f), ("Puzzle/GlyphTiles", 4f), ("Puzzle/StarWaygate", 3.8f),
                ("Bridges/StarBridge", 5f), ("Puzzle/EclipseOrrery", 7f), ("Puzzle/SunDial", 2.2f),
            };
            foreach (var (path, size) in shots)
            {
                var t = level.Find(path);
                if (!t) { Debug.LogWarning("[ForestV2] close-up target missing: " + path); continue; }
                var b = new Bounds(t.position, Vector3.zero);
                foreach (var r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                go.transform.position = b.center - go.transform.forward * 50f;
                oc.orthographicSize = size;
                Render(oc, Path.Combine(dir, t.name + ".png"));
            }
            Object.DestroyImmediate(go);
            Debug.Log("[ForestV2] close-ups in " + dir);
        }

        static void CaptureStage(int index, string folder)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", folder));
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[index]), OpenSceneMode.Single);
            DynamicGI.UpdateEnvironment();
            var cam = Camera.main;
            var level = GameObject.Find("Level").transform;
            var islets = level.Find("DistantIslets");
            var bounds = new Bounds(level.Find("Islands").position, Vector3.zero);
            foreach (var r in level.Find("Islands").GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);

            var go = new GameObject("ShotCam");
            var oc = go.AddComponent<Camera>();
            oc.CopyFrom(cam);
            oc.farClipPlane = 300f;
            go.transform.rotation = cam.transform.rotation;

            go.transform.position = bounds.center - go.transform.forward * 90f;
            oc.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.62f + 3f;
            Render(oc, Path.Combine(dir, folder + "_Overview.png"));

            foreach (Transform island in level.Find("Islands"))
            {
                var b = new Bounds(island.position, Vector3.zero);
                foreach (var r in island.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                var top = new Vector3(island.position.x, island.position.y, island.position.z);
                go.transform.position = top - go.transform.forward * 60f;
                oc.orthographicSize = Mathf.Max(b.extents.x, b.extents.z) * 0.62f + 1f;
                Render(oc, Path.Combine(dir, folder + "_" + island.name + ".png"));
            }
            Object.DestroyImmediate(go);
            Debug.Log("[ForestV2] screenshots in " + dir);
        }

        static void Render(Camera cam, string path)
        {
            const int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = (float)w / h;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}

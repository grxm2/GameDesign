using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>Close-up renders of the gate doors (closed / swinging / open) and the weight plates.</summary>
    public static class DoorPlateShots
    {
        [MenuItem("Tools/Puzzle Game/Capture Door + Plate Close-ups", priority = 91)]
        public static void Capture()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "DoorPlate"));
            Directory.CreateDirectory(dir);
            for (int si = 0; si < GameFlow.StageScenes.Length; si++)
            {
                EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[si]), OpenSceneMode.Single);
                DynamicGI.UpdateEnvironment();
                var cam = Camera.main;
                var go = new GameObject("ShotCam");
                var oc = go.AddComponent<Camera>();
                oc.CopyFrom(cam); oc.farClipPlane = 300f;
                go.transform.rotation = cam.transform.rotation;

                foreach (var gd in Object.FindObjectsByType<GateDoor>(FindObjectsSortMode.None))
                {
                    go.transform.position = gd.transform.position + Vector3.up * 1.5f - go.transform.forward * 60f;
                    oc.orthographicSize = 4.2f;
                    foreach (var a in new[] { 0f, 35f, 70f, 100f })
                    {
                        gd.leftLeaf.localRotation = Quaternion.Euler(0, gd.leftSign * a, 0);
                        gd.rightLeaf.localRotation = Quaternion.Euler(0, gd.rightSign * a, 0);
                        Render(oc, Path.Combine(dir, "Stage" + (si + 1) + "_Door_" + (int)a + ".png"));
                    }
                }
                int pi = 0;
                foreach (var pb in Object.FindObjectsByType<PlateBeacon>(FindObjectsSortMode.None))
                {
                    go.transform.position = pb.transform.position + Vector3.up * 0.8f - go.transform.forward * 60f;
                    oc.orthographicSize = 3.2f;
                    Render(oc, Path.Combine(dir, "Stage" + (si + 1) + "_Plate_" + (pi++) + ".png"));
                }
                Object.DestroyImmediate(go);
            }
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            Debug.Log("[DoorPlate] close-ups in " + dir);
        }


        [MenuItem("Tools/Puzzle Game/Capture Vine Bridge Grow", priority = 92)]
        public static void CaptureVine()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "DoorPlate"));
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            DynamicGI.UpdateEnvironment();
            var g = Object.FindFirstObjectByType<VineBridgeGrow>();
            var cam = Camera.main;
            var go = new GameObject("ShotCam");
            var oc = go.AddComponent<Camera>();
            oc.CopyFrom(cam); oc.farClipPlane = 300f;
            go.transform.rotation = cam.transform.rotation;
            Vector3 mid = (g.switchPoint.position + g.bridge.transform.position) * 0.5f;
            go.transform.position = mid + Vector3.up * 1f - go.transform.forward * 60f;
            oc.orthographicSize = 7.5f;
            // idle: ghost + seed trail
            Render(oc, Path.Combine(dir, "Vine_0_idle.png"));
            // mid grow: about half the planks in, vines half unrolled
            g.bridge.SetActive(true);
            for (int i = 0; i < g.planks.Length; i++) g.planks[i].localScale = i < g.planks.Length / 2 ? g.plankScale[i] : Vector3.zero;
            if (g.posts) g.posts.localScale = Vector3.one;
            if (g.unroll) g.unroll.localScale = new Vector3(1f, 0.7f, 0.5f);
            Render(oc, Path.Combine(dir, "Vine_1_growing.png"));
            for (int i = 0; i < g.planks.Length; i++) g.planks[i].localScale = g.plankScale[i];
            if (g.unroll) g.unroll.localScale = Vector3.one;
            if (g.ghost) g.ghost.SetActive(false);
            Render(oc, Path.Combine(dir, "Vine_2_grown.png"));
            Object.DestroyImmediate(go);
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            Debug.Log("[DoorPlate] vine shots in " + dir);
        }


        [MenuItem("Tools/Puzzle Game/Capture Vine Ghost Bloom Test", priority = 93)]
        public static void CaptureGhostTest()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "DoorPlate"));
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            DynamicGI.UpdateEnvironment();
            var g = Object.FindFirstObjectByType<VineBridgeGrow>();
            var cam = Camera.main;   // real game camera, with the CozyGrade bloom on it
            var keepPos = cam.transform.position; float keepSize = cam.orthographicSize;
            cam.transform.position = g.bridge.transform.position + Vector3.up * 1f - cam.transform.forward * 60f;
            cam.orthographicSize = 7f;
            Render(cam, Path.Combine(dir, "Ghost_on.png"));
            g.ghost.SetActive(false);
            Render(cam, Path.Combine(dir, "Ghost_off.png"));
            g.ghost.SetActive(true);
            foreach (var r in g.trailDots) r.enabled = false;
            Render(cam, Path.Combine(dir, "Ghost_on_noTrail.png"));
            cam.transform.position = keepPos; cam.orthographicSize = keepSize;
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            Debug.Log("[DoorPlate] ghost bloom test in " + dir);
        }


        [MenuItem("Tools/Puzzle Game/Capture Cloud Drift Check", priority = 94)]
        public static void CaptureCloudDrift()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "DoorPlate"));
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            DynamicGI.UpdateEnvironment();
            var g = Object.FindFirstObjectByType<VineBridgeGrow>();
            var cam = Camera.main;
            cam.transform.position = g.bridge.transform.position + Vector3.up * 1f - cam.transform.forward * 60f;
            cam.orthographicSize = 9f;
            var drifts = Object.FindObjectsByType<CloudDrift>(FindObjectsSortMode.None);
            var bases = new System.Collections.Generic.Dictionary<Transform, Vector3>();
            foreach (var d in drifts) foreach (Transform c in d.transform) bases[c] = c.localPosition;
            foreach (var T in new[] { 0f, 40f, 80f, 120f, 160f, 200f })
            {
                foreach (var d in drifts)
                {
                    int i = 0; float width = d.maxX - d.minX;
                    foreach (Transform c in d.transform)
                    {
                        float speed = 0.7f + 0.6f * Mathf.Repeat(i * 0.618f, 1f);
                        Vector3 p = bases[c] + d.wind * (T * speed);
                        p.x = d.minX + Mathf.Repeat(p.x - d.minX, width);
                        c.localPosition = p; i++;
                    }
                }
                Render(cam, Path.Combine(dir, "Clouds_t" + (int)T + ".png"));
            }
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            Debug.Log("[DoorPlate] cloud drift check in " + dir);
        }

        static void Render(Camera cam, string path)
        {
            const int w = 1200, h = 900;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.aspect = (float)w / h; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
        }
    }
}

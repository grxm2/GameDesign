using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Close-up check shots of every stage's exit portal (Reports/Portal/*.png) and a dump of
    /// each portal's hierarchy with local bounds. Batch: -executeMethod SkyIsle.EditorTools.PortalShots.Run
    /// </summary>
    public static class PortalShots
    {
        const string OutDir = "Reports/Portal";
        const int W = 1280, H = 960;

        static readonly string[] Scenes = { GameFlow.TutorialScene, "Stage1_FloatingForest", "Stage2_AncientRuins", "Stage3_CrystalSanctuary" };

        const string FxDir = "Assets/Game/Resources/PortalFx";

        /// <summary>Materials in Resources keep the portal shaders in player builds.</summary>
        [MenuItem("Tools/Puzzle Game/Build portal FX materials")]
        public static void EnsureMaterials()
        {
            if (!AssetDatabase.IsValidFolder(FxDir)) AssetDatabase.CreateFolder("Assets/Game/Resources", "PortalFx");
            foreach (var (name, shader) in new[] { ("PortalVortex", "PortalVortex"), ("PortalGlow", "PortalGlow"), ("PortalTunnel", "PortalTunnel") })
            {
                string path = $"{FxDir}/{name}.mat";
                var sh = AssetDatabase.LoadAssetAtPath<Shader>($"Assets/Game/Materials/{shader}.shader");
                if (!sh) { Debug.LogError("[PortalShots] missing shader " + shader); continue; }
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat) AssetDatabase.CreateAsset(new Material(sh) { name = name }, path);
                else if (mat.shader != sh) { mat.shader = sh; EditorUtility.SetDirty(mat); }
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/Puzzle Game/Debug/Portal check shots")]
        public static void Run()
        {
            if (!Application.isBatchMode && EditorSceneManager.GetActiveScene().isDirty)
            {
                Debug.LogWarning("[PortalShots] Save the open scene first.");
                return;
            }
            EnsureMaterials();
            Directory.CreateDirectory(OutDir);
            var log = new StringBuilder();
            string back = EditorSceneManager.GetActiveScene().path;
            foreach (var scene in Scenes)
            {
                string path = PuzzleGameMenu.ScenePath(scene);
                if (!File.Exists(path)) { log.AppendLine($"## {scene}: missing"); continue; }
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var portal = Object.FindObjectsByType<ExitPortal>(FindObjectsInactive.Include).FirstOrDefault();
                if (!portal) { log.AppendLine($"## {scene}: no ExitPortal"); continue; }
                var gate = PortalVortex.GateRoot(portal.transform);
                // Puzzle-locked gates hide their surface until solved: show everything for the shot.
                foreach (var t in gate.GetComponentsInChildren<Transform>(true)) t.gameObject.SetActive(true);
                log.AppendLine($"## {scene}: gate {gate.name} pos {gate.position} yaw {gate.eulerAngles.y:0}");
                Dump(gate, gate, 0, log);

                var vortex = PortalVortex.Attach(portal.gameObject);
                if (vortex)
                {
                    log.AppendLine($"opening centre {vortex.CenterWorld} half {vortex.HalfWidth:0.00} x {vortex.HalfHeight:0.00}");
                    vortex.EditorPreview(1.5f);
                }

                Vector3 centre = vortex ? vortex.CenterWorld : gate.position + Vector3.up * 1.7f;
                float reach = vortex ? Mathf.Max(6.2f, vortex.HalfHeight * 4.2f) : 6.5f;
                Vector3 fwd = -gate.forward;
                Shoot(scene + "_front", centre + fwd * reach + Vector3.up * 0.6f, centre);
                Shoot(scene + "_angle", centre + Quaternion.Euler(0, 40f, 0) * (fwd * reach) + Vector3.up * 2.0f, centre);
                Shoot(scene + "_back", centre + Quaternion.Euler(0, 150f, 0) * (fwd * reach) + Vector3.up * 1.0f, centre);
                if (Application.isBatchMode)
                {
                    // the iso game camera's view of it
                    var main = Camera.main;
                    if (main) Shoot(scene + "_iso", centre - main.transform.forward * 30f, centre, main.orthographic ? 4.5f : 0f);
                }
                if (vortex) Object.DestroyImmediate(vortex.gameObject);
            }
            File.WriteAllText(OutDir + "/hierarchy.md", log.ToString());
            Debug.Log("[PortalShots] done\n" + log);
            if (!Application.isBatchMode && File.Exists(back)) EditorSceneManager.OpenScene(back);
        }

        static void Dump(Transform t, Transform root, int depth, StringBuilder log)
        {
            string extra = "";
            if (t.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh)
            {
                var b = mf.sharedMesh.bounds;
                var r = t.GetComponent<Renderer>();
                extra = $" mesh {mf.sharedMesh.name} lb c{b.center} s{b.size} wb c{r.bounds.center} s{r.bounds.size} mat {(r.sharedMaterial ? r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name : "-")}";
            }
            if (t.GetComponent<Light>()) extra += " LIGHT";
            if (t.GetComponent<Collider>()) extra += " COL";
            log.AppendLine($"{new string(' ', depth * 2)}- {t.name} lp{t.localPosition} lr{t.localEulerAngles} ls{t.localScale}{extra}");
            foreach (Transform c in t) Dump(c, root, depth + 1, log);
        }

        static void Shoot(string name, Vector3 from, Vector3 at, float ortho = 0f)
        {
            var go = new GameObject("PortalShotCam");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            if (ortho > 0f) { cam.orthographic = true; cam.orthographicSize = ortho; }
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 400f;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            var main = Camera.main;
            if (main) { cam.clearFlags = main.clearFlags; cam.backgroundColor = main.backgroundColor; }
            var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(W, H, RenderTextureFormat.ARGB32, 24) { msaaSamples = 4, sRGB = QualitySettings.activeColorSpace == ColorSpace.Linear });
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply(false);
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes($"{OutDir}/{name}.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }
}

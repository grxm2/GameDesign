using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Debug > "Capture kid animation sheet": poses both kids through every animation state (idle, walk,
    /// run, jump, fall, glide, land, carry, power reactions) by stepping their KidAnimator, plus the three
    /// level looks, and renders a contact sheet to Reports/Kids/KidSheet.png. Edit mode, nothing saved to scenes.
    /// </summary>
    public static class KidShots
    {
        struct Shot { public string label; public float[] steps; }

        [MenuItem("Tools/Puzzle Game/Debug/Capture kid animation sheet", priority = 222)]
        public static void Capture()
        {
            var soarP = AssetDatabase.LoadAssetAtPath<GameObject>(AssetIO.Root + "/Prefabs/Kids/Kid_Soar.prefab");
            var sinkP = AssetDatabase.LoadAssetAtPath<GameObject>(AssetIO.Root + "/Prefabs/Kids/Kid_Sink.prefab");
            if (!soarP || !sinkP) { Debug.LogError("[KidShots] build the kids first"); return; }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var prevActive = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            var holder = new GameObject("KidShots");
            holder.transform.position = new Vector3(0, 800, 0);
            try
            {
                var lightGo = new GameObject("Key"); lightGo.transform.SetParent(holder.transform);
                var l = lightGo.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.15f; l.color = new Color(1f, 0.97f, 0.92f);
                lightGo.transform.rotation = Quaternion.Euler(40, -30, 0);
                var fillGo = new GameObject("Fill"); fillGo.transform.SetParent(holder.transform);
                var f = fillGo.AddComponent<Light>(); f.type = LightType.Directional; f.intensity = 0.45f; f.color = new Color(0.8f, 0.78f, 1f);
                fillGo.transform.rotation = Quaternion.Euler(20, 150, 0);
                var oldAmbient = RenderSettings.ambientLight; var oldMode = RenderSettings.ambientMode;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.55f, 0.52f, 0.6f);

                string[] labels = { "Idle", "Walk", "Walk", "Run", "Jump", "Fall", "Glide", "Land", "Carry", "Power" };
                float gap = 1.75f;
                for (int row = 0; row < 2; row++)
                {
                    var prefab = row == 0 ? soarP : sinkP;
                    for (int c = 0; c < labels.Length; c++)
                    {
                        var spot = new GameObject("Spot").transform; spot.SetParent(holder.transform, false);
                        spot.localPosition = new Vector3((c - 4.5f) * gap, (1 - row) * 2.35f, 0f);
                        spot.localRotation = Quaternion.Euler(0, 200, 0);
                        var kid = (GameObject)Object.Instantiate(prefab, spot);
                        var art = kid.GetComponent<KidArt>(); art.SetLevel(1, true);
                        var an = kid.GetComponent<KidAnimator>(); an.Bind();
                        Simulate(an, c, row == 1);
                    }
                }
                // level row: Soar tiny / normal / giant, Sink feather / normal / heavy
                for (int i = 0; i < 6; i++)
                {
                    bool sink = i >= 3; int lvl = i % 3;
                    var spot = new GameObject("Spot").transform; spot.SetParent(holder.transform, false);
                    float sc = sink ? 1f : new[] { 0.5f, 1f, 1.75f }[lvl];
                    spot.localScale = Vector3.one * sc;
                    spot.localPosition = new Vector3(-7.2f + i * 2.4f + (sink ? 1.2f : 0f), -2.35f - 1.1f, 0f);
                    spot.localRotation = Quaternion.Euler(0, 200, 0);
                    var kid = (GameObject)Object.Instantiate(sink ? sinkP : soarP, spot);
                    kid.GetComponent<KidArt>().SetLevel(lvl, true);
                    var an = kid.GetComponent<KidAnimator>(); an.Bind();
                    for (int k = 0; k < 40; k++) an.Drive(new KidMotion { grounded = true, stride = 2.5f, heavy = sink && lvl == 2, feather = sink && lvl == 0 }, 1f / 60f);
                }

                var camGo = new GameObject("Cam"); camGo.transform.SetParent(holder.transform);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true; cam.orthographicSize = 5.6f;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.86f, 0.8f, 0.93f);
                camGo.transform.position = holder.transform.position + new Vector3(0f, 0.75f, -20f);
                camGo.transform.rotation = Quaternion.Euler(3f, 0f, 0f);
                cam.nearClipPlane = 1f; cam.farClipPlane = 60f;
                int W = 2400, H = 1600;
                var rt = new RenderTexture(W, H, 24) { antiAliasing = 8 };
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                RenderTexture.active = null;
                Directory.CreateDirectory("Reports/Kids");
                File.WriteAllBytes("Reports/Kids/KidSheet.png", tex.EncodeToPNG());
                Object.DestroyImmediate(tex); cam.targetTexture = null; rt.Release();
                RenderSettings.ambientLight = oldAmbient; RenderSettings.ambientMode = oldMode;
                Debug.Log("[KidShots] wrote Reports/Kids/KidSheet.png");
            }
            finally
            {
                SceneManager.SetActiveScene(prevActive);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void Simulate(KidAnimator an, int col, bool sink)
        {
            const float dt = 1f / 60f;
            void Run(float seconds, KidMotion m) { for (float t = 0; t < seconds; t += dt) { m.travel = m.speed * dt; an.Drive(m, dt); } }
            var ground = new KidMotion { grounded = true, stride = 2.5f };
            switch (col)
            {
                case 0: Run(1.3f, ground); break;
                case 1: { var m = ground; m.speed = 4.5f; Run(1.0f, m); break; }
                case 2: { var m = ground; m.speed = 4.5f; Run(1.14f, m); break; }
                case 3: { var m = ground; m.speed = 6.2f; Run(1.08f, m); break; }
                case 4: { var m = ground; m.speed = 3f; Run(0.5f, m); m.grounded = false; m.verticalSpeed = 5f; Run(0.18f, m); break; }
                case 5: { var m = ground; Run(0.3f, m); m.grounded = false; m.verticalSpeed = 3f; Run(0.2f, m); m.verticalSpeed = -6f; Run(0.55f, m); break; }
                case 6: { var m = ground; Run(0.3f, m); m.grounded = false; m.feather = true; m.verticalSpeed = -2f; Run(0.9f, m); break; }
                case 7: { var m = ground; Run(0.3f, m); m.grounded = false; m.verticalSpeed = -7f; Run(0.6f, m); m.grounded = true; m.verticalSpeed = 0f; Run(0.06f, m); break; }
                case 8: { var m = ground; m.carrying = true; m.speed = 3f; Run(0.9f, m); break; }
                case 9: { var m = ground; Run(0.3f, m); an.React(sink ? 2 : 0); Run(0.3f, m); break; }
            }
        }
    }
}

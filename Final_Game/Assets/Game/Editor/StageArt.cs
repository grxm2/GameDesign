using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SkyIsle.EditorTools
{
    public static class StageArt
    {
        const string Root = AssetIO.Root;
        const string DetailGroup = "Ground and structure details";

        static readonly string[] Styles = { "Forest", "Ruins", "Crystal" };
        static readonly Pal[] Stone = { Pal.StoneGray, Pal.StoneWarm, Pal.RuneStone };
        static readonly Pal[] Trim = { Pal.Moss, Pal.Gold, Pal.Metal };
        static readonly string[] RockNames = { "Rock_Boulder", "Rock_Boulder_Warm", "Rock_Boulder_Cool" };
        static readonly string[] SmallRockNames = { "Rock_Small", "Rock_Small_Warm", "Rock_Small_Cool" };
        static readonly Color[] Upper =
        {
            new Color(0.91f, 0.75f, 0.62f), new Color(0.98f, 0.68f, 0.55f), new Color(0.98f, 0.70f, 0.68f)
        };
        static readonly Color[] Horizon =
        {
            new Color(0.72f, 0.86f, 0.79f), new Color(0.92f, 0.77f, 0.66f), new Color(0.82f, 0.73f, 0.82f)
        };
        static readonly Color[] Lower =
        {
            new Color(0.32f, 0.65f, 0.68f), new Color(0.44f, 0.59f, 0.65f), new Color(0.42f, 0.44f, 0.65f)
        };
        static readonly Color[] Cloud =
        {
            new Color(0.91f, 0.96f, 0.89f), new Color(0.99f, 0.86f, 0.76f), new Color(0.91f, 0.85f, 0.96f)
        };
        static readonly Color[] Sunlight =
        {
            new Color(1f, 0.93f, 0.87f), new Color(1f, 0.89f, 0.83f), new Color(1f, 0.91f, 0.96f)
        };
        static readonly Color[] AmbientSky =
        {
            new Color(0.67f, 0.78f, 0.82f), new Color(0.79f, 0.72f, 0.78f), new Color(0.67f, 0.70f, 0.88f)
        };
        static readonly Color[] AmbientGround =
        {
            new Color(0.44f, 0.48f, 0.59f), new Color(0.50f, 0.42f, 0.54f), new Color(0.42f, 0.43f, 0.60f)
        };

        [MenuItem("Tools/Puzzle Game/Apply garden palette and lighting", priority = 71)]
        public static void ApplyGardenLook()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var initialPath = SceneManager.GetActiveScene().path;
            Palette.SaveAlbedo();
            var sceneNames = new[] { GameFlow.MainMenuScene }.Concat(GameFlow.StageScenes).ToArray();
            for (int i = 0; i < sceneNames.Length; i++)
            {
                var scene = EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(sceneNames[i]));
                SetGardenLook(Camera.main, Mathf.Max(0, i - 1));
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save " + scene.path);
            }
            AssetDatabase.SaveAssets();
            if (!Application.isBatchMode && !string.IsNullOrEmpty(initialPath))
                EditorSceneManager.OpenScene(initialPath);
        }

        [MenuItem("Tools/Puzzle Game/Apply sky and ground details", priority = 72)]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var initialPath = SceneManager.GetActiveScene().path;
            AssetIO.SaveMesh(ModelLibrary.Plinth("Plinth_Rune", 3f, 1.1f, 290, Pal.RuneStone),
                Root + "/Models/Puzzle/Plinth_Rune.asset");
            var sceneNames = new[] { GameFlow.MainMenuScene }.Concat(GameFlow.StageScenes).ToArray();
            for (int i = 0; i < sceneNames.Length; i++)
            {
                var scene = EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(sceneNames[i]), OpenSceneMode.Single);
                Decorate(scene, i);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save " + scene.path);
            }
            AssetDatabase.SaveAssets();
            if (!Application.isBatchMode && !string.IsNullOrEmpty(initialPath))
                EditorSceneManager.OpenScene(initialPath, OpenSceneMode.Single);
        }

        /// <summary>Lighting, sky, clouds and grade only (stages built from the modeler's FBX islands).</summary>
        internal static void LookOnly(Scene scene, int stage)
        {
            var camera = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>(true)).First(cam => cam.CompareTag("MainCamera"));
            SetGardenLook(camera, Mathf.Max(0, stage - 1));
        }

        internal static void Decorate(Scene scene, int stage)
        {
            int style = Mathf.Max(0, stage - 1);
            var roots = scene.GetRootGameObjects();
            var level = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).First(t => t.name == "Level");
            var camera = roots.SelectMany(root => root.GetComponentsInChildren<Camera>(true)).First(cam => cam.CompareTag("MainCamera"));
            SetGardenLook(camera, style);

            var previous = level.Find(DetailGroup);
            if (previous) Object.DestroyImmediate(previous.gameObject);
            var details = StageKit.Group(level, DetailGroup);
            var foundations = StageKit.Group(details, "Landmark footings");
            var banks = StageKit.Group(details, "Bridge anchors");
            var cliffs = StageKit.Group(details, "Cliff strata");
            var chapter = level.GetComponentInChildren<WaygateChapter>(true);
            var land = new List<MeshCollider>();
            foreach (Transform island in level.Find("Islands")) land.Add(island.GetComponent<MeshCollider>());
            if (chapter)
                land.AddRange(chapter.GetComponentsInChildren<MeshCollider>(true).Where(c => c.name == "Land and rock"));
            Physics.SyncTransforms();

            var atlas = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/M_LowPoly_Atlas.mat");
            var footing = DetailMesh(style, false);
            var collar = DetailMesh(style, true);
            var rocks = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Models/Rocks/" + RockNames[style] + ".asset");
            var pebbles = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Models/Rocks/" + SmallRockNames[style] + ".asset");
            var anchors = level.Find("Environment").GetComponentsInChildren<MeshFilter>(true);
            foreach (var filter in anchors)
            {
                var t = filter.transform;
                if (t.name.StartsWith("Archway", StringComparison.Ordinal))
                {
                    Seat(t, new Vector3(-1.6f, 0, 0), 1.04f, footing, atlas, foundations, land);
                    Seat(t, new Vector3(1.6f, 0, 0), 1.04f, footing, atlas, foundations, land);
                }
                else if (t.name.StartsWith("Pillar_", StringComparison.Ordinal))
                    Seat(t, Vector3.zero, 1.34f, footing, atlas, foundations, land);
                else if (t.name == "Signpost" || t.name == "Barrel")
                    Seat(t, Vector3.zero, t.name == "Barrel" ? 0.96f : 0.55f, footing, atlas, foundations, land);
            }

            if (chapter)
            {
                foreach (var rotor in chapter.rotors)
                    Seat(rotor, Vector3.zero, stage == 1 ? 0.92f : 1.15f, collar, atlas, foundations, land);
                if (chapter.scaleTray)
                {
                    Seat(chapter.scaleTray, new Vector3(-0.94f, 0, 0.48f), 0.48f, collar, atlas, foundations, land);
                    Seat(chapter.scaleTray, new Vector3(0.94f, 0, 0.48f), 0.48f, collar, atlas, foundations, land);
                    Seat(chapter.scaleTray, new Vector3(-0.94f, 0, -0.48f), 0.48f, collar, atlas, foundations, land);
                    Seat(chapter.scaleTray, new Vector3(0.94f, 0, -0.48f), 0.48f, collar, atlas, foundations, land);
                }
            }

            var fixedBridges = level.Find("Bridges").GetComponentsInChildren<BoxCollider>(true);
            var puzzleBridges = level.Find("Puzzle").GetComponentsInChildren<BoxCollider>(true)
                .Where(c => c.name == "Deck" && c.GetComponentInParent<Animation>());
            var chapterBridges = chapter ? chapter.GetComponentsInChildren<BoxCollider>(true)
                .Where(c => c.name.Contains(" crossing to ") || c.gameObject == chapter.crossing) : Enumerable.Empty<BoxCollider>();
            foreach (var deck in fixedBridges.Concat(puzzleBridges).Concat(chapterBridges))
                if (deck.size.x > 1.3f && deck.size.z > 2f && deck.center.y <= 0f)
                    AnchorDeck(deck, collar, atlas, banks, land);

            foreach (var island in land)
                AddCliffDetails(island, rocks, pebbles, atlas, cliffs);
            if (stage != 0) StageKit.MakeStatic(details.gameObject);
        }

        static void SetGardenLook(Camera camera, int style)
        {
            RenderSettings.skybox = SkyMaterial(style);
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = Lower[style];
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = AmbientSky[style];
            RenderSettings.ambientEquatorColor = Color.Lerp(AmbientGround[style], AmbientSky[style], 0.45f);
            RenderSettings.ambientGroundColor = AmbientGround[style];

            var sun = RenderSettings.sun;
            sun.color = Sunlight[style];
            sun.intensity = 1.02f;
            sun.shadowStrength = 0.59f;
            sun.transform.rotation = Quaternion.Euler(54f, sun.transform.eulerAngles.y, 0f);
            CozyLook.Apply(camera, style);
        }

        static Material SkyMaterial(int style)
        {
            string path = Root + "/Materials/M_SkyDome_" + Styles[style] + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Materials/WaygateSkyDome.shader");
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_Upper", Upper[style]);
            material.SetColor("_Horizon", Horizon[style]);
            material.SetColor("_Lower", Lower[style]);
            material.SetColor("_Cloud", Cloud[style]);
            material.SetFloat("_CloudAmount", 0.20f);
            material.SetFloat("_CloudOffset", style * 5.3f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Mesh DetailMesh(int style, bool collar)
        {
            string name = (collar ? "MechanismCollar_" : "StoneFooting_") + Styles[style];
            string path = Root + "/Models/ArtPass/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) return existing;
            var builder = new MeshBuilder(3040 + style);
            var stone = MeshBuilder.Flat(Stone[style], 3);
            var top = MeshBuilder.Flat(Stone[style], 5);
            if (collar)
            {
                var profile = new[] { new Vector2(0.50f, -0.10f), new Vector2(0.50f, 0.02f),
                    new Vector2(0.41f, 0.10f), new Vector2(0.33f, 0.13f) };
                builder.Lathe(Vector3.zero, profile, 8, (ring, side) => Palette.UV(ring == 1 ? Trim[style] : Stone[style], 4), true, true);
                for (int i = 0; i < 4; ++i)
                {
                    float angle = Mathf.PI * (0.25f + i * 0.5f);
                    var rivet = new Vector3(Mathf.Cos(angle) * 0.36f, 0.116f, Mathf.Sin(angle) * 0.36f);
                    builder.BevelBox(rivet, new Vector3(0.065f, 0.05f, 0.065f), 0.01f, MeshBuilder.Flat(Pal.Gold, 3));
                }
            }
            else
            {
                builder.BevelBox(new Vector3(0, -0.05f, 0), new Vector3(1f, 0.22f, 1f), 0.065f, stone, 0.012f);
                builder.BevelBox(new Vector3(0, 0.085f, 0), new Vector3(0.86f, 0.12f, 0.86f), 0.045f, top, 0.009f);
            }
            return AssetIO.SaveMesh(builder.ToMesh(name), path);
        }

        static bool GroundAt(Vector3 point, IEnumerable<MeshCollider> land, out RaycastHit ground)
        {
            var ray = new Ray(point + Vector3.up * 0.7f, Vector3.down);
            ground = default;
            foreach (var island in land)
                if (island.Raycast(ray, out var hit, 3f) && hit.normal.y > 0.65f &&
                    (ground.collider == null || hit.distance < ground.distance))
                    ground = hit;
            return ground.collider != null;
        }

        static void Seat(Transform model, Vector3 local, float size, Mesh mesh, Material atlas, Transform group,
            IEnumerable<MeshCollider> land)
        {
            Vector3 point = model.TransformPoint(local);
            if (!GroundAt(point, land, out var ground) || Mathf.Abs(point.y - ground.point.y) > 0.6f) return;
            float horizontal = size * Mathf.Max(Mathf.Abs(model.lossyScale.x), Mathf.Abs(model.lossyScale.z));
            float lift = Mathf.Max(1f, (point.y - ground.point.y) / 0.12f);
            Visual(model.name + " footing", mesh, atlas, group, ground.point + Vector3.down * 0.02f,
                Quaternion.Euler(0, model.eulerAngles.y, 0), new Vector3(horizontal, lift, horizontal));
        }

        static void AnchorDeck(BoxCollider deck, Mesh mesh, Material atlas, Transform group, List<MeshCollider> land)
        {
            var t = deck.transform;
            // Animated lift decks are authored down. Probe their permanent landings at deck height.
            float landingHeight = deck.GetComponentInParent<Animation>() ? t.parent.parent.position.y : t.position.y;
            foreach (float end in new[] { -1f, 1f })
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 p = t.TransformPoint(deck.center.x + side * (deck.size.x * 0.5f + 0.04f), 0,
                    deck.center.z + end * (deck.size.z * 0.5f - 0.45f));
                p.y = landingHeight;
                if (!GroundAt(p, land, out var ground) &&
                    !GroundAt(p + t.forward * end * 0.85f, land, out ground)) continue;
                Visual("Stone rope and deck socket", mesh, atlas, group, ground.point,
                    Quaternion.Euler(0, t.eulerAngles.y, 0), new Vector3(0.50f, 0.8f, 0.62f));
            }
        }

        static void AddCliffDetails(MeshCollider island, Mesh rock, Mesh gravel, Material atlas, Transform group)
        {
            var bounds = island.bounds;
            for (int i = 0; i < 5; i++)
            {
                float angle = (i * 59f + 18f) * Mathf.Deg2Rad;
                var outward = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                float reach = Mathf.Max(bounds.extents.x, bounds.extents.z) + 2f;
                float drop = 0.85f + (i % 3) * 0.53f;
                Vector3 origin = new Vector3(bounds.center.x, bounds.max.y - drop, bounds.center.z) + outward * reach;
                if (!island.Raycast(new Ray(origin, -outward), out var hit, reach + 1f) || Mathf.Abs(hit.normal.y) > 0.86f)
                    continue;
                Vector3 side = Vector3.Cross(Vector3.up, outward);
                var facing = Quaternion.LookRotation(outward) * Quaternion.Euler(13 + i * 8, -12, 5);
                Visual("Cliff outcrop", rock, atlas, group, hit.point - outward * 0.27f - Vector3.up * 0.30f,
                    facing, new Vector3(0.76f + 0.10f * (i % 2), 0.70f, 0.56f));
                Visual("Cliff fragments", gravel, atlas, group, hit.point + side * 0.25f - outward * 0.22f - Vector3.up * 0.35f,
                    facing, new Vector3(0.49f, 0.40f, 0.40f));
            }
        }

        static void Visual(string name, Mesh mesh, Material material, Transform parent, Vector3 position, Quaternion rotation,
            Vector3 scale)
        {
            var visual = new GameObject(name);
            visual.transform.SetParent(parent, false);
            visual.transform.SetPositionAndRotation(position, rotation);
            visual.transform.localScale = scale;
            visual.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = visual.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
        }
    }
}

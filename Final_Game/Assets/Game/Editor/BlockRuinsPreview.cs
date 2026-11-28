using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SkyIsle.EditorTools
{
    public static class BlockRuinsPreview
    {
        const string Root = AssetIO.Root;
        const string Folder = Root + "/Previews";
        public const string ScenePath = Folder + "/AncientRuins_BlockPreview.unity";
        static readonly Vector3 Arrival = new Vector3(0, 0, -7.3f);
        static readonly Vector3[] WeightHomes =
        {
            new Vector3(6.3f, 0.35f, -5.6f),
            new Vector3(-2.75f, 0.35f, -6.2f),
            new Vector3(-6.5f, 2.75f, 6.3f)
        };

        [MenuItem("Tools/Puzzle Game/Open block ruins preview")]
        public static void Open()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        public static void Bake()
        {
            AssetIO.EnsureFolder(Folder);
            var original = EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[1]));
            if (!EditorSceneManager.SaveScene(original, ScenePath, true))
                throw new InvalidOperationException("Could not create the block ruins preview.");
            var scene = EditorSceneManager.OpenScene(ScenePath);

            var level = GameObject.Find("Level").transform;
            var chapter = level.GetComponentInChildren<WaygateChapter>(true);
            if (PrefabUtility.IsAnyPrefabInstanceRoot(chapter.gameObject))
                PrefabUtility.UnpackPrefabInstance(chapter.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            chapter.transform.localPosition = Vector3.zero;

            var hud = Object.FindAnyObjectByType<GameHUD>();
            var exitBinding = new GameObject("ExitPortal");
            exitBinding.transform.SetParent(chapter.transform, false);
            Wire.ShowHide(exitBinding, "Player", hud.stageCompletePanel, true, false);

            var mechanisms = chapter.transform.Find("Balanced mechanisms");
            var pointer = chapter.instrument;
            var exit = chapter.exitPortal.transform;
            pointer.SetParent(chapter.transform, false);
            pointer.localPosition = new Vector3(0, 1.2f, 3.1f);
            exit.SetParent(chapter.transform, false);
            exit.localPosition = new Vector3(0, 2.4f, 13.1f);
            exit.localRotation = Quaternion.identity;
            chapter.arrival.SetParent(chapter.transform, false);
            chapter.arrival.localPosition = Arrival;
            foreach (var child in chapter.transform.Cast<Transform>().ToArray())
                if (child != pointer && child != exit && child != chapter.arrival && child != exitBinding.transform && child != mechanisms)
                    Object.DestroyImmediate(child.gameObject);
            foreach (var child in level.Cast<Transform>().ToArray())
                if (child != chapter.transform) Object.DestroyImmediate(child.gameObject);

            chapter.signals = Array.Empty<GameObject>();
            chapter.stations = chapter.weights.Select(weight => weight.transform).ToArray();
            for (int index = 0; index < chapter.weights.Length; index++)
                chapter.weights[index].transform.localPosition = WeightHomes[index];
            mechanisms.Find("Scale clue").localPosition = new Vector3(0, 2.65f, 2.9f);
            chapter.statusLabel.transform.parent.localPosition = new Vector3(0, 1.55f, 3.1f);

            var atlas = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/M_LowPoly_Atlas.mat");
            var geometry = StageKit.Group(level, "Block ruins");
            var masonry = new MeshBuilder(2601);
            Floor(masonry, geometry, "Lower court", -4.2f, 4.25f, -9, 3.75f, 0, 5.2f, Pal.StoneWarm);
            Floor(masonry, geometry, "Copper arcade", 4.25f, 8.8f, -9, -2.5f, 0, 3.4f, Pal.StoneWarm);
            Floor(masonry, geometry, "West landing", -8.8f, -6.25f, -7.6f, -3.65f, 0, 3.1f, Pal.StoneWarm);
            Floor(masonry, geometry, "Upper gallery", -8.8f, 8.8f, 3.7f, 8.45f, 2.4f, 8.4f, Pal.StoneWarm);
            Floor(masonry, geometry, "North arch block", -2.7f, 2.7f, 11.25f, 14, 2.4f, 4.8f, Pal.StoneWarm);
            Ramp(masonry, geometry, "Copper ascent", 6.9f, 3.6f, -2.53f, 3.75f);
            Ramp(masonry, geometry, "Foundry descent", -7.55f, 2.5f, -3.7f, 3.75f);
            DecorateCourt(masonry, geometry);
            AddVisual("Sandstone, copper and enamel", masonry, atlas, geometry);

            chapter.crossing = BuildDeck(atlas, chapter.transform, "Counterweight crossing",
                new Vector3(0, 2.4f, 9.85f), new Vector2(3.1f, 2.85f));
            AddShortcut(geometry, atlas);
            MovePlayer(level, hud);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the block ruins preview.");
            AssetDatabase.SaveAssets();
        }

        static void MovePlayer(Transform level, GameHUD hud)
        {
            var spawn = level.TransformPoint(Arrival + Vector3.up * 0.55f);
            var player = GameObject.FindWithTag("Player");
            player.transform.position = spawn;
            var camera = Camera.main;
            var follow = camera.GetComponent<CameraFollow>();
            camera.transform.position = spawn + follow.offset;
            camera.transform.LookAt(spawn);
            camera.orthographicSize = 9.8f;

            var fall = GameObject.Find("FallRespawnZone").GetComponents<HitAndSetTransform>()
                .First(handler => handler.objectName == "Player");
            fall.position = spawn;
            hud.stageTitle = "Block Ruins Preview";
            hud.objective = "Use the east ramp or raise the west lift. Bring 5 kg back to the scale.";
            var panel = hud.stageCompletePanel.transform.Find("Box");
            panel.Find("Title").GetComponent<Text>().text = "COURTYARD OPEN!";
            panel.Find("Subtitle").GetComponent<Text>().text = "The bridge is restored. Try bringing the heavy weight back by the other route.";
            var retry = panel.Find("NextButton").GetComponent<Button>();
            UnityEventTools.RemovePersistentListener(retry.onClick, 0);
            UnityEventTools.AddPersistentListener(retry.onClick, hud.Restart);
            retry.GetComponentInChildren<Text>().text = "Retry Preview";
        }

        static void Floor(MeshBuilder mesh, Transform parent, string name, float minX, float maxX,
            float minZ, float maxZ, float top, float depth, Pal paving)
        {
            float width = maxX - minX;
            float length = maxZ - minZ;
            var center = new Vector3((minX + maxX) * 0.5f, top, (minZ + maxZ) * 0.5f);
            const float stoneCapDepth = 0.24f;
            mesh.BevelBox(center - Vector3.up * ((depth + stoneCapDepth) * 0.5f),
                new Vector3(width - 0.10f, depth - stoneCapDepth, length - 0.10f),
                0.10f, MeshBuilder.Flat(Pal.RockWarm, 2));
            mesh.BevelBox(center - Vector3.up * 0.37f, new Vector3(width + 0.05f, 0.27f, length + 0.05f),
                0.065f, MeshBuilder.Flat(Pal.StoneWarm, 4));
            mesh.BevelBox(center - Vector3.up * 0.13f, new Vector3(width, 0.26f, length),
                0.065f, MeshBuilder.Flat(paving, 5));
            mesh.Box(center - Vector3.up * (depth - 0.36f), new Vector3(width - 0.55f, 0.38f, length - 0.55f),
                MeshBuilder.Flat(Pal.WoodDark, 2));
            int columns = Mathf.Max(1, Mathf.RoundToInt(width / 1.65f));
            for (int column = 0; column < columns; column++)
            {
                float x = minX + (column + 0.5f) * width / columns;
                for (int row = 0; row < 3; row++)
                {
                    float y = top - 0.82f - row * 0.58f;
                    float stagger = row % 2 == 0 ? 0f : 0.17f;
                    mesh.BevelBox(new Vector3(x + stagger, y, minZ - 0.015f),
                        new Vector3(width / columns - 0.24f, 0.38f, 0.14f), 0.042f,
                        MeshBuilder.Flat(Pal.RockWarm, 3 + (column + row) % 2));
                }
            }
            ColliderBox(parent, name, center - Vector3.up * 0.22f, new Vector3(width, 0.44f, length));
        }

        static void Ramp(MeshBuilder mesh, Transform parent, string name, float x, float width, float start, float end)
        {
            const float rise = 2.4f;
            float run = end - start;
            float angle = -Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            var rotation = Quaternion.Euler(angle, 0, 0);
            float length = Mathf.Sqrt(rise * rise + run * run);
            var middle = new Vector3(x, rise * 0.5f, (start + end) * 0.5f);
            var thickness = rotation * Vector3.up * 0.36f;
            mesh.Push(middle - thickness, rotation);
            mesh.BevelBox(Vector3.zero, new Vector3(width, 0.72f, length), 0.10f, MeshBuilder.Flat(Pal.StoneWarm, 4));
            for (int rib = 0; rib < 8; rib++)
                mesh.Box(new Vector3(0f, 0.362f, -length * 0.5f + (rib + 0.5f) * length / 8f),
                    new Vector3(width - 0.28f, 0.018f, 0.045f), MeshBuilder.Flat(Pal.Sand, 4));
            mesh.Pop();
            var surface = ColliderBox(parent, name, middle - thickness, new Vector3(width, 0.72f, length + 0.04f));
            surface.transform.localRotation = rotation;
        }

        static void DecorateCourt(MeshBuilder mesh, Transform parent)
        {
            for (int row = 0; row < 8; row++)
            for (int column = 0; column < 5; column++)
            {
                var position = new Vector3((column - 2) * 1.04f, 0.006f, -6.9f + row * 1.12f);
                var color = column == 2 ? Pal.Sand : Pal.StoneWarm;
                mesh.BevelBox(position, new Vector3(0.99f, 0.035f, 1.07f), 0.013f,
                    MeshBuilder.Flat(color, 4 + (row + column) % 2));
            }
            for (int span = -5; span <= 5; span++)
            {
                float x = span * 1.46f;
                mesh.BevelBox(new Vector3(x, 2.41f, 5.66f), new Vector3(1.38f, 0.045f, 1.08f),
                    0.017f, MeshBuilder.Flat(Pal.StoneGray, 4 + Mathf.Abs(span) % 2));
                mesh.Box(new Vector3(x, 2.44f, 5.21f), new Vector3(1.23f, 0.016f, 0.07f),
                    MeshBuilder.Flat(Pal.GrassTeal, 3));
            }
            foreach (float x in new[] { -3.0f, 3.0f })
                mesh.Box(new Vector3(x, 0.016f, -2.55f), new Vector3(0.075f, 0.034f, 7.8f),
                    MeshBuilder.Flat(Pal.GrassTeal, 3));
            foreach (float x in new[] { -4.8f, -2.4f, 2.4f, 4.8f })
            {
                var buttress = new Vector3(x, 2.4f, 8.05f);
                mesh.BevelBox(buttress + Vector3.up * 0.59f, new Vector3(1.1f, 1.25f, 0.66f),
                    0.08f, MeshBuilder.Flat(Pal.RockWarm, 4));
                mesh.BevelBox(buttress + Vector3.up * 1.26f, new Vector3(1.28f, 0.16f, 0.82f),
                    0.04f, MeshBuilder.Flat(Pal.StoneWarm, 6));
                mesh.Box(buttress + new Vector3(0, 0.56f, -0.34f), new Vector3(0.12f, 0.45f, 0.035f),
                    MeshBuilder.Flat(Pal.GrassTeal, 2));
                ColliderBox(parent, "Gallery buttress", buttress + Vector3.up * 0.57f,
                    new Vector3(1.1f, 1.14f, 0.66f));
            }
            foreach (float x in new[] { -3.9f, 3.9f })
            for (int step = 0; step < 4; step++)
            {
                var point = new Vector3(x, 0.18f, -8.5f + 0.43f * step);
                mesh.BevelBox(point + Vector3.up * (0.065f * step), new Vector3(0.50f, 0.44f + 0.1f * step, 0.40f),
                    0.04f, MeshBuilder.Flat(Pal.StoneWarm, 4));
            }
            foreach (var (prefab, position, yaw) in new[]
            {
                ("Pillar_Intact_Warm", new Vector3(-3.5f, 0f, 2.85f), 8f),
                ("Pillar_Broken_Warm", new Vector3(3.45f, 0f, 2.9f), 26f),
                ("Pillar_Intact_Warm", new Vector3(-8.25f, 2.4f, 7.5f), 0f),
                ("Pillar_Broken_Warm", new Vector3(8.25f, 2.4f, 7.3f), -10f),
                ("Tree_Round_Autumn", new Vector3(7.95f, 0f, -7.8f), 23f),
                ("Bush_Olive", new Vector3(-8.25f, 0f, -7.0f), 30f),
                ("Bush_Olive", new Vector3(7.65f, 2.4f, 7.95f), 28f)
            }) PlacePrefab("Environment", prefab, parent, position, yaw);
            Sign(parent, "Copper ramp sign", new Vector3(7.9f, 1.6f, -3.15f), "EAST RAMP\nFoundry and 4 kg");
            Sign(parent, "West lift sign", new Vector3(-3.45f, 1.65f, -4.85f), "WEST LIFT\nStep on the switch");
            Sign(parent, "Foundry sign", new Vector3(-6.5f, 4.05f, 7.15f), "FOUNDRY\n4 kg");
        }

        static void AddShortcut(Transform root, Material atlas)
        {
            var lift = StageKit.Group(root, "West lift");
            lift.localPosition = new Vector3(-5.22f, 0, -5.3f);
            var deck = BuildDeck(atlas, lift, "Lift deck", Vector3.down * 5f, new Vector2(2.2f, 2.6f));
            var animation = deck.AddComponent<Animation>();
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "/Animations/Bridge_Rise.anim");
            AnimationUtility.SetAnimationClips(animation, new[] { clip });
            animation.playAutomatically = false;
            animation.cullingType = AnimationCullingType.AlwaysAnimate;
            var body = deck.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            var button = PlacePrefab("Puzzle", "SwitchButton", root, new Vector3(-3f, 0, -5.03f), 0);
            button.name = "West lift switch";
            Wire.Switch(button, animation, clip.name);
        }

        static GameObject BuildDeck(Material atlas, Transform parent, string name, Vector3 point, Vector2 size)
        {
            var builder = new MeshBuilder(2610);
            builder.BevelBox(Vector3.down * 0.21f, new Vector3(size.x, 0.42f, size.y),
                0.07f, MeshBuilder.Flat(Pal.StoneWarm, 5));
            foreach (float edge in new[] { -1f, 1f })
                builder.Box(new Vector3(edge * (size.x * 0.5f - 0.16f), 0.007f, 0f),
                    new Vector3(0.20f, 0.025f, size.y - 0.20f), MeshBuilder.Flat(Pal.Gold, 3));
            var deck = AddVisual(name, builder, atlas, parent);
            deck.transform.localPosition = point;
            var box = deck.AddComponent<BoxCollider>();
            box.center = new Vector3(0, -0.20f, 0);
            box.size = new Vector3(size.x + 0.06f, 0.40f, size.y + 0.06f);
            return deck;
        }

        static GameObject AddVisual(string name, MeshBuilder builder, Material material, Transform parent)
        {
            string key = name.Replace(' ', '_').Replace(',', '_');
            var mesh = AssetIO.SaveMesh(builder.ToMesh(key), $"{Folder}/{key}.asset", false);
            var model = LibraryBuilder.Visual(name, mesh, material);
            model.transform.SetParent(parent, false);
            return model;
        }

        static GameObject ColliderBox(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var geometry = StageKit.Empty(parent, name, center);
            geometry.AddComponent<BoxCollider>().size = size;
            return geometry;
        }

        static GameObject PlacePrefab(string collection, string name, Transform parent, Vector3 position, float yaw)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/{collection}/{name}.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return instance;
        }

        static void Sign(Transform root, string name, Vector3 position, string message)
        {
            StageKit.Empty(root, name, position).AddComponent<WaygateSign>().caption = message;
        }
    }
}

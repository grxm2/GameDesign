using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Unit = SkyIsle.UnitWorkshop.Unit;
using Station = SkyIsle.UnitWorkshop.Station;
using Object = UnityEngine.Object;

namespace SkyIsle.EditorTools
{
    public static class UnitWorkshopPreview
    {
        const string Root = AssetIO.Root;
        const string Folder = Root + "/Previews/UnitWorkshop";
        public const string ScenePath = Folder + "/UnitWorkshop_Preview.unity";
        static readonly Vector3 Spawn = new Vector3(0, 0.55f, -5.4f);

        [MenuItem("Tools/Puzzle Game/Open unit workshop preview")]
        public static void Open()
        {
            if (!EditorApplication.isPlaying && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        public static void Bake()
        {
            AssetIO.EnsureFolder(Folder);
            var original = EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[1]));
            if (!EditorSceneManager.SaveScene(original, ScenePath, true))
                throw new InvalidOperationException("Could not create the unit workshop preview.");
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var level = GameObject.Find("Level").transform;
            foreach (var child in level.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);

            var atlas = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/M_LowPoly_Atlas.mat");
            var shell = StageKit.Group(level, "Workshop stonework");
            var walls = new MeshBuilder(3110);
            AddFloor(walls, shell, "Gauge floor", new Vector3(0, 0, -1.55f), new Vector2(8.4f, 11.1f), 3.5f);
            AddFloor(walls, shell, "Launch walk", new Vector3(0, 0, 5.73f), new Vector2(4.1f, 3.56f), 2.5f);
            AddFloor(walls, shell, "Lift floor", new Vector3(2.2f, 0, 17.76f), new Vector2(10.8f, 8.52f), 4.45f);
            AddFloor(walls, shell, "Exit terrace", new Vector3(4.6f, 1.4f, 26.42f), new Vector2(5.4f, 2.82f), 4.2f);
            AddRamp(walls, shell);
            var keyGate = Gate(walls, shell, atlas, "Gauge lock", -4.2f, 4.2f, 0, 3.15f);
            var liftGate = Gate(walls, shell, atlas, "Load lock", -3.2f, 7.6f, 4.6f, 20.32f);
            AddPaving(walls);
            Visual(shell, atlas, walls, "Workshop masonry");

            var stations = StageKit.Group(level, "Unit stations");
            var measure = KeyStation(stations, atlas, keyGate);
            var span = SpanStation(stations, atlas);
            var load = LoadStation(stations, atlas, liftGate);
            var exitAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Puzzle/Portal_Gold.prefab");
            var portal = (GameObject)PrefabUtility.InstantiatePrefab(exitAsset, level);
            portal.transform.localPosition = new Vector3(4.6f, 1.4f, 26.65f);
            var exit = portal.GetComponents<Collider>().First(c => c.isTrigger);
            exit.enabled = false;

            var player = GameObject.FindWithTag("Player").transform;
            var hud = Object.FindAnyObjectByType<GameHUD>();
            Wire.ShowHide(portal, "Player", hud.stageCompletePanel, true, false);
            var workshop = stations.gameObject.AddComponent<UnitWorkshop>();
            workshop.Configure(player, hud, new[] { measure, span, load }, exit);
            SetupView(level, player, hud, measure.objective);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the unit workshop.");
            AssetDatabase.SaveAssets();
        }

        static Station KeyStation(Transform parent, Material atlas, GameObject gate)
        {
            var station = Console(parent, atlas, "Gauge press", new Vector3(-1.65f, 0, -0.65f), 12,
                new[] { Unit.Mm, Unit.Cm, Unit.M }, 120, "Find the key size that fits the 120 mm gauge.", Pal.Magic);
            station.gate = gate;
            Text(parent, "Key gauge clue", new Vector3(1.9f, 2.03f, -0.3f), "KEY GAUGE\n120 mm SLOT", 0.056f, false);
            var baseMesh = new MeshBuilder(3111);
            baseMesh.BevelBox(new Vector3(0, 0.59f, 0), new Vector3(2.6f, 1.18f, 1.85f),
                0.085f, MeshBuilder.Flat(Pal.RuneStone, 3));
            baseMesh.BevelBox(new Vector3(0, 1.16f, 0), new Vector3(2.65f, 0.16f, 1.91f),
                0.04f, MeshBuilder.Flat(Pal.Metal, 5));
            baseMesh.Box(new Vector3(0, 1.25f, 0.38f), new Vector3(1.1f, 0.055f, 0.22f), MeshBuilder.Flat(Pal.Magic, 0));
            var machine = Visual(parent, atlas, baseMesh, "Key gauge bench");
            machine.transform.localPosition = new Vector3(1.9f, 0, -0.5f);
            Block(parent, "Gauge bench solid", new Vector3(1.9f, 0.55f, -0.5f), new Vector3(2.6f, 1.10f, 1.82f));
            var anchor = StageKit.Empty(parent, "Changing key", new Vector3(1.9f, 1.29f, -0.51f)).transform;
            station.appearances = new GameObject[station.units.Length];
            for (int index = 0; index < station.units.Length; index++)
            {
                float length = index == 0 ? 0.27f : index == 1 ? 1.14f : 2.05f;
                float thickness = index == 2 ? 0.29f : 0.12f;
                var key = new MeshBuilder(3120 + index);
                key.BevelBox(new Vector3(0f, thickness * 0.5f, 0f), new Vector3(length, thickness, thickness * 1.12f),
                    thickness * 0.17f, MeshBuilder.Flat(index == 2 ? Pal.StoneWarm : Pal.Gold, 5));
                key.Torus(new Vector3(-length * 0.44f, thickness * 0.58f, 0f), Quaternion.identity, thickness * 0.92f,
                    thickness * 0.26f, 8, 4, Palette.UV(Pal.Gold, 3));
                for (int tooth = 0; tooth < index + 1; tooth++)
                    key.Box(new Vector3(length * (0.17f + tooth * 0.11f), thickness * 0.38f, thickness * 0.67f),
                        Vector3.one * thickness * 0.58f, MeshBuilder.Flat(Pal.Gold, 3));
                station.appearances[index] = Visual(anchor, atlas, key, "Gauge key " + UnitWorkshop.Value(12, station.units[index]));
            }
            return station;
        }

        static Station SpanStation(Transform parent, Material atlas)
        {
            var station = Console(parent, atlas, "Span console", new Vector3(-1.19f, 0, 6.29f), 6,
                new[] { Unit.Cm, Unit.M, Unit.Km }, 6_000, "Deploy a span that fits the 600 cm gap.", Pal.GrassTeal);
            Text(parent, "Span clue", new Vector3(1.31f, 1.5f, 6.9f), "BRIDGE\n600 cm GAP", 0.043f, false);
            var launch = StageKit.Empty(parent, "Span extensions", new Vector3(0, 0, 7.48f)).transform;
            station.appearances = new GameObject[3];
            for (int index = 0; index < station.units.Length; index++)
            {
                float length = index == 0 ? 0.36f : index == 1 ? 6.04f : 8.2f;
                var bridge = new MeshBuilder(3130 + index);
                var style = index == 2 ? Pal.WoodDark : Pal.RuneStone;
                bridge.BevelBox(new Vector3(0, -0.20f, length * 0.5f), new Vector3(2.72f, 0.40f, length),
                    0.065f, MeshBuilder.Flat(style, 4));
                for (int segment = 0; segment < (index == 0 ? 1 : 7); segment++)
                {
                    int count = index == 0 ? 1 : 7;
                    bridge.Box(new Vector3(0, 0.008f, (segment + 0.5f) * length / count),
                        new Vector3(2.48f, 0.034f, 0.068f),
                        MeshBuilder.Flat(index == 2 ? Pal.Gold : Pal.Metal, 4));
                }
                station.appearances[index] = Visual(launch, atlas, bridge, "Span " + UnitWorkshop.Value(6, station.units[index]));
            }
            var crossing = Block(launch, "Calibrated span collider", new Vector3(0, -0.2f, 3.02f),
                new Vector3(2.72f, 0.4f, 6.11f));
            crossing.enabled = false;
            station.enabledCrossing = crossing;
            return station;
        }

        static Station LoadStation(Transform parent, Material atlas, GameObject gate)
        {
            var station = Console(parent, atlas, "Load console", new Vector3(2.5f, 0, 16.85f), 2,
                new[] { Unit.G, Unit.Kg, Unit.T }, 2_000, "Set a load of 2,000 g to open the terrace gate.", Pal.Gold);
            station.gate = gate;
            Text(parent, "Load clue", new Vector3(5.2f, 2.12f, 17.52f), "COUNTERWEIGHT\n2,000 g", 0.058f, false);
            var stand = new MeshBuilder(3140);
            stand.BevelBox(new Vector3(0, 0.36f, 0), new Vector3(2.42f, 0.72f, 2.12f),
                0.09f, MeshBuilder.Flat(Pal.StoneWarm, 4));
            stand.BevelBox(new Vector3(0, 0.77f, 0), new Vector3(2.52f, 0.18f, 2.18f),
                0.055f, MeshBuilder.Flat(Pal.Gold, 4));
            var scale = Visual(parent, atlas, stand, "Load scale");
            scale.transform.localPosition = new Vector3(5.2f, 0, 17.2f);
            Block(parent, "Scale solid", new Vector3(5.2f, 0.39f, 17.2f), new Vector3(2.48f, 0.78f, 2.16f));
            var anchor = StageKit.Empty(parent, "Changing counterweight", new Vector3(5.2f, 0.87f, 17.2f)).transform;
            station.appearances = new GameObject[3];
            for (int index = 0; index < station.units.Length; index++)
            {
                float width = index == 0 ? 0.25f : index == 1 ? 0.85f : 1.73f;
                float height = index == 0 ? 0.14f : index == 1 ? 0.68f : 1.54f;
                var weight = new MeshBuilder(3141 + index);
                if (index == 0)
                    weight.Lathe(Vector3.zero, new[] { new Vector2(width * 0.5f, 0), new Vector2(width * 0.45f, height) },
                        8, (ring, side) => Palette.UV(Pal.Gold, 5));
                else
                {
                    weight.BevelBox(new Vector3(0, height * 0.5f, 0), new Vector3(width, height, width * 0.88f),
                        0.085f, MeshBuilder.Flat(index == 1 ? Pal.Gold : Pal.Metal, 4));
                    weight.Torus(new Vector3(0, height + width * 0.06f, 0), Quaternion.Euler(90, 0, 0),
                        width * 0.18f, width * 0.042f, 8, 4, Palette.UV(Pal.Gold, 3));
                    for (int band = -1; band <= 1; band += 2)
                        weight.Box(new Vector3(band * width * 0.27f, height * 0.5f, 0),
                            new Vector3(width * 0.07f, height * 0.88f, width * 0.92f), MeshBuilder.Flat(Pal.StoneWarm, 6));
                }
                station.appearances[index] = Visual(anchor, atlas, weight, "Counterweight " + UnitWorkshop.Value(2, station.units[index]));
            }
            return station;
        }

        static Station Console(Transform parent, Material atlas, string name, Vector3 position,
            int number, Unit[] units, int required, string objective, Pal accent)
        {
            var console = StageKit.Group(parent, name);
            console.localPosition = position;
            var stand = new MeshBuilder(3150 + number);
            stand.BevelBox(new Vector3(0, 0.51f, 0), new Vector3(0.82f, 1.02f, 0.75f),
                0.067f, MeshBuilder.Flat(Pal.RuneStone, 4));
            stand.BevelBox(new Vector3(0, 0.98f, 0), new Vector3(0.97f, 0.19f, 0.83f),
                0.05f, MeshBuilder.Flat(accent, 3));
            Visual(console, atlas, stand, name + " station");
            Block(console, "Console solid", new Vector3(0, 0.45f, 0), new Vector3(0.78f, 0.9f, 0.71f));
            var lamp = new MeshBuilder(3160 + number);
            lamp.BevelBox(new Vector3(0, 1.14f, 0), new Vector3(0.26f, 0.22f, 0.25f),
                0.05f, MeshBuilder.Flat(Pal.GrassDeep, 6));
            return new Station
            {
                console = console,
                number = number,
                units = units,
                requiredBaseUnits = required,
                objective = objective,
                readout = Text(console, "Calibration readout", new Vector3(0, 1.83f, 0), "", 0.05f, true),
                acceptedLamp = Visual(console, atlas, lamp, name + " accepted lamp")
            };
        }

        static void AddFloor(MeshBuilder mesh, Transform parent, string name, Vector3 p, Vector2 size, float depth)
        {
            mesh.BevelBox(p - Vector3.up * ((depth + 0.26f) * 0.5f),
                new Vector3(size.x - 0.1f, depth - 0.26f, size.y - 0.1f), 0.12f, MeshBuilder.Flat(Pal.RockCool, 2));
            mesh.BevelBox(p - Vector3.up * 0.13f, new Vector3(size.x, 0.26f, size.y), 0.065f,
                MeshBuilder.Flat(Pal.StoneGray, 5));
            mesh.BevelBox(p - Vector3.up * 0.38f, new Vector3(size.x + 0.13f, 0.19f, size.y + 0.13f), 0.035f,
                MeshBuilder.Flat(Pal.RuneStone, 4));
            int courses = Mathf.RoundToInt(size.x / 1.32f);
            for (int i = 0; i < courses; i++)
            {
                float x = -size.x * 0.5f + (i + 0.5f) * size.x / courses;
                mesh.BevelBox(p + new Vector3(x, -0.77f, -size.y * 0.5f),
                    new Vector3(size.x / courses - 0.13f, 0.35f, 0.15f), 0.04f,
                    MeshBuilder.Flat(Pal.StoneGray, i % 2 + 3));
            }
            Block(parent, name, p - Vector3.up * 0.18f, new Vector3(size.x, 0.36f, size.y));
        }

        static GameObject Gate(MeshBuilder shell, Transform parent, Material atlas, string name, float left, float right,
            float opening, float z)
        {
            const float halfDoor = 1.37f;
            Wall(left, opening - halfDoor);
            Wall(opening + halfDoor, right);
            shell.BevelBox(new Vector3(opening, 2.24f, z), new Vector3(3.2f, 0.35f, 0.72f), 0.065f,
                MeshBuilder.Flat(Pal.StoneWarm, 5));
            var gate = new MeshBuilder(3170);
            gate.BevelBox(new Vector3(0, 1.02f, 0), new Vector3(2.77f, 2.04f, 0.38f), 0.075f,
                MeshBuilder.Flat(Pal.Metal, 3));
            for (int grip = -1; grip <= 1; grip++)
                gate.Box(new Vector3(grip * 0.54f, 1.05f, -0.21f), new Vector3(0.18f, 1.45f, 0.05f),
                    MeshBuilder.Flat(Pal.Gold, 5));
            var door = Visual(parent, atlas, gate, name);
            door.transform.localPosition = new Vector3(opening, 0, z);
            var barrier = door.AddComponent<BoxCollider>();
            barrier.center = Vector3.up;
            barrier.size = new Vector3(2.80f, 2f, 0.43f);
            return door;

            void Wall(float min, float max)
            {
                var p = new Vector3((min + max) * 0.5f, 1.12f, z);
                // Raised wall collision also prevents jumping around a closed station.
                Block(parent, name + " wing", p + Vector3.up * 0.61f, new Vector3(max - min, 3.5f, 0.55f));
                shell.BevelBox(p, new Vector3(max - min, 2.24f, 0.55f), 0.06f, MeshBuilder.Flat(Pal.RuneStone, 4));
                shell.Box(p + new Vector3(0, 0.64f, -0.29f), new Vector3(max - min - 0.10f, 0.06f, 0.035f),
                    MeshBuilder.Flat(Pal.GrassTeal, 4));
            }
        }

        static void AddPaving(MeshBuilder b)
        {
            for (int z = -6; z <= 7; z++)
                b.BevelBox(new Vector3(0, 0.008f, z), new Vector3(2.19f, 0.036f, 0.94f), 0.012f,
                    MeshBuilder.Flat(Pal.RuneStone, 4 + (z & 1)));
            for (int row = 0; row < 5; row++)
            {
                float x = row <= 2 ? row * 1.32f : 4.6f;
                float z = row <= 2 ? 14.55f : 14.55f + (row - 2) * 1.43f;
                b.BevelBox(new Vector3(x, 0.008f, z), new Vector3(1.23f, 0.036f, 1.25f), 0.012f,
                    MeshBuilder.Flat(Pal.RuneStone, 5));
            }
        }

        static void AddRamp(MeshBuilder mesh, Transform parent)
        {
            const float run = 3.1f;
            const float rise = 1.4f;
            var rotation = Quaternion.Euler(-Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0, 0);
            var point = new Vector3(4.6f, rise * 0.5f, 23.49f) - rotation * Vector3.up * 0.22f;
            var size = new Vector3(3.6f, 0.44f, Mathf.Sqrt(run * run + rise * rise) + 0.06f);
            mesh.Push(point, rotation);
            mesh.BevelBox(Vector3.zero, size, 0.07f, MeshBuilder.Flat(Pal.StoneWarm, 5));
            for (int i = -2; i <= 2; i++)
                mesh.Box(new Vector3(0, 0.222f, i * 0.54f), new Vector3(3.3f, 0.022f, 0.05f), MeshBuilder.Flat(Pal.Gold, 4));
            mesh.Pop();
            Block(parent, "Terrace ramp", point, size).transform.localRotation = rotation;
        }

        static void SetupView(Transform level, Transform player, GameHUD hud, string objective)
        {
            player.position = level.TransformPoint(Spawn);
            var camera = Camera.main;
            camera.orthographicSize = 9.35f;
            camera.transform.position = player.position + camera.GetComponent<CameraFollow>().offset;
            camera.transform.LookAt(player);
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/M_SkyDome_Crystal.mat");
            var fall = GameObject.Find("FallRespawnZone").GetComponents<HitAndSetTransform>()
                .First(handler => handler.objectName == "Player");
            fall.position = player.position;
            hud.stageTitle = "Unit Workshop";
            hud.objective = objective;
            hud.transform.Find("ControlsHint").GetComponent<Text>().text =
                "WASD / Arrows: walk   ·   E: change unit   ·   F: test   ·   Q: reset unit   ·   R: restart   ·   Esc: pause";
            var panel = hud.stageCompletePanel.transform.Find("Box");
            panel.Find("Title").GetComponent<Text>().text = "WORKSHOP CALIBRATED";
            panel.Find("Subtitle").GetComponent<Text>().text = "You matched length and mass at all three stations.";
            var retry = panel.Find("NextButton").GetComponent<Button>();
            UnityEventTools.RemovePersistentListener(retry.onClick, 0);
            UnityEventTools.AddPersistentListener(retry.onClick, hud.Restart);
            retry.GetComponentInChildren<Text>().text = "Retry Workshop";
        }

        static BoxCollider Block(Transform parent, string name, Vector3 point, Vector3 size)
        {
            var box = StageKit.Empty(parent, name, point).AddComponent<BoxCollider>();
            box.size = size;
            return box;
        }

        static GameObject Visual(Transform parent, Material atlas, MeshBuilder builder, string name)
        {
            var mesh = AssetIO.SaveMesh(builder.ToMesh(name), $"{Folder}/{name.Replace(' ', '_')}.asset", false);
            var visual = LibraryBuilder.Visual(name, mesh, atlas);
            visual.transform.SetParent(parent, false);
            return visual;
        }

        static TextMesh Text(Transform parent, string name, Vector3 point, string caption, float size, bool readout)
        {
            var sign = StageKit.Empty(parent, name, point);
            sign.AddComponent<CameraFacing>();
            sign.transform.rotation = Quaternion.LookRotation(new Vector3(0, 0, -1));
            var face = StageKit.Empty(sign.transform, "Lettering", Vector3.zero);
            face.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var text = face.AddComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            face.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.characterSize = size;
            text.fontSize = 60;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = readout ? new Color(0.64f, 0.98f, 0.97f) : new Color(1f, 0.91f, 0.64f);
            text.text = caption;
            return text;
        }
    }
}

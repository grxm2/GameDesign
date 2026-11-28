using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Unit = SkyIsle.UnitWorkshop.Unit;
using Object = UnityEngine.Object;

namespace SkyIsle.EditorTools
{
    public static class CampaignUnitStations
    {
        const string Root = AssetIO.Root;
        const string Course = "Assets/Downloads/Session3";
        const string GroupName = "Unit calibration";

        [MenuItem("Tools/Puzzle Game/Refresh campaign unit stations", priority = 73)]
        public static void Apply()
        {
            for (int stage = 1; stage <= 3; stage++) ApplyStage(stage);
            AssetDatabase.SaveAssets();
        }

        internal static void ApplyStage(int stage)
        {
            string path = $"{Root}/Prefabs/Waygates/Chapter{stage}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Install(root.GetComponent<WaygateChapter>());
                if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                    throw new InvalidOperationException("Could not save " + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void Install(WaygateChapter chapter)
        {
            var previous = chapter.transform.Find(GroupName);
            if (previous) Object.DestroyImmediate(previous.gameObject);
            var parent = StageKit.Group(chapter.transform, GroupName);
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/M_LowPoly_Atlas.mat");
            var font = AssetDatabase.LoadAssetAtPath<Font>(LibraryBuilder.InstructorFontPath);
            var station = new UnitWorkshop.Station { console = parent };
            string style;
            string clue;
            float displayHeight;
            switch (chapter.stage)
            {
                case 1:
                    parent.localPosition = new Vector3(1.74f, 0f, 1.62f);
                    station.number = 12;
                    station.units = new[] { Unit.Mm, Unit.Cm, Unit.M };
                    station.requiredBaseUnits = 120;
                    station.objective = "Return to the windmill. Fit the rune core into the 120 mm socket.";
                    style = "Forest";
                    clue = "RUNE SOCKET\n120 mm";
                    displayHeight = 0.20f;
                    var courseBall = AssetDatabase.LoadAllAssetsAtPath(Course + "/FBX/chaosball.fbx").OfType<Mesh>().First();
                    var ballMaterial = AssetDatabase.LoadAssetAtPath<Material>(Course + "/Materials/BallMat.mat");
                    station.appearances = ScaledRuneCores(parent, courseBall, ballMaterial, displayHeight);
                    break;
                case 2:
                    parent.localPosition = new Vector3(1.34f, 0f, 13.62f);
                    station.number = 5;
                    station.units = new[] { Unit.G, Unit.Kg, Unit.T };
                    station.requiredBaseUnits = 5_000;
                    station.objective = "At Copper Court, calibrate the 5,000 g counterweight.";
                    style = "Ruins";
                    clue = "COUNTERWEIGHT\n5,000 g";
                    displayHeight = 0.19f;
                    var weight = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Models/Puzzle/BrassWeight.asset");
                    station.appearances = ScaledWeights(parent, weight, atlas, displayHeight);
                    break;
                case 3:
                    parent.localPosition = new Vector3(1.78f, 0f, 14.35f);
                    station.number = 6;
                    station.units = new[] { Unit.Cm, Unit.M, Unit.Km };
                    station.requiredBaseUnits = 6_000;
                    station.objective = "At Sun Garden, tune the bridge to the 600 cm span.";
                    style = "Crystal";
                    clue = "CAUSEWAY SPAN\n600 cm";
                    displayHeight = 0.24f;
                    station.appearances = ScaledBridge(parent, chapter.crossing.GetComponent<MeshFilter>().sharedMesh, atlas,
                        displayHeight);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(chapter.stage));
            }

            var footing = AssetDatabase.LoadAssetAtPath<Mesh>($"{Root}/Models/ArtPass/StoneFooting_{style}.asset");
            Visual(parent, "Stone pedestal", footing, atlas, new Vector3(0, 0.024f, 0), new Vector3(1.42f, 1.15f, 1.30f));
            var portalTile = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Models/Tiles/Tile_Rune.asset");
            station.acceptedLamp = Visual(parent, "Accepted rune", portalTile, atlas,
                new Vector3(0, 0.155f, -0.7f), new Vector3(0.48f, 0.65f, 0.48f));
            Text(parent, "Engraved target", font, new Vector3(0, 1.99f, 0), clue, 0.047f,
                new Color(1f, 0.90f, 0.66f));
            station.readout = Text(parent, "Unit readout", font, new Vector3(0, 1.42f, 0), "", 0.047f,
                new Color(0.73f, 0.96f, 0.94f));
            parent.gameObject.AddComponent<UnitWorkshop>().ConfigureChapter(chapter, station);
        }

        static GameObject[] ScaledRuneCores(Transform parent, Mesh mesh, Material material, float height)
        {
            var scales = new[] { 0.22f, 0.57f, 1.08f };
            var models = new GameObject[scales.Length];
            float extent = Mathf.Max(mesh.bounds.size.x, Mathf.Max(mesh.bounds.size.y, mesh.bounds.size.z));
            for (int i = 0; i < models.Length; i++)
            {
                float scale = scales[i] / extent;
                var position = Vector3.up * (height - mesh.bounds.min.y * scale) - Vector3.right * mesh.bounds.center.x * scale
                    - Vector3.forward * mesh.bounds.center.z * scale;
                models[i] = Visual(parent, "Rune core " + i, mesh, material, position, Vector3.one * scale);
            }
            return models;
        }

        static GameObject[] ScaledWeights(Transform parent, Mesh mesh, Material material, float height)
        {
            var scales = new[] { 0.33f, 0.92f, 1.55f };
            var models = new GameObject[scales.Length];
            for (int i = 0; i < models.Length; i++)
            {
                float s = scales[i];
                models[i] = Visual(parent, "Brass weight " + i, mesh, material,
                    Vector3.up * (height - mesh.bounds.min.y * s), new Vector3(s, s, s));
            }
            return models;
        }

        static GameObject[] ScaledBridge(Transform parent, Mesh mesh, Material material, float height)
        {
            var spans = new[] { 0.34f, 1.13f, 2.27f };
            var models = new GameObject[spans.Length];
            for (int i = 0; i < models.Length; i++)
            {
                float z = spans[i] / mesh.bounds.size.z;
                models[i] = Visual(parent, "Causeway model " + i, mesh, material,
                    new Vector3(0f, height - mesh.bounds.min.y * 0.28f, -mesh.bounds.center.z * z), new Vector3(0.32f, 0.28f, z));
            }
            return models;
        }

        static GameObject Visual(Transform parent, string name, Mesh mesh, Material material, Vector3 point, Vector3 scale)
        {
            var model = LibraryBuilder.Visual(name, mesh, material);
            model.transform.SetParent(parent, false);
            model.transform.localPosition = point;
            model.transform.localScale = scale;
            return model;
        }

        static TextMesh Text(Transform parent, string name, Font font, Vector3 point, string caption, float size, Color color)
        {
            var root = StageKit.Empty(parent, name, point);
            root.AddComponent<CameraFacing>();
            var face = StageKit.Empty(root.transform, "Lettering", Vector3.zero);
            face.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var text = face.AddComponent<TextMesh>();
            text.font = font;
            face.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            text.fontSize = 60;
            text.characterSize = size;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
            text.text = caption;
            return text;
        }
    }
}

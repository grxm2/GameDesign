using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SkyIsle.EditorTools
{
    public static class GuardianCourtBuilder
    {
        const string Root = AssetIO.Root;
        const float Lane = 7.4f;
        const float Landing = 17.5f;
        const string CourtGroup = "Guardian seals";
        static readonly string[] Names = { "Canopy Relay", "Counterweight Court", "Signal Observatory" };

        [MenuItem("Tools/Puzzle Game/Refresh co-op courts", priority = 75)]
        public static void Apply()
        {
            var atlas = Load<Material>("Materials/M_LowPoly_Atlas");
            for (int stage = 1; stage <= 3; stage++)
            {
                string path = $"{Root}/Prefabs/Waygates/Chapter{stage}.prefab";
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Install(root.transform, stage, atlas);
                    if (!PrefabUtility.SaveAsPrefabAsset(root, path)) throw new InvalidOperationException("Could not save " + path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
        }

        static void Install(Transform chapter, int stage, Material atlas)
        {
            var previous = chapter.Find(CourtGroup);
            if (previous) Object.DestroyImmediate(previous.gameObject);
            var bundle = StageKit.Group(chapter, CourtGroup);
            var puzzle = bundle.gameObject.AddComponent<GuardianPact>();
            string title = Names[stage - 1];
            string suffix = stage == 1 ? "" : stage == 2 ? "_Warm" : "_Rune";
            Vector3 entrance = stage switch
            {
                1 => new Vector3(0f, 0f, -1.95f),
                2 => new Vector3(-0.55f, 0f, 16.6f),
                _ => new Vector3(-0.48f, 0f, 17.15f)
            };
            puzzle.entry = StageKit.Group(bundle, "Team arch");
            puzzle.entry.localPosition = entrance;
            Art(puzzle.entry, "Team arch masonry", Load<Mesh>("Models/Ruins/Archway" + suffix), atlas, Vector3.zero, 0.78f);
            Sign(puzzle.entry, "Team arch inscription", new Vector3(0f, 3.2f, 0f), title + "\nBOTH GUARDIANS");
            puzzle.departure = StageKit.Empty(bundle, "Return checkpoint", entrance).transform;

            var court = StageKit.Group(bundle, title);
            court.localPosition = new Vector3(0f, 0f, 101f);
            puzzle.court = court.gameObject;
            puzzle.courtSpawn = StageKit.Empty(court, "Team checkpoint", new Vector3(0f, 0f, -1.85f)).transform;

            var style = stage == 1 ? IslandStyle.Forest : stage == 2 ? IslandStyle.Ruins : IslandStyle.Crystal;
            var start = BuildIsland(court, stage, "StartIsland", "Departure terrace", Vector3.zero, 11.3f, 4.35f, style, atlas, false);
            BuildIsland(court, stage, "LandingIsland", "Ember terrace", Point(-Lane, Landing), 3.44f, 4.25f, style, atlas, false);
            BuildIsland(court, stage, "LandingIsland", "Tide terrace", Point(Lane, Landing), 3.44f, 4.25f, style, atlas, true);
            Sign(start, "Court title", new Vector3(0f, 1.65f, 2.28f), title.ToUpperInvariant());
            DressCourt(court, stage, suffix, atlas);

            bool firstIsTide = stage != 2;
            float firstLane = firstIsTide ? Lane : -Lane;
            Mesh bridge = BuildBridge(stage);
            puzzle.firstBridge = Bridge(court, firstIsTide ? "Tide bridge" : "Ember bridge", firstLane, bridge, atlas);
            puzzle.secondBridge = Bridge(court, firstIsTide ? "Ember bridge" : "Tide bridge", -firstLane, bridge, atlas);
            puzzle.startSwitch = Seal(court, "Near plate", Point(-firstLane, 2.5f), !firstIsTide, atlas, out puzzle.startGlow);
            Sign(court, "Near plate inscription", Above(-firstLane, 2.5f), firstIsTide ? "EMBER\nHOLD TO SEND TIDE" : "TIDE\nHOLD TO SEND EMBER");

            puzzle.firstConsole = Seal(court, "First latch", Point(firstLane, 15.1f), firstIsTide, atlas, out _);
            Sign(court, "First latch inscription", Above(firstLane, 14.9f), firstIsTide ? "TIDE LATCH\nRIGHT SHIFT" : "EMBER LATCH\nE");

            puzzle.farSwitch = Seal(court, "Far plate", Point(firstLane, 18.65f), firstIsTide, atlas, out puzzle.farGlow);
            puzzle.secondConsole = Seal(court, "Far console", Point(-firstLane, 18.65f), !firstIsTide, atlas, out _);
            switch (stage)
            {
                case 1:
                    Sign(court, "Tide seal inscription", Above(Lane, 18.65f), "TIDE\nFAR SEAL");
                    Sign(court, "Ember seal inscription", Above(-Lane, 18.65f), "EMBER\nFAR SEAL");
                    break;
                case 2:
                    Sign(court, "Counterweight inscription", Above(-Lane, 18.65f), "EMBER\nHOLD THE COUNTERWEIGHT");
                    Sign(court, "Release inscription", Above(Lane, 18.65f), "TIDE RELEASE\nRIGHT SHIFT");
                    break;
                default:
                    Sign(court, "Signal plate inscription", Above(Lane, 18.65f), "TIDE\nHOLD THE SIGNAL PLATE");
                    puzzle.answerClue = Sign(court, "Signal order", new Vector3(Lane, 3.25f, 19.1f), "STAR  >  MOON  >  SUN").gameObject;
                    puzzle.answerClue.SetActive(false);
                    puzzle.dial = Sign(court, "Ember glyph dial", Above(-Lane, 18.65f), "EMBER GLYPH DIAL");
                    break;
            }
            court.gameObject.SetActive(false);
            bundle.gameObject.SetActive(false);
        }

        static void DressCourt(Transform court, int stage, string suffix, Material atlas)
        {
            var decoration = StageKit.Group(court, "Trail markings and landmarks");
            var tile = Load<Mesh>("Models/Tiles/Tile_Rune");
            var pillar = Load<Mesh>("Models/Ruins/Pillar_Intact" + suffix);
            foreach (float x in new[] { -Lane, Lane })
            {
                for (int i = 0; i < 3; i++)
                {
                    Art(decoration, "Approach tile", tile, atlas, new Vector3(x, 0.035f, -0.62f + i * 1.57f), 0.81f);
                    Art(decoration, "Landing tile", tile, atlas, new Vector3(x, 0.035f, 14.1f + i * 1.57f), 0.81f);
                }
                float outward = Mathf.Sign(x);
                Art(decoration, "Bridge marker", pillar, atlas, Point(x + outward * 2.18f, 3.15f), 0.65f);
                Art(decoration, "Landing marker", pillar, atlas, Point(x + outward * 2.18f, 15.1f), 0.65f);
                Mesh landmark = Load<Mesh>(stage == 1 ? "Models/Trees/Tree_Broadleaf" : stage == 2
                    ? "Models/Trees/Tree_Round_Autumn" : "Models/Crystals/CrystalCluster_Shards_A");
                Art(decoration, "Outer landmark", landmark, atlas, Point(x + outward * 2.33f, -2.12f), 0.83f);
                Art(decoration, "Terrace landmark", landmark, atlas, Point(x + outward * 2.07f, 20.2f), 0.69f);
            }
        }

        static Transform BuildIsland(Transform parent, int stage, string asset, string name, Vector3 point,
            float width, float length, IslandStyle style, Material atlas, bool reuse)
        {
            string key = $"Models/Guardians/Court{stage}_{asset}";
            Mesh mesh = reuse ? Load<Mesh>(key) : AssetIO.SaveMesh(
                ModelLibrary.Island(asset, width, length, 1490 + stage * 11 + (asset == "StartIsland" ? 1 : 0), style, 3.5f).mesh,
                Root + "/" + key + ".asset");
            var land = Art(parent, name, mesh, atlas, point);
            land.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            return land;
        }

        static Mesh BuildBridge(int stage)
        {
            const float length = 11.0f;
            var mesh = new MeshBuilder(1760 + stage);
            Pal deck = stage == 1 ? Pal.Wood : stage == 2 ? Pal.StoneWarm : Pal.RuneStone;
            const int segments = 10;
            for (int i = 0; i < segments; i++)
            {
                float z = -length * 0.5f + (i + 0.5f) * length / segments;
                mesh.BevelBox(new Vector3(0f, -0.13f, z), new Vector3(3.35f, 0.26f, length / segments - 0.025f),
                    0.08f, MeshBuilder.Flat(deck, 4 + i % 3));
            }
            foreach (float side in new[] { -1.53f, 1.53f })
            {
                mesh.Box(new Vector3(side, -0.24f, 0f), new Vector3(0.21f, 0.31f, length), MeshBuilder.Flat(Pal.Metal, 3));
                for (int i = -2; i <= 2; i++)
                    mesh.BevelBox(new Vector3(side, 0.12f, i * 2.13f), new Vector3(0.20f, 0.39f, 0.31f),
                        0.047f, MeshBuilder.Flat(Pal.Gold, 5));
            }
            return AssetIO.SaveMesh(mesh.ToMesh("Guardian bridge"), $"{Root}/Models/Guardians/Court{stage}_Bridge.asset");
        }

        static GameObject Bridge(Transform parent, string name, float lane, Mesh mesh, Material atlas)
        {
            var bridge = Art(parent, name, mesh, atlas, Point(lane, 8.9f) + Vector3.up * 0.045f).gameObject;
            var deck = bridge.AddComponent<BoxCollider>();
            deck.size = new Vector3(3.35f, 0.26f, 11.0f);
            deck.center = new Vector3(0f, -0.13f, 0f);
            bridge.SetActive(false);
            return bridge;
        }

        static Transform Seal(Transform parent, string name, Vector3 point, bool tide, Material atlas, out GameObject glow)
        {
            var seal = Art(parent, name, Load<Mesh>("Models/Guardians/" + (tide ? "Tide" : "Ember") + "_Seal"), atlas, point, 1.14f);
            glow = Art(seal, "Lit rune", Load<Mesh>("Models/Tiles/Tile_Rune"), atlas, Vector3.up * 0.115f, 0.52f).gameObject;
            glow.SetActive(false);
            return seal;
        }

        static WaygateSign Sign(Transform parent, string name, Vector3 point, string caption)
        {
            var sign = StageKit.Empty(parent, name, point).AddComponent<WaygateSign>();
            sign.caption = caption;
            return sign;
        }

        static Transform Art(Transform parent, string name, Mesh mesh, Material atlas, Vector3 point, float scale = 1f)
        {
            var visual = LibraryBuilder.Visual(name, mesh, atlas).transform;
            visual.SetParent(parent, false);
            visual.localPosition = point;
            visual.localScale = Vector3.one * scale;
            return visual;
        }

        static T Load<T>(string path) where T : Object
            => AssetDatabase.LoadAssetAtPath<T>($"{Root}/{path}.{(typeof(T) == typeof(Material) ? "mat" : "asset")}");

        static Vector3 Point(float x, float z) => new Vector3(x, 0f, z);
        static Vector3 Above(float x, float z) => new Vector3(x + Mathf.Sign(x) * 1.25f, 1.88f, z);
    }
}

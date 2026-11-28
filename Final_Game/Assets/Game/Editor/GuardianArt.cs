using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SkyIsle.EditorTools
{
    public static class GuardianArt
    {
        const string Root = AssetIO.Root;
        const string Models = Root + "/Models/Guardians";

        [MenuItem("Tools/Puzzle Game/Refresh guardians and seals", priority = 74)]
        public static void Apply()
        {
            var ember = Costume(false);
            var tide = Costume(true);
            const string path = Root + "/Prefabs/Puzzle/Player.prefab";
            var player = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var appearance = player.GetComponent<GuardianAppearance>();
                if (!appearance) appearance = player.AddComponent<GuardianAppearance>();
                appearance.Configure(ember, tide);
                if (!PrefabUtility.SaveAsPrefabAsset(player, path)) throw new InvalidOperationException("Could not save traveler art.");
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }

            Seal(false);
            Seal(true);
            GuardianCourtBuilder.Apply();
        }

        internal static void InstallCostumes(GameObject player)
        {
            var ember = LoadCostume("Ember");
            var tide = LoadCostume("Tide");
            if (!ember.body || !tide.body) return;
            var appearance = player.GetComponent<GuardianAppearance>();
            if (!appearance) appearance = player.AddComponent<GuardianAppearance>();
            appearance.Configure(ember, tide);
        }

        static GuardianAppearance.Costume LoadCostume(string name) => new GuardianAppearance.Costume
        {
            body = AssetDatabase.LoadAssetAtPath<Mesh>($"{Models}/{name}_Body.asset"),
            sleeve = AssetDatabase.LoadAssetAtPath<Mesh>($"{Models}/{name}_Sleeve.asset"),
            boot = AssetDatabase.LoadAssetAtPath<Mesh>($"{Models}/{name}_Boot.asset")
        };

        static GuardianAppearance.Costume Costume(bool tide)
        {
            string name = tide ? "Tide" : "Ember";
            var body = new MeshBuilder(tide ? 482 : 481);
            if (tide) TideBody(body);
            else EmberBody(body);

            var sleeve = new MeshBuilder(tide ? 484 : 483);
            var boot = new MeshBuilder(tide ? 486 : 485);
            Pal cloth = tide ? Pal.RuneStone : Pal.PortalDark;
            var accent = Palette.UV(Pal.Magic, tide ? 0 : 5);
            sleeve.BevelBox(new Vector3(0, -0.13f, 0), new Vector3(tide ? 0.17f : 0.23f, 0.33f, 0.20f),
                0.055f, MeshBuilder.Flat(cloth, tide ? 5 : 3));
            sleeve.Box(new Vector3(0, -0.24f, 0), new Vector3(0.15f, 0.055f, 0.17f), (n, p) => accent);
            sleeve.IcoSphere(new Vector3(0, -0.31f, 0.012f), tide ? 0.069f : 0.078f, 1,
                MeshBuilder.Flat(tide ? Pal.Stone : Pal.StoneWarm, 5));

            boot.BevelBox(new Vector3(0, -0.20f, 0), new Vector3(0.17f, 0.44f, 0.18f),
                0.04f, MeshBuilder.Flat(cloth, 3));
            boot.BevelBox(new Vector3(0, -0.43f, 0.049f),
                new Vector3(tide ? 0.18f : 0.23f, 0.22f, tide ? 0.31f : 0.33f), 0.048f,
                MeshBuilder.Flat(tide ? Pal.RockCool : Pal.Metal, 4));
            boot.Box(new Vector3(0, -0.42f, 0.208f), new Vector3(0.11f, 0.04f, 0.015f), (n, p) => accent);
            return new GuardianAppearance.Costume
            {
                body = Save(body, name + "_Body"),
                sleeve = Save(sleeve, name + "_Sleeve"),
                boot = Save(boot, name + "_Boot")
            };
        }

        static void EmberBody(MeshBuilder b)
        {
            var bronze = MeshBuilder.Flat(Pal.LeafAutumn, 5);
            var dark = MeshBuilder.Flat(Pal.PortalDark, 2);
            b.BevelBox(new Vector3(0, 0.89f, 0), new Vector3(0.57f, 0.62f, 0.43f), 0.12f, bronze);
            b.BevelBox(new Vector3(0, 1.11f, 0), new Vector3(0.68f, 0.19f, 0.44f), 0.055f, MeshBuilder.Flat(Pal.Gold, 4));
            b.BevelBox(new Vector3(0, 0.68f, 0), new Vector3(0.57f, 0.09f, 0.45f), 0.026f, dark);
            b.BevelBox(new Vector3(0, 1.53f, 0), new Vector3(0.56f, 0.51f, 0.48f), 0.12f, bronze);
            b.BevelBox(new Vector3(0, 1.51f, 0.21f), new Vector3(0.41f, 0.24f, 0.09f), 0.042f, dark);
            foreach (float side in new[] { -1f, 1f })
                b.Box(new Vector3(side * 0.10f, 1.535f, 0.263f), new Vector3(0.075f, 0.035f, 0.019f),
                    MeshBuilder.Flat(Pal.Magic, 5));
            b.Lathe(new Vector3(-0.11f, 1.72f, 0), new[]
            {
                new Vector2(0.17f, 0), new Vector2(0.13f, 0.14f), new Vector2(0.06f, 0.27f), new Vector2(0, 0.35f)
            }, 5, (ring, face) => Palette.UV(ring > 1 ? Pal.Magic : Pal.LeafAutumn, 5));
            b.BevelBox(new Vector3(0.18f, 1.75f, -0.025f), new Vector3(0.15f, 0.19f, 0.15f),
                0.055f, MeshBuilder.Flat(Pal.Gold, 5));
            b.Push(new Vector3(0, 0.93f, 0.231f), Quaternion.Euler(0, 0, 45f));
            b.BevelBox(Vector3.zero, new Vector3(0.125f, 0.125f, 0.05f), 0.018f, MeshBuilder.Flat(Pal.Magic, 5));
            b.Pop();
        }

        static void TideBody(MeshBuilder b)
        {
            b.Lathe(new Vector3(0f, 0.53f, 0f), new[]
            {
                new Vector2(0.39f, 0), new Vector2(0.37f, 0.12f), new Vector2(0.25f, 0.42f), new Vector2(0.29f, 0.65f)
            }, 9, (ring, face) => Palette.UV(ring == 0 ? Pal.Magic : Pal.LeafTeal, ring == 0 ? 2 : 4 + face % 2));
            b.Lathe(new Vector3(0, 1.13f, 0), new[]
            {
                new Vector2(0.16f, 0), new Vector2(0.28f, 0.10f), new Vector2(0.33f, 0.30f),
                new Vector2(0.26f, 0.55f), new Vector2(0.12f, 0.76f), new Vector2(0, 0.94f)
            }, 8, (ring, face) => Palette.UV(ring >= 3 ? Pal.Magic : Pal.RuneStone, ring >= 3 ? 0 : 5 + face % 2));
            b.Push(new Vector3(0, 1.45f, 0.259f), Quaternion.identity, new Vector3(0.23f, 0.155f, 0.076f));
            b.IcoSphere(Vector3.zero, 1f, 1, MeshBuilder.Flat(Pal.Stone, 7));
            b.Pop();
            foreach (float side in new[] { -1f, 1f })
                b.Box(new Vector3(side * 0.09f, 1.47f, 0.33f), new Vector3(0.044f, 0.044f, 0.022f),
                    MeshBuilder.Flat(Pal.PortalDark, 1));
            b.DoubleTri(new Vector3(-0.06f, 1.05f, -0.22f), new Vector3(0.16f, 1.18f, -0.09f),
                new Vector3(0.39f, 0.87f, -0.46f), Palette.UV(Pal.Magic, 0));
            b.Torus(new Vector3(0, 0.92f, 0.24f), Quaternion.Euler(90f, 0, 0), 0.083f, 0.018f, 8, 4,
                Palette.UV(Pal.Magic, 0));
        }

        static Mesh Seal(bool tide)
        {
            var builder = new MeshBuilder(tide ? 488 : 487);
            int sides = tide ? 4 : 3;
            builder.Lathe(Vector3.zero, new[] { new Vector2(0.71f, -0.018f), new Vector2(0.71f, 0.04f),
                new Vector2(0.61f, 0.097f) }, sides,
                (ring, side) => Palette.UV(ring == 2 ? Pal.Magic : Pal.RuneStone, ring == 2 ? tide ? 0 : 5 : 4),
                true, true, tide ? 0f : 0.52f);
            return Save(builder, tide ? "Tide_Seal" : "Ember_Seal");
        }

        static Mesh Save(MeshBuilder builder, string name)
            => AssetIO.SaveMesh(builder.ToMesh(name), $"{Models}/{name}.asset");
    }
}

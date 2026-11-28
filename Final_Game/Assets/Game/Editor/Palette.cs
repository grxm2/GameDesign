using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>Colour families of the shared low-poly palette atlas (one row per family).</summary>
    public enum Pal
    {
        Grass, GrassDeep, Dirt, Rock, RockDark, Stone, StoneGray, Sand,
        Wood, WoodDark, Bark, Leaf, LeafLight, Metal, Gold, Rope,
        Flower, Magic, RockCool, GrassTeal, LeafTeal, RuneStone, Moss, RockWarm,
        GrassOlive, LeafAutumn, StoneWarm, PortalDark
    }

    /// <summary>
    /// Generates the palette albedo atlas (T_Palette_Albedo.png). Every generated mesh maps each
    /// triangle's UV to the centre of one palette cell, which gives flat-shaded, hand-painted
    /// colour variation while all opaque environment meshes share a single material.
    /// Each row is a colour family with 8 shades from dark (0) to light (7).
    /// </summary>
    public static class Palette
    {
        public const int Cols = 8;
        public const int Rows = 32;
        public const int CellPx = 8;

        // sRGB base colours (muted, stylised; deliberately not over-saturated)
        static readonly Color[] Bases =
        {
            new Color(0.41f, 0.59f, 0.51f), // Grass
            new Color(0.26f, 0.45f, 0.40f), // GrassDeep
            new Color(0.51f, 0.40f, 0.40f), // Dirt
            new Color(0.48f, 0.46f, 0.57f), // Rock
            new Color(0.37f, 0.36f, 0.47f), // RockDark
            new Color(0.81f, 0.75f, 0.72f), // Stone
            new Color(0.63f, 0.63f, 0.72f), // StoneGray
            new Color(0.89f, 0.76f, 0.64f), // Sand
            new Color(0.62f, 0.42f, 0.36f), // Wood
            new Color(0.42f, 0.30f, 0.29f), // WoodDark
            new Color(0.45f, 0.32f, 0.34f), // Bark
            new Color(0.33f, 0.56f, 0.48f), // Leaf
            new Color(0.57f, 0.70f, 0.56f), // LeafLight
            new Color(0.37f, 0.41f, 0.50f), // Metal
            new Color(0.88f, 0.65f, 0.38f), // Gold
            new Color(0.76f, 0.63f, 0.54f), // Rope
            Color.white,                    // Flower (explicit row)
            Color.white,                    // Magic (explicit row)
            new Color(0.44f, 0.47f, 0.61f), // RockCool
            new Color(0.33f, 0.54f, 0.59f), // GrassTeal
            new Color(0.32f, 0.55f, 0.63f), // LeafTeal
            new Color(0.56f, 0.58f, 0.72f), // RuneStone
            new Color(0.36f, 0.52f, 0.44f), // Moss
            new Color(0.61f, 0.48f, 0.49f), // RockWarm
            new Color(0.53f, 0.60f, 0.45f), // GrassOlive
            new Color(0.78f, 0.50f, 0.40f), // LeafAutumn
            new Color(0.81f, 0.67f, 0.61f), // StoneWarm
            new Color(0.25f, 0.23f, 0.36f), // PortalDark
        };

        static readonly Color[] FlowerRow =
        {
            new Color(0.97f, 0.96f, 0.91f), // 0 white
            new Color(0.95f, 0.60f, 0.62f), // 1 pink
            new Color(0.52f, 0.62f, 0.95f), // 2 blue
            new Color(0.98f, 0.86f, 0.40f), // 3 yellow
            new Color(0.96f, 0.60f, 0.34f), // 4 orange
            new Color(0.70f, 0.52f, 0.89f), // 5 purple
            new Color(0.86f, 0.32f, 0.30f), // 6 red
            new Color(0.99f, 0.80f, 0.27f), // 7 flower centre
        };

        static readonly Color[] MagicRow =
        {
            new Color(0.48f, 0.86f, 1.00f), // 0 cyan
            new Color(0.32f, 0.56f, 1.00f), // 1 blue
            new Color(0.38f, 0.95f, 0.80f), // 2 teal
            new Color(0.70f, 0.46f, 1.00f), // 3 purple
            new Color(0.86f, 0.58f, 1.00f), // 4 violet
            new Color(1.00f, 0.86f, 0.42f), // 5 gold glow
            new Color(0.56f, 1.00f, 0.56f), // 6 green glow
            new Color(0.95f, 0.98f, 1.00f), // 7 white
        };

        public static Color GetColor(Pal family, int shade)
        {
            shade = Mathf.Clamp(shade, 0, Cols - 1);
            if (family == Pal.Flower) return FlowerRow[shade];
            if (family == Pal.Magic) return MagicRow[shade];
            Color b = Bases[(int)family];
            float t = shade / (float)(Cols - 1);
            Color dark = new Color(b.r * 0.58f, b.g * 0.58f, b.b * 0.62f);
            Color light = Color.Lerp(new Color(b.r * 1.12f, b.g * 1.12f, b.b * 1.10f), new Color(1f, 0.97f, 0.88f), 0.12f);
            Color c = Color.Lerp(dark, light, t);
            c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b); c.a = 1f;
            return c;
        }

        public static Vector2 UV(Pal family, int shade)
        {
            shade = Mathf.Clamp(shade, 0, Cols - 1);
            return new Vector2((shade + 0.5f) / Cols, ((int)family + 0.5f) / Rows);
        }

        internal static Texture2D SaveAlbedo()
        {
            return AssetIO.SavePng(BuildTexture(), AssetIO.Root + "/Textures/T_Palette_Albedo.png", importer =>
            {
                importer.textureType = UnityEditor.TextureImporterType.Default;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
                importer.sRGBTexture = true;
            });
        }

        public static Texture2D BuildTexture()
        {
            int w = Cols * CellPx, h = Rows * CellPx;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            int familyCount = System.Enum.GetValues(typeof(Pal)).Length;
            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < Cols; col++)
                {
                    Color c = row < familyCount ? GetColor((Pal)row, col) : new Color(1f, 0f, 1f);
                    for (int y = 0; y < CellPx; y++)
                        for (int x = 0; x < CellPx; x++)
                            px[(row * CellPx + y) * w + col * CellPx + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}

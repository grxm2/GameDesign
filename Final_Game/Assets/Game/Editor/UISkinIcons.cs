using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Themed icons for the cozy UI, drawn procedurally in the same flat, ink-outlined style:
    /// Ember and Tide buddies, a stone waygate frame with a swirling portal, a leaf and a tiny
    /// floating island. They replace the old diamond gem everywhere.
    /// </summary>
    public static partial class UISkin
    {
        static Sprite sEmber, sTide, sPortalFrame, sPortalSwirl, sLeaf, sIsland;

        static bool IconsReady => sEmber && sTide && sPortalFrame && sPortalSwirl && sLeaf && sIsland;

        static Color Over(Color under, Color over) => Color.Lerp(under, new Color(over.r, over.g, over.b, 1f), over.a);

        static void BuildIcons()
        {
            sEmber = Save(Buddy(H("#F08E55"), H("#C9663A"), H("#FFC08F"), H("#FFD45C"), H("#F59A3A"), 6f), "Cozy_Ember.png", 0);
            sTide = Save(Buddy(H("#5FB3BA"), H("#3E8890"), H("#A6DDE0"), H("#BFEFF5"), H("#7ACFE0"), 0f), "Cozy_Tide.png", 0);

            // Stone waygate ring (transparent middle so the swirl can spin underneath).
            Color stone = H("#EACB80"), stoneDark = H("#C29C55"), stoneHi = H("#FFF0C8"), rune = H("#C48FE6");
            sPortalFrame = Save(Make(128, 128, (x, y) =>
            {
                float dx = x - 64f, dy = y - 64f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                if (r > 63.5f || r < 39.5f) return Color.clear;
                Color c;
                if (r > 58f || r < 44f) c = Ink;
                else
                {
                    float seam = Mathf.Abs(Mathf.Repeat(a + 22.5f, 45f) - 22.5f);
                    if (seam * Mathf.Deg2Rad * r < 1.6f) c = Color.Lerp(stoneDark, Ink, 0.5f);
                    else c = dy > 0 ? (r > 53f ? stoneHi : stone) : (r > 53f ? stone : stoneDark);
                    // four glowing rune notches
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = i * Mathf.PI * 0.5f;
                        float rx = 64f + Mathf.Cos(ang) * 51f - x, ry = 64f + Mathf.Sin(ang) * 51f - y;
                        float d = Mathf.Sqrt(rx * rx + ry * ry);
                        if (d < 4.2f) c = d < 2.6f ? rune : Ink;
                    }
                }
                c.a = Mathf.Clamp01(63.5f - r) * Mathf.Clamp01(r - 39.5f);
                return c;
            }), "Cozy_PortalFrame.png", 0);

            // Swirling portal disc (spins under the frame).
            Color deep = H("#7A4BA8"), mint = H("#E2B8F2"), core = H("#FFFFFF");
            sPortalSwirl = Save(Make(128, 128, (x, y) =>
            {
                float dx = x - 64f, dy = y - 64f, r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 46f) return Color.clear;
                float a = Mathf.Atan2(dy, dx);
                float f = 0.5f + 0.5f * Mathf.Sin(3f * a + r * 0.2f);
                f = Mathf.SmoothStep(0f, 1f, f);
                Color c = Color.Lerp(deep, mint, f * Mathf.Clamp01(r / 14f));
                c = Color.Lerp(core, c, Mathf.Clamp01((r - 4f) / 16f));
                c.a = Mathf.Clamp01(46f - r);
                return c;
            }), "Cozy_PortalSwirl.png", 0);

            // Leaf (points straight up; rotate the image to place it).
            var leafPts = new Vector2[34];
            for (int i = 0; i < 17; i++)
            {
                float t = i / 16f, w = 21f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.85f));
                leafPts[i] = new Vector2(32f + w, 6f + 68f * t);
                leafPts[33 - i] = new Vector2(32f - w, 6f + 68f * t);
            }
            Color leafA = H("#9CD17E"), leafB = H("#76AE5A"), vein = H("#5E9147");
            sLeaf = Save(Make(64, 80, (x, y) =>
            {
                float d = PolySdf(new Vector2(x, y), leafPts);
                if (d > 0.5f) return Color.clear;
                Color c = d > -4f ? Ink : (x < 32f ? leafA : leafB);
                if (d <= -4f && Mathf.Abs(x - 32f) < 1.3f && y > 12f && y < 66f) c = vein;
                if (d <= -4f && x < 30f && Mathf.Abs((y - 44f) - (32f - x) * 0.9f) < 1.1f) c = vein;
                if (d <= -4f && x > 34f && Mathf.Abs((y - 30f) - (x - 32f) * 0.9f) < 1.1f) c = vein;
                c.a = Mathf.Clamp01(0.5f - d);
                return c;
            }), "Cozy_Leaf.png", 0);

            // Tiny floating island: grass cap over a rocky cone.
            var rock = new[] { new Vector2(18, 60), new Vector2(110, 60), new Vector2(88, 30), new Vector2(68, 6), new Vector2(50, 14), new Vector2(30, 34) };
            Color grass = H("#8DC26F"), grassHi = H("#B4DC95"), grassLip = H("#5E9147"), rockA = H("#B39A80"), rockB = H("#8E7660");
            sIsland = Save(Make(128, 96, (x, y) =>
            {
                float dCap = RoundedSdf(x - 64f, y - 66f, 52f, 11f, 10f);
                float dRock = PolySdf(new Vector2(x, y), rock);
                float d = Mathf.Min(dCap, dRock);
                if (d > 0.5f) return Color.clear;
                Color c;
                if (dCap < -4f) c = y > 70f ? grassHi : (y > 62f ? grass : grassLip);
                else if (dRock < -4f && dCap > 0f) c = x < 64f + (60f - y) * 0.2f ? rockA : rockB;
                else c = Ink;
                c.a = Mathf.Clamp01(0.5f - d);
                return c;
            }), "Cozy_Island.png", 0);
        }

        /// <summary>Round buddy with a teardrop tuft (flame for Ember, droplet for Tide).</summary>
        static Texture2D Buddy(Color body, Color lip, Color hi, Color tuftFill, Color tuftEdge, float tuftLean)
        {
            Color blush = H("#FF7F8A", 0.45f);
            var tri = new[] { new Vector2(38, 82), new Vector2(62, 82), new Vector2(50 + tuftLean, 105) };
            return Make(100, 110, (x, y) =>
            {
                float dBody = RoundedSdf(x - 50f, y - 46f, 37f, 33f, 20f);
                float dTuft = Mathf.Min(new Vector2(x - 50f, y - 81f).magnitude - 12f, PolySdf(new Vector2(x, y), tri));
                float d = Mathf.Min(dBody, dTuft);
                if (d > 0.5f) return Color.clear;
                Color c = Ink;
                if (dBody < -5f)
                {
                    c = y < 25f ? lip : body;
                    if (RoundedSdf(x - 36f, y - 64f, 10f, 4f, 4f) < 0f) c = hi;
                    // eyes
                    foreach (var ex in new[] { 37f, 63f })
                    {
                        float ed = new Vector2((x - ex) / 5f, (y - 47f) / 7f).magnitude;
                        if (ed < 1f) c = new Vector2(x - ex + 1.6f, y - 50f).magnitude < 2f ? Color.white : Ink;
                        float bd = new Vector2(x - (ex < 50f ? 26f : 74f), y - 36f).magnitude;
                        if (bd < 6f) c = Over(c, blush);
                    }
                    // little smile
                    float sm = new Vector2(x - 50f, y - 42f).magnitude;
                    if (y < 41f && Mathf.Abs(sm - 5f) < 1.4f) c = Ink;
                }
                else if (dTuft < -4.5f && dBody > 0f)
                {
                    c = new Vector2(x - 50f, y - 80f).magnitude < 6f ? tuftFill : Color.Lerp(tuftFill, tuftEdge, 0.65f);
                }
                c.a = Mathf.Clamp01(0.5f - d);
                return c;
            });
        }
    }
}

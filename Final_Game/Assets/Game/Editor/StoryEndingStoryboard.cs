using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// The ending story, played after the last stage's waygate (<see cref="StoryIntroPlayer.EndingSceneName"/>):
    /// the last gate lights, the light runs from island to island, the bridges come back, a memory of the
    /// two kids working together, the two of them at the edge of the world, then the title and a thank-you.
    /// Built from the same captured stage pictures as the intro (shots named end_*, plus the intro's seesaw).
    /// </summary>
    public static partial class StoryIntroBuilder
    {
        /// <summary>The portal tunnel's white flash (PortalTunnel.CloudColor) — the ending fades in from it.</summary>
        static readonly Color PortalWhite = new Color(0.95f, 0.975f, 0.985f, 1f);

        static bool HasEndingShots(StoryCapture.Manifest m) => m != null && m.shots.Exists(x => x.id.StartsWith("end_"));

        static void FillEndingStory(StoryIntroData d, StoryCapture.Manifest m)
        {
            var logo = Tex(AssetIO.Root + "/UI/SinkSoar/SS_Logo.png");
            var glow = Art("glow");
            var rays = Art("rays");
            d.moteTexture = Tex(AssetIO.Root + "/Textures/T_SoftDot.png");
            d.dissolve = 1.3f;
            d.fadeInColor = PortalWhite;
            d.fadeInFromBlack = 2.2f;
            d.fadeOutToBlack = 2.4f;
            d.mouseParallax = 0.05f;
            d.letterbox = 0.1f;
            d.nextScene = GameFlow.MainMenuScene;
            d.panels = new List<StoryPanel>();

            StoryCapture.ShotInfo S(string id) => m.shots.Find(x => x.id == id);
            var warm = new Color(1f, 0.88f, 0.62f, 1f);

            // 1 · the last gate lights ----------------------------------------------------------------------
            var s = S("end_seal");
            if (s != null)
            {
                var p = Shot(s, "The last gate", 9f, new Vector3(0.03f, 0.02f, 0.14f), 3f, 1f);
                p.inkWipe = false;
                p.subtitle = "ประตูบานสุดท้าย…|ถูกจุดขึ้นอีกครั้ง";
                p.motes = 1f; p.moteColor = new Color(1f, 0.9f, 0.7f, 0.6f);
                // the violet sky warms up as the seal lights
                var far = Cap(s, "far", Act(StoryActionType.Pulse, 0.3f, 3f, 0.25f));
                if (far != null) far.tint = new Color(0.9f, 0.88f, 1f);
                AddLayers(p, far, Cap(s, "mid", Act(StoryActionType.Flash, 0.32f, 1.6f, 0.35f)),
                    GlowAt(s, "sun", glow, 0.3f, new Color(1f, 0.92f, 0.6f, 0.8f),
                        Act(StoryActionType.Pop, 0.12f, 0.8f), Act(StoryActionType.Pulse, 0.2f, 2f, 0.4f)),
                    GlowAt(s, "gate", rays, 0.7f, new Color(1f, 0.88f, 0.62f, 0.5f),
                        Act(StoryActionType.Pop, 0.32f, 1.2f), Act(StoryActionType.Pulse, 0.45f, 2f, 0.3f)),
                    GlowAt(s, "gate", glow, 0.36f, new Color(1f, 0.9f, 0.6f, 0.7f),
                        Act(StoryActionType.Pop, 0.31f, 0.6f),
                        Act(StoryActionType.Flash, 0.31f, 1.4f, 0.7f, sound: "sunseal.ignite", shake: 0.25f, burst: StoryBurst.Light, flash: 0.25f),
                        Act(StoryActionType.Pulse, 0.45f, 2f, 0.4f)),
                    Cap(s, "near"));
                d.panels.Add(p);
            }

            // 2 · the light runs from island to island ----------------------------------------------------------
            s = S("end_web");
            if (s != null)
            {
                var p = Shot(s, "The light spreads", 10f, new Vector3(0.04f, 0.02f, 0.1f), 3f, -1f);
                p.subtitle = "แสงวิ่งผ่านจากเกาะสู่เกาะ…|ประตูทุกบานตื่นขึ้น";
                p.motes = 1.1f; p.moteColor = new Color(1f, 0.92f, 0.72f, 0.6f);
                AddLayers(p, Cap(s, "far"), Cap(s, "mid"));
                var arrivalPt = s.Point("arrival"); var gatePt = s.Point("gate");
                Vector2? arrival = arrivalPt != null && arrivalPt.depth > 0.5f ? Px(s, arrivalPt.x, arrivalPt.y) : (Vector2?)null;
                Vector2? gate = gatePt != null && gatePt.depth > 0.5f ? Px(s, gatePt.x, gatePt.y) : (Vector2?)null;
                // the light comes in from the far side of the sky (where the sanctuary is), lands on the first
                // gate, then runs on to the next one
                // the arrival gate sits at the bottom edge and is cropped by the bars: the light goes straight to the exit gate
                if (gate.HasValue) arrival = null;
                Vector2 first = arrival ?? gate ?? Vector2.zero;
                Vector2 entry = new Vector2(1.25f, 0.45f);
                var orb = new StoryLayer
                {
                    name = "light", image = glow, additive = true, tint = new Color(1f, 0.78f, 0.42f, 1f),
                    depth = Mathf.Max(1f, (arrivalPt ?? gatePt)?.depth * 0.7f ?? s.focus * 0.6f), size = 0.24f,
                    offset = entry, hasPivot = true, pivot = entry,
                };
                orb.actions.Add(Act(StoryActionType.Pop, 0.08f, 0.5f, sound: "wake.whoosh"));
                orb.actions.Add(Act(StoryActionType.Pulse, 0.08f, 0.5f, 2.2f));
                orb.actions.Add(Act(StoryActionType.Launch, 0.12f, 3f, 0f, first - entry));
                if (arrival.HasValue && gate.HasValue)
                    orb.actions.Add(Act(StoryActionType.Launch, 0.42f, 1.8f, 0f, gate.Value - arrival.Value, sound: "wake.whoosh"));
                orb.actions.Add(Act(StoryActionType.Hide, arrival.HasValue ? 0.62f : 0.43f, 0.8f));
                p.layers.Add(orb);
                // each gate wakes with a burst of rays and a strong glow (the painted sky is pale, so these run hot)
                var hot = new Color(1f, 0.72f, 0.35f, 1f);
                foreach (var (pt, at, sound) in new[] { ("arrival", 0.29f, "puzzle.solve"), ("gate", arrival.HasValue ? 0.6f : 0.42f, "sunseal.ignite") })
                {
                    if (pt == "arrival" ? !arrival.HasValue : !gate.HasValue) continue;
                    AddLayers(p,
                        GlowAt(s, pt, rays, 0.75f, new Color(1f, 0.8f, 0.5f, 0.85f),
                            Act(StoryActionType.Pop, at, 0.9f), Act(StoryActionType.Pulse, at + 0.1f, 2f, 0.8f)),
                        GlowAt(s, pt, glow, 0.42f, hot,
                            Act(StoryActionType.Pop, at, 0.5f),
                            Act(StoryActionType.Flash, at, 1.2f, 2f, sound: sound, burst: StoryBurst.Sparkle, flash: pt == "gate" ? 0.15f : 0f),
                            Act(StoryActionType.Pulse, at + 0.1f, 2f, 1.2f)));
                }
                AddLayers(p, Cap(s, "near"));
                d.panels.Add(p);
            }

            // 3 · the bridges come back ---------------------------------------------------------------------------
            s = S("end_bridge");
            if (s != null)
            {
                var p = Shot(s, "Bridges", 9f, new Vector3(-0.04f, 0.015f, 0.1f), 2f);
                p.subtitle = "เกาะที่เคยถูกตัดขาด…|กลับมาเชื่อมถึงกันอีกครั้ง";
                p.motes = 1f;
                AddLayers(p, Cap(s, "far"), Cap(s, "mid"),
                    Cap(s, "bridge",
                        Act(StoryActionType.Pop, 0.3f, 1.1f, sound: "vine.launch", burst: StoryBurst.Sparkle),
                        Act(StoryActionType.Flash, 0.3f, 1.4f, 0.6f, sound: "puzzle.solve")),
                    Cap(s, "near"));
                d.panels.Add(p);
            }

            // 4 · a memory: together they cross (the intro's seesaw, in warm sepia) ---------------------------
            s = S("seesaw");
            if (s != null)
            {
                var p = Shot(s, "Memory", 9.5f, new Vector3(0.03f, 0.02f, 0.07f), 2f);
                p.subtitle = "คนหนึ่งสูง คนหนึ่งหนัก…|แต่ไม่มีใครทำได้คนเดียว";
                p.card = new StoryCard { show = true, centred = true, title = "Sink & Soar", subtitle = "ไปด้วยกันเสมอ", accent = Gold, at = 0.62f, until = 0.95f };
                p.motes = 0.8f; p.moteColor = new Color(1f, 0.86f, 0.6f, 0.5f);
                AddSeesaw(p, s, glow, new Color(1f, 0.86f, 0.68f), 0.22f);
                d.panels.Add(p);
            }

            // 5 · the two of them at the edge of the world ----------------------------------------------------------
            s = S("end_sunset");
            if (s != null)
            {
                // show more of the padded capture (the kids stand low in the frame, the sky is the point)
                s.displayFov = Mathf.Min(s.fov - 2f, 47f);
                var p = Shot(s, "Sunset", 10f, new Vector3(0f, 0.01f, 0.04f), 1f);
                p.subtitle = "การเดินทางครั้งนี้จบลงแล้ว…|และพวกเขาจะไม่ลืมกันเลย";
                p.motes = 1.4f; p.moteColor = new Color(1f, 0.85f, 0.6f, 0.6f);
                p.background = Color.Lerp(s.sky, new Color(1f, 0.72f, 0.5f), 0.35f);
                var sunset = new Color(1f, 0.84f, 0.7f);
                var far = Cap(s, "far"); if (far != null) far.tint = sunset;
                var mid = Cap(s, "mid"); if (mid != null) mid.tint = Color.Lerp(Color.white, sunset, 0.6f);
                AddLayers(p, far,
                    GlowAt(s, "horizon", glow, 0.9f, new Color(1f, 0.7f, 0.4f, 0.45f), Act(StoryActionType.Pulse, 0.05f, 3f, 0.25f)),
                    mid,
                    Cap(s, "soar", Act(StoryActionType.Thump, 0.55f, 0.6f, 0.4f)),   // a little hop: "we did it"
                    Cap(s, "sink", Act(StoryActionType.Thump, 0.6f, 0.6f, 0.4f)),
                    Cap(s, "near"));
                d.panels.Add(p);

                // 6 · title and thanks: the same sky, the camera lifting away -----------------------------------
                var t = Shot(s, "Thanks", 9f, new Vector3(0.03f, 0f, -0.02f), -2f);
                t.subtitle = "…แต่ท้องฟ้ายังกว้างใหญ่เสมอ";
                t.background = p.background;
                t.motes = 1.6f; t.moteColor = new Color(1f, 0.88f, 0.65f, 0.6f);
                t.card = new StoryCard { show = true, centred = true, title = "Thank you for playing", subtitle = "ขอบคุณที่ร่วมเดินทางไปด้วยกัน", accent = Gold, at = 0.4f, until = 0.97f };
                var sky = Cap(s, "far"); if (sky != null) sky.tint = sunset;
                AddLayers(t, sky, GlowAt(s, "horizon", glow, 1.1f, new Color(1f, 0.72f, 0.42f, 0.5f), Act(StoryActionType.Pulse, 0f, 3f, 0.3f)));
                if (logo)
                {
                    var title = new StoryLayer
                    {
                        // below the centred "Thank you" card, which sits in the upper third
                        name = "Title", image = logo, depth = Mathf.Max(2f, s.focus * 0.45f), size = 0.3f, offset = new Vector2(0f, -0.1f),
                        hasPivot = true, pivot = new Vector2(0f, -0.1f),
                    };
                    title.actions.Add(Act(StoryActionType.Pop, 0.1f, 0.9f, 1f, sound: "puzzle.solve", burst: StoryBurst.Sparkle));
                    t.layers.Add(title);
                }
                d.panels.Add(t);
            }
        }

        /// <summary>The seesaw beat (Sink slams, the plank tips, Soar flies across) on a captured seesaw shot.</summary>
        static void AddSeesaw(StoryPanel p, StoryCapture.ShotInfo s, Texture2D glow, Color tint, float at)
        {
            var plankPt = s.Point("plank"); var slamPt = s.Point("slam"); var soarPt = s.Point("soar"); var landPt = s.Point("landing");
            Vector2 plank = plankPt != null ? Px(s, plankPt.x, plankPt.y) : Vector2.zero;
            Vector2 slam = slamPt != null ? Px(s, slamPt.x, slamPt.y) : plank + new Vector2(-0.3f, 0f);
            Vector2 soar = soarPt != null ? Px(s, soarPt.x, soarPt.y) : plank + new Vector2(0.3f, 0f);
            float dir = slam.x < plank.x ? 1f : -1f;
            const float tilt = 13f;
            float drop = Mathf.Abs(slam.x - plank.x) * Mathf.Sin(tilt * Mathf.Deg2Rad);
            Vector2 fly = landPt != null && landPt.depth > 0.5f ? Px(s, landPt.x, landPt.y) - soar : new Vector2(-dir * 0.75f, 0.25f);
            Vector2 dest = soar + fly;
            dest.x = Mathf.Clamp(dest.x, -0.9f, 0.9f);
            dest.y = Mathf.Clamp(dest.y, -0.25f, 0.28f);
            fly = dest - soar;
            var layers = new[]
            {
                Cap(s, "far"), Cap(s, "mid"),
                Cap(s, "plank", Act(StoryActionType.Tilt, at + 0.01f, 1.2f, dir * tilt, sound: "mushroom.slam", shake: 0.5f)),
                Cap(s, "sink",
                    Act(StoryActionType.Thump, at, 0.7f, 1.4f, sound: "ability.heavy", burst: StoryBurst.Dust),
                    Act(StoryActionType.Move, at + 0.01f, 0.25f, 1f, new Vector2(0f, -drop))),
                Cap(s, "soar", Act(StoryActionType.Launch, at + 0.03f, 1.5f, 1f, fly, sound: "wake.whoosh", burst: StoryBurst.Sparkle)),
                Cap(s, "near"),
            };
            foreach (var l in layers) if (l != null) { l.tint = new Color(l.tint.r * tint.r, l.tint.g * tint.g, l.tint.b * tint.b, l.tint.a); p.layers.Add(l); }
        }
    }
}

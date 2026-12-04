using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>Little motions a picture layer can perform at a moment in its panel.</summary>
    public enum StoryActionType
    {
        None,
        /// <summary>Scale up from the pivot (amount = final scale), springy.</summary>
        Grow,
        /// <summary>Heavy landing: squash at the pivot and a small drop.</summary>
        Thump,
        /// <summary>Flung along an arc to pivot + vector (frame heights), spinning (amount = turns).</summary>
        Launch,
        /// <summary>Rotate about the pivot by amount degrees, with a wobble.</summary>
        Tilt,
        /// <summary>Move by vector (frame heights), eased.</summary>
        Move,
        /// <summary>Brighten and breathe from now on (amount = strength).</summary>
        Pulse,
        /// <summary>Burst in (alpha 0 → 1) with a scale pop.</summary>
        Pop,
        /// <summary>Flash bright, then settle back (amount = peak alpha multiplier).</summary>
        Flash,
        /// <summary>Fade out.</summary>
        Hide
    }

    public enum StoryBurst { None, Sparkle, Dust, Light }

    [System.Serializable]
    public class StoryAction
    {
        public StoryActionType type;
        [Tooltip("When in the panel (0..1).")]
        [Range(0f, 1f)] public float at = 0.4f;
        public float seconds = 0.6f;
        public float amount = 1f;
        [Tooltip("Frame-height units (Launch target, Move offset).")]
        public Vector2 vector;
        [Tooltip("SoundBank id played as it starts (e.g. ability.grow, mushroom.slam).")]
        public string sound;
        [Tooltip("Camera shake on start (0..1).")]
        public float shake;
        [Tooltip("Particles thrown out at the pivot on start.")]
        public StoryBurst burst;
        [Tooltip("White flash over the whole screen on start (0..1).")]
        public float screenFlash;
    }

    /// <summary>
    /// One picture plane of a story panel. Planes sit at different distances from the camera, so when the
    /// camera drifts the near ones slide faster than the far ones (the "2.5D" parallax look).
    /// </summary>
    [System.Serializable]
    public class StoryLayer
    {
        public string name = "Layer";
        public Texture2D image;
        public Color tint = Color.white;
        [Tooltip("Glow: drawn additively (light, sparks, portal shine).")]
        public bool additive;

        [Tooltip("Distance from the camera in metres. Far = slow, near = fast.")]
        public float depth = 20f;

        [Tooltip("Stretch to cover the whole frame at this depth (skies, cloud banks, framing leaves). " +
                 "Covering takes the camera move into account, so edges never show.")]
        public bool fillFrame;

        [Tooltip("Not filling: stretched sideways to always reach past the frame's edges (ground strips, cliffs). " +
                 "size and offset.y still set its height and place; offset.x is ignored.")]
        public bool spanWidth;

        [Tooltip("Not filling: height as a fraction of the frame height at this depth.")]
        public float size = 0.5f;

        [Tooltip("Not filling: centre, in frame HEIGHTS from the frame centre (so it doesn't depend on the screen's shape), " +
                 "measured from the panel's first camera view.")]
        public Vector2 offset;

        [Tooltip("Point actions scale / turn about, same units as offset. Use 'hasPivot' to enable.")]
        public Vector2 pivot;
        public bool hasPivot;

        [Tooltip("Own slow motion in frame units per second (clouds, drifting rocks).")]
        public Vector2 drift;

        [Tooltip("Gentle up/down float in frame units.")]
        public float bob;

        [Tooltip("Gentle sway in degrees (grass, leaves).")]
        public float sway;

        [Tooltip("When in the panel (0..1) this layer fades in. 0 = there from the start.")]
        [Range(0f, 1f)] public float appearAt;
        public float fadeSeconds = 1.2f;

        public bool flipX;

        public List<StoryAction> actions = new List<StoryAction>();
    }

    /// <summary>Name card that slides in during a panel (character intro or chapter title).</summary>
    [System.Serializable]
    public class StoryCard
    {
        public bool show;
        public string title;
        [TextArea(1, 3)] public string subtitle;
        public Texture2D portrait;
        public Texture2D icon;
        public Color accent = new Color(0.91f, 0.74f, 0.41f);
        [Tooltip("Centred chapter title instead of a side card.")]
        public bool centred;
        public bool rightSide;
        [Range(0f, 1f)] public float at = 0.15f;
        [Range(0f, 1f)] public float until = 0.92f;
    }

    /// <summary>One still "page" of the story: its layers, the camera's slow move, and the narration.</summary>
    [System.Serializable]
    public class StoryPanel
    {
        public string title = "Panel";
        public List<StoryLayer> layers = new List<StoryLayer>();
        public StoryCard card = new StoryCard();

        [Header("Narration")]
        [Tooltip("Subtitle lines. Separate lines with |  — each shows for a share of the time by its length.")]
        [TextArea(2, 5)] public string subtitle;
        [Tooltip("Voice-over (e.g. exported from ElevenLabs). The panel lasts at least as long as this clip.")]
        public AudioClip voice;
        [Tooltip("Seconds before the voice starts.")]
        public float voiceDelay = 0.6f;

        [Header("Camera")]
        [Tooltip("Minimum length in seconds (longer if the voice needs it).")]
        public float duration = 8f;
        public Vector3 cameraFrom = Vector3.zero;
        public Vector3 cameraTo = new Vector3(0.5f, 0f, 1.5f);
        public float fovFrom = 40f;
        public float fovTo = 36f;
        [Tooltip("Camera roll in degrees at the start and end.")]
        public float rollFrom, rollTo;
        public Color background = new Color(0.1f, 0.09f, 0.12f);

        [Header("Transition in")]
        [Tooltip("Ink wipe with a gold edge instead of a soft dissolve.")]
        public bool inkWipe = true;

        [Header("Atmosphere")]
        [Tooltip("Floating dust / pollen motes in front of the picture (0 = none).")]
        [Range(0f, 2f)] public float motes = 1f;
        public Color moteColor = new Color(1f, 0.92f, 0.75f, 0.6f);
    }

    /// <summary>
    /// A whole story intro: the panels in order plus what follows. Played by <see cref="StoryIntroPlayer"/>.
    /// Built by Tools > Puzzle Game > Story Intro; replace images / voice clips in the inspector freely.
    /// </summary>
    [CreateAssetMenu(menuName = "Sky Isle/Story Intro", fileName = "StoryIntro")]
    public class StoryIntroData : ScriptableObject
    {
        public List<StoryPanel> panels = new List<StoryPanel>();

        [Tooltip("Optional complete audio mix aligned to the authored panel durations, starting at the first frame.")]
        public AudioClip soundtrack;

        [Tooltip("Cross-dissolve / ink wipe between panels, seconds.")]
        public float dissolve = 1.4f;
        public float fadeInFromBlack = 1.5f;
        [Tooltip("Colour the story fades in from (the ending comes out of the portal's white flash). It always fades out to black.")]
        public Color fadeInColor = new Color(0.04f, 0.035f, 0.05f, 1f);
        public float fadeOutToBlack = 1.6f;
        [Tooltip("Cinematic black bars, as a fraction of the screen height each.")]
        [Range(0f, 0.2f)] public float letterbox = 0.1f;

        [Tooltip("Soft texture for motes and bursts.")]
        public Texture2D moteTexture;
        [Tooltip("UI material for the ink wipe between panels (SkyIsle/StoryWipe).")]
        public Material wipeMaterial;
        [Tooltip("Material template for additive (glow) layers (SkyIsle/StoryAdditive).")]
        public Material additiveMaterial;
        [Tooltip("Latin display font for card titles.")]
        public Font titleFont;

        [Tooltip("Small camera follow of the mouse (0 = off).")]
        public float mouseParallax = 0.12f;

        [Tooltip("Scene loaded when the story ends or is skipped.")]
        public string nextScene = GameFlow.MainMenuScene;
    }
}

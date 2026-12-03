using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// A looping sound that belongs to a place in the world (a wind causeway, a sandstorm). Loudness follows
    /// the NEAREST player's distance to the place (or to its collider, so long areas sound right along their
    /// whole length), and it fades in/out with <see cref="isOn"/>. Panned gently in the isometric view only.
    /// Added at runtime by <see cref="AmbiencePlayer"/>, so scenes and builders stay untouched.
    /// </summary>
    public class LoopEmitter : MonoBehaviour
    {
        public string soundId;
        [Tooltip("Optional area: distance is measured to its closest point.")]
        public Collider area;
        public float fullDistance = 6f, silentDistance = 30f;
        [Tooltip("Seconds to fade fully in or out.")]
        public float fade = 1.2f;
        public System.Func<bool> isOn;

        AudioSource src;
        SoundBank.Sound sound;
        float level;

        public static LoopEmitter Attach(GameObject host, string id, Collider area, System.Func<bool> isOn, float full = 6f, float silent = 30f)
        {
            var e = host.AddComponent<LoopEmitter>();
            e.soundId = id; e.area = area; e.isOn = isOn; e.fullDistance = full; e.silentDistance = silent;
            return e;
        }

        void Start()
        {
            sound = GameAudio.Find(soundId);
            var clip = sound != null ? sound.PickClip() : null;
            if (!clip) { enabled = false; return; }
            var host = new GameObject("Loop " + soundId);
            host.transform.SetParent(transform, false);
            src = host.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.dopplerLevel = 0f;
            src.rolloffMode = AudioRolloffMode.Custom;
            src.SetCustomCurve(AudioSourceCurveType.CustomRolloff, AnimationCurve.Constant(0f, 1f, 1f));
            src.maxDistance = 500f;
            src.volume = 0f;
            GameAudio.Route(src, sound.bus);
            GameAudio.Muffle(src);
        }

        void Update()
        {
            if (!src) return;
            bool on = isOn == null || isOn();
            Vector3 at = area && area.enabled ? area.bounds.center : transform.position;
            float target = on ? GameAudio.Falloff(GameAudio.DistanceToNearestPlayer(at, area), fullDistance, silentDistance) : 0f;
            level = Mathf.MoveTowards(level, target, Time.unscaledDeltaTime / Mathf.Max(0.05f, fade));
            src.volume = sound.volume * level * GameAudio.DuckGain(sound.bus) * GameAudio.PauseGain;
            src.spatialBlend = GameAudio.SplitScreen ? 0f : 0.35f;
            src.transform.position = at;
            if (level > 0.001f && !src.isPlaying)
            {
                src.time = Random.Range(0f, src.clip.length * 0.9f);
                src.Play();
            }
            else if (level <= 0.001f && src.isPlaying) src.Stop();
        }
    }
}

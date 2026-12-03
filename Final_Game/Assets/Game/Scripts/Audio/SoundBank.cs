using System.Collections.Generic;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>Mixer buses. Master → Music, Ambience, SFX (→ UI).</summary>
    public enum AudioBus { Master, Music, Ambience, SFX, UI }

    /// <summary>
    /// Named sounds with their default mix: volume, random pitch/volume spread and bus.
    /// Lives at Resources/Audio/SoundBank (built by Tools > Puzzle Game > Audio > Build audio system).
    /// Play one with GameAudio.Play("door.thud") or GameAudio.PlayAt("door.thud", position).
    /// </summary>
    [CreateAssetMenu(menuName = "Sky Isle/Sound Bank", fileName = "SoundBank")]
    public class SoundBank : ScriptableObject
    {
        [System.Serializable]
        public class Sound
        {
            public string id;
            [Tooltip("One is picked at random each time (variations avoid the 'machine gun' repeat).")]
            public AudioClip[] clips;
            public AudioBus bus = AudioBus.SFX;
            [Range(0f, 1.5f)] public float volume = 0.8f;
            [Range(0f, 0.5f)] public float volumeJitter = 0.05f;
            [Range(0.1f, 3f)] public float pitch = 1f;
            [Range(0f, 0.5f)] public float pitchJitter = 0.05f;
            [Tooltip("Ignore new plays of this sound for this many seconds after one starts.")]
            [Range(0f, 1f)] public float cooldown = 0f;
            [Tooltip("How much the music dips while this plays (0 = not at all, 0.5 = to half). For stingers and big moments.")]
            [Range(0f, 1f)] public float duckMusic = 0f;

            public AudioClip PickClip()
            {
                if (clips == null || clips.Length == 0) return null;
                return clips[clips.Length == 1 ? 0 : Random.Range(0, clips.Length)];
            }
        }

        public List<Sound> sounds = new List<Sound>();

        Dictionary<string, Sound> lookup;

        public Sound Find(string id)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<string, Sound>();
                foreach (var s in sounds)
                    if (s != null && !string.IsNullOrEmpty(s.id)) lookup[s.id] = s;
            }
            lookup.TryGetValue(id, out var sound);
            return sound;
        }

        void OnValidate() => lookup = null;
    }
}

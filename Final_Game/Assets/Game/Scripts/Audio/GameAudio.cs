using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace SkyIsle
{
    /// <summary>
    /// The game's one audio service. It boots itself before the first scene, lives across scene
    /// loads and owns:
    ///  • the mixer (Resources/Audio/GameMixer): one group per <see cref="AudioBus"/>, volumes saved in PlayerPrefs;
    ///  • a pool of voices for one-shots, so scripts don't each need an AudioSource;
    ///  • co-op aware positional sound: <see cref="PlayAt(AudioClip, Vector3, float, AudioBus, float)"/> is heard
    ///    at the distance of the NEAREST player, so in split screen both players hear their own side of a puzzle
    ///    (Unity allows one AudioListener, which would otherwise favour one player).
    /// Any AudioSource left without a mixer group is routed to SFX when its scene loads.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameAudio : MonoBehaviour
    {
        public const string MixerPath = "Audio/GameMixer";
        public const string BankPath = "Audio/SoundBank";
        const string LegacyMasterKey = "SkyIsle.Volume";
        const int VoiceCount = 24;

        // Distance falloff measured to the nearest player (metres).
        public static float FullVolumeDistance = 14f;
        public static float SilentDistance = 55f;

        static GameAudio instance;

        AudioMixer mixer;
        SoundBank bank;
        readonly Dictionary<AudioBus, AudioMixerGroup> groups = new Dictionary<AudioBus, AudioMixerGroup>();
        readonly List<AudioSource> voices = new List<AudioSource>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        readonly List<Transform> players = new List<Transform>();
        float playersFoundAt = -10f;
        bool splitScreen, playScene;
        AmbiencePlayer ambience;
        MusicPlayer music;
        Scene handledScene;
        // ducking: per bus, the lowest gain asked for that is still held, smoothed
        readonly float[] duckHeldGain = new float[5], duckHeldUntil = new float[5], duckGain = { 1f, 1f, 1f, 1f, 1f };
        // pause muffle: low-pass filters on music / ambience sources, closed while the pause menu is open
        readonly List<AudioLowPassFilter> muffled = new List<AudioLowPassFilter>();
        float pauseAmount;
        float attachCheck;
        int nextVoice;
        AnimationCurve flatRolloff;

        // ------------------------------------------------------------------ boot

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (instance) return;
            var go = new GameObject("GameAudio");
            DontDestroyOnLoad(go);
            go.AddComponent<GameAudio>();
        }

        static GameAudio Instance
        {
            get
            {
                if (!instance && Application.isPlaying) Boot();
                return instance;
            }
        }

        void Awake()
        {
            if (instance && instance != this) { Destroy(gameObject); return; }
            instance = this;

            mixer = Resources.Load<AudioMixer>(MixerPath);
            bank = Resources.Load<SoundBank>(BankPath);
            if (mixer)
            {
                foreach (AudioBus bus in System.Enum.GetValues(typeof(AudioBus)))
                {
                    var found = mixer.FindMatchingGroups(bus.ToString());
                    foreach (var g in found)
                        if (g.name == bus.ToString()) { groups[bus] = g; break; }
                }
            }
            else
            {
                Debug.LogWarning("[GameAudio] No mixer at Resources/" + MixerPath + " — run Tools > Puzzle Game > Audio > Build audio system. Volumes fall back to the master slider only.");
            }

            flatRolloff = AnimationCurve.Constant(0f, 1f, 1f);
            for (int i = 0; i < VoiceCount; i++)
            {
                var v = new GameObject("Voice" + i).AddComponent<AudioSource>();
                v.transform.SetParent(transform, false);
                v.playOnAwake = false;
                v.dopplerLevel = 0f;
                v.rolloffMode = AudioRolloffMode.Custom;
                v.SetCustomCurve(AudioSourceCurveType.CustomRolloff, flatRolloff);
                v.maxDistance = 500f;
                v.ignoreListenerPause = false;
                v.outputAudioMixerGroup = groups.TryGetValue(AudioBus.SFX, out var sfx) ? sfx : null;
                voices.Add(v);
            }

            // Older builds kept the master level on AudioListener.volume: carry it over once.
            // (and the first settings menu kept Music / Effects under their own keys)
            Migrate(LegacyMasterKey, AudioBus.Master);
            Migrate("SkyIsle.Music", AudioBus.Music);
            Migrate("SkyIsle.Effects", AudioBus.SFX);

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void Start()
        {
            ApplyAllVolumes(); // mixer.SetFloat is ignored during Awake
            // Pressing Play in the editor with a scene already open sends no sceneLoaded for it.
            var active = SceneManager.GetActiveScene();
            if (active != handledScene) OnSceneLoaded(active, LoadSceneMode.Single);
        }

        void Update()
        {
            UpdateDucking();
            UpdateMuffle();
            // players spawned after the scene loaded (respawns, late co-op join) get their sounds too
            if (!playScene || Time.unscaledTime < attachCheck) return;
            attachCheck = Time.unscaledTime + 1f;
            CharacterAudio.AttachToPlayers();
        }

        void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) handledScene = scene;
            splitScreen = GameFlow.Mode == ViewMode.SplitThirdPerson && GameFlow.CurrentStage != 0;
            playersFoundAt = -10f;
            playScene = GameFlow.IsPlayScene(scene.name);
            if (playScene) CharacterAudio.AttachToPlayers();
            if (mode == LoadSceneMode.Single)
            {
                if (!ambience) ambience = gameObject.AddComponent<AmbiencePlayer>();
                ambience.EnterScene(scene, splitScreen);
                if (!music) music = gameObject.AddComponent<MusicPlayer>();
                music.EnterScene(scene);
            }
            foreach (var root in scene.GetRootGameObjects())
                foreach (var s in root.GetComponentsInChildren<AudioSource>(true))
                    RouteIfUnassigned(s, AudioBus.SFX);
            ApplyAllVolumes();
        }

        // ------------------------------------------------------------------ volumes

        static string Key(AudioBus bus) => "SkyIsle.Volume." + bus;

        static void Migrate(string oldKey, AudioBus bus)
        {
            if (PlayerPrefs.HasKey(oldKey) && !PlayerPrefs.HasKey(Key(bus)))
                PlayerPrefs.SetFloat(Key(bus), PlayerPrefs.GetFloat(oldKey, 1f));
        }

        /// <summary>Saved slider value, 0..1.</summary>
        public static float GetVolume(AudioBus bus) => PlayerPrefs.GetFloat(Key(bus), DefaultVolume(bus));

        static float DefaultVolume(AudioBus bus) => bus == AudioBus.Music ? 0.7f : 1f;

        /// <summary>Sets and saves a bus level from a 0..1 slider.</summary>
        public static void SetVolume(AudioBus bus, float value)
        {
            value = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(Key(bus), value);
            if (bus == AudioBus.Master) PlayerPrefs.SetFloat(LegacyMasterKey, value);
            var a = Instance;
            if (a) a.ApplyVolume(bus, value);
        }

        void ApplyAllVolumes()
        {
            foreach (AudioBus bus in System.Enum.GetValues(typeof(AudioBus))) ApplyVolume(bus, GetVolume(bus));
        }

        void ApplyVolume(AudioBus bus, float value)
        {
            if (mixer)
            {
                AudioListener.volume = 1f;
                mixer.SetFloat(bus + "Volume", LinearToDb(value));
            }
            else if (bus == AudioBus.Master)
            {
                AudioListener.volume = value;
            }
        }

        /// <summary>Slider position → decibels. Squared so the slider feels even to the ear.</summary>
        public static float LinearToDb(float v) => v <= 0.0001f ? -80f : Mathf.Max(-80f, 20f * Mathf.Log10(v * v));

        // ------------------------------------------------------------------ routing

        public static AudioMixerGroup Group(AudioBus bus)
        {
            var a = Instance;
            return a && a.groups.TryGetValue(bus, out var g) ? g : null;
        }

        /// <summary>Sends a scene AudioSource through a bus (overrides any group it had).</summary>
        public static void Route(AudioSource source, AudioBus bus)
        {
            if (source) source.outputAudioMixerGroup = Group(bus);
        }

        static void RouteIfUnassigned(AudioSource source, AudioBus bus)
        {
            if (source && !source.outputAudioMixerGroup) source.outputAudioMixerGroup = Group(bus);
        }

        // ------------------------------------------------------------------ one-shots

        /// <summary>Non-positional one-shot (UI, stingers, things both players should hear equally).</summary>
        public static AudioSource Play(AudioClip clip, float volume = 1f, AudioBus bus = AudioBus.SFX, float pitch = 1f)
        {
            var a = Instance;
            if (!a || !clip) return null;
            return a.Voice(clip, volume, bus, pitch, null);
        }

        /// <summary>
        /// One-shot from a place in the world. Loudness follows the nearest player (so each half of a split
        /// screen hears its own surroundings); in the isometric view it is also panned left/right.
        /// </summary>
        public static AudioSource PlayAt(AudioClip clip, Vector3 position, float volume = 1f, AudioBus bus = AudioBus.SFX, float pitch = 1f)
        {
            var a = Instance;
            if (!a || !clip) return null;
            float near = a.NearestPlayerDistance(position);
            float fall = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FullVolumeDistance, SilentDistance, near));
            if (fall <= 0.01f) return null;
            return a.Voice(clip, volume * fall, bus, pitch, position);
        }

        /// <summary>Plays a named sound from the SoundBank with its own volume and random variation.</summary>
        public static AudioSource Play(string id, float volumeScale = 1f, float pitchScale = 1f) => PlayBank(id, volumeScale, null, pitchScale);

        /// <summary>Named SoundBank sound from a place in the world (see <see cref="PlayAt(AudioClip, Vector3, float, AudioBus, float)"/>).</summary>
        public static AudioSource PlayAt(string id, Vector3 position, float volumeScale = 1f, float pitchScale = 1f) => PlayBank(id, volumeScale, position, pitchScale);

        static AudioSource PlayBank(string id, float volumeScale, Vector3? position, float pitchScale = 1f)
        {
            var a = Instance;
            if (!a) return null;
            var s = a.bank ? a.bank.Find(id) : null;
            if (s == null) { Debug.LogWarning("[GameAudio] Unknown sound id '" + id + "'"); return null; }
            if (s.cooldown > 0f)
            {
                if (a.lastPlayed.TryGetValue(id, out float t) && Time.unscaledTime - t < s.cooldown) return null;
                a.lastPlayed[id] = Time.unscaledTime;
            }
            var clip = s.PickClip();
            float vol = s.volume * volumeScale * (1f + Random.Range(-s.volumeJitter, s.volumeJitter));
            float pitch = s.pitch * pitchScale * (1f + Random.Range(-s.pitchJitter, s.pitchJitter));
            var src = position.HasValue ? PlayAt(clip, position.Value, vol, s.bus, pitch) : Play(clip, vol, s.bus, pitch);
            if (src && s.duckMusic > 0f) Duck(AudioBus.Music, 1f - s.duckMusic * Mathf.Clamp01(volumeScale), clip.length / Mathf.Max(0.1f, pitch));
            return src;
        }

        /// <summary>A SoundBank entry (clips + mix), e.g. for loops that need their own AudioSource.</summary>
        public static SoundBank.Sound Find(string id)
        {
            var a = Instance;
            return a && a.bank ? a.bank.Find(id) : null;
        }

        /// <summary>Small random pitch around 1, for scripts that play plain clips.</summary>
        public static float Vary(float amount = 0.05f) => 1f + Random.Range(-amount, amount);

        AudioSource Voice(AudioClip clip, float volume, AudioBus bus, float pitch, Vector3? position)
        {
            // Prefer a free voice; otherwise steal the one that has played longest.
            AudioSource v = null;
            for (int i = 0; i < voices.Count; i++)
            {
                var c = voices[(nextVoice + i) % voices.Count];
                if (!c.isPlaying) { v = c; nextVoice = (nextVoice + i + 1) % voices.Count; break; }
            }
            if (!v)
            {
                float best = -1f;
                foreach (var c in voices)
                {
                    float played = c.clip ? c.time / Mathf.Max(0.01f, c.clip.length) : 1f;
                    if (played > best) { best = played; v = c; }
                }
            }

            v.Stop();
            v.clip = clip;
            v.volume = Mathf.Clamp01(volume);
            v.pitch = pitch;
            v.panStereo = 0f;
            v.loop = false;
            v.outputAudioMixerGroup = Group(bus);
            if (position.HasValue && !splitScreen)
            {
                v.transform.position = position.Value;
                v.spatialBlend = 0.35f; // gentle pan only; loudness was handled by distance to players
            }
            else
            {
                v.transform.localPosition = Vector3.zero;
                v.spatialBlend = 0f;
            }
            v.Play();
            return v;
        }

        // ------------------------------------------------------------------ ducking & pause muffle

        /// <summary>
        /// Dips a bus to <paramref name="gain"/> (0..1) for <paramref name="hold"/> seconds: quick down, slow back up.
        /// Music and ambience players multiply their level by <see cref="DuckGain"/>.
        /// </summary>
        public static void Duck(AudioBus bus, float gain, float hold)
        {
            var a = Instance;
            if (!a) return;
            int i = (int)bus;
            float until = Time.unscaledTime + Mathf.Max(0f, hold);
            if (Time.unscaledTime >= a.duckHeldUntil[i]) { a.duckHeldGain[i] = gain; a.duckHeldUntil[i] = until; }
            else { a.duckHeldGain[i] = Mathf.Min(a.duckHeldGain[i], gain); a.duckHeldUntil[i] = Mathf.Max(a.duckHeldUntil[i], until); }
        }

        /// <summary>Current (smoothed) duck level of a bus, 1 = not ducked.</summary>
        public static float DuckGain(AudioBus bus) => instance ? instance.duckGain[(int)bus] : 1f;

        void UpdateDucking()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < duckGain.Length; i++)
            {
                float target = Time.unscaledTime < duckHeldUntil[i] ? duckHeldGain[i] : 1f;
                // ~0.12 s down, ~0.9 s back up
                duckGain[i] = Mathf.MoveTowards(duckGain[i], target, dt * (target < duckGain[i] ? 8f : 1.1f));
            }
        }

        /// <summary>0 while playing, 1 while the pause menu is open (eased).</summary>
        public static float PauseAmount => instance ? instance.pauseAmount : 0f;

        /// <summary>Level multiplier for music / ambience while paused (they stay, a little quieter and muffled).</summary>
        public static float PauseGain => 1f - 0.4f * PauseAmount;

        /// <summary>Gives a music / ambience source the pause-menu muffle.</summary>
        public static void Muffle(AudioSource source)
        {
            var a = Instance;
            if (!a || !source) return;
            var f = source.GetComponent<AudioLowPassFilter>();
            if (!f) f = source.gameObject.AddComponent<AudioLowPassFilter>();
            f.cutoffFrequency = 22000f;
            f.lowpassResonanceQ = 1f;
            a.muffled.Add(f);
        }

        void UpdateMuffle()
        {
            bool paused = GameHUD.Instance && GameHUD.Instance.IsPaused;
            pauseAmount = Mathf.MoveTowards(pauseAmount, paused ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            float cutoff = 22000f * Mathf.Pow(650f / 22000f, Mathf.SmoothStep(0f, 1f, pauseAmount));
            for (int i = muffled.Count - 1; i >= 0; i--)
            {
                if (!muffled[i]) { muffled.RemoveAt(i); continue; }
                muffled[i].cutoffFrequency = cutoff;
            }
        }

        /// <summary>True in the split-screen view (positional sound is then not panned).</summary>
        public static bool SplitScreen => Instance && Instance.splitScreen;

        /// <summary>
        /// Distance from the nearest player to a point, or to the closest point of an area (long winds,
        /// rivers). 0 when there are no players (menus).
        /// </summary>
        public static float DistanceToNearestPlayer(Vector3 point, Collider area = null)
        {
            var a = Instance;
            if (!a) return 0f;
            a.NearestPlayerDistance(point); // refreshes the player list
            if (a.players.Count == 0) return 0f;
            float best = float.MaxValue;
            foreach (var t in a.players)
            {
                if (!t) continue;
                Vector3 target = area && area.enabled ? area.ClosestPoint(t.position) : point;
                best = Mathf.Min(best, Vector3.Distance(t.position, target));
            }
            return best;
        }

        /// <summary>Falloff 0..1 used by PlayAt (full inside <see cref="FullVolumeDistance"/>).</summary>
        public static float Falloff(float distance, float full = -1f, float silent = -1f)
        {
            if (full < 0f) full = FullVolumeDistance;
            if (silent < 0f) silent = SilentDistance;
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(full, silent, distance));
        }

        float NearestPlayerDistance(Vector3 p)
        {
            if (Time.unscaledTime - playersFoundAt > 2f || players.Exists(t => !t))
            {
                players.Clear();
                foreach (var m in FindObjectsByType<TravelerMovement>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    players.Add(m.transform);
                playersFoundAt = Time.unscaledTime;
            }
            if (players.Count == 0) return 0f; // menus, cutscenes: no falloff
            float best = float.MaxValue;
            foreach (var t in players) best = Mathf.Min(best, Vector3.Distance(t.position, p));
            return best;
        }
    }
}

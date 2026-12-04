using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyIsle
{
    /// <summary>
    /// Music for whatever scene is open, on the Music bus. Lives on the GameAudio object.
    ///  • Menu: its theme loops for as long as the menu is open.
    ///  • Play scenes: music comes in "sessions" — a couple of passes of the stage's loop, a slow fade, then
    ///    a rest of ambience only before it returns. A puzzle game is heard for a long time; silence between
    ///    sessions keeps the loop from wearing thin and lets the place's ambience carry the mood.
    ///  • Restarting the same stage keeps the music going; changing scene cross-fades.
    ///  • Stage clear: the music fades and a stinger plays (<see cref="StageClear"/>).
    /// Level follows GameAudio's ducking (stingers, puzzle solves) and the pause-menu muffle.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        public static int LoopsPerSession = 2;
        public static Vector2 RestSeconds = new Vector2(35f, 75f);
        const float FadeIn = 3f, FadeOut = 5f, CrossFade = 2f;

        enum State { Off, Playing, FadingOut, Resting }

        static MusicPlayer instance;
        AudioSource current, previous;
        string track;
        bool sessions;
        State state;
        float level, fadeOutSpeed = 1f / FadeOut, restUntil, lastTime;
        int loopsLeft;

        /// <summary>Track id the scene uses (null for none), and whether it is audible right now.</summary>
        public static string CurrentTrack => instance ? instance.track : null;
        public static bool Audible => instance && instance.current.isPlaying && instance.current.volume > 0.001f;
        /// <summary>Session fade 0..1 (before ducking / pause).</summary>
        public static float Level => instance ? instance.level : 0f;

        static string TrackFor(string scene, out bool sessions)
        {
            sessions = true;
            switch (scene)
            {
                case GameFlow.MainMenuScene: sessions = false; return "music.menu";
                // the story intro shares the menu theme, so it carries on unbroken into the menu
                case StoryIntroPlayer.SceneName: sessions = false; return "music.menu";
                case StoryIntroPlayer.EndingSceneName: sessions = false; return "music.menu";
                case GameFlow.TutorialScene: return "music.training";
                case "Stage1_FloatingForest": return "music.stage1";
                case "Stage2_AncientRuins": return "music.stage2";
                case "Stage3_CrystalSanctuary": return "music.stage3";
                default: return null;
            }
        }

        void Awake()
        {
            instance = this;
            current = NewSource("Music A");
            previous = NewSource("Music B");
        }

        AudioSource NewSource(string name)
        {
            var s = new GameObject(name).AddComponent<AudioSource>();
            s.transform.SetParent(transform, false);
            s.playOnAwake = false;
            s.loop = true;
            s.spatialBlend = 0f;
            s.volume = 0f;
            s.priority = 0; // never stolen by one-shots
            GameAudio.Route(s, AudioBus.Music);
            GameAudio.Muffle(s);
            return s;
        }

        public void EnterScene(Scene scene)
        {
            string next = TrackFor(scene.name, out bool nextSessions);
            sessions = nextSessions;
            fadeOutSpeed = 1f / FadeOut;
            restUntil = 0f;
            if (next == track && next != null)
            {
                // same place again (restart): keep the music going, or bring it back if it was resting / cleared
                if (state != State.Playing) StartSession(false);
                return;
            }
            track = next;
            // cross-fade: the old track keeps fading on "previous"
            var t = previous; previous = current; current = t;
            current.Stop();
            current.volume = 0f;
            level = 0f;
            state = State.Off;
            if (track != null) StartSession(true);
        }

        void StartSession(bool fromTop)
        {
            var sound = GameAudio.Find(track);
            var clip = sound != null ? sound.PickClip() : null;
            if (!clip) { state = State.Off; return; }
            if (current.clip != clip || !current.isPlaying)
            {
                current.clip = clip;
                GameAudio.Route(current, sound.bus);
                if (fromTop || !current.isPlaying) current.time = 0f;
                current.Play();
            }
            loopsLeft = sessions ? LoopsPerSession : int.MaxValue;
            lastTime = current.time;
            state = State.Playing;
        }

        /// <summary>Stage cleared: fade the music out quickly and play the clear (or final clear) stinger.</summary>
        public static void StageClear(bool final)
        {
            var stinger = final ? "music.final_clear" : "music.stage_clear";
            if (instance && instance.state != State.Off && instance.state != State.Resting)
            {
                instance.state = State.FadingOut;
                instance.fadeOutSpeed = 1f / 0.8f;
            }
            if (instance) instance.restUntil = float.MaxValue; // no new session until the scene changes
            var src = GameAudio.Play(stinger);
            if (src && src.clip) GameAudio.Duck(AudioBus.Ambience, 0.6f, src.clip.length * 0.7f);
        }

        void Update()
        {
            if (StoryIntroPlayer.HasSoundtrack)
            {
                current.volume = 0f;
                previous.Stop();
                return;
            }
            float dt = Time.unscaledDeltaTime;
            if (previous.isPlaying)
            {
                previous.volume = Mathf.MoveTowards(previous.volume, 0f, dt / CrossFade);
                if (previous.volume <= 0f) previous.Stop();
            }

            switch (state)
            {
                case State.Playing:
                    level = Mathf.MoveTowards(level, 1f, dt / FadeIn);
                    if (current.time + 0.5f < lastTime) loopsLeft--;            // wrapped round
                    lastTime = current.time;
                    if (sessions && loopsLeft <= 1 && current.clip && current.clip.length - current.time <= FadeOut)
                        state = State.FadingOut;
                    break;
                case State.FadingOut:
                    level = Mathf.MoveTowards(level, 0f, dt * fadeOutSpeed);
                    if (level <= 0f)
                    {
                        current.Stop();
                        fadeOutSpeed = 1f / FadeOut;
                        state = State.Resting;
                        if (restUntil != float.MaxValue) restUntil = Time.time + Random.Range(RestSeconds.x, RestSeconds.y);
                    }
                    break;
                case State.Resting:
                    // Time.time: the rest doesn't run out while the game is paused
                    if (Time.time >= restUntil && Time.timeScale > 0f) StartSession(true);
                    break;
            }

            var s = track != null ? GameAudio.Find(track) : null;
            float vol = s != null ? s.volume : 0f;
            current.volume = vol * level * GameAudio.DuckGain(AudioBus.Music) * GameAudio.PauseGain;
        }
    }
}

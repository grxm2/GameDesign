using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyIsle
{
    /// <summary>
    /// Ambience for whatever scene is open: a seamless stereo bed per place (cross-faded across scene
    /// loads, so the loading clouds never cut to silence), plus "spot" sounds scattered left and right
    /// every few seconds (birds, leaves, stones, crystal chimes), plus loops tied to the world
    /// (wind causeways, the Stage 2 sandstorm) and thunder after the Sanctuary's lightning.
    /// Everything plays on the Ambience bus. Lives on the GameAudio object.
    /// </summary>
    public class AmbiencePlayer : MonoBehaviour
    {
        struct Spot { public string id; public float weight; public Spot(string i, float w) { id = i; weight = w; } }

        class Profile
        {
            public string bed;
            public float bedLevel = 1f;
            public Spot[] spots = new Spot[0];
            public Vector2 gap = new Vector2(5f, 12f);
        }

        static Profile For(string scene)
        {
            switch (scene)
            {
                case GameFlow.MainMenuScene:
                    return new Profile { bed = "amb.bed.sky", bedLevel = 0.8f, spots = new[] { new Spot("amb.bird", 1f) }, gap = new Vector2(6f, 14f) };
                case StoryIntroPlayer.SceneName:
                case StoryIntroPlayer.EndingSceneName:
                    return new Profile { bed = "amb.bed.sky", bedLevel = 0.5f };
                case GameFlow.TutorialScene:
                    return new Profile { bed = "amb.bed.sky", spots = new[] { new Spot("amb.bird", 2f), new Spot("amb.leaves", 1f) }, gap = new Vector2(4f, 10f) };
                case "Stage1_FloatingForest":
                    return new Profile { bed = "amb.bed.forest", spots = new[] { new Spot("amb.bird", 3f), new Spot("amb.leaves", 1f) }, gap = new Vector2(2.5f, 7f) };
                case "Stage2_AncientRuins":
                    return new Profile { bed = "amb.bed.ruins", spots = new[] { new Spot("amb.knock", 1f), new Spot("amb.whistle", 1f), new Spot("amb.trickle", 1.2f) }, gap = new Vector2(5f, 11f) };
                case "Stage3_CrystalSanctuary":
                    return new Profile { bed = "amb.bed.sanctuary", spots = new[] { new Spot("amb.chime", 1f) }, gap = new Vector2(3.5f, 9f) };
                default:
                    return new Profile();
            }
        }

        const float BedFade = 2.5f;

        static AmbiencePlayer instance;
        AudioSource current, previous;
        string currentBed;
        Profile profile = new Profile();
        float nextSpot, bedFade;

        /// <summary>Bed id playing now (for tests / debugging).</summary>
        public string CurrentBed => currentBed;

        void Awake()
        {
            instance = this;
            current = NewBedSource("Ambience bed A");
            previous = NewBedSource("Ambience bed B");
        }

        AudioSource NewBedSource(string name)
        {
            var s = new GameObject(name).AddComponent<AudioSource>();
            s.transform.SetParent(transform, false);
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            GameAudio.Route(s, AudioBus.Ambience);
            GameAudio.Muffle(s);
            return s;
        }

        public void EnterScene(Scene scene)
        {
            profile = For(scene.name);
            nextSpot = Time.time + Random.Range(1.5f, 4f);
            SwitchBed(profile.bed);
            AttachWorldLoops(scene);
        }

        void SwitchBed(string id)
        {
            if (id == currentBed) return;
            currentBed = id;
            // swap: the old bed fades out on "previous" while the new one fades in on "current"
            var t = previous; previous = current; current = t;
            current.Stop();
            current.volume = 0f;
            bedFade = 0f;
            var sound = string.IsNullOrEmpty(id) ? null : GameAudio.Find(id);
            var clip = sound != null ? sound.PickClip() : null;
            if (!clip) { current.clip = null; return; }
            current.clip = clip;
            GameAudio.Route(current, sound.bus);
            current.time = Random.Range(0f, clip.length * 0.9f);
            current.Play();
        }

        void Update()
        {
            if (StoryIntroPlayer.HasSoundtrack)
            {
                current.volume = 0f;
                previous.Stop();
                return;
            }
            float step = Time.unscaledDeltaTime / BedFade;
            var sound = string.IsNullOrEmpty(currentBed) ? null : GameAudio.Find(currentBed);
            float target = sound != null ? sound.volume * profile.bedLevel * GameAudio.DuckGain(AudioBus.Ambience) * GameAudio.PauseGain : 0f;
            // the fade-in is kept apart from the target so ducking / pause react at once
            bedFade = current.clip ? Mathf.MoveTowards(bedFade, 1f, step) : 0f;
            if (current.clip) current.volume = bedFade * target;
            if (previous.isPlaying)
            {
                previous.volume = Mathf.MoveTowards(previous.volume, 0f, step);
                if (previous.volume <= 0f) previous.Stop();
            }

            // spots: only while the game runs (not paused, not mid-loading)
            if (profile.spots.Length == 0 || Time.timeScale == 0f || Time.time < nextSpot) return;
            nextSpot = Time.time + Random.Range(profile.gap.x, profile.gap.y);
            var src = GameAudio.Play(PickSpot());
            if (src) src.panStereo = Random.Range(-0.75f, 0.75f);
        }

        string PickSpot()
        {
            float total = 0f;
            foreach (var s in profile.spots) total += s.weight;
            float r = Random.value * total;
            foreach (var s in profile.spots)
            {
                if ((r -= s.weight) <= 0f) return s.id;
            }
            return profile.spots[profile.spots.Length - 1].id;
        }

        // ------------------------------------------------------------------ world loops

        static void AttachWorldLoops(Scene scene)
        {
            if (!GameFlow.IsPlayScene(scene.name)) return;
            var storms = FindObjectsByType<RuinsSandstorm>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var headwinds = new System.Collections.Generic.HashSet<WindStream>();
            foreach (var s in storms)
            {
                if (s.headwind) headwinds.Add(s.headwind);
                var storm = s;
                if (!s.GetComponent<LoopEmitter>())
                    LoopEmitter.Attach(s.gameObject, "amb.loop.sandstorm", s.headwind ? s.headwind.GetComponent<Collider>() : null,
                        () => storm && storm.isActiveAndEnabled && storm.Blowing, 8f, 40f);
            }
            foreach (var w in FindObjectsByType<WindStream>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (headwinds.Contains(w) || w.GetComponent<LoopEmitter>()) continue;
                var wind = w;
                LoopEmitter.Attach(w.gameObject, "amb.loop.wind", w.GetComponent<Collider>(),
                    () => wind && wind.isActiveAndEnabled, 5f, 28f);
            }
        }

        // ------------------------------------------------------------------ thunder

        /// <summary>Called by LightningStorm: thunder follows the flash after a distance delay.</summary>
        public static void Thunder(float strength)
        {
            if (instance && instance.isActiveAndEnabled) instance.StartCoroutine(instance.ThunderAfter(strength));
        }

        IEnumerator ThunderAfter(float strength)
        {
            yield return new WaitForSeconds(Random.Range(0.5f, 2.2f));
            var src = GameAudio.Play("amb.thunder", strength);
            if (src) src.panStereo = Random.Range(-0.5f, 0.5f);
        }
    }
}

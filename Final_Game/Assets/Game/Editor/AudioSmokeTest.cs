using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Play-mode check of the audio system: main menu (mixer, sliders, routing, sound bank), then
    /// Stage 1 (players get CharacterAudio, surfaces resolve, ability changes make their sounds).
    /// Menu: Tools > Puzzle Game > Audio > Run audio smoke test.
    /// Batch: Unity -batchmode -projectPath Final_Game -executeMethod SkyIsle.EditorTools.AudioSmokeTest.Run
    /// Open editor without clicking: write "build+test" (or "test") to Final_Game/Temp/AudioTask.txt.
    /// Writes Reports/Audio/SmokeTest.md; batch exits 0 (all pass) or 1.
    /// </summary>
    [InitializeOnLoad]
    public static class AudioSmokeTest
    {
        const string Key = "SkyIsle.AudioSmokeTest";
        const string TaskFile = "Temp/AudioTask.txt";

        static readonly string[] Phase2Ids =
        {
            "step.grass", "step.stone", "step.wood", "step.sand", "step.crystal", "jump", "land",
            "ability.grow", "ability.shrink", "ability.heavy", "ability.light", "ability.normal", "ability.blocked",
            "plate.down", "plate.up", "puzzle.solve", "ui.hover",
            "button.down.s", "button.down.m", "button.down.l", "button.up.s", "button.up.m", "button.up.l", "button.nudge",
            // phase 3 ambience
            "amb.bird", "amb.leaves", "amb.knock", "amb.whistle", "amb.trickle", "amb.chime", "amb.thunder",
            "amb.bed.forest", "amb.bed.ruins", "amb.bed.sanctuary", "amb.bed.sky", "amb.loop.wind", "amb.loop.sandstorm",
            // every puzzle moment's own sound
            "ui.click", "pickup", "door.unlock", "door.rumble", "door.thud", "vine.launch", "vine.grow", "vine.pop",
            "wake.launch", "wake.rumble", "wake.whoosh", "glyph.reader", "glyph.right", "glyph.wrong", "mirror.turn",
            "mushroom.slam", "sand.pump", "glass.shatter", "glass.assemble", "glass.ready", "bridge.harden", "segment.form",
            "stone.roll", "sunseal.winch", "sunseal.knock", "sunseal.ignite", "sunseal.turn", "stair.beacon", "stair.assemble", "stair.settle",
            // phase 4 music
            "music.menu", "music.training", "music.stage1", "music.stage2", "music.stage3",
        };

        static int frames, step;
        static float musicBefore;
        static readonly List<string> lines = new List<string>();
        static int fails;
        static readonly Dictionary<AudioBus, float> saved = new Dictionary<AudioBus, float>();

        static AudioSmokeTest()
        {
            if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += ReturnToScene;
            EditorApplication.delayCall += RunRequestedTask;
        }

        /// <summary>Lets a script outside Unity ask the open editor to build and/or test (one shot).</summary>
        static void RunRequestedTask()
        {
            if (!System.IO.File.Exists(TaskFile) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            string task = System.IO.File.ReadAllText(TaskFile).Trim();
            System.IO.File.Delete(TaskFile);
            Debug.Log("[AudioSmokeTest] Requested task: " + task);
            if (task.Contains("sfx")) AudioSetup.RegenerateSfx();
            if (task.Contains("music")) AudioSetup.RegenerateMusic();
            if (task.Contains("build")) AudioSetup.BuildAll();
            if (task.Contains("level")) AudioLoudness.Run(true);
            if (task.Contains("test")) Run();
        }

        static void ReturnToScene(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || SessionState.GetBool(Key, false)) return;
            string back = SessionState.GetString(Key + ".Return", "");
            if (string.IsNullOrEmpty(back)) return;
            SessionState.EraseString(Key + ".Return");
            EditorSceneManager.OpenScene(back);
        }

        [MenuItem("Tools/Puzzle Game/Audio/Run audio smoke test", priority = 70)]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[AudioSmokeTest] Stop Play mode first."); return; }
            if (!Application.isBatchMode)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                SessionState.SetString(Key + ".Return", EditorSceneManager.GetActiveScene().path);
            }
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.MainMenuScene), OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            frames = 0;
            step = 0;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Check(bool ok, string what)
        {
            lines.Add((ok ? "- [x] " : "- [ ] **FAIL** ") + what);
            if (!ok) fails++;
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            frames++;
            try
            {
                if (step == 0 && frames >= 40)
                {
                    lines.Clear(); fails = 0; saved.Clear();
                    foreach (AudioBus b in System.Enum.GetValues(typeof(AudioBus))) saved[b] = GameAudio.GetVolume(b);
                    lines.Add("## Main menu");
                    MenuChecks();
                    lines.Add("");
                    lines.Add("## Stage 1");
                    SceneManager.LoadScene(GameFlow.StageScenes[0]);
                    step = 1; frames = 0;
                    return;
                }
                if (step == 1 && frames >= 240)
                {
                    StageChecks();
                    BedCheck("amb.bed.forest");
                    MusicCheck("music.stage1");
                    musicBefore = MusicSource() ? MusicSource().volume : 0f;
                    Check(GameHUD.Instance, "Stage 1 has its HUD (pause menu)");
                    if (GameHUD.Instance) GameHUD.Instance.Pause();
                    step = 11; frames = 0;
                    return;
                }
                if (step == 11 && frames >= 45)
                {
                    var src = MusicSource();
                    var lp = src ? src.GetComponent<AudioLowPassFilter>() : null;
                    Check(GameAudio.PauseAmount > 0.95f && lp && lp.cutoffFrequency < 1500f && src.volume < musicBefore,
                        $"pause menu muffles the music (cutoff {(lp ? lp.cutoffFrequency : 0f):0} Hz, volume {musicBefore:0.00} → {(src ? src.volume : 0f):0.00})");
                    if (GameHUD.Instance) GameHUD.Instance.Resume();
                    GameAudio.Play("puzzle.solve");
                    step = 12; frames = 0;
                    return;
                }
                if (step == 12 && frames >= 15)
                {
                    Check(GameAudio.DuckGain(AudioBus.Music) < 0.75f, $"puzzle.solve ducks the music (gain {GameAudio.DuckGain(AudioBus.Music):0.00})");
                    lines.Add("");
                    lines.Add("## Stage 2");
                    SceneManager.LoadScene(GameFlow.StageScenes[1]);
                    step = 2; frames = 0;
                    return;
                }
                if (step == 2 && frames >= 240)
                {
                    BedCheck("amb.bed.ruins");
                    MusicCheck("music.stage2");
                    var storm = Object.FindAnyObjectByType<RuinsSandstorm>();
                    Check(!storm || storm.GetComponent<LoopEmitter>(), storm ? "sandstorm got its looping sound emitter" : "no sandstorm in Stage 2 (skipped)");
                    int winds = 0, windLoops = 0;
                    foreach (var w in Object.FindObjectsByType<WindStream>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    {
                        winds++;
                        if (w.GetComponent<LoopEmitter>() || (storm && storm.headwind == w)) windLoops++;
                    }
                    Check(winds == windLoops, $"every wind causeway has a wind loop ({windLoops}/{winds})");
                    lines.Add("");
                    lines.Add("## Stage 3");
                    SceneManager.LoadScene(GameFlow.StageScenes[2]);
                    step = 3; frames = 0;
                    return;
                }
                if (step == 3 && frames >= 240)
                {
                    BedCheck("amb.bed.sanctuary");
                    MusicCheck("music.stage3");
                    var lightning = Object.FindAnyObjectByType<LightningStorm>();
                    Check(lightning, "Sanctuary has its lightning storm");
                    if (lightning) lightning.Strike();
                    step = 4; frames = 0;
                    return;
                }
                if (step == 4)
                {
                    // thunder lands 0.5-2.2 s after the flash: listen over a window, not on one frame
                    bool heard = Playing("AMB_Thunder_1") || Playing("AMB_Thunder_2") || Playing("AMB_Thunder_3");
                    if (heard || frames >= 900)
                    {
                        Check(heard, $"thunder rolls in after a lightning strike (after {frames} frames)");
                        MusicPlayer.StageClear(false);
                        step = 5; frames = 0;
                    }
                    return;
                }
                if (step == 5 && frames >= 60)
                {
                    Check(Playing("MUS_Stinger_StageClear"), "stage clear plays its stinger on the Music bus");
                    Check(MusicPlayer.Level < 0.9f, $"stage clear fades the stage music out (level {MusicPlayer.Level:0.00})");
                    Finish();
                }
            }
            catch (System.Exception e)
            {
                Check(false, "exception: " + e.Message);
                Debug.LogException(e);
                Finish();
            }
        }

        static void MenuChecks()
        {
            Check(Object.FindAnyObjectByType<GameAudio>() != null, "GameAudio booted itself and survives into the menu");
            foreach (AudioBus b in System.Enum.GetValues(typeof(AudioBus)))
                Check(GameAudio.Group(b) && GameAudio.Group(b).name == b.ToString(), $"mixer group {b} found");

            var mixer = GameAudio.Group(AudioBus.Master) ? GameAudio.Group(AudioBus.Master).audioMixer : null;
            GameAudio.SetVolume(AudioBus.SFX, 0.5f);
            float db = 0f;
            bool got = mixer && mixer.GetFloat("SFXVolume", out db);
            Check(got && Mathf.Abs(db - (-12.04f)) < 0.1f, $"SFX slider 0.5 → SFXVolume {db:0.00} dB (expect -12.04)");
            GameAudio.SetVolume(AudioBus.Music, 0f);
            got = mixer && mixer.GetFloat("MusicVolume", out db);
            Check(got && db <= -79.9f, $"Music slider 0 → {db:0.0} dB (silent)");

            var menu = Object.FindAnyObjectByType<MainMenuController>();
            Check(menu && menu.volumeSlider && menu.musicSlider && menu.effectsSlider, "settings panel has Volume / Music / Effects sliders");
            if (menu && menu.musicSlider && menu.effectsSlider && menu.volumeSlider)
            {
                // as if dragged: UI → GameSettings → GameAudio mixer
                menu.musicSlider.value = 0.3f;
                Check(Mathf.Abs(GameAudio.GetVolume(AudioBus.Music) - 0.3f) < 0.001f, "Music slider drives the Music bus");
                menu.effectsSlider.value = 0.4f;
                got = mixer && mixer.GetFloat("SFXVolume", out db);
                Check(got && Mathf.Abs(db - GameAudio.LinearToDb(0.4f)) < 0.1f, $"Effects slider drives the SFX bus ({db:0.0} dB)");
                menu.volumeSlider.value = 0.8f;
                Check(Mathf.Approximately(AudioListener.volume, 1f) && mixer.GetFloat("MasterVolume", out db) && Mathf.Abs(db - GameAudio.LinearToDb(0.8f)) < 0.1f,
                    "Volume slider drives the Master bus (AudioListener.volume left at 1)");
            }

            var click = menu ? GameAudio.Play(menu.clickClip, 0.6f, AudioBus.UI) : null;
            Check(click && click.outputAudioMixerGroup && click.outputAudioMixerGroup.name == "UI", "menu click plays through the UI group");
            var thud = GameAudio.Play("stage.clear", 0.01f);
            Check(thud && thud.clip && thud.clip.name == "SFX_StageClear" && thud.outputAudioMixerGroup.name == "SFX", "SoundBank id 'stage.clear' plays through SFX");

            // phase 2 sounds: every id is in the bank and plays
            var missing = new List<string>();
            AudioSource hover = null;
            foreach (var id in Phase2Ids)
            {
                var src = GameAudio.Play(id, 0.01f);
                if (!src || !src.clip) missing.Add(id);
                if (id == "ui.hover") hover = src;
            }
            BedCheck("amb.bed.sky");
            MusicCheck("music.menu");
            ImportChecks();
            LoudnessCheck();
            Check(missing.Count == 0, $"all {Phase2Ids.Length} phase-2/3/4 sounds are in the SoundBank and play" + (missing.Count > 0 ? " — missing: " + string.Join(", ", missing) : ""));
            Check(hover && hover.outputAudioMixerGroup && hover.outputAudioMixerGroup.name == "UI", "ui.hover plays through the UI group");
            Check(GameAudio.Play("ui.hover", 0.01f) == null, "cooldown: a second ui.hover straight after is skipped");

            int unrouted = 0;
            foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!s.outputAudioMixerGroup) unrouted++;
            Check(unrouted == 0, $"every AudioSource in the menu is routed to a mixer group ({unrouted} unrouted)");

            // surface names used by the stage builders
            var probe = new GameObject("probe").transform;
            (string name, CharacterAudio.Surface? want)[] cases =
            {
                ("Plank", CharacterAudio.Surface.Wood), ("RopeBridge", CharacterAudio.Surface.Wood),
                ("Settled_Flagstones", CharacterAudio.Surface.Stone), ("Path", CharacterAudio.Surface.Stone),
                ("Rune_Stones", CharacterAudio.Surface.Stone), ("Sand_Drift", CharacterAudio.Surface.Sand),
                ("LightBridge", CharacterAudio.Surface.Crystal), ("StarBridge", CharacterAudio.Surface.Crystal),
                ("Terrain", null), ("Isle_Hub_L", null),
            };
            var wrong = new List<string>();
            foreach (var c in cases)
            {
                probe.name = c.name;
                var got2 = CharacterAudio.ByName(probe);
                if (got2 != c.want) wrong.Add($"{c.name}→{(got2.HasValue ? got2.Value.ToString() : "colour")}");
            }
            Object.Destroy(probe.gameObject);
            Check(wrong.Count == 0, "surface names classify as expected (plank=wood, flagstones=stone, sand, light bridge=crystal, terrain=by colour)" + (wrong.Count > 0 ? " — wrong: " + string.Join(", ", wrong) : ""));
        }

        static void StageChecks()
        {
            var players = Object.FindObjectsByType<TravelerMovement>(FindObjectsSortMode.None);
            Check(players.Length >= 2, $"Stage 1 has both players ({players.Length})");
            int withAudio = 0;
            var surfaces = new List<string>();
            foreach (var p in players)
            {
                var ca = p.GetComponent<CharacterAudio>();
                if (!ca) continue;
                withAudio++;
                surfaces.Add($"{p.name}: {ca.ProbeSurface()}");
            }
            Check(players.Length > 0 && withAudio == players.Length, $"every player got CharacterAudio ({withAudio}/{players.Length})");
            lines.Add("  - standing on: " + string.Join(", ", surfaces));

            PlayerAbility ember = null;
            foreach (var p in players)
            {
                var a = p.GetComponent<PlayerAbility>();
                if (a && a.kind == AbilityKind.Height) ember = a;
            }
            Check(ember, "found Ember (Height ability)");
            if (ember)
            {
                int before = ember.level;
                bool changed = ember.SetLevel(0); // shrink always has room
                Check(changed && Playing("SFX_Ability_Shrink"), "Ember shrinking plays ability.shrink");
                ember.SetLevel(before);
            }
        }

        static void BedCheck(string expect)
        {
            var amb = Object.FindAnyObjectByType<AmbiencePlayer>();
            bool bedPlaying = false;
            if (amb)
                foreach (var s in amb.GetComponentsInChildren<AudioSource>())
                    if (s.isPlaying && s.loop && s.volume > 0.01f && s.outputAudioMixerGroup && s.outputAudioMixerGroup.name == "Ambience") bedPlaying = true;
            Check(amb && amb.CurrentBed == expect && bedPlaying, $"ambience bed '{expect}' is playing on the Ambience bus (now: {(amb ? amb.CurrentBed : "none")})");
        }

        static AudioSource MusicSource()
        {
            var mp = Object.FindAnyObjectByType<MusicPlayer>();
            if (!mp) return null;
            foreach (var s in mp.GetComponentsInChildren<AudioSource>())
                if (s.isPlaying && s.loop && s.outputAudioMixerGroup && s.outputAudioMixerGroup.name == "Music") return s;
            return null;
        }

        static void MusicCheck(string expect)
        {
            var s = MusicSource();
            bool ok = MusicPlayer.CurrentTrack == expect && s && s.volume > 0.001f && s.outputAudioMixerGroup && s.outputAudioMixerGroup.name == "Music";
            Check(ok, $"music '{expect}' is playing on the Music bus (now: {MusicPlayer.CurrentTrack ?? "none"}, {(s && s.clip ? s.clip.name : "silent")})");
        }

        static void ImportChecks()
        {
            const string A = "Assets/Game/Audio/";
            AudioImporterSampleSettings Get(string p) => AssetImporter.GetAtPath(A + p) is AudioImporter i ? i.defaultSampleSettings : default;
            var music = Get("Music/MUS_Stage1_Forest.wav");
            Check(music.loadType == AudioClipLoadType.Streaming && music.compressionFormat == AudioCompressionFormat.Vorbis, $"music streams from disk (Vorbis) — {music.loadType}");
            var step = Get("Generated/SFX_Step_Grass_1.wav");
            Check(step.loadType == AudioClipLoadType.DecompressOnLoad && step.compressionFormat == AudioCompressionFormat.ADPCM, $"footsteps decompress on load (ADPCM) — {step.loadType}/{step.compressionFormat}");
            var bed = Get("Ambience/AMB_Bed_Forest.wav");
            Check(bed.loadType == AudioClipLoadType.CompressedInMemory && bed.compressionFormat == AudioCompressionFormat.Vorbis, $"ambience beds stay compressed in memory (Vorbis) — {bed.loadType}");
            var off = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Game/Audio" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(p) is AudioImporter imp && !AudioImportPolicy.Matches(imp, p)) off.Add(System.IO.Path.GetFileName(p));
            }
            Check(off.Count == 0, $"every clip follows the import policy ({off.Count} off{(off.Count > 0 ? ": " + string.Join(", ", off.GetRange(0, Mathf.Min(5, off.Count))) : "")})");
        }

        static void LoudnessCheck()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(AudioSetup.BankAsset);
            var off = new List<string>();
            int measured = 0;
            foreach (var s in bank.sounds)
            {
                var target = AudioLoudness.Target(s.id);
                if (!target.HasValue || s.clips == null) continue;
                double power = 0; int n = 0;
                foreach (var c in s.clips) { var l = AudioLoudness.ClipLevel(c); if (l.HasValue) { power += System.Math.Pow(10, l.Value / 10.0); n++; } }
                if (n == 0) continue;
                measured++;
                float result = (float)(10.0 * System.Math.Log10(power / n)) + 20f * Mathf.Log10(Mathf.Max(0.0001f, s.volume));
                if (Mathf.Abs(result - target.Value) > 1.5f && s.volume < 0.999f) off.Add($"{s.id} {result:0.0}/{target.Value:0}");
            }
            Check(measured > 40 && off.Count == 0, $"loudness: {measured} sounds sit on their targets (±1.5 dB){(off.Count > 0 ? " — off: " + string.Join(", ", off) : "")}");
        }

        static bool Playing(string clipName)
        {
            var root = Object.FindAnyObjectByType<GameAudio>();
            if (!root) return false;
            foreach (var s in root.GetComponentsInChildren<AudioSource>())
                if (s.isPlaying && s.clip && s.clip.name == clipName) return true;
            return false;
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(Key);
            foreach (var kv in saved) GameAudio.SetVolume(kv.Key, kv.Value);
            PlayerPrefs.Save();

            string dir = System.IO.Path.GetFullPath("Reports/Audio");
            System.IO.Directory.CreateDirectory(dir);
            int checks = 0;
            foreach (var l in lines) if (l.StartsWith("- [")) checks++;
            string report = "# Audio smoke test\n\n" + string.Join("\n", lines) + $"\n\n{checks - fails}/{checks} passed\n";
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "SmokeTest.md"), report);
            Debug.Log("[AudioSmokeTest]\n" + report);

            if (Application.isBatchMode) EditorApplication.Exit(fails == 0 ? 0 : 1);
            else EditorApplication.ExitPlaymode(); // ReturnToScene reopens the user's scene once edit mode is back
        }
    }
}

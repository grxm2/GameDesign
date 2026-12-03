using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Batch play-mode check of the audio system on the main menu:
    /// Unity -batchmode -projectPath Final_Game -executeMethod SkyIsle.EditorTools.AudioSmokeTest.Run
    /// Writes Reports/Audio/SmokeTest.md and exits 0 (all pass) or 1.
    /// </summary>
    [InitializeOnLoad]
    public static class AudioSmokeTest
    {
        const string Key = "SkyIsle.AudioSmokeTest";
        static int frames;

        static AudioSmokeTest()
        {
            if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += ReturnToScene;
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
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || ++frames < 40) return;
            EditorApplication.update -= Tick;
            SessionState.EraseBool(Key);

            var lines = new List<string>();
            int fails = 0;
            void Check(bool ok, string what)
            {
                lines.Add((ok ? "- [x] " : "- [ ] **FAIL** ") + what);
                if (!ok) fails++;
            }

            var saved = new Dictionary<AudioBus, float>();
            foreach (AudioBus b in System.Enum.GetValues(typeof(AudioBus))) saved[b] = GameAudio.GetVolume(b);
            try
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
                var thud = GameAudio.Play("door.thud");
                Check(thud && thud.clip && thud.clip.name == "SFX_DoorThud" && thud.outputAudioMixerGroup.name == "SFX", "SoundBank id 'door.thud' plays through SFX");
                var at = GameAudio.PlayAt("pickup", new Vector3(5, 0, 5));
                Check(at != null, "PlayAt with no players in the scene plays at full level");

                int unrouted = 0;
                foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (!s.outputAudioMixerGroup) unrouted++;
                Check(unrouted == 0, $"every AudioSource in the menu is routed to a mixer group ({unrouted} unrouted)");
            }
            catch (System.Exception e)
            {
                Check(false, "exception: " + e.Message);
                Debug.LogException(e);
            }
            finally
            {
                foreach (var kv in saved) GameAudio.SetVolume(kv.Key, kv.Value);
                PlayerPrefs.Save();
            }

            string dir = System.IO.Path.GetFullPath("Reports/Audio");
            System.IO.Directory.CreateDirectory(dir);
            string report = "# Audio smoke test\n\n" + string.Join("\n", lines) + $"\n\n{lines.Count - fails}/{lines.Count} passed\n";
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "SmokeTest.md"), report);
            Debug.Log("[AudioSmokeTest]\n" + report);

            if (Application.isBatchMode) EditorApplication.Exit(fails == 0 ? 0 : 1);
            else
            {
                EditorApplication.ExitPlaymode(); // ReturnToScene reopens the user's scene once edit mode is back
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Tools > Puzzle Game > Audio > Build audio system:
    ///  • Resources/Audio/GameMixer.mixer — Master → Music, Ambience, SFX → UI, each with an exposed
    ///    "&lt;Bus&gt;Volume" parameter that GameAudio drives from the settings sliders;
    ///  • Resources/Audio/SoundBank.asset — named sounds (existing clips are kept, new defaults added).
    /// Unity has no public API to create a mixer, so the mixer is made through the editor's own
    /// (internal) AudioMixerController, the same code as Create > Audio Mixer.
    /// </summary>
    public static class AudioSetup
    {
        public const string Dir = AssetIO.Root + "/Resources/Audio";
        public const string MixerAsset = Dir + "/GameMixer.mixer";
        public const string BankAsset = Dir + "/SoundBank.asset";
        const string ClipDir = AssetIO.Root + "/Audio";

        // bus → parent bus (Master has none)
        static readonly (AudioBus bus, AudioBus parent)[] Layout =
        {
            (AudioBus.Music, AudioBus.Master),
            (AudioBus.Ambience, AudioBus.Master),
            (AudioBus.SFX, AudioBus.Master),
            (AudioBus.UI, AudioBus.SFX),
        };

        // The settings sliders belong to the UI (UISkin / MainMenuController → GameSettings → GameAudio);
        // this builder only makes the audio assets.
        [MenuItem("Tools/Puzzle Game/Audio/Build audio system (mixer + sound bank)", priority = 60)]
        public static void BuildAll()
        {
            BuildMixer(false);
            BuildBank();
            Debug.Log("[AudioSetup] Audio system built: " + MixerAsset + ", " + BankAsset + ".");
        }

        [MenuItem("Tools/Puzzle Game/Audio/Rebuild mixer from scratch", priority = 61)]
        public static void RebuildMixer() => BuildMixer(true);

        public static void RebuildMixerBatch()
        {
            try { BuildMixer(true); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void BatchBuild()
        {
            try { BuildAll(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        // ------------------------------------------------------------------ mixer

        static bool MixerComplete(AudioMixer mixer)
        {
            if (!mixer) return false;
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
            {
                bool found = false;
                foreach (var g in mixer.FindMatchingGroups(bus.ToString())) found |= g.name == bus.ToString();
                if (!found || !mixer.GetFloat(bus + "Volume", out _)) return false;
            }
            return true;
        }

        public static AudioMixer BuildMixer(bool force)
        {
            EnsureFolder(Dir);
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerAsset);
            if (!force && MixerComplete(existing))
            {
                Debug.Log("[AudioSetup] Mixer already complete, kept (use 'Rebuild mixer from scratch' to reset it).");
                return existing;
            }
            if (existing) AssetDatabase.DeleteAsset(MixerAsset);

            var asm = typeof(Editor).Assembly;
            Type ctlType = Need(asm.GetType("UnityEditor.Audio.AudioMixerController"), "AudioMixerController");
            Type grpType = Need(asm.GetType("UnityEditor.Audio.AudioMixerGroupController"), "AudioMixerGroupController");
            Type pathType = Need(asm.GetType("UnityEditor.Audio.AudioGroupParameterPath"), "AudioGroupParameterPath");
            const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

            var create = Need(ctlType.GetMethod("CreateMixerControllerAtPath", Any, null, new[] { typeof(string) }, null), "CreateMixerControllerAtPath");
            var ctl = create.Invoke(null, new object[] { MixerAsset });
            var master = Need(ctlType.GetProperty("masterGroup", Any), "masterGroup").GetValue(ctl);

            var createGroup = Need(ctlType.GetMethod("CreateNewGroup", Any, null, new[] { typeof(string), typeof(bool) }, null), "CreateNewGroup");
            var addChild = Need(ctlType.GetMethod("AddChildToParent", Any, null, new[] { grpType, grpType }, null), "AddChildToParent");
            var volGuid = Need(grpType.GetMethod("GetGUIDForVolume", Any, null, Type.EmptyTypes, null), "GetGUIDForVolume");
            var addExposed = Need(ctlType.GetMethods(Any), "AddExposedParameter");
            var exposedProp = Need(ctlType.GetProperty("exposedParameters", Any), "exposedParameters");

            var groups = new Dictionary<AudioBus, object> { [AudioBus.Master] = master };
            foreach (var (bus, parent) in Layout)
            {
                var g = createGroup.Invoke(ctl, new object[] { bus.ToString(), false });
                addChild.Invoke(ctl, new[] { g, groups[parent] });
                groups[bus] = g;
            }

            foreach (var kv in groups)
            {
                var guid = volGuid.Invoke(kv.Value, null);
                var path = Activator.CreateInstance(pathType, kv.Value, guid);
                addExposed.Invoke(ctl, new[] { path });
                Rename(exposedProp, ctl, guid, kv.Key + "Volume");
            }
            ctlType.GetMethod("OnChangedExposedParameter", Any)?.Invoke(ctl, null);

            EditorUtility.SetDirty((UnityEngine.Object)ctl);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerAsset, ImportAssetOptions.ForceUpdate);
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerAsset);

            if (WriteDefaultView()) mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerAsset);
            if (!MixerComplete(mixer)) throw new InvalidOperationException("[AudioSetup] Mixer was created but its groups / exposed volumes are incomplete.");
            Debug.Log("[AudioSetup] Mixer built: Master → Music, Ambience, SFX → UI.");
            return mixer;
        }

        /// <summary>
        /// A mixer made from code has no group view, so the Audio Mixer window would list no groups.
        /// Write one view ("View") that shows every group. Cosmetic: routing works either way.
        /// </summary>
        static bool WriteDefaultView()
        {
            string file = System.IO.Path.GetFullPath(MixerAsset);
            string text = System.IO.File.ReadAllText(file);
            const string Empty = "m_AudioMixerGroupViews: []";
            if (!text.Contains(Empty)) return false;
            var sb = new System.Text.StringBuilder("m_AudioMixerGroupViews:\n  - guids:\n");
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, @"m_GroupID: ([0-9a-f]{32})"))
                sb.Append("    - ").Append(m.Groups[1].Value).Append('\n');
            sb.Append("    name: View");
            System.IO.File.WriteAllText(file, text.Replace(Empty, sb.ToString()));
            AssetDatabase.ImportAsset(MixerAsset, ImportAssetOptions.ForceUpdate);
            return true;
        }

        static MethodInfo Need(MethodInfo[] methods, string name)
        {
            foreach (var m in methods)
                if (m.Name == name && m.GetParameters().Length == 1) return m;
            throw new MissingMemberException("Unity editor API changed: " + name + " not found.");
        }

        static T Need<T>(T member, string name) where T : class
        {
            if (member == null) throw new MissingMemberException("Unity editor API changed: " + name + " not found.");
            return member;
        }

        /// <summary>Exposed parameters are a struct array {guid, name}: find ours and give it a readable name.</summary>
        static void Rename(PropertyInfo exposedProp, object ctl, object guid, string name)
        {
            var arr = (Array)exposedProp.GetValue(ctl);
            var elType = arr.GetType().GetElementType();
            var guidField = elType.GetField("guid");
            var nameField = elType.GetField("name");
            for (int i = 0; i < arr.Length; i++)
            {
                object boxed = arr.GetValue(i);
                if (!guidField.GetValue(boxed).Equals(guid)) continue;
                nameField.SetValue(boxed, name);
                arr.SetValue(boxed, i);
                exposedProp.SetValue(ctl, arr);
                return;
            }
            throw new InvalidOperationException("[AudioSetup] Exposed parameter for " + name + " not found after adding it.");
        }

        // ------------------------------------------------------------------ sound bank

        /// <summary>Default named sounds. Entries already in the bank keep their tuned values.</summary>
        static readonly (string id, string file, AudioBus bus, float vol, float pitchJitter, float cooldown)[] Defaults =
        {
            ("ui.click",     "SFX_Click",      AudioBus.UI,  0.6f,  0.04f, 0.03f),
            ("stage.clear",  "SFX_StageClear", AudioBus.SFX, 0.9f,  0f,    0.5f),
            ("pickup",       "SFX_Pickup",     AudioBus.SFX, 0.8f,  0.06f, 0.05f),
            ("door.unlock",  "SFX_DoorUnlock", AudioBus.SFX, 0.85f, 0.03f, 0.2f),
            ("door.rumble",  "SFX_DoorRumble", AudioBus.SFX, 0.8f,  0.05f, 0.2f),
            ("door.thud",    "SFX_DoorThud",   AudioBus.SFX, 0.6f,  0.08f, 0.06f),
            ("vine.grow",    "SFX_VineGrow",   AudioBus.SFX, 0.85f, 0.05f, 0.2f),
        };

        public static SoundBank BuildBank()
        {
            EnsureFolder(Dir);
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankAsset);
            if (!bank)
            {
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, BankAsset);
            }
            int added = 0;
            foreach (var d in Defaults)
            {
                if (bank.sounds.Exists(s => s.id == d.id)) continue;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClipDir + "/" + d.file + ".wav");
                if (!clip) { Debug.LogWarning("[AudioSetup] Missing clip " + d.file); continue; }
                bank.sounds.Add(new SoundBank.Sound
                {
                    id = d.id, clips = new[] { clip }, bus = d.bus, volume = d.vol,
                    pitchJitter = d.pitchJitter, volumeJitter = 0.05f, cooldown = d.cooldown,
                });
                added++;
            }
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AudioSetup] Sound bank: {bank.sounds.Count} sounds ({added} new).");
            return bank;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}

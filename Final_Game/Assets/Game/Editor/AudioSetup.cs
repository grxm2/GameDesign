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
            AudioImportPolicy.ApplyAll();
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
            ("stage.clear",  "SFX_StageClear", AudioBus.SFX, 0.9f,  0f,    0.5f),
        };

        /// <summary>
        /// Phase 2 sounds made by <see cref="SfxSynth"/>: id, file stem, bus, volume, pitch spread,
        /// cooldown, number of variations (picked at random) and the generator.
        /// </summary>
        static readonly (string id, string file, AudioBus bus, float vol, float pitchJitter, float cooldown, int variants, Func<int, float[]> make)[] Generated =
        {
            ("step.grass",     "SFX_Step_Grass",   AudioBus.SFX, 0.32f, 0.08f, 0.06f, 4, SfxSynth.StepGrass),
            ("step.stone",     "SFX_Step_Stone",   AudioBus.SFX, 0.30f, 0.08f, 0.06f, 4, SfxSynth.StepStone),
            ("step.wood",      "SFX_Step_Wood",    AudioBus.SFX, 0.34f, 0.07f, 0.06f, 4, SfxSynth.StepWood),
            ("step.sand",      "SFX_Step_Sand",    AudioBus.SFX, 0.34f, 0.08f, 0.06f, 4, SfxSynth.StepSand),
            ("step.crystal",   "SFX_Step_Crystal", AudioBus.SFX, 0.26f, 0.05f, 0.06f, 4, SfxSynth.StepCrystal),
            ("jump",           "SFX_Jump",         AudioBus.SFX, 0.45f, 0.06f, 0.10f, 3, SfxSynth.Jump),
            ("land",           "SFX_Land",         AudioBus.SFX, 0.55f, 0.06f, 0.10f, 3, SfxSynth.Land),
            ("ability.grow",   "SFX_Ability_Grow",   AudioBus.SFX, 0.6f, 0.02f, 0.1f, 1, _ => SfxSynth.Size(true)),
            ("ability.shrink", "SFX_Ability_Shrink", AudioBus.SFX, 0.6f, 0.02f, 0.1f, 1, _ => SfxSynth.Size(false)),
            ("ability.heavy",  "SFX_Ability_Heavy",  AudioBus.SFX, 0.7f, 0.02f, 0.1f, 1, _ => SfxSynth.Heavy()),
            ("ability.light",  "SFX_Ability_Light",  AudioBus.SFX, 0.6f, 0.02f, 0.1f, 1, _ => SfxSynth.Light()),
            ("ability.normal", "SFX_Ability_Normal", AudioBus.SFX, 0.5f, 0.04f, 0.1f, 1, _ => SfxSynth.Normal()),
            ("ability.blocked","SFX_Ability_Blocked",AudioBus.SFX, 0.5f, 0.03f, 0.4f, 1, _ => SfxSynth.Blocked()),
            ("plate.down",     "SFX_Plate_Down",   AudioBus.SFX, 0.7f, 0.05f, 0.08f, 1, _ => SfxSynth.Plate(true)),
            ("plate.up",       "SFX_Plate_Up",     AudioBus.SFX, 0.5f, 0.05f, 0.08f, 1, _ => SfxSynth.Plate(false)),
            // lava-stone floor buttons (FloorButtonKit / StoneButton): s switch, m plate, l heavy plate
            ("button.down.s",  "SFX_Button_Down_S", AudioBus.SFX, 0.55f, 0.04f, 0.1f, 3, v => SfxSynth.StoneButton(0, true, v)),
            ("button.down.m",  "SFX_Button_Down_M", AudioBus.SFX, 0.65f, 0.04f, 0.1f, 3, v => SfxSynth.StoneButton(1, true, v)),
            ("button.down.l",  "SFX_Button_Down_L", AudioBus.SFX, 0.75f, 0.04f, 0.1f, 3, v => SfxSynth.StoneButton(2, true, v)),
            ("button.up.s",    "SFX_Button_Up_S",   AudioBus.SFX, 0.42f, 0.04f, 0.1f, 3, v => SfxSynth.StoneButton(0, false, v)),
            ("button.up.m",    "SFX_Button_Up_M",   AudioBus.SFX, 0.5f,  0.04f, 0.1f, 3, v => SfxSynth.StoneButton(1, false, v)),
            ("button.up.l",    "SFX_Button_Up_L",   AudioBus.SFX, 0.55f, 0.04f, 0.1f, 3, v => SfxSynth.StoneButton(2, false, v)),
            ("button.nudge",   "SFX_Button_Nudge",  AudioBus.SFX, 0.4f,  0.06f, 0.6f, 3, SfxSynth.StoneButtonNudge),
            // a kid's feet on the hot stone (FootGlow): touch sizzle, ember crackle when the button seats
            ("foot.sizzle",    "SFX_Foot_Sizzle",   AudioBus.SFX, 0.3f,  0.1f,  0.12f, 3, SfxSynth.FootSizzle),
            ("foot.spark",     "SFX_Foot_Spark",    AudioBus.SFX, 0.4f,  0.08f, 0.2f,  3, SfxSynth.FootSpark),
            ("puzzle.solve",   "SFX_PuzzleSolve",  AudioBus.SFX, 0.7f, 0f,    0.5f,  1, _ => SfxSynth.PuzzleSolve()),
            ("ui.hover",       "SFX_UI_Hover",     AudioBus.UI,  0.35f, 0.05f, 0.05f, 1, _ => SfxSynth.Hover()),
            // every puzzle moment has its own sound (they used to share the first seven clips)
            ("ui.click",       "SFX_UI_Click",        AudioBus.UI,  0.5f, 0.04f, 0.03f, 1, _ => SfxSynth.UiClick()),
            ("pickup",         "SFX_Pickup_Crystal",  AudioBus.SFX, 0.6f, 0.03f, 0.05f, 1, _ => SfxSynth.Pickup()),
            ("door.unlock",    "SFX_Gate_Unlock",     AudioBus.SFX, 0.8f, 0.03f, 0.2f,  1, _ => SfxSynth.DoorUnlock()),
            ("door.rumble",    "SFX_Gate_Grind",      AudioBus.SFX, 0.8f, 0.04f, 0.2f,  1, _ => SfxSynth.DoorRumble()),
            ("door.thud",      "SFX_Gate_Slam",       AudioBus.SFX, 0.7f, 0.06f, 0.06f, 1, _ => SfxSynth.DoorThud()),
            ("vine.launch",    "SFX_Vine_Launch",     AudioBus.SFX, 0.7f, 0.04f, 0.2f,  1, _ => SfxSynth.VineLaunch()),
            ("vine.grow",      "SFX_Vine_Grow",       AudioBus.SFX, 0.8f, 0.03f, 0.2f,  1, _ => SfxSynth.VineGrow()),
            ("vine.pop",       "SFX_Vine_Pop",        AudioBus.SFX, 0.5f, 0.12f, 0.04f, 1, _ => SfxSynth.VinePop()),
            ("wake.launch",    "SFX_Wake_Launch",     AudioBus.SFX, 0.7f, 0.04f, 0.2f,  1, _ => SfxSynth.WakeLaunch()),
            ("wake.rumble",    "SFX_Wake_Rumble",     AudioBus.SFX, 0.8f, 0.04f, 0.2f,  1, _ => SfxSynth.WakeRumble()),
            ("wake.whoosh",    "SFX_Wake_Whoosh",     AudioBus.SFX, 0.8f, 0.04f, 0.2f,  1, _ => SfxSynth.WakeWhoosh()),
            ("glyph.reader",   "SFX_Glyph_Reader",    AudioBus.SFX, 0.6f, 0.06f, 0.1f,  1, _ => SfxSynth.GlyphReader()),
            ("glyph.right",    "SFX_Glyph_Right",     AudioBus.SFX, 0.6f, 0f,    0.1f,  1, _ => SfxSynth.GlyphRight()),
            ("glyph.wrong",    "SFX_Glyph_Wrong",     AudioBus.SFX, 0.6f, 0.03f, 0.2f,  1, _ => SfxSynth.GlyphWrong()),
            ("mirror.turn",    "SFX_Mirror_Turn",     AudioBus.SFX, 0.7f, 0.05f, 0.15f, 1, _ => SfxSynth.MirrorTurn()),
            ("mushroom.slam",  "SFX_Mushroom_Slam",   AudioBus.SFX, 0.8f, 0.07f, 0.2f,  1, _ => SfxSynth.MushroomSlam()),
            ("sand.pump",      "SFX_Sand_Pump",       AudioBus.SFX, 0.8f, 0.04f, 0.5f,  1, _ => SfxSynth.SandPump()),
            ("glass.shatter",  "SFX_Glass_Shatter",   AudioBus.SFX, 0.8f, 0.05f, 0.15f, 1, _ => SfxSynth.GlassShatter()),
            ("glass.assemble", "SFX_Glass_Assemble",  AudioBus.SFX, 0.7f, 0f,    0.5f,  1, _ => SfxSynth.GlassAssemble()),
            ("glass.ready",    "SFX_Glass_Ready",     AudioBus.SFX, 0.6f, 0f,    0.5f,  1, _ => SfxSynth.GlassReady()),
            ("bridge.harden",  "SFX_Bridge_Harden",   AudioBus.SFX, 0.4f, 0f,    0.05f, 1, _ => SfxSynth.BridgeHarden()),
            ("segment.form",   "SFX_Segment_Form",    AudioBus.SFX, 0.5f, 0f,    0.05f, 1, _ => SfxSynth.SegmentForm()),
            ("stone.roll",     "SFX_Stone_Roll_Loop", AudioBus.SFX, 0.6f, 0f,    0f,    1, _ => SfxSynth.StoneRoll()),
            ("sunseal.winch",  "SFX_Sunseal_Winch",   AudioBus.SFX, 0.7f, 0.03f, 0.3f,  1, _ => SfxSynth.SunsealWinch()),
            ("sunseal.knock",  "SFX_Sunseal_Knock",   AudioBus.SFX, 0.6f, 0f,    0.06f, 1, _ => SfxSynth.SunsealKnock()),
            ("sunseal.ignite", "SFX_Sunseal_Ignite",  AudioBus.SFX, 0.8f, 0f,    0.5f,  1, _ => SfxSynth.SunsealIgnite()),
            ("sunseal.turn",   "SFX_Sunseal_Turn",    AudioBus.SFX, 0.8f, 0.03f, 0.3f,  1, _ => SfxSynth.SunsealTurn()),
            ("stair.beacon",   "SFX_Stair_Beacon",    AudioBus.SFX, 0.6f, 0f,    0.3f,  1, _ => SfxSynth.StairBeacon()),
            ("stair.assemble", "SFX_Stair_Assemble",  AudioBus.SFX, 0.8f, 0f,    0.5f,  1, _ => SfxSynth.StairAssemble()),
            ("stair.settle",   "SFX_Stair_Settle",    AudioBus.SFX, 0.5f, 0.08f, 0.05f, 1, _ => SfxSynth.StairSettle()),
            // MaNorn studio card (LaunchIntro): brush strokes painting the logo, and the stamp
            ("brush.stroke",   "SFX_Brush_Stroke",    AudioBus.SFX, 0.7f, 0.05f, 0.05f, 3, SfxSynth.BrushStroke),
            ("brush.splat",    "SFX_Brush_Splat",     AudioBus.SFX, 0.8f, 0.03f, 0.3f,  1, SfxSynth.BrushSplat),        };

        /// <summary>Phase 3 ambience spots (mono one-shots the AmbiencePlayer scatters around).</summary>
        static readonly (string id, string file, float vol, float pitchJitter, int variants, Func<int, float[]> make)[] AmbienceSpots =
        {
            ("amb.bird",    "AMB_Bird",    0.30f, 0.08f, 6, AmbienceSynth.Bird),
            ("amb.leaves",  "AMB_Leaves",  0.35f, 0.06f, 3, AmbienceSynth.Leaves),
            ("amb.knock",   "AMB_Knock",   0.35f, 0.08f, 3, AmbienceSynth.StoneKnock),
            ("amb.whistle", "AMB_Whistle", 0.30f, 0.05f, 3, AmbienceSynth.Whistle),
            ("amb.trickle", "AMB_Trickle", 0.30f, 0.06f, 2, AmbienceSynth.Trickle),
            ("amb.chime",   "AMB_Chime",   0.28f, 0f,    6, AmbienceSynth.Chime),
            ("amb.thunder", "AMB_Thunder", 0.75f, 0.06f, 3, AmbienceSynth.Thunder),
        };

        /// <summary>Phase 3 loops: stereo beds per place, mono loops for world emitters.</summary>
        static readonly (string id, string file, float vol, Func<float[][]> make)[] AmbienceLoops =
        {
            ("amb.bed.forest",     "AMB_Bed_Forest",     0.55f, AmbienceSynth.ForestBed),
            ("amb.bed.ruins",      "AMB_Bed_Ruins",      0.55f, AmbienceSynth.RuinsBed),
            ("amb.bed.sanctuary",  "AMB_Bed_Sanctuary",  0.5f,  AmbienceSynth.SanctuaryBed),
            ("amb.bed.sky",        "AMB_Bed_Sky",        0.45f, AmbienceSynth.SkyBed),
            ("amb.loop.wind",      "AMB_Loop_Wind",      0.6f,  () => new[] { AmbienceSynth.WindLoop() }),
            ("amb.loop.sandstorm", "AMB_Loop_Sandstorm", 0.65f, () => new[] { AmbienceSynth.SandstormLoop() }),
        };

        /// <summary>Phase 4 music (stereo, made by <see cref="MusicSynth"/>): loops per place and two stingers.</summary>
        static readonly (string id, string file, float vol, Func<float[][]> make)[] Music =
        {
            ("music.menu",        "MUS_Menu",        0.6f,  MusicSynth.Menu),
            ("music.training",    "MUS_Training",    0.5f,  MusicSynth.Training),
            ("music.stage1",      "MUS_Stage1_Forest",    0.5f, MusicSynth.Forest),
            ("music.stage2",      "MUS_Stage2_Ruins",     0.5f, MusicSynth.Ruins),
            ("music.stage3",      "MUS_Stage3_Sanctuary", 0.5f, MusicSynth.Sanctuary),
            ("music.stage_clear", "MUS_Stinger_StageClear", 0.8f, MusicSynth.StageClear),
            ("music.final_clear", "MUS_Stinger_FinalClear", 0.8f, MusicSynth.FinalClear),
        };

        /// <summary>How far each sound dips the music while it plays (phase 5 ducking).</summary>
        static readonly (string id, float duck)[] MusicDucks =
        {
            ("puzzle.solve", 0.5f), ("door.unlock", 0.3f), ("vine.grow", 0.25f), ("amb.thunder", 0.3f),
        };

        /// <summary>Writes the phase 2-4 WAVs (only missing ones unless forced) and returns clips per id.</summary>
        static Dictionary<string, AudioClip[]> GenerateClips(bool force, bool forceMusic = false, bool forceSfx = false)
        {
            var result = new Dictionary<string, AudioClip[]>();
            foreach (var g in Music)
            {
                string path = ClipDir + "/Music/" + g.file + ".wav";
                var clip = force || forceMusic ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (!clip)
                {
                    var ch = g.make();
                    clip = SaveLoopWav(path, ch[0], ch[1], MusicSynth.Rate);
                }
                result[g.id] = new[] { clip };
            }
            foreach (var g in AmbienceSpots)
            {
                var clips = new AudioClip[g.variants];
                for (int v = 0; v < g.variants; v++)
                {
                    string path = ClipDir + "/Ambience/" + g.file + "_" + (v + 1) + ".wav";
                    var clip = force ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    clips[v] = clip ? clip : AssetIO.SaveWav(path, g.make(v), AmbienceSynth.Rate);
                }
                result[g.id] = clips;
            }
            foreach (var g in AmbienceLoops)
            {
                string path = ClipDir + "/Ambience/" + g.file + ".wav";
                var clip = force ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (!clip)
                {
                    var ch = g.make();
                    clip = SaveLoopWav(path, ch[0], ch.Length > 1 ? ch[1] : null, AmbienceSynth.BedRate);
                }
                result[g.id] = new[] { clip };
            }
            foreach (var g in Generated)
            {
                var clips = new AudioClip[g.variants];
                for (int v = 0; v < g.variants; v++)
                {
                    string path = ClipDir + "/Generated/" + g.file + (g.variants > 1 ? "_" + (v + 1) : "") + ".wav";
                    var clip = force || forceSfx ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    clips[v] = clip ? clip : AssetIO.SaveWav(path, g.make(v), SfxSynth.Rate);
                }
                result[g.id] = clips;
            }
            return result;
        }

        /// <summary>16-bit WAV (mono, or stereo when <paramref name="right"/> is given). Import settings come from <see cref="AudioImportPolicy"/>.</summary>
        static AudioClip SaveLoopWav(string path, float[] left, float[] right, int rate)
        {
            EnsureFolder(path.Substring(0, path.LastIndexOf('/')));
            int ch = right != null ? 2 : 1;
            using (var ms = new System.IO.MemoryStream())
            using (var w = new System.IO.BinaryWriter(ms))
            {
                int dataLen = left.Length * 2 * ch;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + dataLen);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE")); w.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                w.Write(16); w.Write((short)1); w.Write((short)ch);
                w.Write(rate); w.Write(rate * 2 * ch); w.Write((short)(2 * ch)); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(dataLen);
                for (int i = 0; i < left.Length; i++)
                {
                    w.Write((short)(Mathf.Clamp(left[i], -1f, 1f) * 32000f));
                    if (ch == 2) w.Write((short)(Mathf.Clamp(right[i], -1f, 1f) * 32000f));
                }
                System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(path), ms.ToArray());
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        [MenuItem("Tools/Puzzle Game/Audio/Regenerate synthesized sounds", priority = 62)]
        public static void RegenerateSounds()
        {
            GenerateClips(true);
            BuildBank();
        }

        [MenuItem("Tools/Puzzle Game/Audio/Regenerate music", priority = 62)]
        public static void RegenerateMusic()
        {
            BuildBank(true);
            AudioLoudness.Run(true);
        }

        [MenuItem("Tools/Puzzle Game/Audio/Regenerate sound effects", priority = 62)]
        public static void RegenerateSfx()
        {
            BuildBank(false, true);
            AudioImportPolicy.ApplyAll();
            AudioLoudness.Run(true);
        }

        public static SoundBank BuildBank() => BuildBank(false);

        static SoundBank BuildBank(bool forceMusic, bool forceSfx = false)
        {
            var generated = GenerateClips(false, forceMusic, forceSfx);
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
            foreach (var g in Generated)
            {
                var existing = bank.sounds.Find(s => s.id == g.id);
                if (existing != null) { existing.clips = generated[g.id]; continue; } // keep tuned levels, refresh clips
                bank.sounds.Add(new SoundBank.Sound
                {
                    id = g.id, clips = generated[g.id], bus = g.bus, volume = g.vol,
                    pitchJitter = g.pitchJitter, volumeJitter = 0.08f, cooldown = g.cooldown,
                });
                added++;
            }
            foreach (var g in AmbienceSpots)
                added += Upsert(bank, g.id, generated[g.id], AudioBus.Ambience, g.vol, g.pitchJitter, 0.3f);
            foreach (var g in AmbienceLoops)
                added += Upsert(bank, g.id, generated[g.id], AudioBus.Ambience, g.vol, 0f, 0f);
            foreach (var g in Music)
                added += Upsert(bank, g.id, generated[g.id], AudioBus.Music, g.vol, 0f, g.id.EndsWith("_clear") ? 1f : 0f);
            foreach (var (id, duck) in MusicDucks)
            {
                var s = bank.sounds.Find(x => x.id == id);
                if (s != null) s.duckMusic = duck;
            }
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AudioSetup] Sound bank: {bank.sounds.Count} sounds ({added} new).");
            return bank;
        }

        /// <summary>Adds a sound, or refreshes only the clips of one already tuned in the bank. Returns 1 when added.</summary>
        static int Upsert(SoundBank bank, string id, AudioClip[] clips, AudioBus bus, float vol, float pitchJitter, float cooldown)
        {
            var existing = bank.sounds.Find(s => s.id == id);
            if (existing != null) { existing.clips = clips; return 0; }
            bank.sounds.Add(new SoundBank.Sound
            {
                id = id, clips = clips, bus = bus, volume = vol,
                pitchJitter = pitchJitter, volumeJitter = pitchJitter > 0f ? 0.1f : 0f, cooldown = cooldown,
            });
            return 1;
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

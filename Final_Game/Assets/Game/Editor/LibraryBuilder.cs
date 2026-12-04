using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>References to every generated asset, handed to the stage builders.</summary>
    public class Lib
    {
        public Material atlas, crystalBlue, crystalPurple, crystalGreen, crystalGold, glowCyan, orb;
        public Material portalGreen, portalGold, portalPurple, barrier;
        public Texture2D paletteTex, swirlTex, barrierTex;
        public Sprite uiPanel, uiButton;
        public Font font;
        public AnimationClip plateDown, plateUp, buttonDown, buttonUp, bridgeRise, spin;
        public AudioClip click, chime, pickup, doorUnlock, doorRumble, doorThud, vineGrow;
        public PhysicsMaterial pmBall, pmCrate, pmWalker;
        public readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        public GameObject this[string name]
        {
            get
            {
                if (prefabs.TryGetValue(name, out var p)) return p;
                throw new KeyNotFoundException("Prefab not generated: " + name);
            }
        }
    }

    /// <summary>
    /// Generates the reusable asset library: palette albedo texture, materials, meshes (.asset +
    /// OBJ copies), legacy animation clips, synthesised SFX and all prefabs under Assets/Game.
    /// Safe to run repeatedly: every asset is updated in place.
    /// </summary>
    public static class LibraryBuilder
    {
        const string P = AssetIO.Root;
        public const string InstructorFontPath = "Assets/Downloads/Session3/Fonts/Futura Bold.TTF";
        public const string InstructorSpinPath = "Assets/Animation/Spin.anim";

        public static Lib Build()
        {
            var lib = new Lib();
            try
            {
                EditorUtility.DisplayProgressBar("Puzzle Game", "Textures & materials", 0.05f);
                BuildTexturesAndMaterials(lib);
                EditorUtility.DisplayProgressBar("Puzzle Game", "Animation, audio, physics", 0.1f);
                BuildClipsAudioPhysics(lib);
                EditorUtility.DisplayProgressBar("Puzzle Game", "Environment prefabs", 0.2f);
                BuildEnvironment(lib);
                EditorUtility.DisplayProgressBar("Puzzle Game", "Props", 0.6f);
                BuildProps(lib);
                EditorUtility.DisplayProgressBar("Puzzle Game", "Puzzle prefabs", 0.75f);
                BuildPuzzle(lib);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            return lib;
        }

        // =====================================================================================
        static void BuildTexturesAndMaterials(Lib lib)
        {
            lib.paletteTex = Palette.SaveAlbedo();
            lib.swirlTex = AssetIO.SavePng(TextureSynth.PortalSwirl(256), P + "/Textures/T_PortalSwirl.png", imp =>
            {
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.mipmapEnabled = true;
            });
            lib.barrierTex = AssetIO.SavePng(TextureSynth.BarrierStreaks(64, 128), P + "/Textures/T_BarrierField.png", imp =>
            {
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Repeat;
            });
            lib.uiPanel = SaveSprite(TextureSynth.RoundedRect(64, 18, 0f), P + "/UI/UI_Panel.png", 22);
            lib.uiButton = SaveSprite(TextureSynth.RoundedRect(64, 26, 0.12f), P + "/UI/UI_Button.png", 28);

            var white = Color.white;
            lib.atlas = AssetIO.SaveMaterial(P + "/Materials/M_LowPoly_Atlas.mat", white, lib.paletteTex, 0.08f, Color.black, false);
            lib.crystalBlue = AssetIO.SaveMaterial(P + "/Materials/M_Crystal_Blue.mat", new Color(0.55f, 0.8f, 1f), null, 0.85f, new Color(0.25f, 0.6f, 1.2f), false);
            lib.crystalPurple = AssetIO.SaveMaterial(P + "/Materials/M_Crystal_Purple.mat", new Color(0.78f, 0.55f, 1f), null, 0.85f, new Color(0.6f, 0.28f, 1.15f), false);
            lib.crystalGreen = AssetIO.SaveMaterial(P + "/Materials/M_Crystal_Green.mat", new Color(0.55f, 1f, 0.72f), null, 0.85f, new Color(0.25f, 0.9f, 0.45f), false);
            lib.crystalGold = AssetIO.SaveMaterial(P + "/Materials/M_Crystal_Gold.mat", new Color(1f, 0.85f, 0.45f), null, 0.8f, new Color(0.95f, 0.65f, 0.2f), false);
            lib.glowCyan = AssetIO.SaveMaterial(P + "/Materials/M_Glow_Cyan.mat", new Color(0.55f, 0.92f, 1f), null, 0.6f, new Color(0.3f, 0.85f, 1.3f), false);
            lib.orb = AssetIO.SaveMaterial(P + "/Materials/M_Orb_Glow.mat", new Color(0.6f, 0.9f, 1f), null, 0.9f, new Color(0.45f, 0.85f, 1.6f), false);
            lib.portalGreen = AssetIO.SaveGlowMaterial(P + "/Materials/M_Portal_Green.mat", new Color(0.35f, 0.9f, 0.55f, 0.75f), lib.swirlTex);
            lib.portalGold = AssetIO.SaveGlowMaterial(P + "/Materials/M_Portal_Gold.mat", new Color(0.95f, 0.7f, 0.3f, 0.75f), lib.swirlTex);
            lib.portalPurple = AssetIO.SaveGlowMaterial(P + "/Materials/M_Portal_Purple.mat", new Color(0.65f, 0.4f, 1f, 0.75f), lib.swirlTex);
            lib.barrier = AssetIO.SaveGlowMaterial(P + "/Materials/M_Barrier_Gold.mat", new Color(0.95f, 0.65f, 0.2f, 0.6f), lib.barrierTex);

            lib.font = AssetDatabase.LoadAssetAtPath<Font>(InstructorFontPath);
            if (lib.font == null) lib.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static Sprite SaveSprite(Texture2D tex, string path, int border)
        {
            AssetIO.SavePng(tex, path, imp =>
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = new Vector4(border, border, border, border);
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.filterMode = FilterMode.Bilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
            });
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void BuildClipsAudioPhysics(Lib lib)
        {
            lib.plateDown = AssetIO.SaveLegacyMoveClip(P + "/Animations/Plate_Down.anim", 0.15f, Vector3.zero, new Vector3(0, -0.07f, 0));
            lib.plateUp = AssetIO.SaveLegacyMoveClip(P + "/Animations/Plate_Up.anim", 0.2f, new Vector3(0, -0.07f, 0), Vector3.zero);
            lib.buttonDown = AssetIO.SaveLegacyMoveClip(P + "/Animations/Button_Down.anim", 0.15f, Vector3.zero, new Vector3(0, -0.09f, 0));
            lib.buttonUp = AssetIO.SaveLegacyMoveClip(P + "/Animations/Button_Up.anim", 0.25f, new Vector3(0, -0.09f, 0), Vector3.zero);
            lib.bridgeRise = AssetIO.SaveLegacyMoveClip(P + "/Animations/Bridge_Rise.anim", 1.6f, new Vector3(0, -5f, 0), Vector3.zero);
            lib.spin = AssetDatabase.LoadAssetAtPath<AnimationClip>(InstructorSpinPath);
            if (lib.spin == null)
            {
                Debug.LogWarning("[PuzzleGame] Instructor Spin.anim not found – generating a fallback spin clip.");
                lib.spin = AssetIO.SaveLegacySpinClip(P + "/Animations/Spin_Fallback.anim", 2f);
            }

            lib.click = AssetIO.SaveWav(P + "/Audio/SFX_Click.wav", AudioSynth.Click(), AudioSynth.Rate);
            lib.chime = AssetIO.SaveWav(P + "/Audio/SFX_StageClear.wav", AudioSynth.Chime(), AudioSynth.Rate);
            lib.pickup = AssetIO.SaveWav(P + "/Audio/SFX_Pickup.wav", AudioSynth.Pickup(), AudioSynth.Rate);
            lib.doorUnlock = AssetIO.SaveWav(P + "/Audio/SFX_DoorUnlock.wav", AudioSynth.DoorUnlock(), AudioSynth.Rate);
            lib.doorRumble = AssetIO.SaveWav(P + "/Audio/SFX_DoorRumble.wav", AudioSynth.DoorRumble(), AudioSynth.Rate);
            lib.vineGrow = AssetIO.SaveWav(P + "/Audio/SFX_VineGrow.wav", AudioSynth.VineGrow(), AudioSynth.Rate);
            lib.doorThud = AssetIO.SaveWav(P + "/Audio/SFX_DoorThud.wav", AudioSynth.DoorThud(), AudioSynth.Rate);

            lib.pmBall = SavePhysics(P + "/Materials/Physics/PM_Ball.asset", 0.8f, 0.8f, 0f);
            lib.pmWalker = SavePhysics(P + "/Materials/Physics/PM_Walker.asset", 0f, 0f, 0f, PhysicsMaterialCombine.Minimum);
            lib.pmCrate = SavePhysics(P + "/Materials/Physics/PM_Crate.asset", 0.08f, 0.1f, 0f, PhysicsMaterialCombine.Minimum);
        }

        static PhysicsMaterial SavePhysics(string path, float dyn, float stat, float bounce, PhysicsMaterialCombine friction = PhysicsMaterialCombine.Average)
        {
            AssetIO.EnsureFolder(System.IO.Path.GetDirectoryName(path));
            var pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (pm == null)
            {
                pm = new PhysicsMaterial(System.IO.Path.GetFileNameWithoutExtension(path));
                AssetDatabase.CreateAsset(pm, path);
            }
            pm.dynamicFriction = dyn;
            pm.staticFriction = stat;
            pm.bounciness = bounce;
            pm.frictionCombine = friction;
            pm.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(pm);
            return pm;
        }

        // =====================================================================================
        static Mesh M(Mesh mesh, string sub) => AssetIO.SaveMesh(mesh, $"{P}/Models/{sub}.asset");

        public static GameObject Visual(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static GameObject Child(GameObject parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot)
        {
            var go = mesh != null ? Visual(name, mesh, mat) : new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            return go;
        }

        static void Save(Lib lib, GameObject go, string folder)
        {
            var prefab = AssetIO.SavePrefab(go, $"{P}/Prefabs/{folder}/{go.name}.prefab");
            lib.prefabs[prefab.name] = prefab;
        }

        static T Box<T>(GameObject go, Vector3 center, Vector3 size, bool trigger = false) where T : Collider
        {
            var c = go.AddComponent<BoxCollider>();
            c.center = center; c.size = size; c.isTrigger = trigger;
            return c as T;
        }

        static BoxCollider AddBox(GameObject go, Vector3 center, Vector3 size, bool trigger = false)
        {
            var c = go.AddComponent<BoxCollider>();
            c.center = center; c.size = size; c.isTrigger = trigger;
            return c;
        }

        static Animation AddLegacyAnimation(GameObject go, bool autoPlay, WrapMode wrap, params AnimationClip[] clips)
        {
            var anim = go.AddComponent<Animation>();
            AnimationUtility.SetAnimationClips(anim, clips);
            anim.clip = autoPlay && clips.Length > 0 ? clips[0] : null;
            anim.playAutomatically = autoPlay;
            anim.wrapMode = wrap;
            anim.cullingType = AnimationCullingType.AlwaysAnimate;
            return anim;
        }

        static Light AddPointLight(GameObject parent, Vector3 pos, Color color, float range, float intensity)
        {
            var go = Child(parent, "GlowLight", null, null, pos, Quaternion.identity);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        // =====================================================================================
        static void BuildEnvironment(Lib lib)
        {
            // ---- islands: three shape variations (+ style variants used as decorative islets)
            var islands = new (string name, float hx, float hz, int seed, IslandStyle st, float exp, float depth)[]
            {
                ("Island_Large", 6f, 5.5f, 101, IslandStyle.Forest, 3.2f, 1f),
                ("Island_Long", 8f, 3.5f, 202, IslandStyle.Forest, 3.6f, 1f),
                ("Island_Small", 2.6f, 2.4f, 303, IslandStyle.Forest, 2.6f, 0.9f),
                ("Islet_Ruins", 2.4f, 2.1f, 404, IslandStyle.Ruins, 2.4f, 0.9f),
                ("Islet_Crystal", 2.2f, 2.4f, 505, IslandStyle.Crystal, 2.5f, 1f),
            };
            foreach (var d in islands)
            {
                var data = ModelLibrary.Island(d.name, d.hx, d.hz, d.seed, d.st, d.exp, d.depth);
                var mesh = M(data.mesh, "Islands/" + d.name);
                var go = Visual(d.name, mesh, lib.atlas);
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                Save(lib, go, "Environment");
            }

            // ---- trees: five shape variations + seasonal / stage colour variants
            var trees = new (string name, int variant, int seed, Pal leaf, Pal leaf2)[]
            {
                ("Tree_Broadleaf", 0, 11, Pal.Leaf, Pal.LeafLight),
                ("Tree_Tall", 1, 12, Pal.Leaf, Pal.LeafLight),
                ("Tree_Round", 2, 13, Pal.LeafLight, Pal.Leaf),
                ("Tree_Pine", 3, 14, Pal.GrassDeep, Pal.Leaf),
                ("Tree_Twisted", 4, 15, Pal.LeafTeal, Pal.GrassTeal),
                ("Tree_Round_Autumn", 2, 16, Pal.LeafAutumn, Pal.LeafLight),
                ("Tree_Broadleaf_Olive", 0, 17, Pal.GrassOlive, Pal.LeafAutumn),
                ("Tree_Broadleaf_Teal", 0, 18, Pal.LeafTeal, Pal.GrassTeal),
                ("Tree_Tall_Teal", 1, 19, Pal.LeafTeal, Pal.GrassTeal),
            };
            foreach (var t in trees)
            {
                var mesh = M(ModelLibrary.Tree(t.name, t.variant, t.seed, t.leaf, t.leaf2), "Trees/" + t.name);
                var go = Visual(t.name, mesh, lib.atlas);
                var cap = go.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0, 1.2f, 0); cap.radius = 0.35f; cap.height = 2.6f;
                Save(lib, go, "Environment");
            }

            // ---- rocks: six shape variations x three stage palettes
            string[] rockNames = { "Boulder", "BoulderLarge", "Small", "Flat", "Menhir", "Cluster" };
            var rockStyles = new (string suffix, Pal fam, Pal dark)[] { ("", Pal.Rock, Pal.RockDark), ("_Warm", Pal.RockWarm, Pal.Rock), ("_Cool", Pal.RockCool, Pal.RockDark) };
            int seed = 40;
            foreach (var s in rockStyles)
                for (int v = 0; v < rockNames.Length; v++)
                {
                    string name = "Rock_" + rockNames[v] + s.suffix;
                    var mesh = M(ModelLibrary.Rock(name, v, seed++, s.fam, s.dark), "Rocks/" + name);
                    var go = Visual(name, mesh, lib.atlas);
                    if (v != 2)
                    {
                        var mc = go.AddComponent<MeshCollider>();
                        mc.sharedMesh = mesh; mc.convex = true;
                    }
                    Save(lib, go, "Environment");
                }

            // ---- ground cover
            var grass = new (string name, int v, Pal fam)[]
            {
                ("GrassTuft_Short", 0, Pal.Grass), ("GrassTuft_Tall", 1, Pal.Grass),
                ("GrassTuft_Short_Olive", 0, Pal.GrassOlive), ("GrassTuft_Tall_Olive", 1, Pal.GrassOlive),
                ("GrassTuft_Short_Teal", 0, Pal.GrassTeal), ("GrassTuft_Tall_Teal", 1, Pal.GrassTeal),
            };
            foreach (var g in grass)
            {
                var mesh = M(ModelLibrary.GrassTuft(g.name, g.v, seed++, g.fam), "Foliage/" + g.name);
                var go = Visual(g.name, mesh, lib.atlas);
                go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Save(lib, go, "Environment");
            }
            string[] flowerColors = { "White", "Pink", "Blue", "Yellow", "Orange", "Purple" };
            for (int i = 0; i < flowerColors.Length; i++)
            {
                string name = "FlowerPatch_" + flowerColors[i];
                var mesh = M(ModelLibrary.FlowerPatch(name, i, 70 + i), "Foliage/" + name);
                var go = Visual(name, mesh, lib.atlas);
                go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Save(lib, go, "Environment");
            }
            var bushes = new (string name, int v, Pal a, Pal b)[]
            {
                ("Bush_A", 0, Pal.Leaf, Pal.LeafLight), ("Bush_B", 1, Pal.LeafLight, Pal.Leaf),
                ("Bush_Olive", 0, Pal.GrassOlive, Pal.LeafAutumn), ("Bush_Teal", 1, Pal.LeafTeal, Pal.GrassTeal),
            };
            foreach (var bsh in bushes)
            {
                var mesh = M(ModelLibrary.Bush(bsh.name, bsh.v, seed++, bsh.a, bsh.b), "Foliage/" + bsh.name);
                var go = Visual(bsh.name, mesh, lib.atlas);
                var sc = go.AddComponent<SphereCollider>();
                sc.center = new Vector3(0, 0.5f, 0); sc.radius = 0.55f;
                Save(lib, go, "Environment");
            }
            foreach (var f in new (string name, Pal fam)[] { ("Fern", Pal.Leaf), ("Fern_Teal", Pal.LeafTeal), ("Fern_Olive", Pal.GrassOlive) })
            {
                var mesh = M(ModelLibrary.Fern(f.name, seed++, f.fam), "Foliage/" + f.name);
                var go = Visual(f.name, mesh, lib.atlas);
                go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Save(lib, go, "Environment");
            }

            // ---- floor tiles
            string[] tiles = { "Tile_Stone", "Tile_StoneGray", "Tile_Sand", "Tile_Rune", "Tile_Warm" };
            for (int i = 0; i < tiles.Length; i++)
            {
                var mesh = M(ModelLibrary.FloorTile(tiles[i], i, 90 + i), "Tiles/" + tiles[i]);
                var go = Visual(tiles[i], mesh, lib.atlas);
                go.AddComponent<PavedFootprint>();
                go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Save(lib, go, "Environment");
            }

            // ---- ruins
            var stones = new (string suffix, Pal stone, Pal accent)[] { ("", Pal.Stone, Pal.Gold), ("_Warm", Pal.StoneWarm, Pal.Gold), ("_Rune", Pal.RuneStone, Pal.RuneStone) };
            foreach (var s in stones)
            {
                foreach (bool broken in new[] { false, true })
                {
                    string name = (broken ? "Pillar_Broken" : "Pillar_Intact") + s.suffix;
                    var mesh = M(ModelLibrary.Pillar(name, broken, seed++, s.stone), "Ruins/" + name);
                    var go = Visual(name, mesh, lib.atlas);
                    float h = broken ? 2.2f : 3.6f;
                    AddBox(go, new Vector3(0, h * 0.5f, 0), new Vector3(1.05f, h, 1.05f));
                    Save(lib, go, "Environment");
                }
                {
                    string name = "Archway" + s.suffix;
                    var mesh = M(ModelLibrary.Archway(name, seed++, s.stone, s.accent), "Ruins/" + name);
                    var go = Visual(name, mesh, lib.atlas);
                    AddBox(go, new Vector3(-1.6f, 1.6f, 0), new Vector3(0.75f, 3.2f, 0.75f));
                    AddBox(go, new Vector3(1.6f, 1.6f, 0), new Vector3(0.75f, 3.2f, 0.75f));
                    Save(lib, go, "Environment");
                }
                {
                    string name = "RuinWall" + s.suffix;
                    var mesh = M(ModelLibrary.RuinWall(name, seed++, s.stone), "Ruins/" + name);
                    var go = Visual(name, mesh, lib.atlas);
                    AddBox(go, new Vector3(0, 1.6f, 0), new Vector3(2.0f, 3.2f, 0.6f));
                    Save(lib, go, "Environment");
                }
            }

            // ---- crystal clusters
            var crystalBase = M(ModelLibrary.CrystalBase("CrystalCluster_Base", 120, Pal.RockCool), "Crystals/CrystalCluster_Base");
            var cMeshA = M(ModelLibrary.CrystalCluster("CrystalCluster_Shards_A", 121, 6, 1f), "Crystals/CrystalCluster_Shards_A");
            var cMeshB = M(ModelLibrary.CrystalCluster("CrystalCluster_Shards_B", 122, 4, 0.8f), "Crystals/CrystalCluster_Shards_B");
            var crystalSets = new (string name, Material mat, Mesh shards)[]
            {
                ("CrystalCluster_Blue", lib.crystalBlue, cMeshA), ("CrystalCluster_Purple", lib.crystalPurple, cMeshA),
                ("CrystalCluster_Green", lib.crystalGreen, cMeshB), ("CrystalCluster_Small_Blue", lib.crystalBlue, cMeshB),
                ("CrystalCluster_Small_Purple", lib.crystalPurple, cMeshB), ("CrystalCluster_Gold", lib.crystalGold, cMeshB),
            };
            foreach (var c in crystalSets)
            {
                var root = new GameObject(c.name);
                Child(root, "Base", crystalBase, lib.atlas, Vector3.zero, Quaternion.identity);
                var shards = Child(root, "Shards", c.shards, c.mat, Vector3.zero, Quaternion.identity);
                shards.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var cap = root.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0, 0.8f, 0); cap.radius = 0.5f; cap.height = 2f;
                Save(lib, root, "Environment");
            }

            // ---- orb shrine (reference centrepiece)
            {
                var root = Visual("OrbShrine", M(ModelLibrary.ShrinePlatform("OrbShrine_Platform", 130), "Ruins/OrbShrine_Platform"), lib.atlas);
                var cap = root.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0, 1.5f, 0); cap.radius = 2.0f; cap.height = 5f;
                var bob = Child(root, "OrbBob", null, null, new Vector3(0, 2.25f, 0), Quaternion.identity);
                var fb = bob.AddComponent<SkyIsle.FloatBob>();
                fb.amplitude = 0.08f; fb.speed = 1.3f;
                var spinner = Child(bob, "Spinner", null, null, Vector3.zero, Quaternion.identity);
                AddLegacyAnimation(spinner, true, WrapMode.Loop, lib.spin);
                Child(spinner, "Orb", M(ModelLibrary.Orb("Orb", 0.36f), "Crystals/Orb"), lib.orb, Vector3.zero, Quaternion.identity);
                AddPointLight(root, new Vector3(0, 2.3f, 0), new Color(0.45f, 0.8f, 1f), 6f, 1.4f);
                Save(lib, root, "Environment");
            }

            // ---- decorative far islets are island prefabs + FloatBob added in scenes
        }

        // =====================================================================================
        static void BuildProps(Lib lib)
        {
            {
                var go = Visual("Barrel", M(ModelLibrary.Barrel("Barrel", 140), "Props/Barrel"), lib.atlas);
                var cap = go.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0, 0.52f, 0); cap.radius = 0.46f; cap.height = 1.05f;
                Save(lib, go, "Props");
            }
            {
                var go = Visual("TreasureChest", M(ModelLibrary.TreasureChest("TreasureChest", 141), "Props/TreasureChest"), lib.atlas);
                AddBox(go, new Vector3(0, 0.45f, 0), new Vector3(1.0f, 0.9f, 0.7f));
                Save(lib, go, "Props");
            }
            {
                // The collider is taller than the visible fence so the jumping ball cannot skip puzzles.
                var go = Visual("Fence", M(ModelLibrary.FenceSegment("Fence", 142), "Props/Fence"), lib.atlas);
                AddBox(go, new Vector3(0, 1.6f, 0), new Vector3(2.0f, 3.2f, 0.25f));
                Save(lib, go, "Props");
            }
            {
                var go = Visual("FencePost", M(ModelLibrary.FencePost("FencePost", 143), "Props/FencePost"), lib.atlas);
                AddBox(go, new Vector3(0, 1.6f, 0), new Vector3(0.22f, 3.2f, 0.22f));
                Save(lib, go, "Props");
            }
            {
                var go = Visual("Signpost", M(ModelLibrary.Signpost("Signpost", 144), "Props/Signpost"), lib.atlas);
                Save(lib, go, "Props");
            }
            {
                var go = Visual("Crate_Decor", M(ModelLibrary.Crate("Crate_Decor", 145), "Props/Crate_Decor"), lib.atlas);
                AddBox(go, Vector3.zero, Vector3.one);
                Save(lib, go, "Props");
            }
            Save(lib, BuildRopeBridge(lib, "RopeBridge_6m", 6f), "Props");
            Save(lib, BuildStoneBridge(lib, "StoneBridge_6m", 6f, Pal.Stone, Pal.StoneGray, "Bridges/StoneBridge_6m"), "Props");
        }

        /// <summary>Rope bridge object with walkable deck collider and invisible side rails.</summary>
        public static GameObject BuildRopeBridge(Lib lib, string name, float length, int seed = 150)
        {
            var mesh = M(ModelLibrary.RopeBridge(name, length, seed), "Bridges/" + name);
            var go = Visual(name, mesh, lib.atlas);
            AddBox(go, new Vector3(0, -0.15f, length * 0.5f), new Vector3(2.0f, 0.3f, length + 0.8f));
            AddBox(go, new Vector3(-1.05f, 1.2f, length * 0.5f), new Vector3(0.15f, 2.4f, length));
            AddBox(go, new Vector3(1.05f, 1.2f, length * 0.5f), new Vector3(0.15f, 2.4f, length));
            return go;
        }

        public static GameObject BuildStoneBridge(Lib lib, string name, float length, Pal stone, Pal trim, string meshPath, int seed = 160)
        {
            var mesh = M(ModelLibrary.StoneBridge(name, length, seed, stone, trim), meshPath);
            var go = Visual(name, mesh, lib.atlas);
            AddBox(go, new Vector3(0, -0.2f, length * 0.5f), new Vector3(2.4f, 0.4f, length + 0.6f));
            AddBox(go, new Vector3(-1.2f, 1.3f, length * 0.5f), new Vector3(0.2f, 2.6f, length));
            AddBox(go, new Vector3(1.2f, 1.3f, length * 0.5f), new Vector3(0.2f, 2.6f, length));
            return go;
        }

        // =====================================================================================
        static void BuildPuzzle(Lib lib)
        {
            // ---- Player: upright traveler with course-based jumping
            {
                var go = Visual("Player", M(ModelLibrary.RuneBall("RuneBall"), "Puzzle/RuneBall"), lib.atlas);
                go.tag = "Player";
                var capsule = go.AddComponent<CapsuleCollider>();
                capsule.radius = 0.44f;
                capsule.height = 1.8f;
                capsule.center = Vector3.up * 0.4f;
                capsule.sharedMaterial = lib.pmWalker;
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 1f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.constraints = RigidbodyConstraints.FreezeRotation;
                go.AddComponent<CanJump>();
                go.AddComponent<TravelerMovement>();
                go.AddComponent<PlayerCarry>();
                TrailKeeperArt.Dress(go, lib.atlas);
                KidBuilder.InstallInto(go);   // the Sink & Soar kids replace the traveler body
                lib.prefabs["RuneBall"] = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Puzzle/RuneBall.prefab");
                go.AddComponent<SkyIsle.TeleportGuard>();
                Save(lib, go, "Puzzle");
            }

            // ---- Pushable crate (name "Crate" is what the plates' HitAnd* scripts check for)
            {
                var go = Visual("Crate", M(ModelLibrary.Crate("Crate", 200), "Puzzle/Crate"), lib.atlas);
                var bc = go.AddComponent<BoxCollider>();
                bc.size = Vector3.one; bc.sharedMaterial = lib.pmCrate;
                var rb = go.AddComponent<Rigidbody>();
                go.AddComponent<CarryWeight>().kilograms = 0;
                rb.mass = 0.6f;
                rb.linearDamping = 2.5f;
                rb.angularDamping = 5f;
                rb.constraints = RigidbodyConstraints.FreezeRotation;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                go.AddComponent<SkyIsle.TeleportGuard>();
                Save(lib, go, "Puzzle");
            }

            // ---- Pressure plate (trigger on the root, animated "Mover" child)
            {
                var root = new GameObject("PressurePlate");
                AddBox(root, new Vector3(0, 0.5f, 0), new Vector3(1.5f, 1.0f, 1.5f), true);
                Child(root, "Base", M(ModelLibrary.PlateBase("PressurePlate_Base", 210), "Puzzle/PressurePlate_Base"), lib.atlas, Vector3.zero, Quaternion.identity);
                var mover = Child(root, "Mover", null, null, Vector3.zero, Quaternion.identity);
                AddLegacyAnimation(mover, false, WrapMode.ClampForever, lib.plateDown, lib.plateUp);
                Child(mover, "Top", M(ModelLibrary.PlateTop("PressurePlate_Top", 211, 0), "Puzzle/PressurePlate_Top"), lib.atlas, Vector3.zero, Quaternion.identity);
                Save(lib, root, "Puzzle");
            }

            // ---- Floor switch for the ball
            {
                var root = new GameObject("SwitchButton");
                AddBox(root, new Vector3(0, 0.5f, 0), new Vector3(1.3f, 1.0f, 1.3f), true);
                Child(root, "Base", M(ModelLibrary.SwitchBase("Switch_Base", 220), "Puzzle/Switch_Base"), lib.atlas, Vector3.zero, Quaternion.identity);
                var mover = Child(root, "Mover", null, null, Vector3.zero, Quaternion.identity);
                AddLegacyAnimation(mover, false, WrapMode.ClampForever, lib.buttonDown, lib.buttonUp);
                Child(mover, "Cap", M(ModelLibrary.SwitchCap("Switch_Cap", 221), "Puzzle/Switch_Cap"), lib.glowCyan, Vector3.zero, Quaternion.identity);
                AddPointLight(root, new Vector3(0, 0.6f, 0), new Color(0.4f, 0.85f, 1f), 3f, 1.1f);
                Save(lib, root, "Puzzle");
            }

            // ---- Wooden gate in stone posts; "Closed" and "Open" states toggled by HitAndShowHide
            {
                var root = new GameObject("Gate");
                var posts = Child(root, "Posts", M(ModelLibrary.GatePosts("Gate_Posts", 230), "Puzzle/Gate_Posts"), lib.atlas, Vector3.zero, Quaternion.identity);
                AddBox(posts, new Vector3(-1.45f, 1.6f, 0), new Vector3(0.5f, 3.2f, 0.5f));
                AddBox(posts, new Vector3(1.45f, 1.6f, 0), new Vector3(0.5f, 3.2f, 0.5f));
                var doorMesh = M(ModelLibrary.GateDoor("Gate_Door", 231), "Puzzle/Gate_Door");
                var closed = Child(root, "Closed", null, null, Vector3.zero, Quaternion.identity);
                AddBox(closed, new Vector3(0, 1.6f, 0), new Vector3(2.5f, 3.2f, 0.3f));
                Child(closed, "DoorLeft", doorMesh, lib.atlas, new Vector3(-1.2f, 0, 0), Quaternion.identity);
                Child(closed, "DoorRight", doorMesh, lib.atlas, new Vector3(1.2f, 0, 0), Quaternion.Euler(0, 180f, 0));
                var open = Child(root, "Open", null, null, Vector3.zero, Quaternion.identity);
                Child(open, "DoorLeft", doorMesh, lib.atlas, new Vector3(-1.2f, 0, 0), Quaternion.Euler(0, -100f, 0));
                Child(open, "DoorRight", doorMesh, lib.atlas, new Vector3(1.2f, 0, 0), Quaternion.Euler(0, 280f, 0));
                open.SetActive(false);
                Save(lib, root, "Puzzle");
            }

            // ---- Portals (frame + spinning swirl using the instructor's Spin.anim)
            var frameMeshes = new Dictionary<string, Mesh>
            {
                { "Green", M(ModelLibrary.PortalFrame("Portal_Frame_Forest", 240, Pal.Stone, Pal.Magic, 6), "Puzzle/Portal_Frame_Forest") },
                { "Gold", M(ModelLibrary.PortalFrame("Portal_Frame_Ruins", 241, Pal.StoneWarm, Pal.Magic, 5), "Puzzle/Portal_Frame_Ruins") },
                { "Purple", M(ModelLibrary.PortalFrame("Portal_Frame_Sanctuary", 242, Pal.RuneStone, Pal.Magic, 4), "Puzzle/Portal_Frame_Sanctuary") },
            };
            var disc = M(ModelLibrary.Disc("Portal_Surface", 1.32f, 32), "Puzzle/Portal_Surface");
            var portals = new (string name, string frame, Material mat, Color light)[]
            {
                ("Portal_Green", "Green", lib.portalGreen, new Color(0.45f, 1f, 0.6f)),
                ("Portal_Gold", "Gold", lib.portalGold, new Color(1f, 0.8f, 0.4f)),
                ("Portal_Purple", "Purple", lib.portalPurple, new Color(0.75f, 0.5f, 1f)),
            };
            foreach (var p in portals)
            {
                var root = new GameObject(p.name);
                AddBox(root, new Vector3(0, 1.2f, 0), new Vector3(2.0f, 2.4f, 1.0f), true);
                var frame = Child(root, "Frame", frameMeshes[p.frame], lib.atlas, Vector3.zero, Quaternion.identity);
                AddBox(frame, new Vector3(-1.55f, 1.2f, 0), new Vector3(0.7f, 2.4f, 0.8f));
                AddBox(frame, new Vector3(1.55f, 1.2f, 0), new Vector3(0.7f, 2.4f, 0.8f));
                var orient = Child(root, "SwirlOrient", null, null, new Vector3(0, 1.95f, 0), Quaternion.Euler(90f, 0, 0));
                var spinner = Child(orient, "Spinner", null, null, Vector3.zero, Quaternion.identity);
                AddLegacyAnimation(spinner, true, WrapMode.Loop, lib.spin);
                var surf = Child(spinner, "Surface", disc, p.mat, Vector3.zero, Quaternion.identity);
                surf.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                AddPointLight(root, new Vector3(0, 1.9f, -0.8f), p.light, 6f, 1.5f);
                Save(lib, root, "Puzzle");
            }

            // ---- Rune crystal pickups (collected by the instructor's HitAndDestroy)
            var gem = M(ModelLibrary.Bipyramid("RuneCrystal_Gem", 0.34f, 1.25f), "Puzzle/RuneCrystal_Gem");
            foreach (var c in new (string name, Material mat, Color light)[]
                     {
                         ("RuneCrystal_Blue", lib.crystalBlue, new Color(0.4f, 0.7f, 1f)),
                         ("RuneCrystal_Purple", lib.crystalPurple, new Color(0.7f, 0.45f, 1f)),
                         ("RuneCrystal_Green", lib.crystalGreen, new Color(0.4f, 1f, 0.6f)),
                     })
            {
                var root = new GameObject(c.name);
                var sc = root.AddComponent<SphereCollider>();
                sc.isTrigger = true; sc.center = new Vector3(0, 0.9f, 0); sc.radius = 0.9f;
                var bob = Child(root, "Bob", null, null, new Vector3(0, 0.95f, 0), Quaternion.identity);
                var fb = bob.AddComponent<SkyIsle.FloatBob>();
                fb.amplitude = 0.12f; fb.speed = 1.6f;
                var spinner = Child(bob, "Spinner", null, null, Vector3.zero, Quaternion.identity);
                AddLegacyAnimation(spinner, true, WrapMode.Loop, lib.spin);
                var g = Child(spinner, "Gem", gem, c.mat, new Vector3(0, -0.62f, 0), Quaternion.identity);
                g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                AddPointLight(root, new Vector3(0, 1.2f, 0), c.light, 4.5f, 1.6f);
                Save(lib, root, "Puzzle");
            }

            // ---- Rune seal (blocks the sanctuary bridge, destroyed by crystal pickups)
            {
                var go = Visual("RuneSeal", M(ModelLibrary.RuneSeal("RuneSeal", 250), "Puzzle/RuneSeal"), lib.atlas);
                AddBox(go, new Vector3(0, 1.6f, 0), new Vector3(2.4f, 3.2f, 0.5f));
                Save(lib, go, "Puzzle");
            }

            // ---- Golden barrier (field hidden by a plate through HitAndShowHide)
            {
                var root = new GameObject("Barrier_Gold");
                var pylon = M(ModelLibrary.Pylon("Barrier_Pylon", 260, Pal.StoneWarm), "Puzzle/Barrier_Pylon");
                var pl = Child(root, "PylonLeft", pylon, lib.atlas, new Vector3(-1.75f, 0, 0), Quaternion.identity);
                AddBox(pl, new Vector3(0, 1.6f, 0), new Vector3(0.5f, 3.2f, 0.5f));
                var pr = Child(root, "PylonRight", pylon, lib.atlas, new Vector3(1.75f, 0, 0), Quaternion.identity);
                AddBox(pr, new Vector3(0, 1.6f, 0), new Vector3(0.5f, 3.2f, 0.5f));
                var field = Child(root, "Field", M(ModelLibrary.EnergyField("Barrier_Field", 3.0f, 2.4f, 261), "Puzzle/Barrier_Field"), lib.barrier, Vector3.zero, Quaternion.identity);
                field.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                AddBox(field, new Vector3(0, 1.6f, 0), new Vector3(3.1f, 3.2f, 0.3f));
                Save(lib, root, "Puzzle");
            }

            // ---- Crate dispenser (cloned crates are spawned at SpawnPoint by HitAndClone)
            {
                var go = Visual("CrateDispenser", M(ModelLibrary.Dispenser("CrateDispenser", 270), "Puzzle/CrateDispenser"), lib.atlas);
                AddBox(go, new Vector3(0, 1.6f, 0), new Vector3(1.7f, 3.2f, 1.7f));
                Child(go, "SpawnPoint", null, null, new Vector3(0, 2.9f, -1.4f), Quaternion.identity);
                Save(lib, go, "Puzzle");
            }

            // ---- Ramp and plinth
            {
                var mesh = M(ModelLibrary.Ramp("Ramp_Stone", 5f, 1f, 2.4f, 280, Pal.StoneWarm), "Puzzle/Ramp_Stone");
                var go = Visual("Ramp_Stone", mesh, lib.atlas);
                // Walkable slope (length 5, rise 1) as a rotated box so the surface matches the visible deck.
                float slope = Mathf.Atan2(1f, 5f) * Mathf.Rad2Deg;
                Vector3 n = Quaternion.Euler(-slope, 0, 0) * Vector3.up;
                var deck = Child(go, "SlopeCollider", null, null, new Vector3(0, 0.5f, 2.5f) - n * 0.2f, Quaternion.Euler(-slope, 0, 0));
                AddBox(deck, Vector3.zero, new Vector3(2.4f, 0.4f, 5.4f));
                var rails = Child(go, "RailColliders", null, null, new Vector3(0, 0.5f, 2.5f), Quaternion.Euler(-slope, 0, 0));
                AddBox(rails, new Vector3(-1.32f, 1.2f, 0), new Vector3(0.2f, 2.4f, 5.2f));
                AddBox(rails, new Vector3(1.32f, 1.2f, 0), new Vector3(0.2f, 2.4f, 5.2f));
                Save(lib, go, "Puzzle");
            }
            {
                var go = Visual("Plinth_Rune", M(ModelLibrary.Plinth("Plinth_Rune", 3f, 1.1f, 290, Pal.RuneStone), "Puzzle/Plinth_Rune"), lib.atlas);
                AddBox(go, new Vector3(0, 0.55f, 0), new Vector3(3f, 1.1f, 3f));
                Save(lib, go, "Puzzle");
            }
        }
    }
}

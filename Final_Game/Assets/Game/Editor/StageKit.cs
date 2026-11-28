using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SkyIsle.EditorTools
{
    public class StageTheme
    {
        public string sceneName;
        public Color sky = new Color(0.45f, 0.58f, 0.69f);
        public Color sunColor = new Color(1f, 0.93f, 0.8f);
        public float sunIntensity = 1.25f;
        public Vector3 sunEuler = new Vector3(50f, 65f, 0f);
        public Color ambSky = new Color(0.66f, 0.74f, 0.85f);
        public Color ambEquator = new Color(0.55f, 0.58f, 0.56f);
        public Color ambGround = new Color(0.33f, 0.3f, 0.27f);
        public float orthoSize = 8.5f;
        public IslandStyle style = IslandStyle.Forest;
        public string[] grass = { "GrassTuft_Short", "GrassTuft_Tall" };
        public string[] flowers = { "FlowerPatch_White", "FlowerPatch_Pink", "FlowerPatch_Blue", "FlowerPatch_Yellow" };
        public string[] bushes = { "Bush_A", "Bush_B", "Fern" };
        public string rockSuffix = "";
        public string tileA = "Tile_Sand", tileB = "Tile_Stone", tileRune = "Tile_Rune";
        public string islet = "Island_Small";
    }

    /// <summary>Working state while a stage scene is being generated.</summary>
    public class StageContext
    {
        public Lib lib;
        public StageTheme theme;
        public int stage;
        public Scene scene;
        public Transform level, islands, bridges, environment, foliage, ruins, props, puzzle, dynamic, hints, decor, waypoints;
        public GameObject player;
        public Camera cam;
        public GameObject killZone;
        public Vector3 spawnLevel;
        public System.Random rng;
        public readonly List<IslandArea> areas = new List<IslandArea>();
        public readonly List<Rect> keepClear = new List<Rect>();

        public Vector3 W(Vector3 levelPos) => level.TransformPoint(levelPos);
        public float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    }

    public struct IslandArea
    {
        public Vector3 center;
        public float hx, hz, exponent;
        public bool scatter;
    }

    /// <summary>
    /// Scene-construction toolkit shared by all stage builders: lighting, camera, player,
    /// islands, bridges, prop placement, instructor-script wiring, UI and saving.
    /// The whole playable layout lives under "Level", rotated 45° so the instructor's
    /// world-axis BallController maps W/A/S/D to screen up/left/down/right in the isometric view.
    /// </summary>
    public static class StageKit
    {
        public const float LevelYaw = 45f;
        const string ScenesDir = AssetIO.Root + "/Scenes";

        // ================================================================== scene setup
        public static StageContext Begin(Lib lib, StageTheme theme, int stage)
        {
            var ctx = new StageContext { lib = lib, theme = theme, stage = stage, rng = new System.Random(1000 + stage) };
            ctx.scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupLighting(theme);

            var levelGo = new GameObject("Level");
            levelGo.transform.rotation = Quaternion.Euler(0, LevelYaw, 0);
            ctx.level = levelGo.transform;
            ctx.islands = Group(ctx.level, "Islands");
            ctx.bridges = Group(ctx.level, "Bridges");
            ctx.environment = Group(ctx.level, "Environment");
            ctx.foliage = Group(ctx.environment, "Foliage");
            ctx.ruins = Group(ctx.environment, "Ruins");
            ctx.props = Group(ctx.environment, "Props");
            ctx.puzzle = Group(ctx.level, "Puzzle");
            ctx.dynamic = Group(ctx.puzzle, "SpawnedObjects");
            ctx.hints = Group(ctx.level, "HintZones");
            ctx.decor = Group(ctx.level, "DistantIslets");
            ctx.waypoints = Group(ctx.level, "_SolutionWaypoints");
            ctx.waypoints.gameObject.tag = "EditorOnly";
            return ctx;
        }

        public static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static void SetupLighting(StageTheme theme)
        {
            var lightRoot = new GameObject("Lighting");
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(lightRoot.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(theme.sunEuler);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = theme.sunColor;
            sun.intensity = theme.sunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.3f;
            RenderSettings.sun = sun;

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = theme.ambSky;
            RenderSettings.ambientEquatorColor = theme.ambEquator;
            RenderSettings.ambientGroundColor = theme.ambGround;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0.3f;
            RenderSettings.fog = false;

            Lightmapping.lightingSettings = LightingSettingsAsset();
        }

        static LightingSettings LightingSettingsAsset()
        {
            string path = AssetIO.Root + "/Settings/LS_RealtimeOnly.lighting";
            AssetIO.EnsureFolder(AssetIO.Root + "/Settings");
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (ls == null)
            {
                ls = new LightingSettings { name = "LS_RealtimeOnly" };
                AssetDatabase.CreateAsset(ls, path);
            }
            ls.bakedGI = false;
            EditorUtility.SetDirty(ls);
            return ls;
        }

        // ================================================================== player / camera / safety
        public static GameObject SpawnPlayer(StageContext ctx, Vector3 levelPos)
        {
            ctx.spawnLevel = levelPos;
            var p = (GameObject)PrefabUtility.InstantiatePrefab(ctx.lib["Player"], ctx.scene);
            p.name = "Player";
            p.transform.position = ctx.W(levelPos);
            p.transform.rotation = Quaternion.identity;
            ctx.player = p;
            return p;
        }

        public static Camera CreateCamera(StageContext ctx)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = ctx.theme.orthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ctx.theme.sky;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 140f;
            cam.allowMSAA = true;
            go.AddComponent<AudioListener>();

            // Instructor's CameraFollow keeps a fixed offset and looks at the ball:
            // offset along pitch 35.264° gives a true isometric view of the 45°-rotated level.
            float pitch = 35.264f * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(0f, Mathf.Sin(pitch), -Mathf.Cos(pitch)) * 40f;
            var follow = go.AddComponent<CameraFollow>();
            follow.target = ctx.player.transform;
            follow.offset = offset;
            follow.useSmoothFollow = false;
            follow.smoothFollow = 5f;
            go.transform.position = ctx.player.transform.position + offset;
            go.transform.LookAt(ctx.player.transform.position);
            ctx.cam = cam;
            return cam;
        }

        /// <summary>
        /// Large trigger under the whole stage. The instructor's HitAndSetTransform returns the
        /// fallen ball to the start; extra components are added for crates.
        /// </summary>
        public static GameObject CreateKillZone(StageContext ctx)
        {
            var go = new GameObject("FallRespawnZone");
            go.transform.position = new Vector3(0, -16f, 0);
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(400f, 6f, 400f);
            Wire.SetTransformWorld(go, "Player", ctx.player.transform, ctx.W(ctx.spawnLevel), Vector3.zero);
            ctx.killZone = go;
            return go;
        }

        public static void AddCrateRespawn(StageContext ctx, GameObject crate)
        {
            Wire.SetTransformSelf(ctx.killZone, crate.name, crate.transform.position, new Vector3(0, LevelYaw, 0));
        }

        // ================================================================== placement helpers
        public static GameObject Place(StageContext ctx, string prefab, Transform parent, Vector3 levelPos, float yaw = 0f, float scale = 1f, string name = null, bool isStatic = true)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(ctx.lib[prefab], ctx.scene);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = parent == ctx.level || IsUnderLevel(ctx, parent) ? LevelToLocal(ctx, parent, levelPos) : levelPos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * scale;
            if (name != null) go.name = name;
            if (isStatic) MakeStatic(go);
            return go;
        }

        static bool IsUnderLevel(StageContext ctx, Transform t)
        {
            for (var p = t; p != null; p = p.parent) if (p == ctx.level) return true;
            return false;
        }

        /// <summary>Group transforms under Level are identity-offset, so level coordinates = local coordinates.</summary>
        static Vector3 LevelToLocal(StageContext ctx, Transform parent, Vector3 levelPos)
        {
            return parent.InverseTransformPoint(ctx.level.TransformPoint(levelPos));
        }

        public static void MakeStatic(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponent<Animation>() != null || t.GetComponentInParent<Animation>() != null) continue;
                if (t.GetComponent<Rigidbody>() != null || t.GetComponent<FloatBob>() != null || t.GetComponentInParent<FloatBob>() != null) continue;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            }
        }

        public static void ClearStatic(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        }

        public static GameObject Empty(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        // ================================================================== islands
        /// <summary>Creates a stage-specific floating island (mesh saved as an asset) with an invisible rim guard.</summary>
        public static IslandData Island(StageContext ctx, string name, Vector3 center, float hx, float hz, int seed, float exponent, IList<Vector2> openingsLevel, float depthMul = 1f, bool scatter = true, IslandStyle? style = null)
        {
            var st = style ?? ctx.theme.style;
            var data = ModelLibrary.Island(name, hx, hz, seed, st, exponent, depthMul);
            string dir = $"{AssetIO.Root}/Models/Stages/Stage{ctx.stage}";
            var mesh = AssetIO.SaveMesh(data.mesh, $"{dir}/{name}.asset");
            var go = LibraryBuilder.Visual(name, mesh, ctx.lib.atlas);
            go.transform.SetParent(ctx.islands, false);
            go.transform.localPosition = center;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            MakeStatic(go);

            var openings = new List<Vector3>();
            if (openingsLevel != null)
                foreach (var o in openingsLevel) openings.Add(new Vector3(o.x - center.x, o.y - center.z, 1.55f));
            var guardMesh = AssetIO.SaveMesh(ModelLibrary.EdgeGuard(name + "_EdgeGuard", data.top, 0.25f, 2.6f, openings), $"{dir}/{name}_EdgeGuard.asset", false);
            var guard = new GameObject("EdgeGuard (invisible)");
            guard.transform.SetParent(go.transform, false);
            guard.AddComponent<MeshCollider>().sharedMesh = guardMesh;
            ctx.areas.Add(new IslandArea { center = center, hx = hx, hz = hz, exponent = exponent, scatter = scatter });
            return data;
        }

        public static GameObject DecorIslet(StageContext ctx, Vector3 levelPos, float yaw, float scale, params (string prefab, Vector3 offset, float yaw, float scale)[] items)
        {
            var root = Place(ctx, ctx.theme.islet, ctx.decor, levelPos, yaw, scale, null, false);
            root.GetComponent<MeshCollider>().enabled = false;
            var bob = root.AddComponent<FloatBob>();
            bob.amplitude = ctx.R(0.18f, 0.35f);
            bob.speed = ctx.R(0.35f, 0.6f);
            foreach (var it in items)
            {
                var c = (GameObject)PrefabUtility.InstantiatePrefab(ctx.lib[it.prefab], ctx.scene);
                c.transform.SetParent(root.transform, false);
                c.transform.localPosition = it.offset;
                c.transform.localRotation = Quaternion.Euler(0, it.yaw, 0);
                c.transform.localScale = Vector3.one * it.scale;
                foreach (var col in c.GetComponentsInChildren<Collider>()) col.enabled = false;
            }
            return root;
        }

        // ================================================================== paths, fences, bridges
        /// <summary>Two-tile-wide paved path between two level points (axis aligned on x or z).</summary>
        public static void Path(StageContext ctx, Vector3 from, Vector3 to, int width = 2, float brokenChance = 0f)
        {
            var group = Group(ctx.environment, $"Path_{from.x:0}_{from.z:0}");
            Vector3 d = to - from;
            float len = new Vector2(d.x, d.z).magnitude;
            Vector3 dir = new Vector3(d.x, 0, d.z).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            int steps = Mathf.Max(1, Mathf.RoundToInt(len));
            for (int i = 0; i <= steps; i++)
            {
                for (int w = 0; w < width; w++)
                {
                    if (brokenChance > 0f && ctx.rng.NextDouble() < brokenChance) continue;
                    float off = (w - (width - 1) * 0.5f);
                    Vector3 p = from + dir * (len * i / steps) + side * off;
                    p.y = from.y + 0.005f;
                    bool checker = ((i + w) % 2) == 0;
                    string tile = ctx.rng.NextDouble() < 0.1 ? ctx.theme.tileRune : checker ? ctx.theme.tileA : ctx.theme.tileB;
                    float yaw = 90f * ctx.rng.Next(0, 4) + ctx.R(-3f, 3f);
                    Place(ctx, tile, group, p, yaw, 1f);
                }
            }
            float minX = Mathf.Min(from.x, to.x) - width * 0.5f - 0.6f, maxX = Mathf.Max(from.x, to.x) + width * 0.5f + 0.6f;
            float minZ = Mathf.Min(from.z, to.z) - width * 0.5f - 0.6f, maxZ = Mathf.Max(from.z, to.z) + width * 0.5f + 0.6f;
            ctx.keepClear.Add(Rect.MinMaxRect(minX, minZ, maxX, maxZ));
        }

        public static void KeepClear(StageContext ctx, Vector3 center, float halfX, float halfZ)
        {
            ctx.keepClear.Add(Rect.MinMaxRect(center.x - halfX, center.z - halfZ, center.x + halfX, center.z + halfZ));
        }

        /// <summary>Fence segments (2 m prefab, stretched to fit) from a to b.</summary>
        public static void FenceLine(StageContext ctx, Vector3 a, Vector3 b, string prefab = "Fence")
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            int count = Mathf.Max(1, Mathf.RoundToInt(len / 2f));
            float segLen = len / count;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90f;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = a + d * ((i + 0.5f) / count);
                var f = Place(ctx, prefab, ctx.props, p, yaw, 1f, "Fence");
                f.transform.localScale = new Vector3(segLen / 2f, 1f, 1f);
            }
        }

        public static GameObject RopeBridge(StageContext ctx, string name, Vector3 start, float yaw, float length)
        {
            var go = LibraryBuilder.BuildRopeBridge(ctx.lib, $"RopeBridge_{length:0.0}m".Replace('.', '_'), length, 150 + ctx.stage);
            go.name = name;
            go.transform.SetParent(ctx.bridges, false);
            go.transform.localPosition = start;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            MakeStatic(go);
            return go;
        }

        public static GameObject StoneBridge(StageContext ctx, string name, Vector3 start, float yaw, float length, Pal stone, Pal trim)
        {
            string meshName = $"StoneBridge_S{ctx.stage}_{name}";
            var go = LibraryBuilder.BuildStoneBridge(ctx.lib, meshName, length, stone, trim, $"Stages/Stage{ctx.stage}/{meshName}", 160 + ctx.stage);
            go.name = name;
            go.transform.SetParent(ctx.bridges, false);
            go.transform.localPosition = start;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            MakeStatic(go);
            return go;
        }

        /// <summary>
        /// Mechanical stone bridge hidden 5 m below the gap. A switch plays the legacy clip
        /// "Bridge_Rise" on its Mover through the instructor's HitAndPlayAnimation.
        /// </summary>
        public static Animation RisingBridge(StageContext ctx, string name, Vector3 start, float yaw, float length, Pal stone, Pal trim)
        {
            var root = new GameObject(name);
            root.transform.SetParent(ctx.puzzle, false);
            root.transform.localPosition = start;
            root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var mover = Empty(root.transform, "Mover", new Vector3(0, -5f, 0));
            var anim = mover.AddComponent<Animation>();
            AnimationUtility.SetAnimationClips(anim, new[] { ctx.lib.bridgeRise });
            anim.playAutomatically = false;
            anim.clip = null;
            anim.cullingType = AnimationCullingType.AlwaysAnimate;
            var rb = mover.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            string meshName = $"RisingBridge_S{ctx.stage}_{name}";
            var deck = LibraryBuilder.BuildStoneBridge(ctx.lib, meshName, length, stone, trim, $"Stages/Stage{ctx.stage}/{meshName}", 170 + ctx.stage);
            deck.name = "Deck";
            deck.transform.SetParent(mover.transform, false);
            // glowing rune strip so the mechanism reads clearly
            return anim;
        }

        // ================================================================== scatter
        public static void ScatterFoliage(StageContext ctx, int perIslandBase, float density = 1f)
        {
            int ai = 0;
            foreach (var area in ctx.areas)
            {
                ai++;
                if (!area.scatter) continue;
                float areaSize = area.hx * area.hz;
                int grassCount = Mathf.RoundToInt(perIslandBase * density * areaSize / 30f);
                int flowerCount = Mathf.RoundToInt(grassCount * 0.45f);
                int bushCount = Mathf.RoundToInt(grassCount * 0.12f);
                var g = Group(ctx.foliage, "Island" + ai);
                ScatterSet(ctx, area, g, ctx.theme.grass, grassCount, 0.8f, 1.3f, 0.55f, 0.3f);
                ScatterSet(ctx, area, g, ctx.theme.flowers, flowerCount, 0.8f, 1.2f, 0.6f, 0.4f);
                ScatterSet(ctx, area, g, ctx.theme.bushes, bushCount, 0.8f, 1.15f, 0.82f, 0.4f);
            }
        }

        static void ScatterSet(StageContext ctx, IslandArea area, Transform parent, string[] prefabs, int count, float sMin, float sMax, float minEdge, float clearPad)
        {
            int placed = 0, tries = 0;
            while (placed < count && tries < count * 30)
            {
                tries++;
                float u = ctx.R(-1f, 1f), v = ctx.R(-1f, 1f);
                float e = area.exponent;
                float f = Mathf.Pow(Mathf.Abs(u), e) + Mathf.Pow(Mathf.Abs(v), e);
                if (f > 0.9f) continue;
                // bias toward the rim so the playable centre stays readable
                if (f < minEdge * minEdge && ctx.rng.NextDouble() < 0.75) continue;
                Vector3 p = area.center + new Vector3(u * area.hx, 0f, v * area.hz);
                bool blocked = false;
                foreach (var r in ctx.keepClear)
                {
                    var rr = new Rect(r.xMin - clearPad, r.yMin - clearPad, r.width + clearPad * 2f, r.height + clearPad * 2f);
                    if (rr.Contains(new Vector2(p.x, p.z))) { blocked = true; break; }
                }
                if (blocked) continue;
                string prefab = prefabs[ctx.rng.Next(prefabs.Length)];
                Place(ctx, prefab, parent, p, ctx.R(0f, 360f), ctx.R(sMin, sMax));
                placed++;
            }
        }

        // ================================================================== hints & waypoints
        public static void Hint(StageContext ctx, Vector3 levelPos, Vector3 size, string message, float duration = 6f, bool once = true)
        {
            var go = Empty(ctx.hints, "Hint_" + ctx.hints.childCount, levelPos);
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.center = new Vector3(0, size.y * 0.5f, 0);
            bc.size = size;
            var hz = go.AddComponent<HintZone>();
            hz.message = message;
            hz.duration = duration;
            hz.showOnce = once;
        }

        public static void Waypoint(StageContext ctx, string name, Vector3 levelPos)
        {
            var go = Empty(ctx.waypoints, name, levelPos);
            go.tag = "EditorOnly";
        }

        // ================================================================== finish
        public static void Finish(StageContext ctx)
        {
            if (ctx.stage > 0)
            {
                var pathToChapter = $"{AssetIO.Root}/Prefabs/Waygates/Chapter{ctx.stage}.prefab";
                var chapter = AssetDatabase.LoadAssetAtPath<GameObject>(pathToChapter);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(chapter, ctx.level);
                instance.transform.localPosition = new Vector3(0, 0, 65);
            }
            StageArt.Decorate(ctx.scene, ctx.stage);
            if (ctx.waypoints != null) ctx.waypoints.SetAsLastSibling();
            string path = $"{ScenesDir}/{ctx.theme.sceneName}.unity";
            AssetIO.EnsureFolder(ScenesDir);
            // keep the previously generated version of this scene (one backup slot, no pile-up)
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                string backupDir = ScenesDir + "/_PreviousGeneration";
                AssetIO.EnsureFolder(backupDir);
                string backup = $"{backupDir}/{ctx.theme.sceneName}_previous.unity";
                AssetDatabase.DeleteAsset(backup);
                AssetDatabase.CopyAsset(path, backup);
            }
            EditorSceneManager.MarkSceneDirty(ctx.scene);
            EditorSceneManager.SaveScene(ctx.scene, path);
            Debug.Log($"[PuzzleGame] Saved {path}");
        }
    }

    /// <summary>Configures the instructor's condition/action scripts (fields are public on those components).</summary>
    public static class Wire
    {
        public static HitAndShowHide ShowHide(GameObject on, string objectName, GameObject target, bool show, bool cancelOnExit)
        {
            var c = on.AddComponent<HitAndShowHide>();
            c.checkType = HitAndShowHide.CheckType.Trigger;
            c.objectName = objectName;
            c.target = target;
            c.action = show ? HitAndShowHide.ShowHide.Show : HitAndShowHide.ShowHide.Hide;
            c.cancelOnExit = cancelOnExit;
            return c;
        }

        public static HitAndPlayAnimation PlayAnimation(GameObject on, string objectName, Animation target, string enter, string exit)
        {
            var c = on.AddComponent<HitAndPlayAnimation>();
            c.checkType = HitAndPlayAnimation.CheckType.Trigger;
            c.objectName = objectName;
            c.target = target;
            c.enterAnimName = enter;
            c.exitAnimName = exit;
            return c;
        }

        public static HitAndClone Clone(GameObject on, string objectName, Transform sourcePrefab, Transform start, Transform parent)
        {
            var c = on.AddComponent<HitAndClone>();
            c.checkType = HitAndClone.CheckType.Trigger;
            c.objectName = objectName;
            c.sourcePrefab = sourcePrefab;
            c.startPosition = start;
            c.cloneParent = parent;
            c.useRepeating = false;
            c.cancelWhenExit = false;
            c.interval = 1f;
            return c;
        }

        public static HitAndDestroy DestroyTarget(GameObject on, string objectName, GameObject target)
        {
            var c = on.AddComponent<HitAndDestroy>();
            c.checkType = HitAndDestroy.CheckType.Trigger;
            c.objectName = objectName;
            c.destroySelf = false;
            c.target = target;
            return c;
        }

        public static HitAndDestroy DestroyIncoming(GameObject on, string objectName)
        {
            var c = on.AddComponent<HitAndDestroy>();
            c.checkType = HitAndDestroy.CheckType.Trigger;
            c.objectName = objectName;
            c.destroySelf = true;
            c.target = null;
            return c;
        }

        public static HitAndSetTransform SetTransformWorld(GameObject on, string objectName, Transform target, Vector3 worldPos, Vector3 worldEuler)
        {
            var c = on.AddComponent<HitAndSetTransform>();
            c.checkType = HitAndSetTransform.CheckType.Trigger;
            c.objectName = objectName;
            c.onSelf = false;
            c.target = target;
            c.position = worldPos;
            c.rotation = worldEuler;
            c.scale = Vector3.one;
            c.space = HitAndSetTransform.Space.World;
            return c;
        }

        public static HitAndSetTransform SetTransformSelf(GameObject on, string objectName, Vector3 worldPos, Vector3 worldEuler)
        {
            var c = on.AddComponent<HitAndSetTransform>();
            c.checkType = HitAndSetTransform.CheckType.Trigger;
            c.objectName = objectName;
            c.onSelf = true;
            c.target = null;
            c.position = worldPos;
            c.rotation = worldEuler;
            c.scale = Vector3.one;
            c.space = HitAndSetTransform.Space.World;
            return c;
        }

        public static HitAndLoadScene LoadScene(GameObject on, string objectName, string scene)
        {
            var c = on.AddComponent<HitAndLoadScene>();
            c.checkType = HitAndLoadScene.CheckType.Trigger;
            c.objectName = objectName;
            c.loadSceneName = scene;
            return c;
        }

        /// <summary>Pressure plate: hides/shows targets while the named object rests on it and animates the plate.</summary>
        public static void Plate(GameObject plate, string objectName, GameObject hideWhilePressed, GameObject showWhilePressed)
        {
            if (hideWhilePressed) ShowHide(plate, objectName, hideWhilePressed, false, true);
            if (showWhilePressed) ShowHide(plate, objectName, showWhilePressed, true, true);
            var mover = plate.transform.Find("Mover").GetComponent<Animation>();
            PlayAnimation(plate, objectName, mover, "Plate_Down", "Plate_Up");
        }

        /// <summary>Floor switch for the ball: presses its cap and optionally plays a clip on another object.</summary>
        public static void Switch(GameObject sw, Animation target, string clip)
        {
            var mover = sw.transform.Find("Mover").GetComponent<Animation>();
            PlayAnimation(sw, "Player", mover, "Button_Down", "Button_Up");
            if (target != null) PlayAnimation(sw, "Player", target, clip, "");
        }
    }
}

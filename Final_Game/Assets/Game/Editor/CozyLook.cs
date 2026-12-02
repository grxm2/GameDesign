using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Cozy / nostalgic atmosphere pass (Monument Valley pastels + Animal Crossing vintage warmth):
    /// pastel sky gradients, warm low sun with lavender-lifted shadows, distance haze, drifting
    /// fluffy clouds above and below the isles, floating pollen motes and a warm film grade.
    /// Menu: Tools/Puzzle Game/Apply cozy lighting and atmosphere. Safe to run repeatedly.
    /// </summary>
    public static class CozyLook
    {
        const string Root = AssetIO.Root;
        const string LayerName = "Cozy Atmosphere";
        static readonly string[] Styles = { "Forest", "Ruins", "Crystal" };

        static Color H(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        struct Look
        {
            public string upper, horizon, lower, skyCloud;
            public string sun; public float sunIntensity;
            public string ambSky, ambEquator, ambGround;
            public string cloudTop, cloudBottom;
            public string shadowTint, highlightTint;
            public string mote;
        }

        static readonly Look[] Looks =
        {
            new Look // Floating Forest + menu: peach sky, mint haze, soft teal depths
            {
                upper = "#F3D0B2", horizon = "#E6EDD8", lower = "#8DC4BF", skyCloud = "#FFF7EC",
                sun = "#FFE2BF", sunIntensity = 1.12f,
                ambSky = "#C6DAD8", ambEquator = "#D5CCC4", ambGround = "#9890AE",
                cloudTop = "#FFFCF6", cloudBottom = "#BFC7EA",
                shadowTint = "#7E78A6", highlightTint = "#A8876A", mote = "#FFF1C9"
            },
            new Look // Ancient Ruins: same fresh daylight as the forest (peach top, mint haze, teal depths)
            {        // so the warm sandstone pops against a cool sky instead of drowning in orange
                upper = "#F4D3B6", horizon = "#E8EEDC", lower = "#94C6C4", skyCloud = "#FFF8EE",
                sun = "#FFE6C6", sunIntensity = 1.08f,
                ambSky = "#C8DBD9", ambEquator = "#D6CEC6", ambGround = "#9A93AE",
                cloudTop = "#FFFCF6", cloudBottom = "#C2C8E8",
                shadowTint = "#7F79A6", highlightTint = "#A6876C", mote = "#FFF1C9"
            },
            new Look // Crystal Sanctuary: dreamy lilac dusk
            {
                upper = "#E6BED8", horizon = "#E5DCF0", lower = "#9C9ED2", skyCloud = "#FFF4FA",
                sun = "#FFE3EC", sunIntensity = 1.08f,
                ambSky = "#D2CCE6", ambEquator = "#CEC3D9", ambGround = "#8C88B4",
                cloudTop = "#FFFBFE", cloudBottom = "#B8B3E6",
                shadowTint = "#6F74AE", highlightTint = "#A88596", mote = "#F4E8FF"
            }
        };

        [MenuItem("Tools/Puzzle Game/Apply cozy lighting and atmosphere", priority = 70)]
        public static void ApplyAll()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string initial = SceneManager.GetActiveScene().path;
            var names = new[] { GameFlow.MainMenuScene }.Concat(GameFlow.StageScenes).ToArray();
            for (int i = 0; i < names.Length; i++)
            {
                var scene = EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(names[i]), OpenSceneMode.Single);
                var cam = Camera.main;
                if (!cam) continue;
                Apply(cam, Mathf.Max(0, i - 1));
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            if (!Application.isBatchMode && !string.IsNullOrEmpty(initial)) EditorSceneManager.OpenScene(initial);
            Debug.Log("[CozyLook] Cozy lighting and atmosphere applied to " + names.Length + " scenes.");
        }

        /// <summary>Applies the look to the active scene for the given style (0 forest, 1 ruins, 2 crystal).</summary>
        public static void Apply(Camera camera, int style)
        {
            style = Mathf.Clamp(style, 0, 2);
            var look = Looks[style];

            // ---------------------------------------------------------------- sky
            var sky = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/M_SkyDome_" + Styles[style] + ".mat");
            if (sky)
            {
                sky.SetColor("_Upper", H(look.upper));
                sky.SetColor("_Horizon", H(look.horizon));
                sky.SetColor("_Lower", H(look.lower));
                sky.SetColor("_Cloud", H(look.skyCloud));
                sky.SetColor("_CloudShade", H(look.cloudBottom));
                sky.SetFloat("_CloudAmount", 0.92f);
                sky.SetFloat("_CloudSpeed", 0.012f);
                sky.SetFloat("_CloudOffset", style * 4.7f);
                EditorUtility.SetDirty(sky);
                RenderSettings.skybox = sky;
                camera.clearFlags = CameraClearFlags.Skybox;
            }
            camera.backgroundColor = H(look.lower);

            // ---------------------------------------------------------------- light
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = H(look.ambSky);
            RenderSettings.ambientEquatorColor = H(look.ambEquator);
            RenderSettings.ambientGroundColor = H(look.ambGround);
            var sun = RenderSettings.sun;
            if (!sun) sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            if (sun)
            {
                sun.color = H(look.sun);
                sun.intensity = look.sunIntensity;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.5f;
                sun.shadowBias = 0.04f;
                sun.shadowNormalBias = 0.3f;
                // lower, warmer afternoon sun from the side for long soft shadows
                sun.transform.rotation = Quaternion.Euler(42f, sun.transform.eulerAngles.y, 0f);
            }

            // ---------------------------------------------------------------- world bounds
            Bounds land = LandBounds(camera);
            float ground = land.max.y;

            // ---------------------------------------------------------------- haze
            float depth = Vector3.Dot(land.center - camera.transform.position, camera.transform.forward);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Color.Lerp(H(look.horizon), H(look.lower), 0.5f);
            RenderSettings.fogStartDistance = depth + 10f;
            RenderSettings.fogEndDistance = depth + 75f;

            // ---------------------------------------------------------------- clouds + motes
            var old = GameObject.Find(LayerName);
            if (old) Object.DestroyImmediate(old);
            var layer = new GameObject(LayerName);
            BuildClouds(layer.transform, land, ground, style, look, camera);
            BuildMotes(layer.transform, land, ground, look);

            // ---------------------------------------------------------------- camera grade
            camera.allowHDR = true;
            var grade = camera.GetComponent<CozyGrade>();
            if (!grade) grade = camera.gameObject.AddComponent<CozyGrade>();
            grade.shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Materials/WaygateCozyGrade.shader");
            grade.shadowTint = H(look.shadowTint);
            grade.highlightTint = H(look.highlightTint);
            grade.bloomIntensity = 0.22f;
            grade.bloomThreshold = 0.9f;
            grade.fade = 0.4f;
            EditorUtility.SetDirty(grade);
        }

        static Bounds LandBounds(Camera camera)
        {
            var level = GameObject.Find("Level");
            var colliders = level ? level.GetComponentsInChildren<MeshCollider>(true) : new MeshCollider[0];
            var islands = level ? level.transform.Find("Islands") : null;
            if (islands) colliders = islands.GetComponentsInChildren<MeshCollider>(true);
            if (colliders.Length == 0)
            {
                Vector3 c = camera.transform.position + camera.transform.forward * 40f;
                return new Bounds(new Vector3(c.x, 0f, c.z), new Vector3(20f, 1f, 20f));
            }
            var b = colliders[0].bounds;
            foreach (var c in colliders) b.Encapsulate(c.bounds);
            // islands hang deep below; the walkable tops sit near their upper bound
            return b;
        }

        // ------------------------------------------------------------------------ clouds
        static void BuildClouds(Transform layer, Bounds land, float ground, int style, Look look, Camera camera)
        {
            var root = new GameObject("Clouds").transform;
            root.SetParent(layer, false);
            var mat = CloudMaterial(style, look);
            var meshes = CloudMeshes();
            var rng = new System.Random(4021 + style * 97);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Physics.SyncTransforms();

            Vector3 c = land.center;
            float ex = land.extents.x, ez = land.extents.z;
            float minX = c.x - ex - 30f, maxX = c.x + ex + 30f;

            void Spawn(string name, Vector3 pos, float scale)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, R(-25f, 25f), 0f);
                go.transform.localScale = new Vector3(scale, scale * R(0.8f, 1f), scale * R(0.8f, 1.1f));
                go.AddComponent<MeshFilter>().sharedMesh = meshes[rng.Next(meshes.Length)];
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                GameObjectUtility.SetStaticEditorFlags(go, 0);
            }

            // Everything solid in the level (islands, decor islets, bridges, props) as boxes.
            var levelRoot = GameObject.Find("Level");
            // Every renderer in the scene except the sky layer itself and the player/UI.
            var solids = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(r => !(r is ParticleSystemRenderer) && !r.transform.IsChildOf(layer) && r.bounds.size.sqrMagnitude < 40000f)
                .Select(r => r.bounds).ToList();

            bool OverLand(Vector3 p, float radius)
            {
                foreach (var sb in solids)
                {
                    if (p.x < sb.min.x - radius || p.x > sb.max.x + radius) continue;
                    if (p.z < sb.min.z - radius || p.z > sb.max.z + radius) continue;
                    if (p.y > sb.max.y + radius * 1.2f || p.y < sb.min.y - radius) continue;
                    return true;
                }
                for (int k = 0; k < 5; k++)
                {
                    Vector3 o = k == 0 ? Vector3.zero : Quaternion.Euler(0, k * 90f, 0) * Vector3.forward * radius;
                    if (Physics.Raycast(new Vector3(p.x + o.x, ground + 30f, p.z + o.z), Vector3.down, 60f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
                }
                return false;
            }

            // A soft sea of clouds well below the isles.
            int sea = 11;
            for (int i = 0; i < sea; i++)
            {
                float lane = (i + (float)rng.NextDouble() * 0.6f) / sea;
                var p = new Vector3(Mathf.Lerp(minX, maxX, lane), ground - R(15f, 19f), c.z + R(-ez - 10f, ez + 6f));
                Spawn("Sea cloud", p, R(3.6f, 5.4f));
            }
            // Puffs drifting between the isles: deep under the islands, and only in lanes behind or in
            // front of the whole level, so a drifting puff never floats over a bridge gap and hides it.
            int placed = 0;
            for (int tries = 0; tries < 120 && placed < 6; tries++)
            {
                bool far = rng.NextDouble() < 0.6;
                float laneZ = far ? R(c.z + ez + 4f, c.z + ez + 9f) : R(c.z - ez - 9f, c.z - ez - 5f);
                var p = new Vector3(R(c.x - ex - 4f, c.x + ex + 4f), ground - R(14f, 17f), laneZ);
                float s = R(1.4f, 2.3f);
                if (OverLand(p, s * 2.4f)) continue;
                Spawn("Drift cloud", p, s);
                placed++;
            }
            // Little cartoon puffs hugging the far edges of the islands.
            var level = GameObject.Find("Level");
            var islands = level ? level.transform.Find("Islands") : null;
            if (islands)
            {
                foreach (var col in islands.GetComponentsInChildren<MeshCollider>(true))
                {
                    var b = col.bounds;
                    if (b.extents.x < 2.5f) continue;
                    int want = 2, got = 0;
                    for (int tries = 0; tries < 30 && got < want; tries++)
                    {
                        // back half only (the camera looks from -z)
                        float ang = R(-70f, 70f) * Mathf.Deg2Rad;
                        var dir = new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang));
                        var p = new Vector3(b.center.x + dir.x * (b.extents.x + 2.4f), b.max.y + R(0.0f, 0.9f), b.center.z + dir.z * (b.extents.z + 2.4f));
                        float sc = R(0.55f, 0.9f);
                        if (OverLand(p, sc * 0.9f)) continue;
                        // don't let a puff line up with anything behind it from the camera's view
                        var behind = new Ray(p, camera.transform.forward);
                        bool blocks = false;
                        foreach (var sb in solids)
                        {
                            var grown = sb; grown.Expand(sc * 2.2f);
                            if (grown.IntersectRay(behind, out float hit) && hit < 120f) { blocks = true; break; }
                        }
                        if (blocks) continue;
                        Spawn("Island puff", p, sc);
                        got++;
                    }
                }
            }

            // island puffs stay put and only bob gently
            var puffRoot = new GameObject("Island puffs").transform;
            puffRoot.SetParent(layer, false);
            foreach (var t in root.Cast<Transform>().Where(t => t.name == "Island puff").ToList()) t.SetParent(puffRoot, true);
            var puffBob = puffRoot.gameObject.AddComponent<CloudDrift>();
            puffBob.wind = Vector3.zero;
            puffBob.minX = minX - 100f; puffBob.maxX = maxX + 100f;
            puffBob.bob = 0.1f;

            var drift = root.gameObject.AddComponent<CloudDrift>();
            drift.minX = minX;
            drift.maxX = maxX;
            drift.wind = new Vector3(0.22f, 0f, 0f);
            drift.bob = 0.2f;
        }

        static Material CloudMaterial(int style, Look look)
        {
            string path = Root + "/Materials/M_Cloud_" + Styles[style] + ".mat";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Materials/WaygateSoftCloud.shader");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetColor("_Top", H(look.cloudTop));
            mat.SetColor("_Bottom", H(look.cloudBottom));
            mat.SetColor("_Rim", Color.white);
            mat.SetFloat("_RimPower", 2f);
            mat.SetFloat("_RimStrength", 0.5f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Mesh[] cloudCache;

        static Mesh[] CloudMeshes()
        {
            if (cloudCache != null && cloudCache.All(m => m)) return cloudCache;
            var sphere = Sphere(18, 12);
            cloudCache = new Mesh[4];
            for (int v = 0; v < 4; v++)
            {
                string path = Root + "/Models/Clouds/Cloud_" + v + ".asset";
                var rng = new System.Random(77 + v * 13);
                float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
                var parts = new List<CombineInstance>();
                // flattened base that ties the puffs together
                parts.Add(new CombineInstance { mesh = sphere, transform = Matrix4x4.TRS(new Vector3(0, 0.15f, 0), Quaternion.identity, new Vector3(3.4f, 0.75f, 1.6f)) });
                int puffs = 5 + v % 3;
                for (int i = 0; i < puffs; i++)
                {
                    float t = puffs == 1 ? 0.5f : i / (float)(puffs - 1);
                    float x = Mathf.Lerp(-1.45f, 1.45f, t) + R(-0.15f, 0.15f);
                    float mid = 1f - Mathf.Abs(t - 0.5f) * 1.3f;
                    float r = Mathf.Lerp(0.55f, 1.05f, mid) * R(0.85f, 1.1f);
                    float z = R(-0.35f, 0.35f);
                    parts.Add(new CombineInstance { mesh = sphere, transform = Matrix4x4.TRS(new Vector3(x, r * 0.55f, z), Quaternion.identity, Vector3.one * r * 2f) });
                }
                // one or two puffs on top for a cumulus shape
                parts.Add(new CombineInstance { mesh = sphere, transform = Matrix4x4.TRS(new Vector3(R(-0.5f, 0.3f), 1.15f, R(-0.2f, 0.2f)), Quaternion.identity, Vector3.one * R(1.3f, 1.7f)) });
                if (v % 2 == 0)
                    parts.Add(new CombineInstance { mesh = sphere, transform = Matrix4x4.TRS(new Vector3(R(0.4f, 0.9f), 0.95f, R(-0.2f, 0.2f)), Quaternion.identity, Vector3.one * R(1.0f, 1.3f)) });
                var mesh = new Mesh { name = "Cloud_" + v };
                mesh.CombineMeshes(parts.ToArray(), true, true);
                mesh.RecalculateBounds();
                AssetIO.EnsureFolder(Root + "/Models/Clouds");
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing) { EditorUtility.CopySerialized(mesh, existing); cloudCache[v] = existing; }
                else { AssetDatabase.CreateAsset(mesh, path); cloudCache[v] = mesh; }
            }
            Object.DestroyImmediate(sphere);
            return cloudCache;
        }

        static Mesh Sphere(int lon, int lat)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            for (int y = 0; y <= lat; y++)
            {
                float v = y / (float)lat;
                float phi = v * Mathf.PI;
                for (int x = 0; x <= lon; x++)
                {
                    float theta = x / (float)lon * Mathf.PI * 2f;
                    var n = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    verts.Add(n * 0.5f);
                    norms.Add(n);
                }
            }
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = y * (lon + 1) + x, b = a + lon + 1;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(b); tris.Add(a + 1); tris.Add(b + 1);
                }
            var m = new Mesh();
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetTriangles(tris, 0);
            return m;
        }

        // ------------------------------------------------------------------------ motes
        static void BuildMotes(Transform layer, Bounds land, float ground, Look look)
        {
            var go = new GameObject("Pollen motes");
            go.transform.SetParent(layer, false);
            go.transform.position = new Vector3(land.center.x, ground + 2.2f, land.center.z);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
            Color mote = H(look.mote);
            main.startColor = new ParticleSystem.MinMaxGradient(mote, Color.white);
            main.maxParticles = 140;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.004f;
            main.playOnAwake = true;

            var emission = ps.emission;
            emission.rateOverTime = 14f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(land.size.x + 8f, 4.5f, land.size.z + 8f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.2f), new GradientAlphaKey(0.85f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.22f;
            noise.scrollSpeed = 0.12f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = MoteMaterial();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortMode = ParticleSystemSortMode.None;
        }

        static Material MoteMaterial()
        {
            string texPath = Root + "/Textures/T_SoftDot.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (!tex)
            {
                var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                        float a = Mathf.Clamp01(1f - d);
                        a = a * a * (3f - 2f * a);
                        float core = Mathf.Clamp01(1f - d * 2.2f);
                        t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Max(a * 0.55f, core)));
                    }
                t.Apply();
                tex = AssetIO.SavePng(t, texPath, imp =>
                {
                    imp.alphaIsTransparency = true;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.mipmapEnabled = true;
                });
            }
            string matPath = Root + "/Materials/M_PollenMote.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended") ?? Shader.Find("Particles/Standard Unlit");
            if (!mat) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
            mat.shader = shader;
            mat.mainTexture = tex;
            if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}

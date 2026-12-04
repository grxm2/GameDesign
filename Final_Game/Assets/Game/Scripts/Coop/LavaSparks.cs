using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Tiny glowing cubes thrown out of the lava-stone buttons by the kids' feet: fast sparks that fall back
    /// (a press) and slow embers that drift up (standing on a lit button). One pooled set for the whole scene,
    /// no particle system and no lights; the cubes match the kids' blocky look.
    /// </summary>
    public sealed class LavaSparks : MonoBehaviour
    {
        struct Spark
        {
            public Transform t;
            public Renderer r;
            public Vector3 v, spin;
            public float age, life, size, lift;
            public Color c;
            public bool on;
        }

        const int Max = 96;
        static LavaSparks instance;
        readonly Spark[] pool = new Spark[Max];
        Material mat;
        Mesh cube;
        MaterialPropertyBlock block;
        int next;

        static LavaSparks Get()
        {
            if (instance) return instance;
            var go = new GameObject("LavaSparks") { hideFlags = HideFlags.DontSave };
            instance = go.AddComponent<LavaSparks>();
            return instance;
        }

        void Init()
        {
            if (mat) return;
            mat = new Material(Shader.Find("Sprites/Default")) { name = "LavaSparks", hideFlags = HideFlags.DontSave };
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube = tmp.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) Destroy(tmp); else DestroyImmediate(tmp);
            block = new MaterialPropertyBlock();
        }

        /// <summary>Fast sparks: thrown up and out from a point, then fall back with gravity.</summary>
        public static void Burst(Vector3 at, Color color, int count, float speed, float size = 0.055f)
        {
            var s = Get();
            for (int i = 0; i < count; i++)
            {
                Vector2 d = Random.insideUnitCircle.normalized;
                var v = new Vector3(d.x, 0f, d.y) * speed * Random.Range(0.35f, 1f) + Vector3.up * speed * Random.Range(0.8f, 1.5f);
                s.Spawn(at + new Vector3(d.x, 0, d.y) * 0.05f, v, color, Random.Range(0.35f, 0.7f), size * Random.Range(0.6f, 1.2f), -9f);
            }
        }

        /// <summary>One slow ember drifting up off the hot stone.</summary>
        public static void Ember(Vector3 at, Color color, float size = 0.04f)
        {
            var v = new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(0.35f, 0.7f), Random.Range(-0.12f, 0.12f));
            Get().Spawn(at, v, color, Random.Range(0.9f, 1.5f), size * Random.Range(0.7f, 1.2f), 0.25f);
        }

        void Spawn(Vector3 at, Vector3 v, Color c, float life, float size, float lift)
        {
            Init();
            ref var s = ref pool[next];
            next = (next + 1) % Max;
            if (!s.t)
            {
                var go = new GameObject("Spark") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = cube;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                s.t = go.transform; s.r = r;
            }
            s.t.position = at;
            s.t.rotation = Random.rotation;
            s.v = v; s.spin = Random.insideUnitSphere * 720f;
            s.age = 0f; s.life = life; s.size = size; s.lift = lift; s.c = c; s.on = true;
            s.t.gameObject.SetActive(true);
            Draw(ref s);
        }

        void Update() => Advance(Time.deltaTime);

        /// <summary>Moves every spark on by dt (Update does this; editor previews call it by hand).</summary>
        public static void Advance(float dt)
        {
            if (instance) instance.Step(dt);
        }

        void Step(float dt)
        {
            if (dt <= 0f) return;
            for (int i = 0; i < Max; i++)
            {
                ref var s = ref pool[i];
                if (!s.on) continue;
                s.age += dt;
                if (s.age >= s.life || !s.t) { s.on = false; if (s.t) s.t.gameObject.SetActive(false); continue; }
                s.v += Vector3.up * s.lift * dt;
                s.v *= Mathf.Exp(-dt * (s.lift > 0f ? 0.8f : 1.6f));
                s.t.position += s.v * dt;
                s.t.rotation = Quaternion.Euler(s.spin * dt) * s.t.rotation;
                Draw(ref s);
            }
        }

        void Draw(ref Spark s)
        {
            float u = s.age / s.life;
            float k = (1f - u) * (1f - u);
            s.t.localScale = Vector3.one * s.size * Mathf.Lerp(1f, 0.4f, u);
            // hot white-yellow core cooling into the button's colour, then a dark ember red
            Color c = u < 0.25f ? Color.Lerp(new Color(1f, 0.95f, 0.75f), s.c, u / 0.25f)
                                : Color.Lerp(s.c, new Color(0.85f, 0.2f, 0.04f), (u - 0.25f) / 0.75f);
            float hdr = 1.6f * k + 0.2f;
            s.r.GetPropertyBlock(block);
            block.SetColor("_Color", new Color(c.r * hdr, c.g * hdr, c.b * hdr, Mathf.Clamp01(k * 1.3f)));
            s.r.SetPropertyBlock(block);
        }

        /// <summary>Editor previews: remove every spark.</summary>
        public static void Clear()
        {
            if (!instance) return;
            if (Application.isPlaying) Destroy(instance.gameObject); else DestroyImmediate(instance.gameObject);
            instance = null;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            if (mat) { if (Application.isPlaying) Destroy(mat); else DestroyImmediate(mat); }
        }
    }
}

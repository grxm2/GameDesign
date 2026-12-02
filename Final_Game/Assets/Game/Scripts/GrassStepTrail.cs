using UnityEngine;
using UnityEngine.Rendering;

namespace SkyIsle
{
    /// <summary>
    /// Little bursts of grass blades kicked up at each footstep on turf (and a bigger burst on
    /// landing). Blades sample the terrain's own palette colour so they always match the island.
    /// </summary>
    public sealed class GrassStepTrail : MonoBehaviour
    {
        public Mesh cubeMesh;
        public Material atlas;
        [Tooltip("Blades per footstep at full walking speed.")]
        [Range(1, 12)] public int bladesPerStep = 6;
        const int Capacity = 48;
        const float Gravity = 7.5f;
        static readonly int AtlasTransform = Shader.PropertyToID("_MainTex_ST");
        readonly RaycastHit[] hits = new RaycastHit[16];
        readonly Blade[] blades = new Blade[Capacity];
        MaterialPropertyBlock tint;
        Rigidbody player;
        GameObject pool;
        int next;

        struct Blade
        {
            public Transform transform;
            public MeshRenderer renderer;
            public Vector3 position, velocity, spin, size;
            public Quaternion rotation;
            public float age, life, floor;
            public bool resting;
        }

        void Start()
        {
            tint = new MaterialPropertyBlock();
            player = GetComponentInParent<Rigidbody>();
            pool = new GameObject("Grass footsteps");
            // Not parented to the player: blades stay where they were kicked up.
            pool.transform.SetParent(null, false);
            pool.hideFlags = HideFlags.DontSave;
            for (int i = 0; i < Capacity; i++)
            {
                var go = new GameObject("Grass blade");
                go.transform.SetParent(pool.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = cubeMesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = atlas;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                go.SetActive(false);
                blades[i] = new Blade { transform = go.transform, renderer = renderer, age = 1f, life = 0f };
            }
        }

        void OnDestroy()
        {
            if (pool) Destroy(pool);
        }

        /// <summary>Kick up blades from under one foot.</summary>
        public void Plant(Transform leg, float strength = 1f)
        {
            Vector3 sole = leg.TransformPoint(new Vector3(0f, -0.49f, 0.04f));
            int count = Mathf.Max(2, Mathf.RoundToInt(bladesPerStep * Mathf.Clamp01(strength)));
            Emit(sole, count, 1f, -transform.forward);
        }

        /// <summary>Ring of blades around the feet, e.g. on landing.</summary>
        public void Burst(Vector3 feet, int count)
        {
            Emit(feet, count, 1.35f, Vector3.zero);
        }

        void Emit(Vector3 point, int count, float power, Vector3 bias)
        {
            if (!pool) return;
            if (!TryFindTurf(point, out RaycastHit turf) || PavedFootprint.Covers(turf.point)) return;
            Vector2 uv = turf.textureCoord;

            for (int n = 0; n < count; n++)
            {
                ref Blade b = ref blades[next];
                next = (next + 1) % Capacity;

                Vector2 ring = Random.insideUnitCircle;
                Vector3 outward = new Vector3(ring.x, 0f, ring.y);
                if (outward.sqrMagnitude < 0.01f) outward = Vector3.forward;
                outward.Normalize();
                Vector3 horizontal = (outward * Random.Range(0.6f, 1.3f) + bias * 0.7f) * power;

                b.position = turf.point + Vector3.up * 0.03f + outward * Random.Range(0.02f, 0.12f);
                b.velocity = horizontal + Vector3.up * Random.Range(1.6f, 2.6f) * power;
                b.floor = turf.point.y + 0.02f;
                b.rotation = Quaternion.Euler(Random.Range(-35f, 35f), Random.Range(0f, 360f), Random.Range(-35f, 35f));
                b.spin = new Vector3(Random.Range(-540f, 540f), Random.Range(-180f, 180f), Random.Range(-540f, 540f));
                float length = Random.Range(0.09f, 0.16f);
                float width = Random.Range(0.028f, 0.04f);
                b.size = new Vector3(width, length, width * 0.6f);
                b.age = 0f;
                b.life = Random.Range(0.5f, 0.85f);
                b.resting = false;

                // Pick a shade from the same grass row of the palette atlas: mostly darker or base,
                // with the odd lighter blade, so the burst reads against the turf.
                float shade = Random.value;
                float dx = shade < 0.45f ? -0.25f : shade < 0.8f ? -0.125f : 0.0625f;
                float x = Mathf.Clamp(uv.x + dx, 0.0625f, 0.97f);
                tint.SetVector(AtlasTransform, new Vector4(0f, 0f, x, uv.y));
                b.renderer.SetPropertyBlock(tint);
                b.transform.SetPositionAndRotation(b.position, b.rotation);
                b.transform.localScale = b.size;
                b.transform.gameObject.SetActive(true);
            }
        }

        static readonly System.Collections.Generic.Dictionary<Mesh, bool> uvCache = new System.Collections.Generic.Dictionary<Mesh, bool>();

        static bool HasUVs(Mesh mesh)
        {
            if (!mesh) return false;
            if (!uvCache.TryGetValue(mesh, out bool has))
            {
                has = mesh.HasVertexAttribute(VertexAttribute.TexCoord0);
                uvCache[mesh] = has;
            }
            return has;
        }

        bool TryFindTurf(Vector3 sole, out RaycastHit turf)
        {
            turf = default;
            int count = Physics.RaycastNonAlloc(sole + Vector3.up * 0.40f, Vector3.down, hits,
                0.80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return false;
            float grassDistance = float.PositiveInfinity;
            float solidDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.rigidbody == player) continue;
                // Meshes without UVs (e.g. the Ruins "Terrain" collider) can't be turf, and reading
                // textureCoord on them logs an error at every footstep.
                if (hit.collider is MeshCollider meshCollider && HasUVs(meshCollider.sharedMesh)
                    && hit.normal.y > 0.7f && hit.triangleIndex >= 0)
                {
                    Vector2 uv = hit.textureCoord;
                    int row = Mathf.FloorToInt(uv.y * 32f);
                    // Forest, teal and olive turf are rows 0, 19 and 24 in the 32-row palette.
                    if (uv != Vector2.zero && (row == 0 || row == 19 || row == 24))
                    {
                        if (hit.distance < grassDistance) { turf = hit; grassDistance = hit.distance; }
                        continue;
                    }
                }
                solidDistance = Mathf.Min(solidDistance, hit.distance);
            }
            // A bridge deck wins at coplanar seams where it overlaps the island.
            return grassDistance < solidDistance - 0.035f;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            for (int i = 0; i < Capacity; i++)
            {
                ref Blade b = ref blades[i];
                if (b.age >= b.life) continue;
                b.age += dt;
                if (b.age >= b.life) { b.transform.gameObject.SetActive(false); continue; }

                if (!b.resting)
                {
                    b.velocity.y -= Gravity * dt;
                    b.velocity.x *= Mathf.Exp(-2.5f * dt);
                    b.velocity.z *= Mathf.Exp(-2.5f * dt);
                    b.position += b.velocity * dt;
                    b.rotation = Quaternion.Euler(b.spin * dt) * b.rotation;
                    if (b.position.y <= b.floor && b.velocity.y < 0f)
                    {
                        // Small hop, then settle flat on the ground.
                        b.position.y = b.floor;
                        if (b.velocity.y < -1.2f)
                        {
                            b.velocity = new Vector3(b.velocity.x * 0.4f, -b.velocity.y * 0.25f, b.velocity.z * 0.4f);
                            b.spin *= 0.4f;
                        }
                        else
                        {
                            b.resting = true;
                            b.rotation = Quaternion.Euler(90f, b.rotation.eulerAngles.y, 0f);
                        }
                    }
                }

                float t = b.age / b.life;
                // Pop in fast, shrink away at the end.
                float grow = Mathf.Clamp01(b.age / 0.06f);
                float fade = t > 0.65f ? 1f - (t - 0.65f) / 0.35f : 1f;
                b.transform.SetPositionAndRotation(b.position, b.rotation);
                b.transform.localScale = b.size * (grow * fade);
            }
        }

        void OnDisable()
        {
            if (!pool) return;
            for (int i = 0; i < Capacity; i++)
            {
                blades[i].age = blades[i].life;
                if (blades[i].transform) blades[i].transform.gameObject.SetActive(false);
            }
        }
    }
}

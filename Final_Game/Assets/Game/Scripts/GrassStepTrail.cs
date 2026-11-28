using UnityEngine;
using UnityEngine.Rendering;

namespace SkyIsle
{
    public sealed class GrassStepTrail : MonoBehaviour
    {
        public Mesh cubeMesh;
        public Material atlas;
        const float Lifetime = 0.50f;
        const float Size = 0.15f;
        const int Capacity = 6;
        static readonly int AtlasTransform = Shader.PropertyToID("_MainTex_ST");
        readonly RaycastHit[] hits = new RaycastHit[16];
        readonly Chip[] chips = new Chip[Capacity];
        MaterialPropertyBlock tint;
        Rigidbody player;
        GameObject pool;
        int next;

        struct Chip
        {
            public Transform transform;
            public MeshRenderer renderer;
            public Vector3 origin, velocity;
            public float age;
        }

        void Start()
        {
            tint = new MaterialPropertyBlock();
            player = GetComponentInParent<Rigidbody>();
            pool = new GameObject("Grass footsteps");
            pool.transform.SetParent(player.transform, false);
            for (int i = 0; i < Capacity; i++)
            {
                var go = new GameObject("Grass chip");
                go.transform.SetParent(pool.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = cubeMesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = atlas;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                go.SetActive(false);
                chips[i] = new Chip { transform = go.transform, renderer = renderer, age = Lifetime };
            }
        }

        public void Plant(Transform leg)
        {
            Vector3 sole = leg.TransformPoint(new Vector3(0f, -0.49f, 0.04f));
            if (!TryFindTurf(sole, out RaycastHit turf) || PavedFootprint.Covers(turf.point)) return;

            ref Chip chip = ref chips[next];
            next = (next + 1) % Capacity;
            chip.age = 0f;
            chip.origin = turf.point + Vector3.up * 0.085f;
            chip.velocity = -transform.forward * 0.44f + Vector3.up * 1.05f;
            chip.transform.SetPositionAndRotation(chip.origin, transform.rotation * Quaternion.Euler(9f, 22f * next, 12f));
            chip.transform.localScale = Vector3.one * Size;
            Vector2 uv = turf.textureCoord;
            // Use a darker shade from the same grass row in the game's palette atlas.
            tint.SetVector(AtlasTransform, new Vector4(0f, 0f, Mathf.Max(0.0625f, uv.x - 0.25f), uv.y));
            chip.renderer.SetPropertyBlock(tint);
            chip.transform.gameObject.SetActive(true);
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
                if (hit.collider is MeshCollider && hit.normal.y > 0.7f && hit.triangleIndex >= 0)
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
            for (int i = 0; i < Capacity; i++)
            {
                ref Chip chip = ref chips[i];
                if (chip.age >= Lifetime) continue;
                chip.age += Time.deltaTime;
                if (chip.age >= Lifetime) { chip.transform.gameObject.SetActive(false); continue; }
                float t = chip.age;
                Vector3 p = chip.origin + chip.velocity * t;
                p.y = Mathf.Max(chip.origin.y, p.y - 3f * t * t);
                chip.transform.position = p;
                chip.transform.localScale = Vector3.one * (Size * (1f - t / Lifetime));
            }
        }

        void OnDisable()
        {
            if (!pool) return;
            for (int i = 0; i < Capacity; i++)
            {
                chips[i].age = Lifetime;
                chips[i].transform.gameObject.SetActive(false);
            }
        }
    }
}

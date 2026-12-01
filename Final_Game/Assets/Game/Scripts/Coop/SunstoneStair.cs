using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkyIsle
{
    /// <summary>Reveals a sandstone crossing from the far bank after its switch is pressed.</summary>
    [RequireComponent(typeof(PuzzleLink))]
    public sealed class SunstoneStair : MonoBehaviour
    {
        public Transform switchPoint;
        public GameObject entryBlocker;
        public Vector3 start, crest, landing;
        public Material sandstone, gold, spectralGold;
        public AudioClip chime, assembly;
        public bool IsWalkable => solidDeck && solidDeck.activeSelf;

        const float HalfWidth = 1.02f;
        const int FlightPanels = 5, LandingPanels = 3;
        const float RestHalfLength = 0.58f;
        const float LightFlight = 0.55f, PanelInterval = 0.075f;
        static readonly Color Glow = new Color(1f, 0.60f, 0.20f);
        readonly List<Mesh> meshes = new List<Mesh>();
        PuzzleLink link;
        GameObject solidDeck;
        Transform beacon;
        Light beaconLight;
        Renderer[] traces, trims;
        Vector3[] joints;
        MaterialPropertyBlock tint;
        bool started;

        void Awake()
        {
            link = GetComponent<PuzzleLink>();
            tint = new MaterialPropertyBlock();
            solidDeck = Child("Assembled sandstone", transform).gameObject;
            solidDeck.SetActive(false);
            BuildDeck();
        }

        void Update()
        {
            if (started || !link.IsOn) return;
            started = true;
            StartCoroutine(Reveal());
        }

        void BuildDeck()
        {
            int count = FlightPanels * 2 + 1 + LandingPanels;
            traces = new Renderer[count];
            trims = new Renderer[count];
            joints = new Vector3[count + 1];
            var top = new Vector3[(count + 1) * 2];
            var indices = new int[count * 6];
            Vector3 rest = (start + crest) * 0.5f;
            Vector3 restStart = rest - Vector3.forward * RestHalfLength;
            Vector3 restEnd = rest + Vector3.forward * RestHalfLength;
            int upperFlight = FlightPanels + 1;
            int upperLanding = upperFlight + FlightPanels;
            Vector3 current = start;
            for (int i = 0; i <= count; i++)
            {
                Vector3 at = i <= FlightPanels ? Vector3.Lerp(start, restStart, (float)i / FlightPanels)
                    : i <= upperLanding ? Vector3.Lerp(restEnd, crest, (float)(i - upperFlight) / FlightPanels)
                    : Vector3.Lerp(crest, landing, (float)(i - upperLanding) / LandingPanels);
                joints[i] = at;
                top[i * 2] = at - Vector3.right * HalfWidth;
                top[i * 2 + 1] = at + Vector3.right * HalfWidth;
                if (i == 0) continue;

                int row = i * 2 - 2, triangle = (i - 1) * 6;
                indices[triangle] = row; indices[triangle + 1] = row + 2; indices[triangle + 2] = row + 3;
                indices[triangle + 3] = row; indices[triangle + 4] = row + 3; indices[triangle + 5] = row + 1;

                MakeSlab(current, at, i);
                Mesh bands = Bands(current, at);
                trims[i - 1] = RenderMesh($"Gold inlay {i}", solidDeck.transform, bands, gold);
                traces[i - 1] = RenderMesh($"Light trace {i}", transform, bands, spectralGold);
                traces[i - 1].shadowCastingMode = ShadowCastingMode.Off;
                traces[i - 1].gameObject.SetActive(false);
                current = at;
            }

            // One joined surface follows the exact visible deck, including the change in slope at the crest.
            Mesh tread = MeshFrom("Joined tread", top, indices);
            // GrassStepTrail samples collider UVs. Zero UVs identify the tread as solid stone.
            tread.uv = new Vector2[top.Length];
            solidDeck.AddComponent<MeshCollider>().sharedMesh = tread;
            for (int i = 0; i < 5; i++)
            {
                var guide = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                guide.name = "Dormant rune light";
                var collider = guide.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                guide.transform.SetParent(transform, false);
                guide.transform.localPosition = Vector3.Lerp(start, crest, (i + 1) / 6f)
                    + new Vector3(HalfWidth - 0.12f, 0.11f, 0f);
                guide.transform.localScale = Vector3.one * 0.10f;
                var renderer = guide.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = gold;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        void MakeSlab(Vector3 from, Vector3 to, int index)
        {
            Vector3 width = Vector3.right * HalfWidth;
            Vector3 inset = Vector3.right * (HalfWidth - 0.17f);
            Vector3 drop = Vector3.down * 0.22f;
            var v = new[] { from - width, to - width, to + width, from + width,
                from - inset + drop, to - inset + drop, to + inset + drop, from + inset + drop };
            // Duplicate corners on each face so the bevel stays crisp under the stage lighting.
            int[] faces = { 0,1,2,3, 4,5,1,0, 3,2,6,7, 0,3,7,4, 1,5,6,2, 7,6,5,4 };
            var flat = new Vector3[24];
            var tris = new int[36];
            for (int i = 0; i < flat.Length; i++) flat[i] = v[faces[i]];
            for (int i = 0; i < 6; i++)
            {
                int a = i * 4, t = i * 6;
                tris[t] = a; tris[t + 1] = a + 1; tris[t + 2] = a + 2;
                tris[t + 3] = a; tris[t + 4] = a + 2; tris[t + 5] = a + 3;
            }
            RenderMesh($"Sandstone slab {index}", solidDeck.transform, MeshFrom("Sandstone panel", flat, tris), sandstone);
        }

        Mesh Bands(Vector3 from, Vector3 to)
        {
            var vertices = new List<Vector3>(20);
            var triangles = new List<int>(30);
            void Stripe(float x0, float x1, float t0, float t1)
            {
                Vector3 a = Vector3.Lerp(from, to, t0) + Vector3.up * 0.008f;
                Vector3 b = Vector3.Lerp(from, to, t1) + Vector3.up * 0.008f;
                int n = vertices.Count;
                vertices.Add(a + Vector3.right * x0); vertices.Add(b + Vector3.right * x0);
                vertices.Add(b + Vector3.right * x1); vertices.Add(a + Vector3.right * x1);
                triangles.Add(n); triangles.Add(n + 1); triangles.Add(n + 2);
                triangles.Add(n); triangles.Add(n + 2); triangles.Add(n + 3);
            }
            Stripe(-0.96f, -0.89f, 0f, 1f);
            Stripe(0.89f, 0.96f, 0f, 1f);
            Stripe(-0.88f, 0.88f, 0.035f, 0.092f);
            Stripe(-0.20f, 0.20f, 0.47f, 0.55f);
            Stripe(-0.037f, 0.037f, 0.32f, 0.70f);
            return MeshFrom("Sun rune inlay", vertices.ToArray(), triangles.ToArray());
        }

        IEnumerator Reveal()
        {
            MakeBeacon();
            Vector3 from = switchPoint ? switchPoint.position + Vector3.up * 0.35f : transform.TransformPoint(landing);
            Vector3 bank = transform.TransformPoint(landing + Vector3.up * 0.15f);
            if (chime) AudioSource.PlayClipAtPoint(chime, from, 0.8f);
            for (float t = 0f; t < LightFlight; t += Time.deltaTime)
            {
                float k = t / LightFlight;
                beacon.position = Vector3.Lerp(from, bank, Mathf.SmoothStep(0f, 1f, k))
                    + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.85f);
                yield return null;
            }

            float duration = traces.Length * PanelInterval;
            if (assembly) AudioSource.PlayClipAtPoint(assembly, bank, 0.75f);
            int revealed = traces.Length;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                float distance = k * traces.Length;
                int section = Mathf.Clamp(Mathf.FloorToInt(distance), 0, traces.Length - 1);
                while (revealed > traces.Length - 1 - section) traces[--revealed].gameObject.SetActive(true);
                int farJoint = traces.Length - section;
                Vector3 p = Vector3.Lerp(joints[farJoint], joints[farJoint - 1], distance - section);
                beacon.position = transform.TransformPoint(p + Vector3.up * 0.12f);
                yield return null;
            }

            // Light is decoration. The sandstone and its collision appear together.
            foreach (var trace in traces) trace.gameObject.SetActive(false);
            solidDeck.SetActive(true);
            if (entryBlocker) entryBlocker.SetActive(false);
            beacon.position = transform.TransformPoint(start + Vector3.up * 0.12f);
            if (GameHUD.Instance) GameHUD.Instance.ShowHint("The sunstone stair is solid. Ember, follow the light to Tide.", 4.5f);
            const float settleTime = 0.45f;
            for (float t = 0f; t < settleTime; t += Time.deltaTime)
            {
                float fade = 1f - Mathf.SmoothStep(0f, 1f, t / settleTime);
                tint.SetColor("_EmissionColor", Glow * (1.9f * fade));
                foreach (var trim in trims) trim.SetPropertyBlock(tint);
                beaconLight.intensity = 3.4f * fade;
                beacon.localScale = Vector3.one * Mathf.Lerp(0.06f, 0.29f, fade);
                yield return null;
            }
            foreach (var trim in trims) trim.SetPropertyBlock(null);
            Destroy(beacon.gameObject);
        }

        void MakeBeacon()
        {
            var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "Travelling sun spark";
            var collider = spark.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            beacon = spark.transform;
            beacon.SetParent(transform, false);
            beacon.localScale = Vector3.one * 0.24f;
            spark.GetComponent<Renderer>().sharedMaterial = gold;
            beaconLight = spark.AddComponent<Light>();
            beaconLight.color = Glow;
            beaconLight.range = 2.8f;
            beaconLight.intensity = 3.4f;
        }

        static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        static MeshRenderer RenderMesh(string name, Transform parent, Mesh mesh, Material material)
        {
            GameObject piece = Child(name, parent).gameObject;
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        Mesh MeshFrom(string name, Vector3[] vertices, int[] triangles)
        {
            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            return mesh;
        }

        void OnDestroy()
        {
            foreach (Mesh mesh in meshes) Destroy(mesh);
        }
    }
}

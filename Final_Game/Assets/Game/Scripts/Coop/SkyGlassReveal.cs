using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkyIsle
{
    /// <summary>Draws energy from the vault lens and assembles the original sky-glass tiles in order.</summary>
    public sealed class SkyGlassReveal : MonoBehaviour
    {
        public GameObject beam;
        public GameObject[] edgeBlockers;
        public Mesh sparkMesh;
        public Material sparkMaterial;
        public AudioClip assembly;
        public bool Ready { get; private set; }

        const float BeamTime = 0.55f;
        const float Stagger = 0.14f;
        const float TileTime = 0.36f;

        Tile[] tiles;
        Collider[] colliders;
        bool[] colliderEnabled;
        Transform spark;
        Light glow;
        Vector3 beamScale;

        sealed class Tile
        {
            public FragileTile rules;
            public Transform visual;
            public Vector3 position, scale;
            public Quaternion rotation;
            public Renderer[] renderers;
            public bool[] rendererEnabled;
        }

        void Awake()
        {
            var pieces = GetComponentsInChildren<FragileTile>(true);
            Array.Sort(pieces, (a, b) => transform.InverseTransformPoint(a.visual.position).z
                .CompareTo(transform.InverseTransformPoint(b.visual.position).z));
            tiles = new Tile[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                var visual = pieces[i].visual;
                var renderers = visual.GetComponentsInChildren<Renderer>(true);
                tiles[i] = new Tile
                {
                    rules = pieces[i],
                    visual = visual,
                    position = visual.localPosition,
                    scale = visual.localScale,
                    rotation = visual.localRotation,
                    renderers = renderers,
                    rendererEnabled = Array.ConvertAll(renderers, renderer => renderer.enabled)
                };
            }
            colliders = GetComponentsInChildren<Collider>(true);
            colliderEnabled = Array.ConvertAll(colliders, collider => collider.enabled);
            beamScale = beam.transform.localScale;
        }

        void OnEnable()
        {
            if (Ready) return;
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;
            foreach (Tile tile in tiles)
            {
                tile.rules.enabled = false;
                foreach (Renderer renderer in tile.renderers) renderer.enabled = false;
            }
            StartCoroutine(Assemble());
        }

        IEnumerator Assemble()
        {
            Vector3 lens = beam.transform.position;
            Vector3 mouth = tiles[0].rules.transform.position + Vector3.up * 0.23f;
            beam.transform.localScale = new Vector3(beamScale.x, beamScale.y, beamScale.z * 0.02f);
            beam.SetActive(true);
            MakeSpark();
            if (assembly) AudioSource.PlayClipAtPoint(assembly, mouth, 0.85f);

            for (float t = 0f; t < BeamTime; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / BeamTime);
                beam.transform.localScale = new Vector3(beamScale.x, beamScale.y, beamScale.z * Mathf.Lerp(0.02f, 1f, k));
                spark.position = Vector3.Lerp(lens, mouth, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.54f);
                yield return null;
            }
            beam.transform.localScale = beamScale;

            float duration = (tiles.Length - 1) * Stagger + TileTime;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                for (int i = 0; i < tiles.Length; i++)
                {
                    float elapsed = t - i * Stagger;
                    if (elapsed < 0f) break;
                    Tile tile = tiles[i];
                    Show(tile);
                    float u = Mathf.Clamp01(elapsed / TileTime);
                    float k = 1f - Mathf.Pow(1f - u, 3f);
                    tile.visual.localPosition = tile.position - Vector3.up * (0.38f * (1f - k));
                    tile.visual.localScale = tile.scale * Mathf.Lerp(0.9f, 1f, k);
                    tile.visual.localRotation = tile.rotation * Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 10f : -10f) * (1f - k));
                }
                float next = Mathf.Clamp(t / Stagger, 0f, tiles.Length - 1);
                int index = Mathf.Min(Mathf.FloorToInt(next), tiles.Length - 2);
                spark.position = Vector3.Lerp(tiles[index].rules.transform.position,
                    tiles[index + 1].rules.transform.position, next - index) + Vector3.up * 0.23f;
                yield return null;
            }

            foreach (Tile tile in tiles)
            {
                tile.visual.localPosition = tile.position;
                tile.visual.localScale = tile.scale;
                tile.visual.localRotation = tile.rotation;
                Show(tile);
                tile.rules.enabled = true;
            }
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = colliderEnabled[i];
            foreach (GameObject blocker in edgeBlockers) if (blocker) blocker.SetActive(false);
            Ready = true;
            glow.intensity = 4f;
            if (GameHUD.Instance)
                GameHUD.Instance.ShowHint("The sky-glass is ready. Tide, turn Feather before crossing.", 4f);

            const float fadeTime = 0.28f;
            for (float t = 0f; t < fadeTime; t += Time.deltaTime)
            {
                spark.localScale = Vector3.one * Mathf.Lerp(3.2f, 0.3f, t / fadeTime);
                glow.intensity = Mathf.Lerp(4f, 0f, t / fadeTime);
                yield return null;
            }
            Destroy(spark.gameObject);
        }

        static void Show(Tile tile)
        {
            for (int i = 0; i < tile.renderers.Length; i++)
                tile.renderers[i].enabled = tile.rendererEnabled[i];
        }

        void MakeSpark()
        {
            var point = new GameObject("Sky-glass light");
            spark = point.transform;
            spark.SetParent(transform, false);
            spark.localScale = Vector3.one * 1.8f;
            point.AddComponent<MeshFilter>().sharedMesh = sparkMesh;
            var renderer = point.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = sparkMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            glow = point.AddComponent<Light>();
            glow.color = new Color(0.39f, 0.87f, 1f);
            glow.range = 3.8f;
            glow.intensity = 3.2f;
            glow.shadows = LightShadows.None;
        }

        void OnDisable()
        {
            StopAllCoroutines();
            if (spark) Destroy(spark.gameObject);
            if (Ready || !beam) return;
            beam.transform.localScale = beamScale;
            beam.SetActive(false);
        }
    }
}

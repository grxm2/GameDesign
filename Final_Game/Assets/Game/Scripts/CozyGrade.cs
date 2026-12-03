using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Camera post effect for the built-in pipeline: soft bloom plus a warm, nostalgic colour
    /// grade (white balance, lavender/peach split toning, milky blacks, vignette, film grain).
    /// UI on Screen Space - Overlay canvases is not affected.
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(Camera)), ImageEffectAllowedInSceneView]
    public class CozyGrade : MonoBehaviour
    {
        public Shader shader;

        [Header("Bloom")]
        [Range(0f, 2f)] public float bloomThreshold = 0.82f;
        [Range(0f, 1f)] public float bloomKnee = 0.5f;
        [Range(0f, 2f)] public float bloomIntensity = 0.35f;
        [Range(1, 6)] public int bloomIterations = 5;

        [Header("Grade")]
        public Color whiteBalance = new Color(1.03f, 1f, 0.95f);
        [Range(0f, 1.5f)] public float saturation = 0.9f;
        [Range(0.5f, 1.5f)] public float contrast = 0.94f;
        public Color shadowTint = new Color(0.47f, 0.45f, 0.62f);
        public Color highlightTint = new Color(0.62f, 0.52f, 0.42f);
        [Range(0f, 1f)] public float splitAmount = 0.28f;
        public Color fadeColor = new Color(0.16f, 0.13f, 0.17f);
        [Range(0f, 1f)] public float fade = 0.55f;

        [Header("Lens")]
        public Color vignetteColor = new Color(0.62f, 0.5f, 0.48f);
        [Range(0f, 1f)] public float vignette = 0.45f;
        [Range(0f, 0.1f)] public float grain = 0.025f;

        Material material;
        readonly RenderTexture[] chain = new RenderTexture[8];

        static readonly int ThresholdId = Shader.PropertyToID("_Threshold");
        static readonly int BloomTexId = Shader.PropertyToID("_BloomTex");

        void OnDisable()
        {
            if (material) DestroyImmediate(material);
            material = null;
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            // Tiny viewports (a split-screen half sliding open or shut) have no room for the bloom chain.
            if (!shader || !shader.isSupported || src.width < 8 || src.height < 8) { Graphics.Blit(src, dst); return; }
            if (!material) material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };

            float knee = Mathf.Max(bloomThreshold * bloomKnee, 1e-4f);
            material.SetVector(ThresholdId, new Vector4(bloomThreshold, knee, knee * 2f, 0.25f / knee));
            material.SetFloat("_BloomIntensity", bloomIntensity);
            material.SetVector("_WhiteBalance", (Vector4)whiteBalance);
            material.SetFloat("_Saturation", saturation);
            material.SetFloat("_Contrast", contrast);
            material.SetVector("_ShadowTint", (Vector4)shadowTint);
            material.SetVector("_HighlightTint", (Vector4)highlightTint);
            material.SetFloat("_SplitAmount", splitAmount);
            material.SetVector("_FadeColor", (Vector4)fadeColor);
            material.SetFloat("_Fade", fade * 0.18f);
            material.SetVector("_VignetteColor", (Vector4)vignetteColor);
            material.SetFloat("_Vignette", vignette);
            material.SetFloat("_Grain", grain);

            // Bloom pyramid.
            int w = src.width / 2, h = src.height / 2;
            var format = src.format;
            RenderTexture current = RenderTexture.GetTemporary(w, h, 0, format);
            Graphics.Blit(src, current, material, 0);
            chain[0] = current;
            int levels = 1;
            for (; levels < bloomIterations; levels++)
            {
                w /= 2; h /= 2;
                if (w < 2 || h < 2) break;
                var next = RenderTexture.GetTemporary(w, h, 0, format);
                Graphics.Blit(current, next, material, 1);
                chain[levels] = next;
                current = next;
            }
            for (int i = levels - 2; i >= 0; i--)
            {
                Graphics.Blit(current, chain[i], material, 2);
                current = chain[i];
            }

            material.SetTexture(BloomTexId, chain[0]);
            Graphics.Blit(src, dst, material, 3);

            for (int i = 0; i < levels; i++)
            {
                RenderTexture.ReleaseTemporary(chain[i]);
                chain[i] = null;
            }
        }
    }
}

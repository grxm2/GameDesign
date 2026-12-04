using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// One of the two Sink &amp; Soar kids, built from the Blender models (Tools > Puzzle Game > Characters).
    /// Holds the rigid "bones" (each body part is its own transform, pivoted at its joint), the glowing
    /// outline hulls and the level colours: Soar's outline goes green / orange / purple as it grows,
    /// Sink's outline and chest patch go blue / yellow / red as it gets heavier.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KidArt : MonoBehaviour
    {
        public AbilityKind kind = AbilityKind.Height;

        [Header("Bones (rest rotation is identity, +Z faces forward)")]
        public Transform hips;
        public Transform chest, head, eyes, brows, topper, pack;
        public Transform armL, armR, handL, handR, legL, legR, footL, footR;

        [Header("Look")]
        public Renderer[] outlines;
        public Color[] outlineColors = { Color.white, Color.white, Color.white };
        [Tooltip("Renderer holding the chest patch (Sink only) and the material slot it uses.")]
        public Renderer patchRenderer;
        public int patchSlot = -1;
        public Material[] patchMaterials;

        public int Level { get; private set; } = 1;
        MaterialPropertyBlock block;

        void Awake()
        {
            SetLevel(Level, true);
            // feet answer the lava-stone buttons; added here so kids built before FootGlow existed get it too
            if (Application.isPlaying && footL && !GetComponent<FootGlow>()) gameObject.AddComponent<FootGlow>();
        }

        /// <summary>Colours for level 0 / 1 / 2 (Tiny-Normal-Giant or Feather-Normal-Heavy).</summary>
        public void SetLevel(int level, bool force = false)
        {
            level = Mathf.Clamp(level, 0, 2);
            if (level == Level && !force) return;
            Level = level;
            if (block == null) block = new MaterialPropertyBlock();
            Color c = outlineColors != null && outlineColors.Length > level ? outlineColors[level] : Color.white;
            if (outlines != null)
                foreach (var r in outlines)
                {
                    if (!r) continue;
                    r.GetPropertyBlock(block);
                    block.SetColor("_Color", c);
                    r.SetPropertyBlock(block);
                }
            if (patchRenderer && patchSlot >= 0 && patchMaterials != null && patchMaterials.Length > level && patchMaterials[level])
            {
                var mats = patchRenderer.sharedMaterials;
                if (patchSlot < mats.Length) { mats[patchSlot] = patchMaterials[level]; patchRenderer.sharedMaterials = mats; }
            }
        }

        public Color OutlineColor => outlineColors != null && outlineColors.Length > Level ? outlineColors[Level] : Color.white;
    }
}

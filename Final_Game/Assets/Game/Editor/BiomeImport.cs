using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Import rules for the Maya models in Assets/Game/Art/Biomes (made by the team's modeler).
    /// The FBX files are in metres, +Y up, +Z forward, flat-shaded with one Lambert per colour.
    /// Material names carry the colour: M_RRGGBB, M_RRGGBB_emit (glows), M_RRGGBB_veil / _wind (see-through).
    /// Unity's Standard shader ignores vertex colours, so every material is rebuilt from its name.
    /// No colliders are imported: the stage builder adds exactly the colliders the puzzles need.
    /// </summary>
    public class BiomeImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Game/Art/Biomes";

        static bool Ours(string path) => path.Replace('\\', '/').StartsWith(Folder + "/");

        void OnPreprocessModel()
        {
            if (!Ours(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.bakeAxisConversion = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importVisibility = false;
            mi.importBlendShapes = false;
            mi.addCollider = false;
            mi.isReadable = true;                       // the builder reads island tops for edge guards
            mi.importNormals = ModelImporterNormals.Import; // keep the modeler's flat normals
            mi.importTangents = ModelImporterTangents.None;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.optimizeMeshPolygons = true;
            mi.optimizeMeshVertices = true;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importAnimation = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }

        void OnPostprocessMaterial(Material material)
        {
            if (!Ours(assetPath)) return;
            Style(material);
        }

        /// <summary>Colour, glow and transparency from the material name.</summary>
        public static void Style(Material m)
        {
            string n = m.name;
            int i = n.IndexOf("M_");
            if (i < 0 || n.Length < i + 8) return;
            if (!TryHex(n.Substring(i + 2, 6), out var col)) return;
            bool emit = n.Contains("_emit");
            bool veil = n.Contains("_veil");
            bool wind = n.Contains("_wind");

            var standard = Shader.Find("Standard");
            if (standard && m.shader != standard) m.shader = standard;
            m.SetColor("_Color", veil ? new Color(col.r, col.g, col.b, 0.45f) : wind ? new Color(col.r, col.g, col.b, 0.32f) : col);
            m.SetFloat("_Glossiness", emit || veil ? 0.35f : 0.04f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_SpecularHighlights", 0f);
            m.SetFloat("_GlossyReflections", 0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.EnableKeyword("_GLOSSYREFLECTIONS_OFF");

            if (emit)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", col * 0.85f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }

            if (veil || wind)
            {
                // Standard shader "Fade" mode
                m.SetFloat("_Mode", 2f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                if (veil)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", col * 0.5f);
                }
            }
        }

        static bool TryHex(string hex, out Color c)
        {
            c = Color.white;
            if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v)) return false;
            c = new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
            return true;
        }

        [MenuItem("Tools/Puzzle Game/Reimport modeler's 3D models", priority = 30)]
        public static void ReimportAll()
        {
            AssetDatabase.ImportAsset(Folder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("[PuzzleGame] Reimported " + Folder);
        }
    }
}

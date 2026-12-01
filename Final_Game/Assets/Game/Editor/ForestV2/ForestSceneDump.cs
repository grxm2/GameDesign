using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>Writes the Stage 1 hierarchy (names, positions, bounds, components) to a text file.</summary>
    public static class ForestSceneDump
    {
        public static void Run()
        {
            string outPath = System.Environment.GetEnvironmentVariable("FOREST_DUMP") ?? "ForestDump.txt";
            int depth = int.TryParse(System.Environment.GetEnvironmentVariable("FOREST_DUMP_DEPTH"), out var d) ? d : 4;
            var scene = EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[0]), OpenSceneMode.Single);
            var sb = new StringBuilder();
            foreach (var root in scene.GetRootGameObjects()) Write(sb, root.transform, 0, depth);
            File.WriteAllText(outPath, sb.ToString());
            Debug.Log("[ForestV2] dump written " + outPath);
        }

        static void Write(StringBuilder sb, Transform t, int level, int max)
        {
            var b = new Bounds(); bool has = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
            }
            string comps = string.Join(",", t.GetComponents<Component>().Where(c => c && !(c is Transform)).Select(c => c.GetType().Name));
            var prefab = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
            sb.Append(new string(' ', level * 2)).Append(t.gameObject.activeSelf ? "" : "[off] ").Append(t.name)
              .Append("  pos=").Append(V(t.position)).Append(" rot=").Append(V(t.eulerAngles)).Append(" scl=").Append(V(t.lossyScale));
            if (has) sb.Append(" bounds=").Append(V(b.center)).Append("±").Append(V(b.extents));
            if (comps.Length > 0) sb.Append(" {").Append(comps).Append("}");
            if (prefab) sb.Append(" <prefab ").Append(AssetDatabase.GetAssetPath(prefab)).Append(">");
            sb.Append("  children=").Append(t.childCount).AppendLine();
            if (level + 1 >= max) return;
            foreach (Transform c in t) Write(sb, c, level + 1, max);
        }

        static string V(Vector3 v) => $"({v.x:0.##},{v.y:0.##},{v.z:0.##})";
    }
}

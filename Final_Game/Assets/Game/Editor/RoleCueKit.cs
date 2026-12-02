using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Places <see cref="RoleCue"/> highlights while a stage is built: at a solution waypoint (snapped to the
    /// walkable surface below it) or on a moving deck. All cues live under Puzzle/Role cues.
    /// </summary>
    public static class RoleCueKit
    {
        public static RoleCue AtWaypoint(StageContext ctx, string waypoint, RoleCue.Role role, float radius = 0.85f,
            Vector3 offset = default)
        {
            var wp = ctx.waypoints.Find(waypoint);
            if (!wp) { Debug.LogWarning("[RoleCueKit] Missing waypoint " + waypoint); return null; }
            return At(ctx, waypoint.Replace("WP_", "") + " cue", wp.localPosition + offset, role, radius);
        }

        public static RoleCue At(StageContext ctx, string name, Vector3 levelPos, RoleCue.Role role, float radius = 0.85f)
        {
            var root = Root(ctx);
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = levelPos;
            go.transform.position = Snap(go.transform.position);
            var cue = go.AddComponent<RoleCue>();
            cue.role = role;
            cue.radius = radius;
            return cue;
        }

        /// <summary>A cue that rides on a moving platform (sits on the top of its box collider).</summary>
        public static RoleCue OnDeck(StageContext ctx, Transform deck, string name, RoleCue.Role role, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(deck, false);
            var box = deck.GetComponent<BoxCollider>();
            Vector3 top = box ? box.center + Vector3.up * box.size.y * 0.5f : Vector3.zero;
            go.transform.localPosition = top;
            go.transform.localRotation = Quaternion.identity;
            // undo the deck's scale so the cue keeps its own size
            var s = deck.lossyScale;
            go.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, s.x), 1f / Mathf.Max(0.01f, s.y), 1f / Mathf.Max(0.01f, s.z));
            var cue = go.AddComponent<RoleCue>();
            cue.role = role;
            cue.radius = radius;
            cue.columnHeight = 1.25f;
            return cue;
        }

        /// <summary>Play mode: renders each RoleCue from the game camera's angle into Reports/RoleCues/{scene}.</summary>
        [UnityEditor.MenuItem("Tools/Puzzle Game/Debug/Capture role cues (play mode)", priority = 302)]
        public static void CaptureCues()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[RoleCueKit] Enter play mode first."); return; }
            var cam = Camera.main;
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Reports", "RoleCues", scene));
            System.IO.Directory.CreateDirectory(dir);
            var go = new GameObject("CueShotCam");
            var oc = go.AddComponent<Camera>();
            oc.CopyFrom(cam);
            oc.farClipPlane = 300f;
            go.transform.rotation = cam.transform.rotation;
            foreach (var cue in Object.FindObjectsByType<RoleCue>(FindObjectsSortMode.None))
            {
                go.transform.position = cue.transform.position + Vector3.up * 1f - go.transform.forward * 60f;
                oc.orthographicSize = 3.2f;
                const int w = 900, h = 600;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                oc.targetTexture = rt; oc.aspect = (float)w / h; oc.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, cue.name + ".png"), tex.EncodeToPNG());
                oc.targetTexture = null; RenderTexture.active = null;
                Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
            }
            Object.DestroyImmediate(go);
            Debug.Log("[RoleCueKit] cue shots in " + dir);
        }

        static Transform Root(StageContext ctx)
        {
            var root = ctx.puzzle.Find("Role cues");
            if (root) return root;
            root = new GameObject("Role cues").transform;
            root.SetParent(ctx.puzzle, false);
            return root;
        }

        /// <summary>Drops the point onto the highest solid (non-trigger) surface within 2.5 m above/below.</summary>
        static Vector3 Snap(Vector3 world)
        {
            Physics.SyncTransforms();
            var hits = Physics.RaycastAll(world + Vector3.up * 2.5f, Vector3.down, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            foreach (var h in hits)
            {
                if (h.collider.attachedRigidbody && h.collider.attachedRigidbody.GetComponent<PlayerAbility>()) continue;
                if (h.collider.name.Contains("EdgeGuard") || h.collider.transform.parent && h.collider.transform.parent.name.Contains("EdgeGuard")) continue;
                if (h.normal.y < 0.6f) continue;
                if (h.point.y > best && h.point.y <= world.y + 0.6f) best = h.point.y;
            }
            if (best > float.NegativeInfinity) world.y = best;
            return world;
        }
    }
}

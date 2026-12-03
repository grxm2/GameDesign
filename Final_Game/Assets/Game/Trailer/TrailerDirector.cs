using System.Collections.Generic;
using System.IO;
using System.Text;
using SkyIsle.Testing;
using UnityEngine;

namespace SkyIsle.Trailer
{
    // ---------------------------------------------------------------- job description (Trailer_Capture/job.json)
    [System.Serializable] public class TrailerJob
    {
        public string id = "job";
        public int stage = 1;
        public string mode = "scout";          // scout | shoot | flyover
        public bool runPlaytest = true;       // false = characters stay idle at spawn
        public bool hideCharacters = false;
        public int fps = 60;
        public int width = 1920, height = 1080, quality = 95;
        public int scoutEvery = 12;           // scout: grab one small frame every N frames
        public float maxSeconds = 600f;       // flyover / safety stop (game time)
        public List<TrailerShot> shots = new List<TrailerShot>();
    }

    [System.Serializable] public class TrailerShot
    {
        public string name = "shot";
        public float t0, t1;
        public TrailerRig rig = new TrailerRig();
    }

    [System.Serializable] public class TrailerRig
    {
        public string type = "follow";        // follow | path | game
        public string target = "both";        // ember | tide | both | point
        public Vector3 point;                 // level-local, for target "point"
        public string yawMode = "cam";        // cam (relative to game camera) | world | facing
        public float yaw, yawEnd, pitch = 15f, pitchEnd = float.NaN;
        public float dist = 8f, distEnd = float.NaN;
        public float fov = 38f, fovEnd = float.NaN;
        public Vector3 lookOffset = new Vector3(0f, 0.9f, 0f);
        public float smooth = 0.25f;
        public float shake = 0.25f;           // degrees of slow handheld drift
        public float ease = 1f;               // 0 linear, 1 ease-in-out
        public bool avoid = true;             // crane up over walls / hedges between the camera and the subject
        public bool scaleWithTarget = true;   // frame a Giant or Tiny character at the same apparent size
        public List<Vector3> pathPos = new List<Vector3>();   // level-local camera positions
        public List<Vector3> pathLook = new List<Vector3>();  // level-local look points
    }

    /// <summary>
    /// Films a co-op playtest run (or an idle stage) with cinematic perspective cameras. Game time is locked
    /// with Time.captureFramerate so every pass of the same stage plays the same way and every frame is smooth.
    /// scout: small frames from four standard angles + an event log, to choose shots.
    /// shoot: full-size JPG frames for each listed shot window. Output goes to Trailer_Capture/(id)/.
    /// </summary>
    public class TrailerDirector : MonoBehaviour
    {
        public static TrailerJob Job;
        public static string OutDir;
        public static bool Finished;

        LocalCoopSession coop;
        Transform level, ember, tide;
        Camera gameCam, cam;
        float gameYaw;
        int frame, logSeen;
        float t;
        StringBuilder events = new StringBuilder(), track = new StringBuilder();
        readonly Dictionary<string, RigState> states = new Dictionary<string, RigState>();
        RenderTexture rtSmall, rtBig;
        Texture2D texSmall, texBig;
        bool ready;
        float emberBase = 1f, tideBase = 1f;

        class RigState { public Vector3 focus, vel; public bool init; public float yawSmooth, yawVel, curDist, distVel, lift, liftVel, lastT; }

        void Start()
        {
            Finished = false;
            Application.runInBackground = true;
            Time.captureFramerate = Mathf.Max(1, Job.fps);
            Directory.CreateDirectory(OutDir);
            events.AppendLine("time,frame,event");
            track.AppendLine("time,frame,ex,ey,ez,emberLevel,tx,ty,tz,tideLevel");
        }

        bool Setup()
        {
            var hud = GameHUD.Instance;
            if (!hud || hud.Coop == null || hud.Coop.Second == null) return false;
            coop = hud.Coop;
            ember = coop.First.transform; tide = coop.Second.transform;
            var lv = GameObject.Find("Level"); level = lv ? lv.transform : null;
            gameCam = Camera.main;
            gameYaw = gameCam ? gameCam.transform.eulerAngles.y : 45f;

            var go = new GameObject("TrailerCam");
            cam = go.AddComponent<Camera>();
            if (gameCam) cam.CopyFrom(gameCam);
            cam.orthographic = false; cam.nearClipPlane = 0.08f; cam.farClipPlane = 900f;
            cam.enabled = false; cam.allowMSAA = true; cam.allowHDR = true;
            var grade = gameCam ? gameCam.GetComponent<CozyGrade>() : null;
            if (grade)
            {
                var g = go.AddComponent<CozyGrade>();
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(grade), g);
                g.shader = grade.shader;
            }
            rtSmall = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            texSmall = new Texture2D(640, 360, TextureFormat.RGB24, false);
            rtBig = new RenderTexture(Job.width, Job.height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            texBig = new Texture2D(Job.width, Job.height, TextureFormat.RGB24, false);
            emberBase = ember.lossyScale.y; tideBase = tide.lossyScale.y;
            DumpLevel();
            return true;
        }

        void LateUpdate()
        {
            if (Finished) return;
            if (!ready) { ready = Setup(); if (!ready) return; }
            Tidy();
            t = Time.time;

            // events from the playtest log
            while (logSeen < ForestV2Playtest.Log.Count)
            {
                string line = ForestV2Playtest.Log[logSeen++].Replace("\"", "'");
                events.AppendLine($"{t:0.000},{frame},\"{line}\"");
            }
            if (frame % 6 == 0)
            {
                var eh = coop.Height; var tw = coop.Weight;
                Vector3 e = Local(ember.position), w = Local(tide.position);
                track.AppendLine($"{t:0.000},{frame},{e.x:0.00},{e.y:0.00},{e.z:0.00},{eh.LevelName},{w.x:0.00},{w.y:0.00},{w.z:0.00},{tw.LevelName}");
            }

            if (Job.mode == "scout")
            {
                if (frame % Mathf.Max(1, Job.scoutEvery) == 0)
                {
                    int n = frame / Mathf.Max(1, Job.scoutEvery);
                    Grab(Scout("game"), rtSmall, texSmall, "game", n, 70);
                    Grab(Scout("two"), rtSmall, texSmall, "two", n, 70);
                    Grab(Scout("ember"), rtSmall, texSmall, "ember", n, 70);
                    Grab(Scout("tide"), rtSmall, texSmall, "tide", n, 70);
                }
            }
            else
            {
                bool preview = Job.mode == "preview";
                foreach (var s in Job.shots)
                {
                    if (t < s.t0 || t > s.t1) continue;
                    int n = Mathf.RoundToInt((t - s.t0) * Job.fps);
                    if (preview) { if (n % Mathf.Max(1, Job.scoutEvery) != 0) continue; Grab(s.rig, rtSmall, texSmall, s.name, n, 70, s); }
                    else Grab(s.rig, rtBig, texBig, s.name, n, Job.quality, s);
                }
            }

            frame++;
            bool playDone = Job.runPlaytest && ForestV2Playtest.Finished;
            float lastShot = 0f; foreach (var s in Job.shots) lastShot = Mathf.Max(lastShot, s.t1);
            bool shotsDone = Job.mode != "scout" && Job.shots.Count > 0 && t > lastShot + 0.1f;
            if (playDone || shotsDone || t > Job.maxSeconds) Finish();
        }

        void OnDisable() { if (!Finished && ready) Flush(); }

        void Finish()
        {
            Flush();
            Finished = true;
            Time.captureFramerate = 0;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        void Flush()
        {
            File.WriteAllText(Path.Combine(OutDir, "events.csv"), events.ToString());
            File.WriteAllText(Path.Combine(OutDir, "track.csv"), track.ToString());
        }

        // hide HUD canvases and the floating EMBER / TIDE name tags; optionally the characters
        void Tidy()
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.renderMode != RenderMode.WorldSpace || c.transform.IsChildOf(ember) || c.transform.IsChildOf(tide)) c.enabled = false;
            foreach (var p in new[] { ember, tide })
            {
                foreach (var tm in p.GetComponentsInChildren<TextMesh>(true))
                    if (tm.TryGetComponent<MeshRenderer>(out var mr)) mr.enabled = false;
                if (Job.hideCharacters)
                    foreach (var r in p.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
        }

        TrailerRig Scout(string which)
        {
            switch (which)
            {
                case "game": return new TrailerRig { type = "game" };
                case "two": return new TrailerRig { target = "both", yaw = 35f, pitch = 16f, dist = 11f, fov = 40f, shake = 0f };
                case "ember": return new TrailerRig { target = "ember", yaw = -40f, pitch = 10f, dist = 4.8f, fov = 36f, shake = 0f };
                default: return new TrailerRig { target = "tide", yaw = 40f, pitch = 10f, dist = 4.8f, fov = 36f, shake = 0f };
            }
        }

        // ---------------------------------------------------------------- camera rigs
        void Place(TrailerRig r, string key, float u)
        {
            if (!states.TryGetValue(key, out var st)) states[key] = st = new RigState();
            float e = Mathf.Lerp(u, u * u * (3f - 2f * u), Mathf.Clamp01(r.ease));
            cam.fieldOfView = Mathf.Lerp(r.fov, float.IsNaN(r.fovEnd) ? r.fov : r.fovEnd, e);

            if (r.type == "path" && r.pathPos.Count > 0)
            {
                Vector3 p = World(Spline(r.pathPos, e));
                Vector3 l = r.pathLook.Count > 0 ? World(Spline(r.pathLook, e)) : Focus(r) + r.lookOffset;
                cam.transform.position = p;
                cam.transform.rotation = Quaternion.LookRotation(l - p);
            }
            else
            {
                float dt = st.init ? Mathf.Max(1f / Job.fps, t - st.lastT) : 1f / Job.fps;
                st.lastT = t;
                Vector3 f = Focus(r);
                float k = 1f;
                if (r.scaleWithTarget && r.target != "point")
                {
                    float se = ember.lossyScale.y / emberBase, sd = tide.lossyScale.y / tideBase;
                    k = r.target == "ember" ? se : r.target == "tide" ? sd : Mathf.Max(se, sd);
                }
                if (!st.init) { st.focus = f; st.vel = Vector3.zero; }
                st.focus = Vector3.SmoothDamp(st.focus, f, ref st.vel, Mathf.Max(0.0001f, r.smooth), Mathf.Infinity, dt);
                float baseYaw = r.yawMode == "world" ? 0f : gameYaw;
                if (r.yawMode == "facing")
                {
                    Transform who = r.target == "tide" ? tide : ember;
                    float fy = who.eulerAngles.y;
                    if (!st.init) st.yawSmooth = fy;
                    st.yawSmooth = Mathf.SmoothDampAngle(st.yawSmooth, fy, ref st.yawVel, 0.8f, Mathf.Infinity, dt);
                    baseYaw = st.yawSmooth;
                }
                float yaw = baseYaw + Mathf.Lerp(r.yaw, float.IsNaN(r.yawEnd) ? r.yaw : r.yawEnd, e);
                float pitch = Mathf.Lerp(r.pitch, float.IsNaN(r.pitchEnd) ? r.pitch : r.pitchEnd, e);
                float dist = Mathf.Lerp(r.dist, float.IsNaN(r.distEnd) ? r.dist : r.distEnd, e) * Mathf.Pow(k, 0.8f);
                Vector3 look = st.focus + r.lookOffset * k;

                // crane up until the subject is in clear view (keeps the distance, never dives into a wall)
                float wantLift = 0f;
                if (r.avoid)
                {
                    wantLift = 45f;
                    for (int i = 0; i <= 9; i++)
                    {
                        float lift = i * 5f;
                        Quaternion qq = Quaternion.Euler(Mathf.Min(pitch + lift, 80f), yaw, 0f);
                        if (Clear(look, -(qq * Vector3.forward), dist) >= dist - 0.01f) { wantLift = lift; break; }
                    }
                }
                if (!st.init) st.lift = wantLift;
                st.lift = Mathf.SmoothDamp(st.lift, wantLift, ref st.liftVel, wantLift > st.lift ? 0.25f : 0.9f, Mathf.Infinity, dt);
                Quaternion q = Quaternion.Euler(Mathf.Min(pitch + st.lift, 80f), yaw, 0f);
                float clear = r.avoid ? Clear(look, -(q * Vector3.forward), dist) : dist;
                if (!st.init) st.curDist = clear;
                st.curDist = Mathf.SmoothDamp(st.curDist, clear, ref st.distVel, clear < st.curDist ? 0.08f : 0.6f, Mathf.Infinity, dt);
                cam.transform.position = look - q * Vector3.forward * st.curDist;
                cam.transform.rotation = q;
            }
            st.init = true;
            if (r.shake > 0f)
            {
                float s = t * 0.35f;
                cam.transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(s, 1.7f) - 0.5f) * 2f * r.shake,
                                                           (Mathf.PerlinNoise(4.2f, s) - 0.5f) * 2f * r.shake, 0f);
            }
        }

        float Clear(Vector3 from, Vector3 dir, float dist)
        {
            float best = dist;
            foreach (var h in Physics.SphereCastAll(from, 0.3f, dir, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.distance <= 0f) continue;
                var tr = h.collider.transform;
                if (tr.IsChildOf(ember) || tr.IsChildOf(tide)) continue;
                best = Mathf.Min(best, Mathf.Max(0.6f, h.distance - 0.25f));
            }
            return best;
        }

        Vector3 Focus(TrailerRig r)
        {
            switch (r.target)
            {
                case "ember": return ember.position;
                case "tide": return tide.position;
                case "point": return World(r.point);
                default: return (ember.position + tide.position) * 0.5f;
            }
        }

        static Vector3 Spline(List<Vector3> pts, float u)
        {
            if (pts.Count == 1) return pts[0];
            float f = Mathf.Clamp01(u) * (pts.Count - 1);
            int i = Mathf.Min(Mathf.FloorToInt(f), pts.Count - 2);
            float s = f - i;
            Vector3 p0 = pts[Mathf.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(i + 2, pts.Count - 1)];
            return 0.5f * ((2f * p1) + (-p0 + p2) * s + (2f * p0 - 5f * p1 + 4f * p2 - p3) * s * s + (-p0 + 3f * p1 - 3f * p2 + p3) * s * s * s);
        }

        Vector3 World(Vector3 local) => level ? level.TransformPoint(local) : local;
        Vector3 Local(Vector3 world) => level ? level.InverseTransformPoint(world) : world;

        void Grab(TrailerRig r, RenderTexture rt, Texture2D tex, string folder, int n, int quality, TrailerShot shot = null)
        {
            Camera c;
            if (r.type == "game") c = gameCam;
            else
            {
                float u = shot != null ? Mathf.InverseLerp(shot.t0, shot.t1, t) : 0f;
                Place(r, folder, u);
                c = cam;
            }
            if (!c) return;
            var prev = c.targetTexture; float aspect = c.aspect;
            c.targetTexture = rt; c.aspect = (float)rt.width / rt.height;
            c.Render();
            c.targetTexture = prev; c.aspect = aspect;
            if (c == gameCam) c.ResetAspect();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply(false);
            RenderTexture.active = null;
            string dir = Path.Combine(OutDir, folder);
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, n.ToString("00000") + ".jpg"), tex.EncodeToJPG(quality));
        }

        void DumpLevel()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"gameCamYaw,{gameYaw:0.0}");
            if (gameCam) sb.AppendLine($"gameCam,{gameCam.transform.eulerAngles},{(gameCam.orthographic ? "ortho " + gameCam.orthographicSize : "fov " + gameCam.fieldOfView)},clear {gameCam.clearFlags}");
            if (level)
            {
                var b = new Bounds(level.position, Vector3.zero);
                foreach (var r in level.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                sb.AppendLine($"levelBoundsLocal,{Local(b.min)},{Local(b.max)}");
                var wps = level.Find("_SolutionWaypoints");
                if (wps) foreach (Transform w in wps) sb.AppendLine($"wp,{w.name},{Local(w.position).x:0.00},{Local(w.position).y:0.00},{Local(w.position).z:0.00}");
                foreach (Transform c in level) sb.AppendLine($"child,{c.name},{Local(c.position).x:0.00},{Local(c.position).y:0.00},{Local(c.position).z:0.00}");
            }
            File.WriteAllText(Path.Combine(OutDir, "level.txt"), sb.ToString());
        }
    }
}

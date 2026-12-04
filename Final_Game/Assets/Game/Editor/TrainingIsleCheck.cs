using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Tools > Puzzle Game > Debug > Check Training Isle lessons. Plays the Training Isle and meets each
    /// lesson's goal in turn (powers set, kids placed on the plate / in the hedge / on the switch / in the
    /// waygate) and checks the director moves on every time. The walking and climbing between goals is
    /// Stage 1's, which its own playtest covers. Report: Reports/TrainingIsle/LessonCheck.md
    /// </summary>
    [InitializeOnLoad]
    public static class TrainingIsleCheck
    {
        const string Key = "SkyIsle.TrainingCheck.Step", TimeKey = "SkyIsle.TrainingCheck.Time", LogKey = "SkyIsle.TrainingCheck.Log";
        static TrainingIsleCheck() => EditorApplication.update += Tick;

        [MenuItem("Tools/Puzzle Game/Debug/Check Training Isle lessons", priority = 221)]
        static void Run()
        {
            if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.TutorialScene), OpenSceneMode.Single);
            SessionState.SetInt(Key, 1);
            SessionState.SetFloat(TimeKey, -1f);
            SessionState.SetString(LogKey, "");
            EditorApplication.isPlaying = true;
        }

        static void Log(string line) => SessionState.SetString(LogKey, SessionState.GetString(LogKey, "") + line + "\n");

        static Vector3 Mark(string name, Vector3 offset = default)
        {
            var m = GameObject.Find(name);
            return m ? m.transform.position + offset : Vector3.zero;
        }

        static void Put(PlayerAbility who, Vector3 p)
        {
            if (!who) return;
            var rb = who.GetComponent<Rigidbody>();
            p += Vector3.up * 0.3f;
            if (rb) { rb.position = p; rb.linearVelocity = Vector3.zero; }
            who.transform.position = p;
        }

        static int expected;

        static void Tick()
        {
            int step = SessionState.GetInt(Key, 0);
            if (step == 0 || !EditorApplication.isPlaying) return;
            float now = (float)EditorApplication.timeSinceStartup;
            float at = SessionState.GetFloat(TimeKey, -1f);
            if (at < 0f) { SessionState.SetFloat(TimeKey, now + 4f); return; }
            if (now < at) return;

            var dir = Object.FindAnyObjectByType<TutorialDirector>();
            var hud = GameHUD.Instance;
            var soar = hud && hud.Coop ? hud.Coop.Height : null;
            var sink = hud && hud.Coop ? hud.Coop.Weight : null;
            if (!dir || !soar || !sink) { Log("FAIL Training Isle did not start (director or players missing)"); Finish(); return; }

            if (step == 1)
            {
                // the Giant must be able to WALK to the ledge's foot and take a run-up: the lane in front of it has to be free of walls and props
                var ledge = GameObject.Find("SummitStep_Rock");
                bool clear = ledge != null;
                if (clear)
                    for (int k = 0; k < 7; k++)
                    {
                        var c = ledge.transform.TransformPoint(0f, 1.1f, -1.4f - 0.5f * k);
                    {
                        var hits = Physics.OverlapCapsule(c + Vector3.down * 0.5f, c + Vector3.up * 0.5f, 0.4f, ~0, QueryTriggerInteraction.Ignore);
                        if (hits.Length > 0)
                        {
                            clear = false;
                            var names = new System.Collections.Generic.List<string>();
                            foreach (var h in hits) { var t = h.transform; string n = h.name; for (int d = 0; d < 3 && t.parent; d++) { t = t.parent; n = t.name + "/" + n; } names.Add(n); }
                            Log($"detail: lane blocked {1.4f + 0.5f * k:0.0} m in front of the ledge at {c} by {string.Join(", ", names)}");
                            break;
                        }
                    }
                    }
                Log((clear ? "PASS " : "FAIL ") + "Giant can walk up to the ledge and take a run-up");
            }

            // check the previous action advanced the lesson
            if (step > 1)
            {
                bool ok = dir.Current >= step - 1 || dir.Finished || (step - 1 == dir.lessons.Length && hud.IsCompleted);
                Log((ok ? "PASS " : "FAIL ") + $"Lesson {step - 1} \"{dir.lessons[Mathf.Min(step - 2, dir.lessons.Length - 1)].title}\" completes (now on {dir.Current + 1})");
            }
            float next = 2.2f;
            switch (step)
            {
                case 1: Put(soar, Mark("Zone_SoarRing", Vector3.down * 0.9f)); Put(sink, Mark("Zone_SinkRing", Vector3.down * 0.9f)); break;
                case 2: soar.SetLevel(2); sink.SetLevel(2); next = 1.6f; break;
                case 3: soar.SetLevel(1); Put(sink, Mark("Mark_Plate")); next = 2.6f; break;
                case 4: Put(soar, Mark("Mark_Gate")); break;
                case 5: soar.SetLevel(0); Put(soar, Mark("Mark_Pen")); next = 3f; break;
                case 6: soar.SetLevel(1); sink.SetLevel(1); Put(sink, Mark("Mark_Barrier")); next = 2.6f; break;
                case 7: soar.SetLevel(2); Put(soar, Mark("Mark_WindSwitch")); next = 2.6f; break;
                case 8: soar.SetLevel(1); sink.SetLevel(0); Put(sink, Mark("Mark_Portal", new Vector3(1.5f, 0, -1f))); next = 2.6f; break;
                case 9: sink.SetLevel(1); Put(soar, GameObject.Find("ExitPortal").transform.position); Put(sink, GameObject.Find("ExitPortal").transform.position); next = 4.5f; break; // the portal pulls them through first
                default: Finish(); return;
            }
            SessionState.SetInt(Key, step + 1);
            SessionState.SetFloat(TimeKey, now + next);
        }

        static void Finish()
        {
            string log = SessionState.GetString(LogKey, "");
            int pass = 0, fail = 0;
            foreach (var l in log.Split('\n')) { if (l.StartsWith("PASS")) pass++; if (l.StartsWith("FAIL")) fail++; }
            var sb = new StringBuilder();
            sb.AppendLine("# Training Isle lesson check").AppendLine();
            sb.AppendLine("Each lesson's goal is met directly (players placed, powers set) and the tutorial director must move on.").AppendLine();
            foreach (var l in log.Split('\n')) if (l.Length > 0) sb.AppendLine("- " + l);
            sb.AppendLine().AppendLine($"**Result: {pass} passed, {fail} failed.**");
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "TrainingIsle"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "LessonCheck.md"), sb.ToString());
            Debug.Log($"[TrainingIsleCheck] {pass} passed, {fail} failed");
            SessionState.SetInt(Key, 0);
            EditorApplication.isPlaying = false;
        }
    }
}

using System.IO;
using SkyIsle.Testing;
using SkyIsle.Trailer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>
    /// Watches Trailer_Capture/job.json (next to Assets). When one appears and the editor is idle, it opens the stage,
    /// enters play mode with the co-op playtest (optional) and a TrailerDirector, then writes Trailer_Capture/status.json.
    /// Never discards unsaved scene changes: it refuses to start while any open scene is dirty.
    /// </summary>
    [InitializeOnLoad]
    public static class TrailerJobRunner
    {
        const string Key = "SkyIsle.Trailer.Running";
        static double nextPoll;

        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Trailer_Capture"));

        static TrailerJobRunner()
        {
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
            EditorApplication.playModeStateChanged -= OnChange;
            EditorApplication.playModeStateChanged += OnChange;
            if (!SessionState.GetBool(Key, false)) Status("idle", "Trailer job runner ready (Unity " + Application.unityVersion + ")");
        }

        [MenuItem("Tools/Puzzle Game/Trailer/Run job.json now", priority = 120)]
        static void RunNow() { nextPoll = 0; Poll(); }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || SessionState.GetBool(Key, false)) return;
            string refresh = Path.Combine(Root, "refresh.request");
            if (File.Exists(refresh)) { File.Delete(refresh); Status("refreshing", "Reimporting changed scripts"); AssetDatabase.Refresh(); return; }
            string path = Path.Combine(Root, "job.json");
            if (!File.Exists(path)) return;

            TrailerJob job;
            try { job = JsonUtility.FromJson<TrailerJob>(File.ReadAllText(path)); }
            catch (System.Exception e) { Consume(path, "bad"); Status("error", "job.json could not be read: " + e.Message); return; }
            Consume(path, "taken");

            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty) { Status("error", "An open scene has unsaved changes; save it, then send the job again.", job.id); return; }

            int stage = Mathf.Clamp(job.stage, 1, GameFlow.StageScenes.Length);
            SessionState.SetBool(Key, true);
            SessionState.SetString(Key + ".job", JsonUtility.ToJson(job));
            SessionState.SetBool(Key + ".prevEnabled", EditorSettings.enterPlayModeOptionsEnabled);
            SessionState.SetInt(Key + ".prevOpts", (int)EditorSettings.enterPlayModeOptions);
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorSceneManager.OpenScene(PuzzleGameMenu.ScenePath(GameFlow.StageScenes[stage - 1]), OpenSceneMode.Single);
            Status("running", $"Stage {stage}, {job.mode}", job.id);
            EditorApplication.isPlaying = true;
        }

        static void Consume(string path, string suffix)
        {
            string to = Path.Combine(Root, "job." + suffix + ".json");
            if (File.Exists(to)) File.Delete(to);
            File.Move(path, to);
        }

        static void OnChange(PlayModeStateChange s)
        {
            if (!SessionState.GetBool(Key, false)) return;
            var job = JsonUtility.FromJson<TrailerJob>(SessionState.GetString(Key + ".job", "{}"));
            if (s == PlayModeStateChange.EnteredPlayMode)
            {
                ForestV2Playtest.Finished = false;
                ForestV2Playtest.Log.Clear();
                TrailerDirector.Job = job;
                TrailerDirector.OutDir = Path.Combine(Root, job.id);
                var go = new GameObject("TrailerDirector");
                if (job.runPlaytest)
                {
                    if (job.stage == 3) go.AddComponent<SanctuaryV2Playtest>();
                    else if (job.stage == 2) go.AddComponent<RuinsV2Playtest>();
                    else go.AddComponent<ForestV2Playtest>();
                }
                go.AddComponent<TrailerDirector>();
            }
            else if (s == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key, false);
                EditorSettings.enterPlayModeOptionsEnabled = SessionState.GetBool(Key + ".prevEnabled", false);
                EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)SessionState.GetInt(Key + ".prevOpts", 0);
                Time.captureFramerate = 0;
                string passed = job.runPlaytest ? (ForestV2Playtest.Passed ? "playtest passed" : "playtest had failures") : "no playtest";
                Status("done", $"Stage {job.stage} {job.mode} finished; {passed}; director finished {TrailerDirector.Finished}", job.id);
            }
        }

        static void Status(string state, string message, string id = "")
        {
            Directory.CreateDirectory(Root);
            File.WriteAllText(Path.Combine(Root, "status.json"),
                "{\"state\":\"" + state + "\",\"id\":\"" + id + "\",\"message\":\"" + message.Replace("\"", "'") + "\",\"time\":\"" + System.DateTime.Now.ToString("s") + "\"}");
        }
    }
}

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    public static class WaygateBuild
    {
        [MenuItem("Tools/Puzzle Game/Build Sink and Soar for Mac")]
        public static void BuildMac()
        {
            PuzzleGameMenu.ConfigureBuildSettings();
            Directory.CreateDirectory("CarryBuild/Sink_and_Soar_Mac");
            var options = new BuildPlayerOptions {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                target = BuildTarget.StandaloneOSX,
                locationPathName = "CarryBuild/Sink_and_Soar_Mac/Sink & Soar.app",
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("macOS build ended with " + report.summary.result);
            Debug.Log("Built Sink & Soar in CarryBuild/Sink_and_Soar_Mac");
        }
    }
}

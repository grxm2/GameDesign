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
        [MenuItem("Tools/Puzzle Game/Build Waygate Isles for Mac")]
        public static void BuildMac()
        {
            PuzzleGameMenu.ConfigureBuildSettings();
            Directory.CreateDirectory("CarryBuild/Waygate_Isles_Carry_Mac");
            var options = new BuildPlayerOptions {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                target = BuildTarget.StandaloneOSX,
                locationPathName = "CarryBuild/Waygate_Isles_Carry_Mac/Waygate Isles Carry.app",
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("macOS build ended with " + report.summary.result);
            Debug.Log("Built Waygate Isles in CarryBuild/Waygate_Isles_Carry_Mac");
        }
    }
}

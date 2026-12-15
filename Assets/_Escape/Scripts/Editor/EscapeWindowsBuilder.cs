using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Escape.Editor
{
    /// <summary>
    /// Editor menu and batch entry point for building the Windows x64 standalone player.
    /// </summary>
    public static class EscapeWindowsBuilder
    {
        public const string DefaultOutputPath = "Builds/Windows/EscapeTest.exe";

        [MenuItem("Escape/Build/Windows x64")]
        public static void BuildWindowsFromMenu()
        {
            BuildReport report = PerformWindowsBuild();
            if (report != null && report.summary.result == BuildResult.Succeeded)
            {
                EditorUtility.RevealInFinder(DefaultOutputPath);
            }
        }

        public static BuildReport PerformWindowsBuild()
        {
            return PerformWindowsBuild(DefaultOutputPath);
        }

        public static BuildReport PerformWindowsBuild(string outputPath)
        {
            if (string.IsNullOrWhiteSpace(outputPath))
            {
                throw new ArgumentException("Output path must not be empty.", nameof(outputPath));
            }

            List<string> enabledScenes = new List<string>();
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].enabled && !string.IsNullOrEmpty(scenes[i].path))
                {
                    enabledScenes.Add(scenes[i].path);
                }
            }

            if (enabledScenes.Count == 0)
            {
                throw new InvalidOperationException("No enabled scenes are configured in EditorBuildSettings.");
            }

            string directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = enabledScenes.ToArray(),
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            double totalMb = summary.totalSize / (1024.0 * 1024.0);
            string message = string.Format(
                "EscapeWindowsBuilder: {0} -> {1} ({2:F1} MB, {3:F1}s, errors={4}, warnings={5})",
                summary.result,
                summary.outputPath,
                totalMb,
                summary.totalTime.TotalSeconds,
                summary.totalErrors,
                summary.totalWarnings);

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }

            return report;
        }
    }
}

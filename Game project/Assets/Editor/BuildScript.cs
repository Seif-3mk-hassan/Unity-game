using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LastLight.Editor
{
    public static class BuildScript
    {
        private static readonly string[] ReleaseScenes =
        {
            "Assets/Scenes/StartMenu.unity",
            "Assets/Scenes/Level01.unity",
            "Assets/Scenes/Level02.unity",
            "Assets/Scenes/Level03.unity"
        };

        [MenuItem("Last Light/Build Windows (.exe)")]
        public static void BuildWindows64()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outputDir = Path.Combine(projectRoot, "Builds", "Windows");
            Directory.CreateDirectory(outputDir);
            string outputExe = Path.Combine(outputDir, "Last Light.exe");

            PlayerSettings.productName = "Last Light";
            PlayerSettings.resizableWindow = true;

            EditorBuildSettingsScene[] buildScenes = new EditorBuildSettingsScene[ReleaseScenes.Length];
            for (int i = 0; i < ReleaseScenes.Length; i++)
            {
                buildScenes[i] = new EditorBuildSettingsScene(ReleaseScenes[i], true);
            }
            EditorBuildSettings.scenes = buildScenes;

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = ReleaseScenes,
                locationPathName = outputExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log("Windows build succeeded: " + outputExe + " (" + (summary.totalSize / (1024f * 1024f)).ToString("F1") + " MB)");
                if (!Application.isBatchMode)
                {
                    EditorUtility.RevealInFinder(outputExe);
                }
            }
            else
            {
                Debug.LogError("Windows build failed with result: " + summary.result + " (errors: " + summary.totalErrors + ")");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}

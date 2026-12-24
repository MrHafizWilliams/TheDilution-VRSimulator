using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TheDilution.Editor
{
    /// <summary>
    /// Dedicated Unity 6.6 WebGL build & publish pipeline for the
    /// MyCobot-Web-Dashboard--TheDilution-Project FastAPI web dashboard at static/unity-twin/.
    /// </summary>
    public static class TheDilutionWebGLPublisher
    {
        public const string DefaultDashboardOutputDir =
            @"C:\Users\Makers-USM\Desktop\TheDilution (Robot Dashboard)\MyCobot-Web-Dashboard--TheDilution-Project\static\unity-twin";

        [MenuItem("TheDilution/Build & Publish WebGL to Dashboard", false, 20)]
        public static void BuildAndPublishMenu()
        {
            BuildAndPublish(DefaultDashboardOutputDir, interactiveDialog: true);
        }

        [MenuItem("TheDilution/Build WebGL to Custom Folder...", false, 21)]
        public static void BuildToCustomFolderMenu()
        {
            string folder = EditorUtility.OpenFolderPanel("Select WebGL Publish Folder", DefaultDashboardOutputDir, "unity-twin");
            if (!string.IsNullOrEmpty(folder))
            {
                BuildAndPublish(folder, interactiveDialog: true);
            }
        }

        public static void BuildAndPublishBatch()
        {
            // Always rebuild the 4-station Digital Twin scene fresh before WebGL compilation!
            TheDilutionSceneBuilder.BuildScene(interactiveDialog: false);
            bool ok = BuildAndPublish(DefaultDashboardOutputDir, interactiveDialog: false);
            if (!ok)
            {
                EditorApplication.Exit(1);
            }
        }

        public static bool BuildAndPublish(string outputDir, bool interactiveDialog)
        {
            if (!File.Exists(TheDilutionSceneBuilder.ScenePath))
            {
                Debug.Log("[TheDilution] Building 4-Station Sterile Compounding Digital Twin scene...");
                TheDilutionSceneBuilder.BuildScene(interactiveDialog: false);
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            }

            PlayerSettings.productName = "TheDilutionTwin";
            PlayerSettings.companyName = "USM_CortexMaker";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.runInBackground = true;

            if (!Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }
            string oldBuildDir = Path.Combine(outputDir, "Build");
            if (Directory.Exists(oldBuildDir))
            {
                Directory.Delete(oldBuildDir, recursive: true);
            }

            var buildOptions = new BuildPlayerOptions
            {
                scenes = new[] { TheDilutionSceneBuilder.ScenePath },
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            Debug.Log($"[TheDilution] Starting Unity 6.6 WebGL build -> {outputDir}");
            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                WriteDashboardManifest(outputDir);
                Debug.Log($"[TheDilution] WebGL Published Successfully ({summary.totalSize / (1024f * 1024f):F2} MB) -> {outputDir}");
                if (interactiveDialog)
                {
                    EditorUtility.DisplayDialog(
                        "Published to Dashboard!",
                        $"Unity 6.6 WebGL 4-Station Digital Twin published to:\n{outputDir}",
                        "OK"
                    );
                }
                return true;
            }
            else
            {
                string msg = $"WebGL build failed ({summary.result}) with {summary.totalErrors} error(s).";
                Debug.LogError("[TheDilution] " + msg);
                if (interactiveDialog)
                {
                    EditorUtility.DisplayDialog("WebGL Publish Failed", msg, "OK");
                }
                return false;
            }
        }

        private static void WriteDashboardManifest(string outputDir)
        {
            string buildSubDir = Path.Combine(outputDir, "Build");
            if (!Directory.Exists(buildSubDir)) return;

            string loader = FindFirstRelative(buildSubDir, "*.loader.js");
            string data = FindFirstRelative(buildSubDir, "*.data*");
            string framework = FindFirstRelative(buildSubDir, "*.framework.js*");
            string code = FindFirstRelative(buildSubDir, "*.wasm*");

            string json = "{\n" +
                          $"  \"builtAt\": \"{DateTime.UtcNow:O}\",\n" +
                          $"  \"unityVersion\": \"{Application.unityVersion}\",\n" +
                          $"  \"loaderUrl\": \"/unity-twin/Build/{loader}\",\n" +
                          $"  \"dataUrl\": \"/unity-twin/Build/{data}\",\n" +
                          $"  \"frameworkUrl\": \"/unity-twin/Build/{framework}\",\n" +
                          $"  \"codeUrl\": \"/unity-twin/Build/{code}\",\n" +
                          "  \"productName\": \"TheDilutionTwin\",\n" +
                          "  \"companyName\": \"USM_CortexMaker\",\n" +
                          "  \"productVersion\": \"2.0.0\"\n" +
                          "}\n";

            File.WriteAllText(Path.Combine(outputDir, "twin-manifest.json"), json);
        }

        private static string FindFirstRelative(string dir, string pattern)
        {
            string[] files = Directory.GetFiles(dir, pattern);
            return files.Length == 0 ? string.Empty : Path.GetFileName(files[0]);
        }
    }
}

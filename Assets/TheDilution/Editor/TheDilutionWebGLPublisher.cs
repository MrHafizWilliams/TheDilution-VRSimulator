using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TheDilution.Editor
{
    /// <summary>
    /// One-click WebGL build & publish pipeline from Unity 6.6 directly into
    /// the "Dashboard to Control" FastAPI web dashboard at static/unity-twin/.
    /// </summary>
    public static class TheDilutionWebGLPublisher
    {
        public const string DefaultDashboardOutputDir =
            @"C:\Users\Zulhafiz\Desktop\Dashboard to Control\static\unity-twin";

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

        /// <summary>
        /// Entry point for headless Unity batchmode:
        /// -executeMethod TheDilution.Editor.TheDilutionWebGLPublisher.BuildAndPublishBatch
        /// </summary>
        public static void BuildAndPublishBatch()
        {
            BuildAndPublish(DefaultDashboardOutputDir, interactiveDialog: false);
        }

        public static void BuildAndPublish(string outputDir, bool interactiveDialog)
        {
            if (!File.Exists(TheDilutionSceneBuilder.ScenePath))
            {
                Debug.Log("[TheDilution] Digital Twin scene not found yet — building scene first...");
                TheDilutionSceneBuilder.BuildScene(interactiveDialog: false);
            }

            // Configure WebGL settings for seamless zero-friction loading inside FastAPI localhost:8000
            PlayerSettings.productName = "TheDilutionTwin";
            PlayerSettings.companyName = "USM_CortexMaker";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.runInBackground = true;

            if (!Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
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
                // Write build manifest JSON so Dashboard app.js knows exact filenames dynamically
                WriteDashboardManifest(outputDir);
                Debug.Log($"[TheDilution] WebGL Published Successfully ({summary.totalSize / (1024f * 1024f):F2} MB) -> {outputDir}");
                if (interactiveDialog)
                {
                    EditorUtility.DisplayDialog(
                        "Published to Dashboard!",
                        $"Unity 6.6 WebGL Digital Twin built and published to:\n{outputDir}\n\n" +
                        "Open or refresh http://localhost:8000 (via start_dashboard.bat) to control your live 3D Digital Twin!",
                        "Open Dashboard Ready"
                    );
                }
            }
            else
            {
                string msg = $"WebGL build failed ({summary.result}) with {summary.totalErrors} error(s). Check Unity Console (and ensure Web Build Support module is installed in Unity Hub).";
                Debug.LogError("[TheDilution] " + msg);
                if (interactiveDialog)
                {
                    EditorUtility.DisplayDialog("WebGL Publish Failed", msg, "OK");
                }
            }
        }

        private static void WriteDashboardManifest(string outputDir)
        {
            string buildSubDir = Path.Combine(outputDir, "Build");
            if (!Directory.Exists(buildSubDir))
                return;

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
                          "  \"productVersion\": \"1.0.0\"\n" +
                          "}\n";

            File.WriteAllText(Path.Combine(outputDir, "twin-manifest.json"), json);
        }

        private static string FindFirstRelative(string dir, string pattern)
        {
            string[] files = Directory.GetFiles(dir, pattern);
            if (files.Length == 0) return string.Empty;
            return Path.GetFileName(files[0]);
        }
    }
}

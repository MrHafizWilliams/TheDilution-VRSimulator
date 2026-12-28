using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TheDilution.Editor
{
    /// <summary>
    /// Dedicated Unity 6.6 WebGL build & publish pipeline for the
    /// MyCobot-Web-Dashboard--TheDilution-Project FastAPI web dashboard:
    ///   - Embedded Digital Twin -> static/unity-twin/ (twin-manifest.json)
    ///   - Completed VR Simulator -> static/unity-vr/   (vr-manifest.json)
    /// </summary>
    public static class TheDilutionWebGLPublisher
    {
        private static string ResolveDashboardStaticSubdir(string subFolder)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
            string parentDir = Directory.GetParent(projectRoot)?.FullName ?? string.Empty;
            string siblingDashboard = Path.Combine(parentDir, "MyCobot-Web-Dashboard--TheDilution-Project");
            if (Directory.Exists(siblingDashboard))
            {
                return Path.Combine(siblingDashboard, "static", subFolder);
            }
            return Path.Combine(@"c:\Users\Zulhafiz\Desktop\MyCobot Web Dashboard\MyCobot-Web-Dashboard--TheDilution-Project", "static", subFolder);
        }

        public static string DefaultDashboardOutputDir => ResolveDashboardStaticSubdir("unity-twin");
        public static string DefaultDashboardVrOutputDir => ResolveDashboardStaticSubdir("unity-vr");

        [MenuItem("TheDilution/Build & Publish WebGL to Dashboard (Digital Twin)", false, 20)]
        public static void BuildAndPublishMenu()
        {
            BuildAndPublish(DefaultDashboardOutputDir, interactiveDialog: true);
        }

        [MenuItem("TheDilution/Build & Publish VR Simulator (WebGL) to Dashboard", false, 21)]
        public static void BuildAndPublishVRMenu()
        {
            BuildAndPublishVR(DefaultDashboardVrOutputDir, interactiveDialog: true);
        }

        [MenuItem("TheDilution/Build & Publish BOTH (DTwin + VR) to Dashboard", false, 22)]
        public static void BuildAndPublishAllMenu()
        {
            bool twinOk = BuildAndPublish(DefaultDashboardOutputDir, interactiveDialog: false);
            bool vrOk = BuildAndPublishVR(DefaultDashboardVrOutputDir, interactiveDialog: false);
            EditorUtility.DisplayDialog(
                (twinOk && vrOk) ? "Published DTwin + VR to Dashboard!" : "Publish Completed with Errors",
                $"Digital Twin (static/unity-twin): {(twinOk ? "SUCCESS" : "FAILED")}\n" +
                $"VR Simulator (static/unity-vr): {(vrOk ? "SUCCESS" : "FAILED")}\n\n" +
                "Open http://localhost:8000 and click 'Quest 3 VR' to launch the live VR Simulator!",
                "OK"
            );
        }

        [MenuItem("TheDilution/Build WebGL to Custom Folder...", false, 23)]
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
            TheDilutionSceneBuilder.BuildScene(interactiveDialog: false);
            bool ok = BuildAndPublish(DefaultDashboardOutputDir, interactiveDialog: false);
            if (!ok) EditorApplication.Exit(1);
        }

        public static void BuildAndPublishVRBatch()
        {
            bool ok = BuildAndPublishVR(DefaultDashboardVrOutputDir, interactiveDialog: false);
            if (!ok) EditorApplication.Exit(1);
        }

        public static void BuildAndPublishAllBatch()
        {
            TheDilutionSceneBuilder.BuildScene(interactiveDialog: false);
            bool twinOk = BuildAndPublish(DefaultDashboardOutputDir, interactiveDialog: false);
            bool vrOk = BuildAndPublishVR(DefaultDashboardVrOutputDir, interactiveDialog: false);
            if (!twinOk || !vrOk) EditorApplication.Exit(1);
        }

        public static bool BuildAndPublish(string outputDir, bool interactiveDialog)
        {
            Debug.Log("[TheDilution] Rebuilding fresh 4-Station Sterile Compounding Digital Twin scene before WebGL publish...");
            TheDilutionSceneBuilder.BuildScene(interactiveDialog: false);

            return BuildWebGlScene(
                scenePath: TheDilutionSceneBuilder.ScenePath,
                outputDir: outputDir,
                urlPrefix: "/unity-twin",
                manifestFileName: "twin-manifest.json",
                productName: "TheDilutionTwin",
                productVersion: "2.1.0",
                initialMemoryMb: 32,
                interactiveDialog: interactiveDialog,
                displayLabel: "4-Station Digital Twin"
            );
        }

        public static bool BuildAndPublishVR(string outputDir, bool interactiveDialog)
        {
            // ALWAYS rebuild the VR scene fresh so the First-Person Full-Body Avatar, AI Doctor,
            // Cardinal Cross Machine & Live WebSocket Bridge are guaranteed up-to-date in WebGL!
            Debug.Log("[TheDilution VR] Rebuilding fresh Cardinal Cross VR Inspection Scene (with First-Person Full-Body Avatar) before WebGL publish...");
            TheDilutionVRSetup.BuildVRScene(interactiveDialog: false);

            return BuildWebGlScene(
                scenePath: TheDilutionVRSetup.VrScenePath,
                outputDir: outputDir,
                urlPrefix: "/unity-vr",
                manifestFileName: "vr-manifest.json",
                productName: "TheDilutionVR",
                productVersion: "3.1.0",
                initialMemoryMb: 64,
                interactiveDialog: interactiveDialog,
                displayLabel: "Unity 6.6 VR Simulator"
            );
        }

        private static bool BuildWebGlScene(
            string scenePath,
            string outputDir,
            string urlPrefix,
            string manifestFileName,
            string productName,
            string productVersion,
            int initialMemoryMb,
            bool interactiveDialog,
            string displayLabel)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            }

            PlayerSettings.productName = productName;
            PlayerSettings.companyName = "USM_CortexMaker";
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.initialMemorySize = initialMemoryMb;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.maximumMemorySize = 2048;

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
                scenes = new[] { scenePath },
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            Debug.Log($"[TheDilution] Starting Unity 6.6 WebGL build ({displayLabel}) -> {outputDir}");
            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                WriteDashboardManifest(outputDir, urlPrefix, manifestFileName, productName, productVersion);
                Debug.Log($"[TheDilution] {displayLabel} WebGL Published Successfully ({summary.totalSize / (1024f * 1024f):F2} MB) -> {outputDir}");
                if (interactiveDialog)
                {
                    EditorUtility.DisplayDialog(
                        "Published to Dashboard!",
                        $"Unity 6.6 {displayLabel} published to:\n{outputDir}\n\nSize: {summary.totalSize / (1024f * 1024f):F2} MB",
                        "OK"
                    );
                }
                return true;
            }
            else
            {
                string msg = $"{displayLabel} WebGL build failed ({summary.result}) with {summary.totalErrors} error(s).";
                Debug.LogError("[TheDilution] " + msg);
                if (interactiveDialog)
                {
                    EditorUtility.DisplayDialog("WebGL Publish Failed", msg, "OK");
                }
                return false;
            }
        }

        private static void WriteDashboardManifest(
            string outputDir,
            string urlPrefix,
            string manifestFileName,
            string productName,
            string productVersion)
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
                          $"  \"loaderUrl\": \"{urlPrefix}/Build/{loader}\",\n" +
                          $"  \"dataUrl\": \"{urlPrefix}/Build/{data}\",\n" +
                          $"  \"frameworkUrl\": \"{urlPrefix}/Build/{framework}\",\n" +
                          $"  \"codeUrl\": \"{urlPrefix}/Build/{code}\",\n" +
                          $"  \"productName\": \"{productName}\",\n" +
                          $"  \"companyName\": \"USM_CortexMaker\",\n" +
                          $"  \"productVersion\": \"{productVersion}\"\n" +
                          "}\n";

            File.WriteAllText(Path.Combine(outputDir, manifestFileName), json);
        }

        private static string FindFirstRelative(string dir, string pattern)
        {
            string[] files = Directory.GetFiles(dir, pattern);
            return files.Length == 0 ? string.Empty : Path.GetFileName(files[0]);
        }
    }
}

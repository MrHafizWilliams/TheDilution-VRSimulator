using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TheDilution.VR;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
#endif

namespace TheDilution.Editor
{
    /// <summary>
    /// Complete Meta Quest / Meta Horizon OS VR setup for The Dilution Digital Twin in Unity 6.6:
    /// 1. Build VR Inspection Scene (1:1 real-world pharmaceutical cleanroom + toggleable 2.4x walkthrough scale)
    /// 2. Configure OpenXR + Meta Quest Support + Android ARM64 IL2CPP PlayerSettings (for both Quest Link & Standalone APK)
    /// 3. Build Meta Quest APK ready for Meta Quest Developer Hub (MQDH)
    /// Leaves the WebGL Dashboard scene (TheDilutionDigitalTwin.unity) 100% untouched.
    /// </summary>
    public static class TheDilutionVRSetup
    {
        public const string VrScenePath = "Assets/Scenes/TheDilutionDigitalTwin_VR.unity";
        public const string DefaultQuestApkPath = "Builds/Quest/TheDilution_VR_Quest.apk";

        [MenuItem("TheDilution/VR (Meta Quest)/1. Build VR Inspection Scene", false, 40)]
        public static void BuildVRSceneMenu()
        {
            BuildVRScene(interactiveDialog: true);
        }

        /// <summary>
        /// Headless Unity batchmode entry point:
        /// -executeMethod TheDilution.Editor.TheDilutionVRSetup.BuildVRSceneBatch
        /// </summary>
        public static void BuildVRSceneBatch()
        {
            BuildVRScene(interactiveDialog: false);
        }

        [MenuItem("TheDilution/VR (Meta Quest)/2. Configure OpenXR & Meta Quest Settings", false, 41)]
        public static void ConfigureQuestOpenXRMenu()
        {
            ConfigureQuestSettings(openSettingsWindow: true);
        }

        [MenuItem("TheDilution/VR (Meta Quest)/3. Build Meta Quest APK (for MQDH)", false, 42)]
        public static void BuildQuestApkMenu()
        {
            BuildQuestApk(DefaultQuestApkPath, interactiveDialog: true);
        }

        // =====================================================================
        // 1. Build True-Scale 1:1 VR Inspection Scene (+ 2.4x Scale Toggle)
        // =====================================================================

        public static void BuildVRScene(bool interactiveDialog)
        {
            TheDilutionSceneBuilder.ResetCacheAndFolders();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            TheDilutionFontAndMaterialFactory.EnsureTmpEssentialsAndFonts();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Cleanroom Lighting + Medical Campus Daylight Skybox + Reflection Probe + URP Post-Processing
            var skyboxMat = TheDilutionFontAndMaterialFactory.GetOrCreateMedicalDaylightSkybox();
            if (skyboxMat != null) RenderSettings.skybox = skyboxMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.82f, 0.90f, 0.97f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.65f, 0.72f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.31f, 0.38f);

            var keyObj = new GameObject("KeyLight");
            var key = keyObj.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1.00f, 0.976f, 0.941f); // Subtle warm daylight #FFF9F0
            key.intensity = 1.28f;
            key.shadows = LightShadows.Soft;
            keyObj.transform.rotation = Quaternion.Euler(46f, -34f, 0f);

            var fillObj = new GameObject("FillLight");
            var fill = fillObj.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.82f, 0.93f, 1.0f); // Cool cleanroom bounce #D1EEFF
            fill.intensity = 0.56f;
            fill.shadows = LightShadows.None;
            fillObj.transform.rotation = Quaternion.Euler(28f, 138f, 0f);

            // Chamber LED light tracked dynamically by VRScaleSwitcher
            var chamberLightObj = new GameObject("ChamberInteriorLight");
            var chamberLight = chamberLightObj.AddComponent<Light>();
            chamberLight.type = LightType.Point;
            chamberLight.color = new Color(0.95f, 0.99f, 1.0f);
            chamberLight.intensity = 0.96f;
            chamberLight.range = 4.40f;
            chamberLightObj.transform.position = new Vector3(0f, 1.82f, 0.0f);

            // Real-time OnAwake Reflection Probe so stainless steel, chrome & cleanroom glass look crisp
            var reflObj = new GameObject("CleanroomReflectionProbe");
            reflObj.transform.position = new Vector3(0f, 1.85f, 0f);
            var refl = reflObj.AddComponent<ReflectionProbe>();
            refl.mode = ReflectionProbeMode.Realtime;
            refl.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            refl.boxProjection = true;
            refl.size = new Vector3(13.6f, 4.2f, 10.6f);
            refl.resolution = 256;
            refl.intensity = 0.85f;

            // Global URP Post-Processing Volume (Quest-friendly: Neutral Tonemapping + subtle HDR Bloom + ColorAdjustments)
            BuildVRPostProcessingVolume();

            // 2. Grand 1:1 Human-Scale Hospital Sterile Compounding Pharmacy Suite (Floor Y = 0.00m, Island Top Y = 0.66m)
            GameObject workbenchRoot = BuildVRCleanroomEnvironment();

            // 3. Flagship 2.40m x 2.16m Cardinal Cross 4-Station Hospital Compounding Workstation on Equipment Island (Y = 0.66m)
            var machineRoot = new GameObject("TheDilution_DigitalTwin");
            TheDilutionCardinalWorkstationBuilder.BuildCardinalCrossWorkstationInScene(
                machineRoot.transform,
                out var machineCtrl,
                out var towerLightCtrl,
                out var robotCtrl
            );
            var dilutionCtrl = machineRoot.GetComponent<AutonomousDilutionController>();
            if (dilutionCtrl != null) dilutionCtrl.autoRunOnStart = false;
            machineRoot.transform.position = new Vector3(0f, 0.66f, 0f);
            machineRoot.transform.localScale = Vector3.one;

            // 4. VR Scale Switcher (A / X button toggles 1:1 Grand Hospital Scale <-> 1.50x Walk-In Scale!)
            var scaleSwitcherObj = new GameObject("VRScaleController");
            var scaleSwitcher = scaleSwitcherObj.AddComponent<VRScaleSwitcher>();
            scaleSwitcher.machineRoot = machineRoot.transform;
            scaleSwitcher.workbenchObject = workbenchRoot;
            scaleSwitcher.chamberInteriorLight = chamberLight;
            scaleSwitcher.towerHaloLight = towerLightCtrl.statusHaloLight;
            scaleSwitcher.labScale = 1.0f;
            scaleSwitcher.labMachinePosition = new Vector3(0f, 0.66f, 0f);
            scaleSwitcher.walkthroughScale = 1.50f;
            scaleSwitcher.walkthroughMachinePosition = new Vector3(0f, 0.0f, 0.35f);

            // 5. 3D Job ID Registration & Login Access Terminal (positioned cleanly on front-left so the Dilution machine is unobstructed!)
            var authManager = BuildVRJobAuthTerminal(dilutionCtrl);
            authManager.lockedPosition = new Vector3(-1.02f, 1.38f, -1.78f);
            authManager.lockedEuler = new Vector3(0f, -24f, 0f);
            authManager.dockedPosition = new Vector3(-2.62f, 1.46f, -0.15f);

            // 6. 3D Wireless Machine Remote Control (Manual START / PAUSE / HOME / E-STOP)
            var remoteCtrl = BuildVRWirelessRemote(dilutionCtrl, machineCtrl, authManager, scaleSwitcher);

            // 7. Upgraded AI Doctor Assistant ("Dr. Alex") + Humanoid MoCap Animations + Interactive Holo-Console
            var assistantCtrl = BuildClinicalAssistant(authManager, dilutionCtrl, machineCtrl);

            // 8. Meta Quest OpenXR Player Rig (6-DOF Head + Left/Right Controllers + Lasers + Locomotion)
            BuildMetaQuestRig(scaleSwitcher, machineCtrl, towerLightCtrl, dilutionCtrl, authManager, assistantCtrl, remoteCtrl);

            // 9. Real-Time Dashboard Remote Control Bridge (Native WebSocket + UDP Quest Auto-Discovery + WebGL /vr HUD)
            var bridgeObj = new GameObject("DigitalTwinBridge");
            var bridge = bridgeObj.AddComponent<DigitalTwinWebBridge>();
            bridge.robotArm = robotCtrl;
            bridge.towerLight = towerLightCtrl;
            bridge.machine = machineCtrl;
            bridge.localSequencer = dilutionCtrl;
            bridge.clinicalAssistant = assistantCtrl;
            bridge.captureKeyboardInWebGL = true;
            bridge.enableLiveDashboardSync = true;
            bridge.enableUdpAutoDiscovery = true;
            bridge.pollLocalDashboardInEditor = true;

            EditorSceneManager.SaveScene(scene, VrScenePath);
            EnsureSceneInBuildSettings(VrScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[TheDilution VR] Meta Quest VR Inspection Scene built at {VrScenePath}");
            if (interactiveDialog)
            {
                EditorUtility.DisplayDialog(
                    "Meta Quest VR Scene Built!",
                    $"Cardinal Cross VR Inspection Scene saved to:\n{VrScenePath}\n\n" +
                    "• Cardinal Cross 4-Station Layout (2.40m × 2.16m on Island Y = 0.66m):\n" +
                    "  Center: myCobot 280 Pi • Top: 01 Empty Tray • Left: 02 Microdosing & Mixing\n" +
                    "  Right: 03 Prepared Bottles (1–4) • Bottom Front: 04 Pickup Hatch\n" +
                    "• Upgraded AI Doctor (Dr. Alex) with Humanoid MoCap + IK Look-At + Holo-Console\n" +
                    "• Press A / X on Quest controller (or 'V' on PC) to toggle 1:1 ↔ 1.50x Walk-In Scale\n" +
                    "• Left Stick walks around & leans inside • Right Stick turns & adjusts height",
                    "Great!"
                );
            }
        }

        private static GameObject BuildVRCleanroomEnvironment()
        {
            var envRoot = new GameObject("PharmaceuticalCleanroom_VR").transform;

            // Full 1024px URP PBR Cleanroom Materials (Albedo + Normal + Metallic/Smoothness + AO)
            Material matStainless     = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("Pharma_StainlessSteel", "pbr_stainless", new Color(0.92f, 0.95f, 0.98f), new Vector2(3f, 2f), bumpScale: 0.72f, smoothnessScale: 0.96f, occlusionStrength: 0.75f, fallbackMetallic: 0.86f, fallbackSmoothness: 0.76f);
            Material matStainlessDark = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("Pharma_StainlessFrame", "pbr_stainless", new Color(0.54f, 0.60f, 0.66f), new Vector2(2f, 2f), bumpScale: 0.65f, smoothnessScale: 0.84f, occlusionStrength: 0.75f, fallbackMetallic: 0.80f, fallbackSmoothness: 0.62f);
            Material matIslandWhite   = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("Pharma_IslandWhite",    "pbr_medical_polymer", new Color(0.97f, 0.985f, 1.0f), new Vector2(3f, 2f), bumpScale: 0.45f, smoothnessScale: 0.94f, occlusionStrength: 0.60f, fallbackMetallic: 0.05f, fallbackSmoothness: 0.60f);
            Material matBenchMat      = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("Pharma_ESDMat",         "pbr_esd_mat", Color.white, new Vector2(4f, 3.6f), bumpScale: 1.0f, smoothnessScale: 0.90f, occlusionStrength: 0.85f, fallbackMetallic: 0.04f, fallbackSmoothness: 0.30f);
            Material matWallPanel     = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("Pharma_CleanroomWall",  "pbr_wallpanel", Color.white, new Vector2(5f, 2f), bumpScale: 0.85f, smoothnessScale: 0.92f, occlusionStrength: 0.78f, fallbackMetallic: 0.05f, fallbackSmoothness: 0.50f);
            Material matWallAccent    = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_TealStripe", new Color(0.05f, 0.54f, 0.54f), 0.14f, 0.64f);
            Material matMullion       = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("Pharma_AluMullion",     "pbr_stainless", new Color(0.76f, 0.81f, 0.86f), new Vector2(1.5f, 3f), bumpScale: 0.50f, smoothnessScale: 0.88f, occlusionStrength: 0.65f, fallbackMetallic: 0.78f, fallbackSmoothness: 0.68f);
            Material matFloor         = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("Pharma_EpoxyFloor",     "pbr_terrazzo", Color.white, new Vector2(7f, 5.5f), bumpScale: 0.88f, smoothnessScale: 0.98f, occlusionStrength: 0.78f, fallbackMetallic: 0.04f, fallbackSmoothness: 0.78f);
            Material matCeiling       = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("Pharma_CeilingPanel",   "pbr_ceiling_acoustic", Color.white, new Vector2(7f, 5.5f), bumpScale: 0.85f, smoothnessScale: 0.80f, occlusionStrength: 0.80f, fallbackMetallic: 0.05f, fallbackSmoothness: 0.28f);
            Material matHepaGrille    = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("Pharma_HEPAGrille",     "pbr_hepa_grille", Color.white, new Vector2(2.6f, 2.6f), bumpScale: 1.15f, smoothnessScale: 0.90f, occlusionStrength: 0.95f, fallbackMetallic: 0.68f, fallbackSmoothness: 0.54f);
            Material matWindowGlass   = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("Pharma_CleanroomGlass", new Color(0.78f, 0.94f, 0.99f, 0.12f), 0.10f, 0.97f);
            Material matBezel         = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_MonitorBezel", new Color(0.07f, 0.10f, 0.14f), 0.35f, 0.58f);
            Material matAmberBottle   = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("Pharma_AmberGlass", new Color(0.62f, 0.28f, 0.05f, 0.84f), 0.06f, 0.92f);
            Material matClearBottle   = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("Pharma_ClearGlass", new Color(0.84f, 0.96f, 1.0f, 0.58f), 0.06f, 0.95f);
            Material matCapTeal       = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_CapTeal", new Color(0.04f, 0.72f, 0.64f), 0.06f, 0.64f);
            Material matCapBlue       = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_CapBlue", new Color(0.08f, 0.44f, 0.86f), 0.06f, 0.64f);
            Material matCapWhite      = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_CapWhite", new Color(0.95f, 0.97f, 0.98f), 0.04f, 0.56f);
            Material matBin           = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_SterileBin", new Color(0.10f, 0.46f, 0.64f), 0.06f, 0.48f);
            Material matLedTroffer    = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("Pharma_LEDTroffer", Color.white);
            matLedTroffer.SetColor("_EmissionColor", new Color(0.94f, 0.98f, 1.0f) * 2.2f);
            EditorUtility.SetDirty(matLedTroffer);

            float ceilY = 4.10f;
            float roomMidY = ceilY * 0.5f;
            float backZ = 3.80f;
            float sideX = 6.80f;

            // --- A. Seamless Hospital Terrazzo Cleanroom Floor (Y = 0.00m XR Floor Origin!) ---
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CleanroomEpoxyFloor", envRoot,
                new Vector3(0f, -0.04f, -1.5f), new Vector3(14.2f, 0.08f, 11.4f), matFloor));

            // --- B. Architectural Hospital Equipment Island Pedestal (2.84m W x 2.60m D, Top Surface = Y 0.66m) ---
            // Clean architectural hospital compounding cabinet base sized for the 2.40m x 2.16m Cardinal Cross isolator!
            var benchRoot = new GameObject("StainlessPharmaWorkbench_1to1");
            benchRoot.transform.SetParent(envRoot, false);
            Transform bt = benchRoot.transform;

            float islW = 2.84f, islD = 2.60f;
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Workbench_Top", bt, new Vector3(0f, 0.635f, 0f), new Vector3(islW, 0.05f, islD), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Workbench_TealTrim", bt, new Vector3(0f, 0.592f, 0f), new Vector3(islW - 0.06f, 0.036f, islD - 0.06f), matWallAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Workbench_CabinetBody", bt, new Vector3(0f, 0.315f, 0f), new Vector3(islW - 0.12f, 0.52f, islD - 0.12f), matIslandWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Workbench_ToeKick", bt, new Vector3(0f, 0.035f, 0f), new Vector3(islW - 0.24f, 0.07f, islD - 0.24f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Workbench_ESDMat", bt, new Vector3(0f, 0.662f, 0f), new Vector3(2.54f, 0.004f, 2.30f), matBenchMat));
            for (int c = -1; c <= 1; c++)
            {
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"IslandDoor_{c + 2}", bt, new Vector3(c * 0.84f, 0.32f, -(islD - 0.10f) * 0.5f), new Vector3(0.76f, 0.44f, 0.018f), matStainless));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"IslandHandle_{c + 2}", bt, new Vector3(c * 0.84f, 0.47f, -(islD - 0.06f) * 0.5f), new Vector3(0.22f, 0.016f, 0.022f), matStainlessDark));
            }

            // Sleek Free-Standing VR Controls Guide Pedestal at Left-Front (GuideFace sits cleanly in front of Bezel -> zero z-fighting!)
            var guideStand = new GameObject("VRControlsGuideStand").transform;
            guideStand.SetParent(bt, false);
            guideStand.localPosition = new Vector3(-1.84f, 1.06f, -1.46f);
            guideStand.localRotation = Quaternion.Euler(14f, 26f, 0f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Guide_Base", guideStand, new Vector3(0f, -1.04f, 0.04f), new Vector3(0.32f, 0.014f, 0.32f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Guide_Pole", guideStand, new Vector3(0f, -0.52f, 0.04f), new Vector3(0.042f, 0.52f, 0.042f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GuideBezel", guideStand, new Vector3(0f, 0f, 0.010f), new Vector3(0.46f, 0.325f, 0.016f), matBezel));
            TheDilutionSceneBuilder.CreateEnvQuad(guideStand, "GuideFace", "vr_controls_card.png", new Vector3(0f, 0f, -0.002f), Quaternion.identity, new Vector2(0.440f, 0.305f), 0.42f);

            // --- C. Architectural Modular Cleanroom Walls with Real Transparent Observation Windows & Walkable Portals ---
            var wallsRoot = new GameObject("CleanroomWalls_VR").transform;
            wallsRoot.SetParent(envRoot, false);

            // C1. BACK WALL (Z = +3.80):
            //     - Cutout 1: Real Glass Observation Window at X ∈ [-5.20, -1.80], Y ∈ [0.95, 2.95] -> sees live 3D Hospital Corridor & Campus!
            //     - Cutout 2: Open Automatic Sliding Glass Portal at X ∈ [+4.95, +6.45], Y ∈ [0.00, 2.40] -> walkable into Hospital Corridor!
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallBack_FarLeft",   wallsRoot, new Vector3(-6.00f, roomMidY, backZ), new Vector3(1.60f, ceilY, 0.14f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallBack_WinBot",    wallsRoot, new Vector3(-3.50f, 0.475f, backZ),   new Vector3(3.40f, 0.95f, 0.14f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallBack_WinTop",    wallsRoot, new Vector3(-3.50f, 3.525f, backZ),   new Vector3(3.40f, 1.15f, 0.14f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallBack_Center",    wallsRoot, new Vector3( 1.575f, roomMidY, backZ),new Vector3(6.75f, ceilY, 0.14f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallBack_DoorTop",   wallsRoot, new Vector3( 5.70f, 3.25f, backZ),    new Vector3(1.50f, 1.70f, 0.14f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallBack_FarRight",  wallsRoot, new Vector3( 6.625f, roomMidY, backZ),new Vector3(0.35f, ceilY, 0.14f), matWallPanel));
            // Corridor Sliding Portal Frame & Retracted Glass Door Leaf (open so user can walk straight through!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CorrPortal_FrameL",  wallsRoot, new Vector3(4.95f, 1.20f, backZ), new Vector3(0.07f, 2.42f, 0.18f), matMullion));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CorrPortal_FrameR",  wallsRoot, new Vector3(6.45f, 1.20f, backZ), new Vector3(0.07f, 2.42f, 0.18f), matMullion));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CorrPortal_Header",  wallsRoot, new Vector3(5.70f, 2.44f, backZ), new Vector3(1.58f, 0.10f, 0.20f), matMullion));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CorrPortal_SignBox", wallsRoot, new Vector3(5.70f, 2.66f, backZ - 0.08f), new Vector3(1.36f, 0.24f, 0.03f), matBezel));
            TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                wallsRoot, "CorrPortal_Lbl", "CORRIDOR • DISPENSARY • QC LAB",
                new Vector3(5.70f, 2.66f, backZ - 0.10f), Quaternion.identity,
                new Vector2(1.28f, 0.20f), fontSize: 0.42f, new Color(0.20f, 0.92f, 0.86f),
                TextAlignmentOptions.Center, useMono: false, bold: true, wordWrap: false, enableAutoSize: true, autoSizeMin: 0.18f, padX: 0.03f, padY: 0.01f);

            // C2. LEFT WALL (X = -6.80): Real Glass Observation Window at Z ∈ [-5.60, -3.50], Y ∈ [0.95, 2.85] -> sees Outpatient Dispensary!
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallLeft_North",  wallsRoot, new Vector3(-sideX, roomMidY,  0.15f), new Vector3(0.14f, ceilY, 7.30f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallLeft_WinBot", wallsRoot, new Vector3(-sideX, 0.475f,  -4.55f), new Vector3(0.14f, 0.95f, 2.10f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallLeft_WinTop", wallsRoot, new Vector3(-sideX, 3.475f,  -4.55f), new Vector3(0.14f, 1.25f, 2.10f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallLeft_South",  wallsRoot, new Vector3(-sideX, roomMidY, -6.20f), new Vector3(0.14f, ceilY, 1.20f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallLeft_WinGlass", wallsRoot, new Vector3(-sideX, 1.90f, -4.55f), new Vector3(0.014f, 1.90f, 2.10f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallLeft_WinSill",  wallsRoot, new Vector3(-sideX, 0.95f, -4.55f), new Vector3(0.22f, 0.05f, 2.20f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallLeft_WinTopF",  wallsRoot, new Vector3(-sideX, 2.85f, -4.55f), new Vector3(0.18f, 0.05f, 2.18f), matMullion));

            // C3. RIGHT WALL (X = +6.80): Real Panoramic Observation Glass at Z ∈ [-2.10, +0.60], Y ∈ [1.45, 3.05] -> sees Analytical QC Lab!
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallRight_North",  wallsRoot, new Vector3(sideX, roomMidY,  2.20f), new Vector3(0.14f, ceilY, 3.20f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallRight_WinBot", wallsRoot, new Vector3(sideX, 0.725f,  -0.75f), new Vector3(0.14f, 1.45f, 2.70f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallRight_WinTop", wallsRoot, new Vector3(sideX, 3.575f,  -0.75f), new Vector3(0.14f, 1.05f, 2.70f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallRight_South",  wallsRoot, new Vector3(sideX, roomMidY, -4.45f), new Vector3(0.14f, ceilY, 4.70f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallRight_WinGlass", wallsRoot, new Vector3(sideX, 2.25f, -0.75f), new Vector3(0.014f, 1.60f, 2.70f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallRight_WinSill",  wallsRoot, new Vector3(sideX, 1.45f, -0.75f), new Vector3(0.22f, 0.05f, 2.78f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallRight_WinTopF",  wallsRoot, new Vector3(sideX, 3.05f, -0.75f), new Vector3(0.18f, 0.05f, 2.76f), matMullion));

            // C4. REAR WALL (Z = -6.80): Cutout Airlock Double-Door Portal at X ∈ [-1.06, +1.06], Y ∈ [0.00, 2.36] -> walkable into ISO-7 Ante-Room!
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallRear_Left",    wallsRoot, new Vector3(-3.93f, roomMidY, -6.80f), new Vector3(5.74f, ceilY, 0.14f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallRear_Right",   wallsRoot, new Vector3( 3.93f, roomMidY, -6.80f), new Vector3(5.74f, ceilY, 0.14f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WallRear_DoorTop", wallsRoot, new Vector3( 0.00f, 3.23f,    -6.80f), new Vector3(2.16f, 1.74f, 0.14f), matWallPanel));

            // Sanitary Stainless Cove Kickplates & Medical Teal Dado Bands (respecting open doorways & observation windows!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Kickplate_BackL", wallsRoot, new Vector3(-0.95f, 0.11f, backZ - 0.08f), new Vector3(11.7f, 0.22f, 0.025f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TealStripe_BackC", wallsRoot, new Vector3( 1.575f, 1.08f, backZ - 0.075f), new Vector3(6.70f, 0.11f, 0.014f), matWallAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TealStripe_LeftN", wallsRoot, new Vector3(-sideX + 0.075f, 1.08f, 0.15f), new Vector3(0.014f, 0.11f, 7.25f), matWallAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TealStripe_Right", wallsRoot, new Vector3( sideX - 0.075f, 1.08f, -1.5f), new Vector3(0.014f, 0.11f, 10.6f), matWallAccent));

            // Back-Left: REAL Crystal-Clear Architectural Observation Window looking directly into the 3D Hospital Pharmacy Corridor!
            var winRoot = new GameObject("HospitalObservationWindow").transform;
            winRoot.SetParent(wallsRoot, false);
            winRoot.localPosition = new Vector3(-3.50f, 1.95f, backZ);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Win_FrameL",   winRoot, new Vector3(-1.72f, 0f, 0f), new Vector3(0.08f, 2.08f, 0.19f), matMullion));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Win_FrameR",   winRoot, new Vector3( 1.72f, 0f, 0f), new Vector3(0.08f, 2.08f, 0.19f), matMullion));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Win_FrameTop", winRoot, new Vector3( 0f, 1.01f, 0f), new Vector3(3.52f, 0.08f, 0.19f), matMullion));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Win_Glass",    winRoot, new Vector3( 0f, 0f, 0f),    new Vector3(3.38f, 1.96f, 0.014f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Win_Sill",     winRoot, new Vector3( 0f, -1.00f, 0f), new Vector3(3.60f, 0.07f, 0.24f), matStainless));

            // Center-Top: Backlit Hospital Pharmacy Header Plaque (fixed 2K crisp sign with zero text clipping!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("ISO5_SignBezel", wallsRoot, new Vector3(0f, 3.22f, backZ - 0.09f), new Vector3(3.30f, 0.84f, 0.04f), matBezel));
            TheDilutionSceneBuilder.CreateEnvQuad(wallsRoot, "ISO5_SignFace", "hospital_pharmacy_wall_sign.png", new Vector3(0f, 3.22f, backZ - 0.115f), Quaternion.identity, new Vector2(3.20f, 0.80f), 0.36f);

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GMP_MonitorBezel", wallsRoot, new Vector3(3.05f, 2.05f, backZ - 0.09f), new Vector3(2.26f, 1.30f, 0.05f), matBezel));
            TheDilutionSceneBuilder.CreateEnvQuad(wallsRoot, "GMP_MonitorScreen", "hospital_ehr_telemetry_screen.png", new Vector3(3.05f, 2.05f, backZ - 0.120f), Quaternion.identity, new Vector2(2.16f, 1.22f), 0.48f);

            // Tidy Brushed-Stainless Back-Right Credenza below EHR Monitor (shifted slightly left of Corridor Sliding Doorway!)
            var shelfRoot = new GameObject("PharmaReagentCredenza").transform;
            shelfRoot.SetParent(wallsRoot, false);
            shelfRoot.localPosition = new Vector3(3.05f, 0f, backZ - 0.42f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Credenza_Body", shelfRoot, new Vector3(0f, 0.44f, 0f), new Vector3(2.36f, 0.88f, 0.62f), matIslandWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Credenza_Top", shelfRoot, new Vector3(0f, 0.90f, 0f), new Vector3(2.42f, 0.04f, 0.66f), matStainless));
            for (int i = 0; i < 5; i++)
            {
                float bx = -0.80f + i * 0.40f;
                bool amber = (i % 2 == 0);
                TheDilutionSceneBuilder.CreatePharmaBottle(shelfRoot, $"WallBottle_{i + 1}", new Vector3(bx, 0.92f, 0.05f), 0.095f, 0.24f,
                    amber ? matAmberBottle : matClearBottle, amber ? matCapWhite : matCapTeal);
            }

            // Right Perimeter Wall: Authentic USP <797> Hospital Protocol Wall Placard (fixed 2K crisp sign!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("USP_Bezel", wallsRoot, new Vector3(sideX - 0.09f, 1.85f, 1.95f), new Vector3(0.035f, 1.56f, 1.18f), matMullion));
            TheDilutionSceneBuilder.CreateEnvQuad(wallsRoot, "USP_Face", "hospital_poster_usp797.png", new Vector3(sideX - 0.112f, 1.85f, 1.95f), Quaternion.Euler(0f, 90f, 0f), new Vector2(1.12f, 1.50f), 0.22f);

            // Suspended Cleanroom Ceiling + Perforated HEPA Arrays + Daylight LED Troffers
            var ceilRoot = new GameObject("CleanroomCeiling").transform;
            ceilRoot.SetParent(envRoot, false);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CeilingSlab", ceilRoot, new Vector3(0f, ceilY, -1.5f), new Vector3(13.8f, 0.10f, 10.8f), matCeiling));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HEPA_L", ceilRoot, new Vector3(-0.95f, ceilY - 0.06f, 0.05f), new Vector3(1.55f, 0.06f, 1.55f), matHepaGrille));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HEPA_R", ceilRoot, new Vector3( 0.95f, ceilY - 0.06f, 0.05f), new Vector3(1.55f, 0.06f, 1.55f), matHepaGrille));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("LED_Panel_1", ceilRoot, new Vector3(-3.4f, ceilY - 0.055f, 0.0f), new Vector3(2.2f, 0.03f, 0.45f), matLedTroffer));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("LED_Panel_2", ceilRoot, new Vector3( 3.4f, ceilY - 0.055f, 0.0f), new Vector3(2.2f, 0.03f, 0.45f), matLedTroffer));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("LED_Panel_3", ceilRoot, new Vector3( 0.0f, ceilY - 0.055f, -2.8f), new Vector3(2.8f, 0.03f, 0.45f), matLedTroffer));

            // --- D. Clean Perimeter Hospital Pharmacy Furnishings ---
            BuildExpandedCleanroomLabProps(envRoot, matStainless, matStainlessDark, matBenchMat, matWallPanel, matMullion,
                matWindowGlass, matBezel, matAmberBottle, matClearBottle, matCapTeal, matCapBlue, matCapWhite, matBin, matLedTroffer);

            // --- E. Surrounding Walkable Multi-Room Hospital & Pharmaceutical Building Complex ---
            TheDilutionHospitalComplexBuilder.BuildSurroundingHospitalComplex(
                envRoot, matStainless, matStainlessDark, matWallPanel, matWallAccent, matMullion,
                matWindowGlass, matBezel, matLedTroffer, matAmberBottle, matClearBottle,
                matCapTeal, matCapBlue, matCapWhite);

            return benchRoot;
        }

        private static void BuildExpandedCleanroomLabProps(
            Transform envRoot,
            Material matStainless, Material matStainlessDark, Material matBenchMat,
            Material matWallPanel, Material matMullion, Material matWindowGlass,
            Material matBezel, Material matAmberBottle, Material matClearBottle,
            Material matCapTeal, Material matCapBlue, Material matCapWhite,
            Material matBin, Material matLedTroffer)
        {
            var propsRoot = new GameObject("ExpandedMedicalLabProps").transform;
            propsRoot.SetParent(envRoot, false);

            Material matWhiteBox = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("Lab_WhiteEquipment", "pbr_medical_polymer", Color.white, new Vector2(2f, 2f), bumpScale: 0.45f, smoothnessScale: 0.94f, occlusionStrength: 0.60f, fallbackMetallic: 0.05f, fallbackSmoothness: 0.58f);
            Material matDarkMetal = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("Lab_DarkHardware", "pbr_stainless", new Color(0.16f, 0.19f, 0.24f), new Vector2(2f, 2f), bumpScale: 0.55f, smoothnessScale: 0.78f, occlusionStrength: 0.70f, fallbackMetallic: 0.66f, fallbackSmoothness: 0.55f);
            Material matChrome = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("Lab_Chrome", "pbr_stainless", new Color(0.92f, 0.95f, 0.98f), new Vector2(2f, 2f), bumpScale: 0.35f, smoothnessScale: 1.0f, occlusionStrength: 0.55f, fallbackMetallic: 0.92f, fallbackSmoothness: 0.88f);
            Material matBioRed = TheDilutionSceneBuilder.GetOrCreateMaterial("Lab_BiohazardRed", new Color(0.84f, 0.14f, 0.14f), 0.08f, 0.60f);
            Material matSharpsYellow = TheDilutionSceneBuilder.GetOrCreateMaterial("Lab_SharpsYellow", new Color(0.92f, 0.72f, 0.06f), 0.08f, 0.58f);
            Material matIvBag = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("Lab_IVSalineBag", new Color(0.82f, 0.92f, 1.0f, 0.72f), 0.05f, 0.88f);
            Material matDoorMetal = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("Lab_AirlockDoor", "pbr_stainless", new Color(0.82f, 0.87f, 0.92f), new Vector2(1.5f, 2.5f), bumpScale: 0.55f, smoothnessScale: 0.86f, occlusionStrength: 0.65f, fallbackMetallic: 0.60f, fallbackSmoothness: 0.66f);
            Material matSafetyLine = TheDilutionSceneBuilder.GetOrCreateMaterial("Lab_SafetyBorder", new Color(0.05f, 0.58f, 0.54f), 0.08f, 0.56f);
            Material matFloorMat = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("Lab_OperatorMat", "pbr_esd_mat", Color.white, new Vector2(4.5f, 1.4f), bumpScale: 1.05f, smoothnessScale: 0.90f, occlusionStrength: 0.85f, fallbackMetallic: 0.04f, fallbackSmoothness: 0.28f);

            // 1. Center Operator Anti-Fatigue Floor Mat & Safety Perimeter Markings (Grand 2.84m x 2.60m Island)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("OperatorFloorMat", propsRoot, new Vector3(0f, 0.006f, -1.94f), new Vector3(2.76f, 0.012f, 0.80f), matFloorMat));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("SafetyLine_Front", propsRoot, new Vector3(0f, 0.002f, -2.52f), new Vector3(4.50f, 0.003f, 0.035f), matSafetyLine));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("SafetyLine_Back", propsRoot, new Vector3(0f, 0.002f, 1.92f), new Vector3(4.50f, 0.003f, 0.035f), matSafetyLine));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("SafetyLine_Left", propsRoot, new Vector3(-2.25f, 0.002f, -0.30f), new Vector3(0.035f, 0.003f, 4.48f), matSafetyLine));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("SafetyLine_Right", propsRoot, new Vector3(2.25f, 0.002f, -0.30f), new Vector3(0.035f, 0.003f, 4.48f), matSafetyLine));

            // 2. LEFT WALL: Class II Biosafety Laminar Flow Hood (X = -6.08, Z = +0.10)
            var hood = new GameObject("BiosafetyLaminarHood").transform;
            hood.SetParent(propsRoot, false);
            hood.localPosition = new Vector3(-6.08f, 0f, 0.10f);
            hood.localRotation = Quaternion.Euler(0f, 90f, 0f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Hood_Base", hood, new Vector3(0f, 0.425f, 0f), new Vector3(1.75f, 0.85f, 0.82f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Hood_Deck", hood, new Vector3(0f, 0.875f, 0.02f), new Vector3(1.78f, 0.05f, 0.86f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Hood_Back", hood, new Vector3(0f, 1.45f, -0.36f), new Vector3(1.75f, 1.15f, 0.10f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Hood_SideL", hood, new Vector3(-0.84f, 1.45f, 0f), new Vector3(0.08f, 1.15f, 0.82f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Hood_SideR", hood, new Vector3(0.84f, 1.45f, 0f), new Vector3(0.08f, 1.15f, 0.82f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Hood_Canopy", hood, new Vector3(0f, 2.18f, 0.02f), new Vector3(1.78f, 0.34f, 0.86f), matWhiteBox));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Hood_Lamp", hood, new Vector3(0f, 1.98f, 0f), new Vector3(1.56f, 0.04f, 0.14f), matLedTroffer));
            var sash = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Hood_Sash", hood, new Vector3(0f, 1.62f, 0.40f), new Vector3(1.60f, 0.58f, 0.016f), matWindowGlass));
            sash.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
            TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                hood, "Hood_Label", "CLASS II BIOSAFETY HOOD\nAIRFLOW 0.45 m/s • HEPA OK",
                new Vector3(0f, 2.18f, 0.455f), Quaternion.Euler(0f, 180f, 0f),
                new Vector2(1.56f, 0.26f), fontSize: 0.42f, new Color(0.06f, 0.34f, 0.44f),
                TextAlignmentOptions.Center, useMono: false, bold: true, wordWrap: true, enableAutoSize: true, autoSizeMin: 0.18f, padX: 0.04f, padY: 0.02f);
            TheDilutionSceneBuilder.CreatePharmaBottle(hood, "HoodFlask_1", new Vector3(-0.45f, 0.90f, -0.05f), 0.11f, 0.22f, matClearBottle, matCapTeal);
            TheDilutionSceneBuilder.CreatePharmaBottle(hood, "HoodFlask_2", new Vector3(-0.26f, 0.90f, -0.08f), 0.09f, 0.18f, matAmberBottle, matCapWhite);
            TheDilutionSceneBuilder.CreatePharmaBottle(hood, "HoodFlask_3", new Vector3(0.36f, 0.90f, -0.04f), 0.10f, 0.20f, matClearBottle, matCapBlue);

            // 3. LEFT WALL BACK: Pharmaceutical Cold-Chain Refrigerator (X = -6.12, Z = +2.35)
            var fridge = new GameObject("PharmaColdRefrigerator").transform;
            fridge.SetParent(propsRoot, false);
            fridge.localPosition = new Vector3(-6.12f, 0f, 2.35f);
            fridge.localRotation = Quaternion.Euler(0f, 90f, 0f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Fridge_Body", fridge, new Vector3(0f, 1.04f, 0f), new Vector3(0.98f, 2.08f, 0.80f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Fridge_Header", fridge, new Vector3(0f, 1.92f, 0.405f), new Vector3(0.92f, 0.24f, 0.03f), matBezel));
            TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                fridge, "Fridge_Temp", "PHARMA FRIDGE  4.0°C OK",
                new Vector3(0f, 1.92f, 0.424f), Quaternion.Euler(0f, 180f, 0f),
                new Vector2(0.86f, 0.20f), fontSize: 0.34f, new Color(0.14f, 0.92f, 0.86f),
                TextAlignmentOptions.Center, useMono: true, bold: true, wordWrap: false, enableAutoSize: true, autoSizeMin: 0.16f, padX: 0.02f, padY: 0.01f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Fridge_DoorGlass", fridge, new Vector3(0f, 0.98f, 0.405f), new Vector3(0.82f, 1.48f, 0.02f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Fridge_Handle", fridge, new Vector3(0.36f, 1.12f, 0.43f), new Vector3(0.03f, 0.42f, 0.04f), matChrome));
            for (int s = 0; s < 4; s++)
            {
                float sy = 0.42f + s * 0.36f;
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"Fridge_Shelf_{s}", fridge, new Vector3(0f, sy, 0.02f), new Vector3(0.80f, 0.02f, 0.62f), matStainless));
                for (int b = 0; b < 4; b++)
                    TheDilutionSceneBuilder.CreatePharmaBottle(fridge, $"ColdVial_{s}_{b}", new Vector3(-0.26f + b * 0.17f, sy + 0.01f, 0.14f), 0.075f, 0.18f,
                        ((s + b) % 2 == 0) ? matAmberBottle : matClearBottle, (b % 2 == 0) ? matCapTeal : matCapBlue);
            }

            // 4. LEFT WALL FRONT: Biohazard Waste, Yellow Sharps & Wall PPE Dispenser
            var waste = new GameObject("BiohazardAndPPEStation").transform;
            waste.SetParent(propsRoot, false);
            waste.localPosition = new Vector3(-6.22f, 0f, -1.85f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("BiohazardBin", waste, new Vector3(0f, 0.34f, 0f), new Vector3(0.44f, 0.68f, 0.40f), matBioRed));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("BiohazardLid", waste, new Vector3(0f, 0.71f, 0f), new Vector3(0.46f, 0.06f, 0.42f), matDarkMetal));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("SharpsBin", waste, new Vector3(0.02f, 0.18f, -0.46f), new Vector3(0.24f, 0.36f, 0.24f), matSharpsYellow));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("SharpsLid", waste, new Vector3(0.02f, 0.38f, -0.46f), new Vector3(0.26f, 0.05f, 0.26f), matWhiteBox));

            var ppe = new GameObject("PPEGloveDispenser").transform;
            ppe.SetParent(propsRoot, false);
            ppe.localPosition = new Vector3(-6.64f, 1.42f, -3.15f);
            ppe.localRotation = Quaternion.Euler(0f, 90f, 0f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("PPE_Plate", ppe, Vector3.zero, new Vector3(0.84f, 0.34f, 0.12f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GloveBox_S", ppe, new Vector3(-0.26f, 0f, 0.04f), new Vector3(0.22f, 0.24f, 0.14f), matCapTeal));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GloveBox_M", ppe, new Vector3(0f, 0f, 0.04f), new Vector3(0.22f, 0.24f, 0.14f), matCapBlue));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("MaskBox", ppe, new Vector3(0.26f, 0f, 0.04f), new Vector3(0.22f, 0.24f, 0.14f), matWhiteBox));

            // 5. RIGHT WALL: Clinical Analytical Bench (Centrifuge, Microscope, Balance, EHR Workstation & Stool)
            var rightLab = new GameObject("ClinicalAnalyticalWorkbench").transform;
            rightLab.SetParent(propsRoot, false);
            rightLab.localPosition = new Vector3(6.10f, 0f, -0.35f);
            rightLab.localRotation = Quaternion.Euler(0f, -90f, 0f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("RB_Top", rightLab, new Vector3(0f, 0.855f, 0f), new Vector3(2.85f, 0.05f, 0.88f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("RB_Shelf", rightLab, new Vector3(0f, 0.22f, 0f), new Vector3(2.70f, 0.03f, 0.78f), matStainlessDark));
            Vector2[] rbLegs = { new Vector2(-1.34f, -0.36f), new Vector2(1.34f, -0.36f), new Vector2(-1.34f, 0.36f), new Vector2(1.34f, 0.36f) };
            for (int i = 0; i < rbLegs.Length; i++)
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder($"RB_Leg_{i}", rightLab, new Vector3(rbLegs[i].x, 0.42f, rbLegs[i].y), new Vector3(0.052f, 0.42f, 0.052f), matStainlessDark));

            // Centrifuge
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Centrifuge_Body", rightLab, new Vector3(-1.04f, 0.99f, 0.02f), new Vector3(0.38f, 0.22f, 0.42f), matWhiteBox));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Centrifuge_Lid", rightLab, new Vector3(-1.04f, 1.12f, 0.02f), new Vector3(0.36f, 0.05f, 0.38f), matCapTeal));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Centrifuge_Disp", rightLab, new Vector3(-1.04f, 0.98f, 0.235f), new Vector3(0.18f, 0.07f, 0.02f), matBezel));

            // Microscope (Unity Asset Store CR_Lab2_Microscope URP prefab, with clean procedural fallback)
            if (!TryPlaceNormalizedAssetPrefab(
                    "Assets/room/Cosmic_Retro_Laboratory_2_Demo/Prefabs/Props/CR_Lab2_Microscope.prefab",
                    "AssetStore_LabMicroscope",
                    rightLab,
                    new Vector3(-0.46f, 0.880f, 0.04f),
                    Quaternion.Euler(0f, 180f, 0f),
                    0.38f,
                    stripColliders: true))
            {
                var micro = new GameObject("CompoundMicroscope").transform;
                micro.SetParent(rightLab, false);
                micro.localPosition = new Vector3(-0.46f, 0.88f, 0.04f);
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Micro_Base", micro, new Vector3(0f, 0.02f, 0f), new Vector3(0.20f, 0.04f, 0.26f), matWhiteBox));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Micro_Arm", micro, new Vector3(0f, 0.17f, -0.08f), new Vector3(0.05f, 0.30f, 0.06f), matWhiteBox));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Micro_Stage", micro, new Vector3(0f, 0.14f, 0.02f), new Vector3(0.14f, 0.015f, 0.14f), matDarkMetal));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Micro_Lens", micro, new Vector3(0f, 0.22f, 0.02f), new Vector3(0.036f, 0.05f, 0.036f), matChrome));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Micro_EyeL", micro, new Vector3(-0.026f, 0.34f, 0.02f), new Vector3(0.03f, 0.06f, 0.03f), matDarkMetal)).transform.localRotation = Quaternion.Euler(32f, 0f, 0f);
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Micro_EyeR", micro, new Vector3(0.026f, 0.34f, 0.02f), new Vector3(0.03f, 0.06f, 0.03f), matDarkMetal)).transform.localRotation = Quaternion.Euler(32f, 0f, 0f);
            }

            // Analytical Balance
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Balance_Base", rightLab, new Vector3(0.05f, 0.915f, 0.02f), new Vector3(0.26f, 0.07f, 0.30f), matWhiteBox));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Balance_Shield", rightLab, new Vector3(0.05f, 1.08f, -0.01f), new Vector3(0.22f, 0.26f, 0.22f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Balance_Pan", rightLab, new Vector3(0.05f, 0.96f, -0.01f), new Vector3(0.12f, 0.005f, 0.12f), matChrome));

            // Pharmacy EHR Workstation + Asset Store Lab Stool
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("EHR_Monitor", rightLab, new Vector3(0.68f, 1.18f, -0.18f), new Vector3(0.56f, 0.34f, 0.025f), matBezel));
            TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                rightLab, "EHR_Text", "PHARMACY EHR QUEUE\nRX-402: CEFAZOLIN 1G\nRX-403: VANCOMYCIN\nSTATUS: VERIFIED OK",
                new Vector3(0.68f, 1.18f, -0.163f), Quaternion.Euler(0f, 180f, 0f),
                new Vector2(0.50f, 0.29f), fontSize: 0.26f, new Color(0.14f, 0.92f, 0.82f),
                TextAlignmentOptions.Center, useMono: true, bold: true, wordWrap: true, enableAutoSize: true, autoSizeMin: 0.12f, padX: 0.018f, padY: 0.012f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("EHR_Stand", rightLab, new Vector3(0.68f, 0.99f, -0.20f), new Vector3(0.05f, 0.22f, 0.05f), matDarkMetal));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("EHR_Keyboard", rightLab, new Vector3(0.68f, 0.89f, 0.14f), new Vector3(0.42f, 0.018f, 0.14f), matBezel));
            if (!TryPlaceNormalizedAssetPrefab(
                    "Assets/room/Cosmic_Retro_Laboratory_2_Demo/Prefabs/Props/CR_Lab2_Stool.prefab",
                    "AssetStore_LabStool",
                    rightLab,
                    new Vector3(0.68f, 0.0f, 0.72f),
                    Quaternion.identity,
                    0.62f,
                    stripColliders: true))
            {
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Stool_Seat", rightLab, new Vector3(0.68f, 0.58f, 0.68f), new Vector3(0.38f, 0.025f, 0.38f), matBenchMat));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Stool_Post", rightLab, new Vector3(0.68f, 0.30f, 0.68f), new Vector3(0.05f, 0.26f, 0.05f), matChrome));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Stool_Base", rightLab, new Vector3(0.68f, 0.04f, 0.68f), new Vector3(0.46f, 0.015f, 0.46f), matDarkMetal));
            }

            // Sleek Architectural Potted Foliage beside the Back-Right Corridor Sliding Glass Portal
            TryPlaceNormalizedAssetPrefab(
                "Assets/Ornamental Flower Set/Resources/Furniture01/FurniturePrefab/Furniture_foliageplant_12_lod_set.prefab",
                "AssetStore_CleanroomEntryPlant",
                propsRoot,
                new Vector3(4.42f, 0.0f, 3.25f),
                Quaternion.Euler(0f, -28f, 0f),
                1.38f,
                stripColliders: true);

            // 6. RIGHT WALL FRONT: 4-Tier Stainless Sterile Supply Rack (X = +6.18, Z = -3.45)
            var rack = new GameObject("SterileSupplyRack").transform;
            rack.SetParent(propsRoot, false);
            rack.localPosition = new Vector3(6.18f, 0f, -3.45f);
            rack.localRotation = Quaternion.Euler(0f, -90f, 0f);
            Vector2[] rp = { new Vector2(-0.68f, -0.26f), new Vector2(0.68f, -0.26f), new Vector2(-0.68f, 0.26f), new Vector2(0.68f, 0.26f) };
            for (int i = 0; i < rp.Length; i++)
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder($"RackPost_{i}", rack, new Vector3(rp[i].x, 0.99f, rp[i].y), new Vector3(0.036f, 0.99f, 0.036f), matChrome));
            for (int tier = 0; tier < 4; tier++)
            {
                float ty = 0.28f + tier * 0.48f;
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"RackTier_{tier}", rack, new Vector3(0f, ty, 0f), new Vector3(1.42f, 0.03f, 0.56f), matStainless));
                if (tier == 0)
                {
                    TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("RackBinL", rack, new Vector3(-0.36f, ty + 0.155f, 0f), new Vector3(0.46f, 0.28f, 0.38f), matBin));
                    TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("RackBinR", rack, new Vector3(0.36f, ty + 0.155f, 0f), new Vector3(0.46f, 0.28f, 0.38f), matBin));
                }
                else if (tier == 1)
                {
                    for (int k = 0; k < 5; k++)
                        TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"IVPack_{k}", rack, new Vector3(-0.48f + k * 0.24f, ty + 0.135f, 0.04f), new Vector3(0.18f, 0.24f, 0.12f), matIvBag));
                }
                else
                {
                    for (int k = 0; k < 6; k++)
                        TheDilutionSceneBuilder.CreatePharmaBottle(rack, $"RackReagent_{tier}_{k}", new Vector3(-0.52f + k * 0.21f, ty + 0.015f, 0.02f), 0.085f, 0.23f,
                            ((tier + k) % 2 == 0) ? matAmberBottle : matClearBottle, (k % 2 == 0) ? matCapTeal : matCapWhite);
                }
            }

            // 7. BACK-LEFT CORNER: Rolling Stainless Procedure Cart (with 4 proper legs + wheels!) + Chrome IV Stand
            var cart = new GameObject("MedicalProcedureCart").transform;
            cart.SetParent(propsRoot, false);
            cart.localPosition = new Vector3(-4.35f, 0f, 2.15f);
            cart.localRotation = Quaternion.Euler(0f, -20f, 0f);
            Vector2[] cartLegs = { new Vector2(-0.33f, -0.20f), new Vector2(0.33f, -0.20f), new Vector2(-0.33f, 0.20f), new Vector2(0.33f, 0.20f) };
            for (int i = 0; i < cartLegs.Length; i++)
            {
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder($"CartLeg_{i}", cart, new Vector3(cartLegs[i].x, 0.45f, cartLegs[i].y), new Vector3(0.026f, 0.41f, 0.026f), matChrome));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder($"CartWheel_{i}", cart, new Vector3(cartLegs[i].x, 0.04f, cartLegs[i].y), new Vector3(0.070f, 0.026f, 0.070f), matDarkMetal)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Cart_Handle", cart, new Vector3(0.36f, 0.89f, 0f), new Vector3(0.022f, 0.21f, 0.022f), matChrome)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Cart_Top", cart, new Vector3(0f, 0.84f, 0f), new Vector3(0.72f, 0.03f, 0.46f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Cart_Mid", cart, new Vector3(0f, 0.46f, 0f), new Vector3(0.72f, 0.03f, 0.46f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Cart_Bot", cart, new Vector3(0f, 0.14f, 0f), new Vector3(0.72f, 0.03f, 0.46f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Cart_Tray", cart, new Vector3(-0.14f, 0.875f, 0f), new Vector3(0.30f, 0.04f, 0.22f), matWhiteBox));
            TheDilutionSceneBuilder.CreatePharmaBottle(cart, "CartVial_1", new Vector3(0.14f, 0.855f, 0.06f), 0.065f, 0.15f, matClearBottle, matCapTeal);
            TheDilutionSceneBuilder.CreatePharmaBottle(cart, "CartVial_2", new Vector3(0.24f, 0.855f, -0.05f), 0.06f, 0.14f, matAmberBottle, matCapBlue);

            var iv = new GameObject("IVInfusionStand").transform;
            iv.SetParent(propsRoot, false);
            iv.localPosition = new Vector3(-3.45f, 0f, 2.35f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("IV_Base", iv, new Vector3(0f, 0.02f, 0f), new Vector3(0.48f, 0.018f, 0.48f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("IV_Pole", iv, new Vector3(0f, 1.00f, 0f), new Vector3(0.032f, 0.99f, 0.032f), matChrome));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("IV_Bar", iv, new Vector3(0f, 1.98f, 0f), new Vector3(0.36f, 0.014f, 0.014f), matChrome));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("IV_BagL", iv, new Vector3(-0.15f, 1.84f, 0f), new Vector3(0.11f, 0.19f, 0.045f), matIvBag));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("IV_BagR", iv, new Vector3(0.15f, 1.84f, 0f), new Vector3(0.11f, 0.19f, 0.045f), matIvBag));

            // 8. REAR WALL (Behind Player, Z = -6.80): Walkable Double Cleanroom Airlock Doors into ISO-7 Gowning Ante-Room!
            var airlock = new GameObject("CleanroomAirlockEntry").transform;
            airlock.SetParent(propsRoot, false);
            airlock.localPosition = new Vector3(0f, 0f, -6.80f);
            // Perimeter Frame Posts & Header (hollow walkthrough opening, no solid wall blocking entry!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("DoorFrameL", airlock, new Vector3(-1.10f, 1.21f, 0f), new Vector3(0.09f, 2.42f, 0.20f), matMullion));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("DoorFrameR", airlock, new Vector3( 1.10f, 1.21f, 0f), new Vector3(0.09f, 2.42f, 0.20f), matMullion));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("DoorFrameTop", airlock, new Vector3(0f, 2.40f, 0f), new Vector3(2.30f, 0.10f, 0.20f), matMullion));
            // Left Airlock Door Closed (with viewing glass)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("DoorLeft", airlock, new Vector3(-0.54f, 1.16f, 0f), new Vector3(1.02f, 2.32f, 0.05f), matDoorMetal));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("DoorGlassL", airlock, new Vector3(-0.54f, 1.50f, 0f), new Vector3(0.42f, 0.82f, 0.06f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("PushBarL", airlock, new Vector3(-0.54f, 1.02f, 0.06f), new Vector3(0.76f, 0.04f, 0.06f), matChrome));
            // Right Airlock Door Swung Open 82° into ISO-7 Ante-Room so VR user walks right through!
            var rightDoorPivot = new GameObject("DoorRight_OpenPivot").transform;
            rightDoorPivot.SetParent(airlock, false);
            rightDoorPivot.localPosition = new Vector3(1.05f, 0f, 0f);
            rightDoorPivot.localRotation = Quaternion.Euler(0f, -82f, 0f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("DoorRight", rightDoorPivot, new Vector3(-0.51f, 1.16f, 0f), new Vector3(1.02f, 2.32f, 0.05f), matDoorMetal));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("DoorGlassR", rightDoorPivot, new Vector3(-0.51f, 1.50f, 0f), new Vector3(0.42f, 0.82f, 0.06f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("PushBarR", rightDoorPivot, new Vector3(-0.51f, 1.02f, 0.06f), new Vector3(0.76f, 0.04f, 0.06f), matChrome));

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("AirlockHeader", airlock, new Vector3(0f, 2.68f, 0.08f), new Vector3(2.36f, 0.30f, 0.04f), matBezel));
            TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                airlock, "AirlockText", "ISO-5 CLEANROOM AIRLOCK  •  +18.2 Pa  •  ANTE-ROOM EXIT",
                new Vector3(0f, 2.68f, 0.108f), Quaternion.Euler(0f, 180f, 0f),
                new Vector2(2.24f, 0.24f), fontSize: 0.44f, new Color(0.14f, 0.94f, 0.62f),
                TextAlignmentOptions.Center, useMono: false, bold: true, wordWrap: false, enableAutoSize: true, autoSizeMin: 0.20f, padX: 0.04f, padY: 0.01f);

            // Grounded Stainless Gowning Bench beside Airlock (with proper legs!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GowningBench", airlock, new Vector3(-2.35f, 0.46f, 0.40f), new Vector3(1.45f, 0.06f, 0.42f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GowningBench_LegL", airlock, new Vector3(-2.96f, 0.23f, 0.40f), new Vector3(0.06f, 0.44f, 0.36f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GowningBench_LegR", airlock, new Vector3(-1.74f, 0.23f, 0.40f), new Vector3(0.06f, 0.44f, 0.36f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("FireExtinguisher", propsRoot, new Vector3(6.25f, 0.28f, -6.10f), new Vector3(0.17f, 0.26f, 0.17f), matBioRed));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("FireExtNozzle", propsRoot, new Vector3(6.25f, 0.58f, -6.10f), new Vector3(0.05f, 0.045f, 0.05f), matDarkMetal));
        }

        private const string CityDoctorPrefabPath = "Assets/DenysAlmaral/CityPeople/Prefabs/professions/Doctor_Male_B.prefab";
        private const string LegacyDoctorPrefabPath = "Assets/BackRock Studios/LowPoly-Doctor/Prefab/Lowpoly_Doctor.prefab";
        private const string LegacyDoctorAnimControllerPath = "Assets/BackRock Studios/LowPoly-Doctor/Animations/Doctor_AnimController.controller";
        private const string DoctorTexturesFolder = "Assets/BackRock Studios/LowPoly-Doctor/Textures";
        private const string GeneratedDoctorControllerPath = "Assets/TheDilution/Animations/AIDoctor_Animator.controller";
        private const string VrVolumeProfilePath = "Assets/TheDilution/Materials/CleanroomVR_VolumeProfile.asset";

        private static void BuildVRPostProcessingVolume()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VrVolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VrVolumeProfilePath);
            }

            if (!profile.TryGet<Tonemapping>(out var tone))
                tone = profile.Add<Tonemapping>(true);
            tone.active = true;
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.Neutral;

            if (!profile.TryGet<Bloom>(out var bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.05f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.28f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;

            if (!profile.TryGet<ColorAdjustments>(out var colorAdj))
                colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.08f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 6f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 8f;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var volObj = new GameObject("CleanroomVR_GlobalVolume");
            var vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.weight = 1f;
            vol.sharedProfile = profile;
        }

        internal static bool TryPlaceNormalizedAssetPrefab(
            string prefabAssetPath,
            string instanceName,
            Transform parent,
            Vector3 localFloorPos,
            Quaternion localRot,
            float targetHeightMeters,
            bool stripColliders)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabAssetPath);
            if (prefab == null) return false;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = instanceName;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            if (stripColliders)
            {
                foreach (var col in inst.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(col);
            }

            Bounds b = default;
            bool hasB = false;
            var rends = inst.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (!hasB) { b = rends[i].bounds; hasB = true; }
                else b.Encapsulate(rends[i].bounds);
            }

            float scale = (hasB && b.size.y > 0.005f) ? (targetHeightMeters / b.size.y) : 1f;
            inst.transform.localScale = Vector3.one * scale;
            inst.transform.localRotation = localRot;

            // Compute vertical offset in parent space so base rests flush at localFloorPos.y
            float minLocalY = float.MaxValue;
            for (int i = 0; i < rends.Length; i++)
            {
                Vector3 minW = rends[i].bounds.min;
                Vector3 minP = parent != null ? parent.InverseTransformPoint(minW) : minW;
                if (minP.y < minLocalY) minLocalY = minP.y;
            }
            float yAdjust = minLocalY < float.MaxValue ? (localFloorPos.y - minLocalY) : localFloorPos.y;
            inst.transform.localPosition = new Vector3(localFloorPos.x, yAdjust, localFloorPos.z);
            return true;
        }

        private static AnimationClip LoadFirstAnimationClip(string fbxAssetPath)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(fbxAssetPath);
            if (assets == null) return null;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                    return clip;
            }
            return null;
        }

        private static RuntimeAnimatorController GetOrCreateAIDoctorAnimatorController()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TheDilution/Animations"))
            {
                AssetDatabase.CreateFolder("Assets/TheDilution", "Animations");
            }

            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(GeneratedDoctorControllerPath);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(GeneratedDoctorControllerPath);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(GeneratedDoctorControllerPath);
            controller.AddParameter("IsTalking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsInspecting", AnimatorControllerParameterType.Bool);

            // Enable Humanoid IK Pass on Layer 0 so Unity invokes OnAnimatorIK on VRDoctorIKRelay!
            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;

            var sm = controller.layers[0].stateMachine;

            var clipIdle = LoadFirstAnimationClip("Assets/DenysAlmaral/CityPeople/Animations/idle_m_2_220f.fbx")
                        ?? LoadFirstAnimationClip("Assets/Kevin Iglesias/Human Animations/Animations/Female/Idles/HumanF@Idle01.fbx");
            var clipInspect = LoadFirstAnimationClip("Assets/DenysAlmaral/CityPeople/Animations/idle_selfcheck_1_300f.fbx")
                           ?? clipIdle;
            var clipTalk = LoadFirstAnimationClip("Assets/MoCapCentral/MC_Sample/Animations/Idle/MCU_am_Stand_Conv_Talk_05_Generic.FBX")
                        ?? clipInspect;

            var stIdle = sm.AddState("Idle");
            stIdle.motion = clipIdle;
            sm.defaultState = stIdle;

            var stInspect = sm.AddState("Inspecting");
            stInspect.motion = clipInspect;

            var stTalk = sm.AddState("Talking");
            stTalk.motion = clipTalk;

            AddBoolTransition(stIdle, stTalk, "IsTalking", true, 0.25f);
            AddBoolTransition(stTalk, stIdle, "IsTalking", false, 0.30f);

            AddBoolTransition(stIdle, stInspect, "IsInspecting", true, 0.30f);
            AddBoolTransition(stInspect, stIdle, "IsInspecting", false, 0.30f);

            AddBoolTransition(stInspect, stTalk, "IsTalking", true, 0.22f);
            AddBoolTransition(stTalk, stInspect, "IsTalking", false, 0.30f, extraParam: "IsInspecting", extraVal: true);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static void AddBoolTransition(
            AnimatorState from, AnimatorState to,
            string param, bool val, float duration,
            string extraParam = null, bool extraVal = false)
        {
            var tr = from.AddTransition(to);
            tr.hasExitTime = false;
            tr.duration = duration;
            tr.AddCondition(val ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);
            if (!string.IsNullOrEmpty(extraParam))
            {
                tr.AddCondition(extraVal ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, extraParam);
            }
        }

        private static void ConvertDoctorMaterialsToUrp()
        {
            Shader urpLit = TheDilutionSceneBuilder.GetUrpLitShader();
            if (urpLit == null) return;

            var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DoctorTexturesFolder}/nf2_aiStandardSurface1_Base_Color.png");
            var normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DoctorTexturesFolder}/nf2_aiStandardSurface1_Normal_OpenGL.png");

            string[] matFiles =
            {
                $"{DoctorTexturesFolder}/lambert2.mat",
                $"{DoctorTexturesFolder}/nf2_aiStandardSurface1.mat",
                $"{DoctorTexturesFolder}/lambert2Editable.mat"
            };

            foreach (string matPath in matFiles)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) continue;

                Color preservedColor = matPath.EndsWith("lambert2Editable.mat", StringComparison.OrdinalIgnoreCase)
                    ? new Color(1f, 0.415f, 0f, 1f)
                    : Color.white;

                mat.shader = urpLit;
                mat.SetColor("_BaseColor", preservedColor);
                mat.SetColor("_Color", preservedColor);
                mat.SetFloat("_Metallic", 0.0f);
                mat.SetFloat("_Smoothness", 0.28f);

                if (baseTex != null)
                {
                    mat.SetTexture("_BaseMap", baseTex);
                    mat.SetTexture("_MainTex", baseTex);
                }
                if (normalTex != null)
                {
                    mat.SetTexture("_BumpMap", normalTex);
                    mat.SetFloat("_BumpScale", 0.85f);
                    mat.EnableKeyword("_NORMALMAP");
                }
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
        }

        private static VRClinicalAssistantController BuildClinicalAssistant(
            VRJobAuthManager authManager,
            AutonomousDilutionController dilutionCtrl,
            TheDilutionMachineController machineCtrl)
        {
            var root = new GameObject("ClinicalAssistant_Doctor");
            root.transform.position = new Vector3(2.68f, 0f, -1.02f);
            root.transform.rotation = Quaternion.Euler(0f, -132f, 0f); // Faces operator & Cardinal Cross workstation
            var ctrl = root.AddComponent<VRClinicalAssistantController>();
            ctrl.authManager = authManager;
            ctrl.dilutionController = dilutionCtrl;
            ctrl.machineController = machineCtrl;
            ctrl.assistantDisplayName = "DR. ALEX • AI PHARMACIST";

            Material matBezel     = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_MonitorBezel", new Color(0.06f, 0.10f, 0.16f), 0.30f, 0.52f);
            Material matHoloGlass = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("AI_HoloPanelGlass", new Color(0.04f, 0.11f, 0.18f, 0.88f), 0.12f, 0.72f);
            Material matHoloFrame = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("AI_HoloFrame", new Color(0.08f, 0.78f, 0.88f));
            matHoloFrame.SetColor("_EmissionColor", new Color(0.05f, 0.56f, 0.68f));
            EditorUtility.SetDirty(matHoloFrame);
            Material matBtnTeal   = TheDilutionSceneBuilder.GetOrCreateMaterial("AI_HoloBtnTeal",  new Color(0.05f, 0.44f, 0.48f), 0.16f, 0.55f);
            Material matBtnCyan   = TheDilutionSceneBuilder.GetOrCreateMaterial("AI_HoloBtnCyan",  new Color(0.06f, 0.34f, 0.54f), 0.16f, 0.55f);
            Material matBtnGreen  = TheDilutionSceneBuilder.GetOrCreateMaterial("AI_HoloBtnGreen", new Color(0.06f, 0.54f, 0.36f), 0.16f, 0.55f);
            Material matBtnSlate  = TheDilutionSceneBuilder.GetOrCreateMaterial("AI_HoloBtnSlate", new Color(0.12f, 0.19f, 0.29f), 0.16f, 0.50f);
            Material matEqBar     = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("AI_VoiceEqBar", new Color(0.14f, 0.90f, 0.96f));
            matEqBar.SetColor("_EmissionColor", new Color(0.10f, 0.72f, 0.84f));
            EditorUtility.SetDirty(matEqBar);
            Material matFloorRing = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("AI_FloorPresenceRing", new Color(0.08f, 0.78f, 0.86f));
            matFloorRing.SetColor("_EmissionColor", new Color(0.05f, 0.45f, 0.52f));
            EditorUtility.SetDirty(matFloorRing);

            // Subtle holographic floor presence ring beneath Dr. Alex
            var presenceRing = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("DoctorPresenceRing", root.transform, new Vector3(0f, 0.004f, 0f), new Vector3(0.76f, 0.002f, 0.76f), matFloorRing));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("DoctorPresenceInner", root.transform, new Vector3(0f, 0.005f, 0f), new Vector3(0.70f, 0.0025f, 0.70f), TheDilutionSceneBuilder.GetOrCreateMaterial("AI_PresenceDisc", new Color(0.10f, 0.18f, 0.24f), 0.10f, 0.40f)));
            ctrl.floorPresenceRing = presenceRing.GetComponent<Renderer>();

            // Clickable assistant body collider (clicking doctor advances Guided Tour!)
            var bodyTrigger = TheDilutionSceneBuilder.CreateBox("AssistantClickBounds", root.transform, new Vector3(0f, 0.92f, 0f), new Vector3(0.58f, 1.82f, 0.48f), null);
            var mr = bodyTrigger.GetComponent<Renderer>();
            if (mr != null) UnityEngine.Object.DestroyImmediate(mr);
            bodyTrigger.AddComponent<DigitalTwinInteractable>().actionId = "assistant:tour";

            // 1. Prefer realistic-proportioned URP Asset Store Doctor_Male_B + MoCap Central Talking Animator + OnAnimatorIK!
            var cityDoctorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CityDoctorPrefabPath);
            var legacyDoctorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LegacyDoctorPrefabPath);

            if (cityDoctorPrefab != null)
            {
                var doctorInst = (GameObject)PrefabUtility.InstantiatePrefab(cityDoctorPrefab, root.transform);
                doctorInst.name = "Doctor_Male_B_Humanoid";
                doctorInst.transform.localPosition = Vector3.zero;
                doctorInst.transform.localRotation = Quaternion.identity;
                doctorInst.transform.localScale = Vector3.one;

                // Strip CityPeople random-shuffle demo script so our AI Clinical Animator owns every animation cleanly
                foreach (var mb in doctorInst.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb != null && mb.GetType().Name == "CityPeople")
                    {
                        UnityEngine.Object.DestroyImmediate(mb);
                    }
                }
                foreach (var col in doctorInst.GetComponentsInChildren<Collider>(true))
                {
                    UnityEngine.Object.DestroyImmediate(col);
                }

                // Measure rendered bounds and normalize cleanly to 1.76m adult clinical stature flush on floor Y = 0
                NormalizeCharacterHeightOnFloor(doctorInst, 1.76f);

                var anim = doctorInst.GetComponent<Animator>() ?? doctorInst.AddComponent<Animator>();
                anim.runtimeAnimatorController = GetOrCreateAIDoctorAnimatorController();
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                ctrl.characterAnimator = anim;

                // Attach VRDoctorIKRelay right next to Animator so Unity invokes OnAnimatorIK for natural eye/head look-at!
                var ikRelay = doctorInst.GetComponent<VRDoctorIKRelay>() ?? doctorInst.AddComponent<VRDoctorIKRelay>();
                ctrl.ikRelay = ikRelay;

                // Attach sleek glowing Clinical Tablet to Left Hand humanoid bone (if available)
                AttachClinicalTabletToHand(anim, matBezel, matHoloFrame);
                Debug.Log("[TheDilution VR] Upgraded AI Doctor using CityPeople Doctor_Male_B (URP Humanoid) + MoCap Talking + IK Look-At.");
            }
            else if (legacyDoctorPrefab != null)
            {
                ConvertDoctorMaterialsToUrp();
                var doctorInst = (GameObject)PrefabUtility.InstantiatePrefab(legacyDoctorPrefab, root.transform);
                doctorInst.name = "Lowpoly_Doctor_Character";
                NormalizeCharacterHeightOnFloor(doctorInst, 1.72f);

                var anim = doctorInst.GetComponent<Animator>() ?? doctorInst.AddComponent<Animator>();
                var animCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(LegacyDoctorAnimControllerPath);
                if (animCtrl != null) anim.runtimeAnimatorController = animCtrl;
                anim.applyRootMotion = false;
                ctrl.characterAnimator = anim;
            }
            else
            {
                BuildProceduralAssistantFallback(root.transform, ctrl, matBezel);
            }

            // 2. Spatial AudioSource + Imported Clinical UI SFX Clips
            var voiceAudio = root.AddComponent<AudioSource>();
            voiceAudio.spatialBlend = 0.78f;
            voiceAudio.minDistance = 1.2f;
            voiceAudio.maxDistance = 12f;
            voiceAudio.playOnAwake = false;
            voiceAudio.volume = 0.80f;
            ctrl.voiceAudioSource = voiceAudio;
            ctrl.sfxSpeakChime  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TerminalUISfxPackLiteEdition/TerminalFeedback/Positive/PosHigh/UIBeep_PositiveHighM_HA_TerminalUI_07.wav");
            ctrl.sfxClick       = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TerminalUISfxPackLiteEdition/Navigation/Clicks/UIClick_Digital_HA_TerminalUI_121.wav");
            ctrl.sfxAlert       = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TerminalUISfxPackLiteEdition/TerminalFeedback/Negative/NegHigh/UIBeep_NegativeHighM_HA_TerminalUI_05.wav");
            ctrl.sfxPanelWhoosh = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TerminalUISfxPackLiteEdition/Whooshes/UIMvmt_Whoosh_HA_TerminalUI_67.wav");

            // 3. Eye-Level Interactive Glassmorphic VR Holo-Console beside Dr. Alex (clear of T-pose arm + crisp bounded Inter/RobotoMono TMP!)
            var holo = new GameObject("AI_Doctor_HoloConsole").transform;
            holo.SetParent(root.transform, false);
            holo.localPosition = new Vector3(-1.08f, 1.46f, 0.24f);
            Vector3 awayFromOperator = holo.position - new Vector3(0f, 1.46f, -2.62f);
            awayFromOperator.y = 0f;
            if (awayFromOperator.sqrMagnitude > 0.01f)
            {
                holo.rotation = Quaternion.LookRotation(awayFromOperator.normalized, Vector3.up);
            }
            ctrl.holoConsoleRoot = holo;

            // Sleek backlit glassmorphic housing (faces local -Z toward operator!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HoloFrameOuter", holo, new Vector3(0f, 0f, 0.012f), new Vector3(1.06f, 0.76f, 0.010f), matHoloFrame));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HoloGlassBody",  holo, new Vector3(0f, 0f, 0.002f), new Vector3(1.02f, 0.72f, 0.014f), matHoloGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HoloHeaderBar",  holo, new Vector3(0f, 0.300f, -0.007f), new Vector3(1.00f, 0.094f, 0.006f), matBezel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HoloDivider",    holo, new Vector3(0f, 0.165f, -0.007f), new Vector3(0.96f, 0.004f, 0.004f), matHoloFrame));

            // Header Title + Status Badge + Live 7-Bar AI Voice Equalizer Waveform (strictly bounded inside HeaderBar!)
            ctrl.headerTmp = TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                holo, "HoloHeader", "DR. ALEX • AI PHARMACIST",
                new Vector3(-0.14f, 0.318f, -0.013f), Quaternion.identity,
                new Vector2(0.68f, 0.044f), fontSize: 0.26f, new Color(0.22f, 0.94f, 0.98f),
                TextAlignmentOptions.MidlineLeft, useMono: false, bold: true, wordWrap: false, enableAutoSize: false, padX: 0.012f, padY: 0.002f);
            ctrl.statusBadgeTmp = TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                holo, "HoloStatusBadge", "CLINICAL GUIDE • ONLINE",
                new Vector3(-0.14f, 0.278f, -0.013f), Quaternion.identity,
                new Vector2(0.68f, 0.032f), fontSize: 0.175f, new Color(0.56f, 0.96f, 0.78f),
                TextAlignmentOptions.MidlineLeft, useMono: true, bold: true, wordWrap: false, enableAutoSize: false, padX: 0.012f, padY: 0.002f);

            ctrl.equalizerBars = new Transform[7];
            for (int b = 0; b < 7; b++)
            {
                var bar = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"VoiceEqBar_{b + 1}", holo,
                    new Vector3(0.30f + b * 0.024f, 0.300f, -0.012f),
                    new Vector3(0.014f, 0.022f, 0.006f), matEqBar));
                ctrl.equalizerBars[b] = bar.transform;
            }

            // 4-Station Live Pipeline Indicator Pills (01 TRAY | 02 DOSE | 03 STORE | 04 HATCH)
            string[] pillLabels = { "01 TRAY", "02 DOSE", "03 STORE", "04 HATCH" };
            ctrl.stationPillRenderers = new Renderer[4];
            for (int p = 0; p < 4; p++)
            {
                float px = -0.352f + p * 0.235f;
                var pillMat = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial($"AI_StationPill_{p + 1}", new Color(0.11f, 0.18f, 0.28f));
                var pill = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"StationPill_{p + 1}", holo, new Vector3(px, 0.208f, -0.009f), new Vector3(0.212f, 0.046f, 0.008f), pillMat));
                TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                    holo, $"StationPillTxt_{p + 1}", pillLabels[p],
                    new Vector3(px, 0.208f, -0.015f), Quaternion.identity,
                    new Vector2(0.196f, 0.038f), fontSize: 0.175f, Color.white,
                    TextAlignmentOptions.Center, useMono: true, bold: true, wordWrap: false, enableAutoSize: true, autoSizeMin: 0.10f, padX: 0.006f, padY: 0.002f);
                ctrl.stationPillRenderers[p] = pill.GetComponent<Renderer>();
            }

            // Main Clinical Guidance Body & Footer Readout (strictly bounded with clean inner margins!)
            ctrl.bodyTmp = TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                holo, "HoloBody", "Welcome to The Dilution ISO-5 Suite!\nTap [GUIDED TOUR] for a 4-station walkthrough.",
                new Vector3(0f, 0.036f, -0.013f), Quaternion.identity,
                new Vector2(0.94f, 0.235f), fontSize: 0.23f, Color.white,
                TextAlignmentOptions.Center, useMono: false, bold: false, wordWrap: true, enableAutoSize: false, padX: 0.022f, padY: 0.008f);
            ctrl.footerHintTmp = TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                holo, "HoloFooter", "Top: 01 Tray | Left: 02 Dose | Right: 03 Store | Front: 04 Hatch",
                new Vector3(0f, -0.112f, -0.013f), Quaternion.identity,
                new Vector2(0.96f, 0.044f), fontSize: 0.155f, new Color(0.62f, 0.86f, 0.96f),
                TextAlignmentOptions.Center, useMono: true, bold: false, wordWrap: false, enableAutoSize: false, padX: 0.016f, padY: 0.002f);

            // 6 Interactive Laser-Clickable AI Action Buttons (2 Rows x 3 Columns, strictly bounded SDF text!)
            CreateHoloButton(holo, "Btn_Tour",       "GUIDED TOUR",   new Vector3(-0.318f, -0.198f, -0.012f), new Vector3(0.292f, 0.068f, 0.018f), matBtnTeal,  "assistant:tour");
            CreateHoloButton(holo, "Btn_Explain",    "EXPLAIN STEP",  new Vector3( 0.000f, -0.198f, -0.012f), new Vector3(0.292f, 0.068f, 0.018f), matBtnCyan,  "assistant:explain");
            CreateHoloButton(holo, "Btn_QA",         "ASK AI Q&A",    new Vector3( 0.318f, -0.198f, -0.012f), new Vector3(0.292f, 0.068f, 0.018f), matBtnCyan,  "assistant:qa");

            CreateHoloButton(holo, "Btn_USP",        "USP <797>",     new Vector3(-0.318f, -0.284f, -0.012f), new Vector3(0.292f, 0.068f, 0.018f), matBtnSlate, "assistant:usp");
            CreateHoloButton(holo, "Btn_StartPause", "START / PAUSE", new Vector3( 0.000f, -0.284f, -0.012f), new Vector3(0.292f, 0.068f, 0.018f), matBtnGreen, "assistant:start_pause");
            ctrl.voiceToggleTmp = CreateHoloButton(holo, "Btn_Voice", "VOICE: ON", new Vector3(0.318f, -0.284f, -0.012f), new Vector3(0.292f, 0.068f, 0.018f), matBtnSlate, "assistant:voice");

            return ctrl;
        }

        private static void NormalizeCharacterHeightOnFloor(GameObject characterInst, float targetHeightMeters)
        {
            Bounds combinedBounds = default;
            bool hasBounds = false;
            var renderers = characterInst.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                Bounds b = renderers[i].bounds;
                if (!hasBounds) { combinedBounds = b; hasBounds = true; }
                else combinedBounds.Encapsulate(b);
            }

            if (hasBounds && combinedBounds.size.y > 0.01f)
            {
                float scaleFactor = targetHeightMeters / combinedBounds.size.y;
                characterInst.transform.localScale = Vector3.one * scaleFactor;

                float minY = float.MaxValue;
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i].bounds.min.y < minY) minY = renderers[i].bounds.min.y;
                }
                if (minY < float.MaxValue)
                {
                    characterInst.transform.localPosition = new Vector3(0f, -minY, 0f);
                }
            }
        }

        private static void AttachClinicalTabletToHand(Animator anim, Material matBezel, Material matAccent)
        {
            if (anim == null || !anim.isHuman) return;
            Transform leftHand = anim.GetBoneTransform(HumanBodyBones.LeftHand);
            if (leftHand == null) return;

            var tab = new GameObject("ClinicalTabletProp").transform;
            tab.SetParent(leftHand, false);
            tab.localPosition = new Vector3(0.04f, 0.03f, 0.05f);
            tab.localRotation = Quaternion.Euler(18f, 75f, -12f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TabletBody", tab, Vector3.zero, new Vector3(0.22f, 0.014f, 0.16f), matBezel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TabletScreen", tab, new Vector3(0f, 0.008f, 0f), new Vector3(0.195f, 0.003f, 0.135f), matAccent));
        }

        private static TMP_Text CreateHoloButton(Transform parent, string name, string label, Vector3 pos, Vector3 scale, Material mat, string actionId)
        {
            var go = TheDilutionSceneBuilder.CreateBox(name, parent, pos, scale, mat);
            go.AddComponent<DigitalTwinInteractable>().actionId = actionId;
            return TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                parent, name + "_Lbl", label,
                new Vector3(pos.x, pos.y, pos.z - scale.z * 0.58f), Quaternion.identity,
                new Vector2(scale.x - 0.018f, scale.y - 0.010f), fontSize: 0.22f, Color.white,
                TextAlignmentOptions.Center, useMono: false, bold: true, wordWrap: false, enableAutoSize: true, autoSizeMin: 0.11f, padX: 0.008f, padY: 0.004f);
        }

        private static void BuildProceduralAssistantFallback(Transform root, VRClinicalAssistantController ctrl, Material matBezel)
        {
            Material matSkin = TheDilutionSceneBuilder.GetOrCreateMaterial("Asst_Skin", new Color(0.91f, 0.74f, 0.62f), 0.02f, 0.35f);
            Material matHair = TheDilutionSceneBuilder.GetOrCreateMaterial("Asst_Dark", new Color(0.12f, 0.14f, 0.18f), 0.05f, 0.30f);
            Material matCoat = TheDilutionSceneBuilder.GetOrCreateMaterial("Asst_LabCoat", new Color(0.97f, 0.98f, 0.99f), 0.02f, 0.40f);
            Material matScrubs = TheDilutionSceneBuilder.GetOrCreateMaterial("Asst_ScrubsTeal", new Color(0.06f, 0.46f, 0.43f), 0.04f, 0.35f);
            Material matCap = TheDilutionSceneBuilder.GetOrCreateMaterial("Asst_CapBlue", new Color(0.22f, 0.74f, 0.97f), 0.04f, 0.40f);

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Leg_L", root, new Vector3(-0.10f, 0.46f, 0f), new Vector3(0.115f, 0.39f, 0.115f), matScrubs));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Leg_R", root, new Vector3(0.10f, 0.46f, 0f), new Vector3(0.115f, 0.39f, 0.115f), matScrubs));

            var upper = new GameObject("UpperBody").transform;
            upper.SetParent(root, false);
            upper.localPosition = new Vector3(0f, 0.85f, 0f);
            ctrl.upperBody = upper;
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CoatTorso", upper, new Vector3(0f, 0.32f, 0f), new Vector3(0.34f, 0.48f, 0.21f), matCoat));

            var head = new GameObject("Head").transform;
            head.SetParent(upper, false);
            head.localPosition = new Vector3(0f, 0.58f, 0f);
            ctrl.headTransform = head;
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateSphere("Skull", head, new Vector3(0f, 0.18f, 0f), 0.21f, matSkin));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Eye_L", head, new Vector3(-0.036f, 0.19f, 0.102f), new Vector3(0.018f, 0.014f, 0.012f), matHair));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Eye_R", head, new Vector3(0.036f, 0.19f, 0.102f), new Vector3(0.018f, 0.014f, 0.012f), matHair));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateSphere("SurgicalCap", head, new Vector3(0f, 0.23f, -0.01f), 0.215f, matCap));
        }

        private static VRRemoteControlController BuildVRWirelessRemote(
            AutonomousDilutionController dilutionCtrl,
            TheDilutionMachineController machineCtrl,
            VRJobAuthManager authManager,
            VRScaleSwitcher scaleSwitcher)
        {
            var root = new GameObject("TheDilution_WirelessRemote");
            root.transform.position = new Vector3(1.84f, 0.90f, -1.46f);
            root.transform.rotation = Quaternion.Euler(0f, 22f, 0f);
            var ctrl = root.AddComponent<VRRemoteControlController>();
            ctrl.dilutionController = dilutionCtrl;
            ctrl.machineController = machineCtrl;
            ctrl.authManager = authManager;
            ctrl.scaleSwitcher = scaleSwitcher;
            ctrl.benchPosition = new Vector3(1.84f, 0.90f, -1.46f);
            ctrl.walkthroughPosition = new Vector3(2.45f, 0.90f, -1.85f);

            Material matBody = TheDilutionSceneBuilder.GetOrCreateMaterial("Remote_Chassis", new Color(0.09f, 0.14f, 0.21f), 0.28f, 0.50f);
            Material matTrim = TheDilutionSceneBuilder.GetOrCreateMaterial("Remote_Trim", new Color(0.06f, 0.65f, 0.91f), 0.35f, 0.60f);
            Material matChrome = TheDilutionSceneBuilder.GetOrCreateMaterial("Lab_Chrome", new Color(0.84f, 0.88f, 0.92f), 0.90f, 0.82f);
            Material matBase = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_StainlessFrame", new Color(0.54f, 0.58f, 0.62f), 0.78f, 0.52f);
            Material matStart = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("Remote_BtnStart", new Color(0.06f, 0.76f, 0.48f));
            matStart.SetColor("_EmissionColor", new Color(0.04f, 0.55f, 0.35f));
            Material matPause = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("Remote_BtnPause", new Color(0.95f, 0.62f, 0.06f));
            matPause.SetColor("_EmissionColor", new Color(0.65f, 0.40f, 0.03f));
            Material matReset = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("Remote_BtnReset", new Color(0.04f, 0.52f, 0.80f));
            matReset.SetColor("_EmissionColor", new Color(0.02f, 0.36f, 0.62f));
            Material matStop = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("Remote_BtnStop", new Color(0.86f, 0.14f, 0.14f));
            matStop.SetColor("_EmissionColor", new Color(0.60f, 0.08f, 0.08f));

            // Free-standing sleek chrome pedestal (always visible since remote sits cleanly beside the 2.64m island!)
            var pedestal = new GameObject("RemotePedestal");
            pedestal.transform.SetParent(root.transform, false);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Ped_Base", pedestal.transform, new Vector3(0f, -0.88f, 0f), new Vector3(0.32f, 0.014f, 0.32f), matBase));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Ped_Pole", pedestal.transform, new Vector3(0f, -0.44f, 0f), new Vector3(0.048f, 0.44f, 0.048f), matChrome));
            pedestal.SetActive(true);
            ctrl.pedestalObject = null;

            var tilt = new GameObject("RemoteTiltDeck").transform;
            tilt.SetParent(root.transform, false);
            tilt.localRotation = Quaternion.Euler(-24f, 0f, 0f); // Tilted cleanly toward player at -Z

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Chassis", tilt, new Vector3(0f, 0.016f, -0.025f), new Vector3(0.26f, 0.032f, 0.39f), matBody));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Trim", tilt, new Vector3(0f, 0.005f, -0.025f), new Vector3(0.268f, 0.010f, 0.398f), matTrim));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Antenna", tilt, new Vector3(0.10f, 0.055f, 0.15f), new Vector3(0.01f, 0.045f, 0.01f), matChrome));

            // OLED status text on upper face (bounded RobotoMono TMP rotated +90 on X so it faces +Y cleanly!)
            ctrl.oledTmp = TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                tilt, "RemoteOLED", "THE DILUTION REMOTE\nLOGIN REQ\nOP: LOCKED",
                new Vector3(0f, 0.034f, 0.104f), Quaternion.Euler(90f, 0f, 0f),
                new Vector2(0.236f, 0.092f), fontSize: 0.155f, new Color(0.22f, 0.85f, 0.98f),
                TextAlignmentOptions.Center, useMono: true, bold: true, wordWrap: true, enableAutoSize: false, padX: 0.008f, padY: 0.004f);

            // 5 Physical Tactile Clickable Remote Buttons (Start, Pause, Home, E-Stop, Staff Ready Toggle)
            ctrl.startButtonMesh = CreateRemoteKey(tilt, "Btn_Start", "START", new Vector3(-0.058f, 0.038f, 0.002f), new Vector3(0.105f, 0.022f, 0.064f), matStart, "remote_start");
            ctrl.pauseButtonMesh = CreateRemoteKey(tilt, "Btn_Pause", "PAUSE", new Vector3(0.058f, 0.038f, 0.002f), new Vector3(0.105f, 0.022f, 0.064f), matPause, "remote_pause");
            ctrl.resetButtonMesh = CreateRemoteKey(tilt, "Btn_Reset", "HOME", new Vector3(-0.058f, 0.038f, -0.078f), new Vector3(0.105f, 0.022f, 0.060f), matReset, "remote_reset");
            ctrl.estopButtonMesh = CreateRemoteKey(tilt, "Btn_Stop", "STOP", new Vector3(0.058f, 0.038f, -0.078f), new Vector3(0.105f, 0.022f, 0.060f), matStop, "estop");
            CreateRemoteKey(tilt, "Btn_StaffReady", "STAFF READY", new Vector3(0f, 0.038f, -0.158f), new Vector3(0.220f, 0.022f, 0.058f), matReset, "toggle_staff_ready");

            return ctrl;
        }

        private static Transform CreateRemoteKey(Transform parent, string name, string label, Vector3 pos, Vector3 scale, Material mat, string actionId)
        {
            var pivot = new GameObject(name + "_Pivot").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pos;
            var go = TheDilutionSceneBuilder.CreateBox(name, pivot, Vector3.zero, scale, mat);
            go.AddComponent<DigitalTwinInteractable>().actionId = actionId;
            TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                pivot, "Lbl", label,
                new Vector3(0f, scale.y * 0.53f, 0f), Quaternion.Euler(90f, 0f, 0f),
                new Vector2(scale.x - 0.010f, scale.z - 0.008f), fontSize: 0.175f, Color.white,
                TextAlignmentOptions.Center, useMono: false, bold: true, wordWrap: false, enableAutoSize: true, autoSizeMin: 0.09f, padX: 0.004f, padY: 0.002f);
            return pivot;
        }

        private static VRJobAuthManager BuildVRJobAuthTerminal(AutonomousDilutionController dilutionCtrl)
        {
            var root = new GameObject("VR_JobID_AuthTerminal");
            var auth = root.AddComponent<VRJobAuthManager>();
            auth.terminalRoot = root.transform;
            auth.dilutionController = dilutionCtrl;

            Material matPanel = TheDilutionSceneBuilder.GetOrCreateMaterial("Auth_Panel", new Color(0.05f, 0.09f, 0.16f), 0.20f, 0.45f);
            Material matBorder = TheDilutionSceneBuilder.GetOrCreateMaterial("Auth_Border", new Color(0.08f, 0.72f, 0.88f), 0.35f, 0.65f);
            Material matKey = TheDilutionSceneBuilder.GetOrCreateMaterial("Auth_Key", new Color(0.11f, 0.19f, 0.30f), 0.15f, 0.50f);
            Material matTeal = TheDilutionSceneBuilder.GetOrCreateMaterial("Auth_KeyTeal", new Color(0.06f, 0.58f, 0.54f), 0.15f, 0.55f);
            Material matGreen = TheDilutionSceneBuilder.GetOrCreateMaterial("Auth_KeyGreen", new Color(0.06f, 0.68f, 0.42f), 0.15f, 0.55f);
            Material matRed = TheDilutionSceneBuilder.GetOrCreateMaterial("Auth_KeyRed", new Color(0.76f, 0.16f, 0.18f), 0.15f, 0.55f);

            // Terminal Backdrop (faces -Z straight toward operator at Z = -1.18m!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TerminalFrame", root.transform, new Vector3(0f, 0f, 0.012f), new Vector3(0.76f, 0.72f, 0.018f), matBorder));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TerminalBody", root.transform, Vector3.zero, new Vector3(0.73f, 0.69f, 0.022f), matPanel));

            auth.modeHeaderTmp = TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                root.transform, "HeaderText", "VR CLEANROOM JOB ID LOGIN",
                new Vector3(0f, 0.295f, -0.014f), Quaternion.identity,
                new Vector2(0.68f, 0.056f), fontSize: 0.28f, new Color(0.22f, 0.86f, 0.98f),
                TextAlignmentOptions.Center, useMono: false, bold: true, wordWrap: false, enableAutoSize: false, padX: 0.014f, padY: 0.004f);

            // --- Keypad / Login & Register View ---
            var keypadRoot = new GameObject("AuthKeypadView");
            keypadRoot.transform.SetParent(root.transform, false);
            auth.keypadContainer = keypadRoot;

            auth.jobIdDisplayTmp = TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                keypadRoot.transform, "JobIdText", "JOB ID : PHARM-001 ◄",
                new Vector3(0f, 0.225f, -0.014f), Quaternion.identity,
                new Vector2(0.66f, 0.046f), fontSize: 0.25f, Color.white,
                TextAlignmentOptions.Center, useMono: true, bold: true, wordWrap: false, enableAutoSize: false, padX: 0.014f, padY: 0.002f);
            auth.pinDisplayTmp = TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                keypadRoot.transform, "PinText", "PIN    : ----",
                new Vector3(0f, 0.175f, -0.014f), Quaternion.identity,
                new Vector2(0.66f, 0.046f), fontSize: 0.25f, new Color(0.85f, 0.92f, 0.98f),
                TextAlignmentOptions.Center, useMono: true, bold: true, wordWrap: false, enableAutoSize: false, padX: 0.014f, padY: 0.002f);
            auth.statusFeedbackTmp = TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                keypadRoot.transform, "FeedbackText", "Select prefix/digits or tap DEMO LOGIN",
                new Vector3(0f, 0.125f, -0.014f), Quaternion.identity,
                new Vector2(0.68f, 0.042f), fontSize: 0.175f, new Color(0.58f, 0.84f, 0.98f),
                TextAlignmentOptions.Center, useMono: false, bold: false, wordWrap: false, enableAutoSize: false, padX: 0.014f, padY: 0.002f);

            // Row 1: Login | Register | Demo Shortcut
            CreateAuthKey(keypadRoot.transform, "Key_Login", "LOGIN", new Vector3(-0.22f, 0.06f, -0.02f), new Vector3(0.19f, 0.055f, 0.02f), matTeal, "auth:mode_login");
            CreateAuthKey(keypadRoot.transform, "Key_Reg", "REGISTER", new Vector3(0.0f, 0.06f, -0.02f), new Vector3(0.19f, 0.055f, 0.02f), matKey, "auth:mode_register");
            CreateAuthKey(keypadRoot.transform, "Key_Demo", "DEMO LOGIN", new Vector3(0.22f, 0.06f, -0.02f), new Vector3(0.20f, 0.055f, 0.02f), matGreen, "auth:demo");

            // Row 2: Job ID Role Prefixes
            CreateAuthKey(keypadRoot.transform, "P_Pharm", "PHARM-", new Vector3(-0.24f, -0.01f, -0.02f), new Vector3(0.145f, 0.048f, 0.02f), matKey, "auth:prefix:PHARM-");
            CreateAuthKey(keypadRoot.transform, "P_Dr", "DR-", new Vector3(-0.08f, -0.01f, -0.02f), new Vector3(0.145f, 0.048f, 0.02f), matKey, "auth:prefix:DR-");
            CreateAuthKey(keypadRoot.transform, "P_Nurse", "NURSE-", new Vector3(0.08f, -0.01f, -0.02f), new Vector3(0.145f, 0.048f, 0.02f), matKey, "auth:prefix:NURSE-");
            CreateAuthKey(keypadRoot.transform, "P_Tech", "TECH-", new Vector3(0.24f, -0.01f, -0.02f), new Vector3(0.145f, 0.048f, 0.02f), matKey, "auth:prefix:TECH-");

            // Field Selectors on Left + 3x4 Numeric Keypad on Right
            CreateAuthKey(keypadRoot.transform, "F_Id", "EDIT ID", new Vector3(-0.23f, -0.10f, -0.02f), new Vector3(0.18f, 0.065f, 0.02f), matTeal, "auth:field_id");
            CreateAuthKey(keypadRoot.transform, "F_Pin", "EDIT PIN", new Vector3(-0.23f, -0.18f, -0.02f), new Vector3(0.18f, 0.065f, 0.02f), matTeal, "auth:field_pin");
            CreateAuthKey(keypadRoot.transform, "F_Submit", "SUBMIT OK", new Vector3(-0.23f, -0.265f, -0.02f), new Vector3(0.18f, 0.072f, 0.02f), matGreen, "auth:submit");

            string[,] pad = { { "1", "2", "3" }, { "4", "5", "6" }, { "7", "8", "9" }, { "CLR", "0", "OK" } };
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    string lbl = pad[r, c];
                    string act = lbl == "CLR" ? "auth:clear" : (lbl == "OK" ? "auth:submit" : $"auth:digit:{lbl}");
                    Material km = lbl == "CLR" ? matRed : (lbl == "OK" ? matGreen : matKey);
                    CreateAuthKey(keypadRoot.transform, $"Pad_{lbl}", lbl,
                        new Vector3(-0.01f + c * 0.125f, -0.088f - r * 0.068f, -0.02f),
                        new Vector3(0.112f, 0.056f, 0.02f), km, act);
                }
            }

            // --- Active Operator Session View (Docked to side after login) ---
            var sessionRoot = new GameObject("AuthActiveSessionView");
            sessionRoot.transform.SetParent(root.transform, false);
            auth.sessionContainer = sessionRoot;

            auth.activeSessionTmp = TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                sessionRoot.transform, "SessionText", "AUTHORIZED OPERATOR",
                new Vector3(0f, 0.08f, -0.016f), Quaternion.identity,
                new Vector2(0.66f, 0.26f), fontSize: 0.24f, new Color(0.14f, 0.94f, 0.62f),
                TextAlignmentOptions.Center, useMono: true, bold: true, wordWrap: true, enableAutoSize: false, padX: 0.016f, padY: 0.008f);
            CreateAuthKey(sessionRoot.transform, "Btn_Logout", "SIGN OUT JOB ID", new Vector3(0f, -0.18f, -0.022f), new Vector3(0.36f, 0.085f, 0.025f), matRed, "auth:logout");
            sessionRoot.SetActive(false);

            return auth;
        }

        private static void CreateAuthKey(Transform parent, string name, string label, Vector3 pos, Vector3 scale, Material mat, string actionId)
        {
            var go = TheDilutionSceneBuilder.CreateBox(name, parent, pos, scale, mat);
            go.AddComponent<DigitalTwinInteractable>().actionId = actionId;
            TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                parent, name + "_Lbl", label,
                new Vector3(pos.x, pos.y, pos.z - scale.z * 0.58f), Quaternion.identity,
                new Vector2(scale.x - 0.012f, scale.y - 0.008f), fontSize: 0.20f, Color.white,
                TextAlignmentOptions.Center, useMono: false, bold: true, wordWrap: false, enableAutoSize: true, autoSizeMin: 0.10f, padX: 0.005f, padY: 0.003f);
        }

        private static void BuildMetaQuestRig(
            VRScaleSwitcher scaleSwitcher,
            TheDilutionMachineController machineCtrl,
            TowerLightController towerLightCtrl,
            AutonomousDilutionController dilutionCtrl,
            VRJobAuthManager authManager,
            VRClinicalAssistantController assistantCtrl,
            VRRemoteControlController remoteCtrl)
        {
            var rigRoot = new GameObject("XR_Origin_MetaQuest");
            rigRoot.transform.position = new Vector3(0f, 0f, -2.62f);

            var cameraOffset = new GameObject("CameraOffset").transform;
            cameraOffset.SetParent(rigRoot.transform, false);

            // Stereo VR Main Camera + Daylight Skybox + URP Post-Processing Enabled
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(cameraOffset, false);
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.62f, 0.78f, 0.92f, 1f);
            cam.fieldOfView = 68f;     // Natural spacious FPS FOV framing both arms/hands & the full cleanroom!
            cam.nearClipPlane = 0.03f; // Clean close-up inspection with zero avatar clipping!
            cam.farClipPlane = 240f;   // Renders surrounding hospital campus buildings, rolling hills & sunlit clouds!
            var camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.volumeLayerMask = ~0;
            camObj.AddComponent<AudioListener>();
            if (assistantCtrl != null) assistantCtrl.playerHeadTarget = camObj.transform;

#if ENABLE_INPUT_SYSTEM
            var hmdDriver = camObj.AddComponent<TrackedPoseDriver>();
            hmdDriver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            hmdDriver.positionInput = new InputActionProperty(new InputAction("HMD Pos", InputActionType.Value, "<XRHMD>/centerEyePosition"));
            hmdDriver.rotationInput = new InputActionProperty(new InputAction("HMD Rot", InputActionType.Value, "<XRHMD>/centerEyeRotation"));
#endif

            // Tracked Left & Right Quest Controller Anchors + Laser Pointers
            var leftAnchor = CreateVRHandAnchor(cameraOffset, "LeftHandAnchor", isRight: false, out LineRenderer leftLaser);
            var rightAnchor = CreateVRHandAnchor(cameraOffset, "RightHandAnchor", isRight: true, out LineRenderer rightLaser);

            // Attach First-Person Full-Body Pharmacist Avatar (Articulated Left/Right Arms, Gloved Hands, Torso & Controllable Left/Right Legs!)
            var fullBodyAvatar = TheDilutionVRAvatarBuilder.BuildFirstPersonPharmacistAvatar(
                rigRoot.transform,
                camObj.transform,
                leftAnchor,
                rightAnchor);

            var rigCtrl = rigRoot.AddComponent<MetaQuestVRRigController>();
            rigCtrl.cameraOffset = cameraOffset;
            rigCtrl.vrCamera = cam;
            rigCtrl.leftHandAnchor = leftAnchor;
            rigCtrl.rightHandAnchor = rightAnchor;
            rigCtrl.leftLaser = leftLaser;
            rigCtrl.rightLaser = rightLaser;
            rigCtrl.fullBodyAvatar = fullBodyAvatar;
            rigCtrl.scaleSwitcher = scaleSwitcher;
            rigCtrl.machineController = machineCtrl;
            rigCtrl.towerLightController = towerLightCtrl;
            rigCtrl.dilutionController = dilutionCtrl;
            rigCtrl.authManager = authManager;
            rigCtrl.clinicalAssistant = assistantCtrl;
            rigCtrl.remoteControl = remoteCtrl;
            rigCtrl.defaultRigPosition = new Vector3(0f, 0f, -2.62f);
            rigCtrl.boundsX = new Vector2(-12.6f, 12.2f);
            rigCtrl.boundsZ = new Vector2(-10.8f, 20.5f); // Includes walkable Outdoor Healing Courtyard Terrace!
        }

        private static Transform CreateVRHandAnchor(Transform parent, string name, bool isRight, out LineRenderer laser)
        {
            var hand = new GameObject(name);
            hand.transform.SetParent(parent, false);

#if ENABLE_INPUT_SYSTEM
            string handTag = isRight ? "{RightHand}" : "{LeftHand}";
            var driver = hand.AddComponent<TrackedPoseDriver>();
            driver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            driver.positionInput = new InputActionProperty(new InputAction($"{name} Pos", InputActionType.Value, $"<XRController>{handTag}/devicePosition"));
            driver.rotationInput = new InputActionProperty(new InputAction($"{name} Rot", InputActionType.Value, $"<XRController>{handTag}/deviceRotation"));
#endif

            // Cleanroom Laser Ray (emitted directly from the articulated First-Person surgical-gloved hand!)
            laser = hand.AddComponent<LineRenderer>();
            laser.positionCount = 2;
            laser.startWidth = 0.004f;
            laser.endWidth = 0.0015f;
            laser.useWorldSpace = true;
            laser.enabled = false;
            var laserShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (laserShader != null)
            {
                var lrMat = new Material(laserShader);
                lrMat.color = new Color(0.22f, 0.74f, 0.97f, 0.9f);
                laser.sharedMaterial = lrMat;
            }

            return hand.transform;
        }

        // =====================================================================
        // 2. Configure OpenXR + Meta Quest Support + Android PlayerSettings
        // =====================================================================

        public static void ConfigureQuestSettings(bool openSettingsWindow)
        {
            // Android / Meta Horizon OS PlayerSettings (Quest 2 / Quest 3 / Quest 3S / Quest Pro)
            PlayerSettings.companyName = "USM_CortexMaker";
            PlayerSettings.productName = "TheDilution_VR";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.usm.cortexmaker.thedilutionvr");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;

            // Prefer Vulkan on Android (Meta Quest Unity 6 URP best practice) with OpenGLES3 fallback
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });

            // Try to auto-enable OpenXR Loader for Standalone (Quest Link) & Android (Standalone Quest) via reflection
            bool xrConfigured = TryAutoEnableOpenXRLoaders();

            AssetDatabase.SaveAssets();

            string statusNote = xrConfigured
                ? "OpenXR Loader was automatically initialized for Standalone (Quest Link) and Android (Meta Quest)."
                : "Please check the box next to 'OpenXR' under BOTH the Windows (PC) and Android tabs in XR Plug-in Management, then enable 'Meta Quest Support' & 'Oculus Touch Controller Profile' under OpenXR.";

            Debug.Log("[TheDilution VR] Meta Quest PlayerSettings configured (ARM64 IL2CPP, Linear, Vulkan, Android API 29+).");

            if (openSettingsWindow)
            {
                SettingsService.OpenProjectSettings("Project/XR Plug-in Management");
                EditorUtility.DisplayDialog(
                    "Meta Quest VR Settings Configured",
                    "Android / Quest PlayerSettings are now configured (IL2CPP ARM64, Vulkan, Linear Color, API 29+).\n\n" +
                    statusNote + "\n\n" +
                    "Quick verification in the XR Plug-in Management window that just opened:\n" +
                    "• Windows tab (for Meta Horizon Link): Check 'OpenXR' → add 'Oculus Touch Controller Profile'\n" +
                    "• Android tab (for Quest APK): Check 'OpenXR' → enable 'Meta Quest Support' & 'Oculus Touch Controller Profile'",
                    "Got It!"
                );
            }
        }

        private static bool TryAutoEnableOpenXRLoaders()
        {
            try
            {
                // Safely inspect XR Plug-in Management via reflection so this compiles even before package reload
                Type perTargetType = Type.GetType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget, Unity.XR.Management.Editor");
                Type metadataStoreType = Type.GetType("UnityEditor.XR.Management.Metadata.XRPackageMetadataStore, Unity.XR.Management.Editor");
                if (perTargetType == null || metadataStoreType == null)
                    return false;

                var assignMethod = metadataStoreType.GetMethod("AssignLoader", BindingFlags.Public | BindingFlags.Static);
                var getSettingsMethod = perTargetType.GetMethod("XRGeneralSettingsForBuildTarget", BindingFlags.Public | BindingFlags.Static);
                if (assignMethod == null || getSettingsMethod == null)
                    return false;

                bool okAny = false;
                foreach (var group in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
                {
                    object generalSettings = getSettingsMethod.Invoke(null, new object[] { group });
                    if (generalSettings == null) continue;
                    var managerProp = generalSettings.GetType().GetProperty("Manager");
                    object manager = managerProp?.GetValue(generalSettings);
                    if (manager == null) continue;

                    object res = assignMethod.Invoke(null, new object[] { manager, "UnityEngine.XR.OpenXR.OpenXRLoader", group });
                    if (res is bool b && b) okAny = true;
                }
                return okAny;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TheDilution VR] Auto-enable OpenXR skipped (configure via XR Plug-in Management UI): " + ex.Message);
                return false;
            }
        }

        // =====================================================================
        // 3. Build Standalone Meta Quest APK (Ready for Meta Quest Developer Hub)
        // =====================================================================

        public static void BuildQuestApk(string apkPath, bool interactiveDialog)
        {
            if (!File.Exists(VrScenePath))
            {
                BuildVRScene(interactiveDialog: false);
            }

            ConfigureQuestSettings(openSettingsWindow: false);

            string fullPath = Path.GetFullPath(apkPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { VrScenePath },
                locationPathName = fullPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            Debug.Log($"[TheDilution VR] Building Meta Quest APK -> {fullPath}");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[TheDilution VR] Meta Quest APK Built Successfully ({summary.totalSize / (1024f * 1024f):F2} MB) -> {fullPath}");
                if (interactiveDialog)
                {
                    EditorUtility.DisplayDialog(
                        "Meta Quest APK Ready!",
                        $"Standalone Meta Quest APK built successfully:\n{fullPath}\n\n" +
                        "To install on your headset:\n" +
                        "1. Plug your Meta Quest into this PC via USB-C\n" +
                        "2. Open Meta Quest Developer Hub (MQDH) → Device Manager\n" +
                        "3. Drag & drop this .apk onto 'Install App' (or open Unknown Sources in headset to launch 'TheDilution_VR')!",
                        "Awesome!"
                    );
                }
            }
            else
            {
                string msg = $"Meta Quest APK build failed ({summary.result}) with {summary.totalErrors} error(s). Check Unity Console (ensure Android SDK/NDK is installed via Unity Hub & OpenXR Meta Quest Support is enabled).";
                Debug.LogError("[TheDilution VR] " + msg);
                if (interactiveDialog)
                {
                    EditorUtility.DisplayDialog("Quest APK Build Failed", msg, "OK");
                }
            }
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
            {
                if (string.Equals(s.path, scenePath, StringComparison.OrdinalIgnoreCase))
                    return;
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}

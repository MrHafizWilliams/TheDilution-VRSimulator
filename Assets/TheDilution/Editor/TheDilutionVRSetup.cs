using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TheDilution.VR;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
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

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Cleanroom Lighting (optimized for crisp 72-90 FPS stereo VR)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.76f, 0.85f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.54f, 0.60f, 0.66f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.30f, 0.36f);

            var keyObj = new GameObject("KeyLight");
            var key = keyObj.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(0.98f, 0.99f, 1.0f);
            key.intensity = 1.30f;
            key.shadows = LightShadows.Soft;
            keyObj.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            var fillObj = new GameObject("FillLight");
            var fill = fillObj.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.78f, 0.92f, 1.0f);
            fill.intensity = 0.50f;
            fill.shadows = LightShadows.None;
            fillObj.transform.rotation = Quaternion.Euler(30f, 135f, 0f);

            // Chamber LED light tracked dynamically by VRScaleSwitcher
            var chamberLightObj = new GameObject("ChamberInteriorLight");
            var chamberLight = chamberLightObj.AddComponent<Light>();
            chamberLight.type = LightType.Point;
            chamberLight.color = new Color(0.96f, 0.99f, 1.0f);
            chamberLight.intensity = 0.85f;
            chamberLight.range = 3.80f;
            chamberLightObj.transform.position = new Vector3(0f, 1.76f, 0.0f);

            // 2. Grand 1:1 Human-Scale Hospital Sterile Compounding Pharmacy Suite (Floor Y = 0.00m, Island Top Y = 0.66m)
            GameObject workbenchRoot = BuildVRCleanroomEnvironment();

            // 3. Flagship 2.24m x 2.04m 4-Section Hospital Compounding Workstation on Equipment Island (Y = 0.66m)
            var machineRoot = new GameObject("TheDilution_DigitalTwin");
            TheDilutionSceneBuilder.BuildCompleteMachineInScene(
                machineRoot.transform,
                out var machineCtrl,
                out var towerLightCtrl,
                out var robotCtrl
            );
            var dilutionCtrl = machineRoot.GetComponent<AutonomousDilutionController>();
            if (dilutionCtrl != null) dilutionCtrl.autoRunOnStart = false;
            machineRoot.transform.position = new Vector3(0f, 0.66f, 0f);
            machineRoot.transform.localScale = Vector3.one;

            // 4. VR Scale Switcher (A / X button toggles 1:1 Grand Hospital Scale <-> 1.55x Walk-In Scale!)
            var scaleSwitcherObj = new GameObject("VRScaleController");
            var scaleSwitcher = scaleSwitcherObj.AddComponent<VRScaleSwitcher>();
            scaleSwitcher.machineRoot = machineRoot.transform;
            scaleSwitcher.workbenchObject = workbenchRoot;
            scaleSwitcher.chamberInteriorLight = chamberLight;
            scaleSwitcher.towerHaloLight = towerLightCtrl.statusHaloLight;
            scaleSwitcher.labScale = 1.0f;
            scaleSwitcher.labMachinePosition = new Vector3(0f, 0.66f, 0f);
            scaleSwitcher.walkthroughScale = 1.55f;
            scaleSwitcher.walkthroughMachinePosition = new Vector3(0f, 0.0f, 0.35f);

            // 5. 3D Job ID Registration & Login Access Terminal
            var authManager = BuildVRJobAuthTerminal(dilutionCtrl);

            // 6. 3D Wireless Machine Remote Control (Manual START / PAUSE / HOME / E-STOP)
            var remoteCtrl = BuildVRWirelessRemote(dilutionCtrl, machineCtrl, authManager, scaleSwitcher);

            // 7. 3D Human Doctor / Nurse Clinical Assistant ("Dr. Aina") + Guidance Holo-Board
            var assistantCtrl = BuildClinicalAssistant(authManager, dilutionCtrl, machineCtrl);

            // 8. Meta Quest OpenXR Player Rig (6-DOF Head + Left/Right Controllers + Lasers + Locomotion)
            BuildMetaQuestRig(scaleSwitcher, machineCtrl, towerLightCtrl, dilutionCtrl, authManager, assistantCtrl, remoteCtrl);

            // 6. Keep DigitalTwinWebBridge ready (disabled live polling during static inspection; flip true for live autonomous sync!)
            var bridgeObj = new GameObject("DigitalTwinBridge");
            var bridge = bridgeObj.AddComponent<DigitalTwinWebBridge>();
            bridge.robotArm = robotCtrl;
            bridge.towerLight = towerLightCtrl;
            bridge.machine = machineCtrl;
            bridge.pollLocalDashboardInEditor = false;

            EditorSceneManager.SaveScene(scene, VrScenePath);
            EnsureSceneInBuildSettings(VrScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[TheDilution VR] Meta Quest VR Inspection Scene built at {VrScenePath}");
            if (interactiveDialog)
            {
                EditorUtility.DisplayDialog(
                    "Meta Quest VR Scene Built!",
                    $"VR Inspection Scene saved to:\n{VrScenePath}\n\n" +
                    "• Floor origin at Y = 0.00m, Stainless Lab Workbench at Y = 0.88m\n" +
                    "• The Dilution + myCobot 280 Pi start at true 1:1 real-world lab scale\n" +
                    "• Press A / X on Quest controller (or 'V' on PC) to toggle 1:1 ↔ 2.4x Walkthrough Scale\n" +
                    "• Left Stick walks around & leans inside • Right Stick turns & adjusts height\n\n" +
                    "Next: Run 'TheDilution → VR (Meta Quest) → 2. Configure OpenXR & Meta Quest Settings'.",
                    "Great!"
                );
            }
        }

        private static GameObject BuildVRCleanroomEnvironment()
        {
            var envRoot = new GameObject("PharmaceuticalCleanroom_VR").transform;
            const string EnvTex = "Assets/TheDilution/Textures/Environment";

            // Realistic Textured Hospital-Pharmaceutical PBR Materials
            Material matStainless = TheDilutionSceneBuilder.GetOrCreateTiledUrpMaterial("Pharma_StainlessSteel", $"{EnvTex}/brushed_stainless_steel.png", new Color(0.88f, 0.91f, 0.93f), 0.78f, 0.64f, new Vector2(3f, 2f));
            Material matStainlessDark = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_StainlessFrame", new Color(0.56f, 0.61f, 0.66f), 0.78f, 0.54f);
            Material matIslandWhite = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_IslandWhite", new Color(0.95f, 0.97f, 0.99f), 0.05f, 0.48f);
            Material matBenchMat = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_ESDMat", new Color(0.11f, 0.19f, 0.27f), 0.08f, 0.34f);
            Material matWallPanel = TheDilutionSceneBuilder.GetOrCreateTiledUrpMaterial("Pharma_CleanroomWall", $"{EnvTex}/hospital_wall_cladding.png", Color.white, 0.04f, 0.42f, new Vector2(5f, 2f));
            Material matWallAccent = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_TealStripe", new Color(0.05f, 0.54f, 0.54f), 0.08f, 0.48f);
            Material matMullion = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_AluMullion", new Color(0.72f, 0.77f, 0.81f), 0.76f, 0.60f);
            Material matFloor = TheDilutionSceneBuilder.GetOrCreateTiledUrpMaterial("Pharma_EpoxyFloor", $"{EnvTex}/hospital_floor_terrazzo.png", Color.white, 0.06f, 0.56f, new Vector2(7f, 6f));
            Material matCeiling = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_CeilingPanel", new Color(0.92f, 0.95f, 0.97f), 0.02f, 0.32f);
            Material matHepaGrille = TheDilutionSceneBuilder.GetOrCreateTiledUrpMaterial("Pharma_HEPAGrille", $"{EnvTex}/hepa_perforated_grille.png", Color.white, 0.62f, 0.46f, new Vector2(2f, 2f));
            Material matWindowGlass = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("Pharma_CleanroomGlass", new Color(0.78f, 0.94f, 0.99f, 0.16f), 0.08f, 0.95f);
            Material matBezel = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_MonitorBezel", new Color(0.08f, 0.11f, 0.15f), 0.35f, 0.48f);
            Material matAmberBottle = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("Pharma_AmberGlass", new Color(0.62f, 0.28f, 0.05f, 0.84f), 0.05f, 0.88f);
            Material matClearBottle = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("Pharma_ClearGlass", new Color(0.84f, 0.96f, 1.0f, 0.58f), 0.05f, 0.92f);
            Material matCapTeal = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_CapTeal", new Color(0.04f, 0.72f, 0.64f), 0.05f, 0.55f);
            Material matCapBlue = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_CapBlue", new Color(0.08f, 0.44f, 0.86f), 0.05f, 0.55f);
            Material matCapWhite = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_CapWhite", new Color(0.94f, 0.96f, 0.97f), 0.02f, 0.45f);
            Material matBin = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_SterileBin", new Color(0.10f, 0.46f, 0.64f), 0.05f, 0.40f);
            Material matLedTroffer = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("Pharma_LEDTroffer", Color.white);
            matLedTroffer.SetColor("_EmissionColor", new Color(0.94f, 0.98f, 1.0f) * 2.2f);
            EditorUtility.SetDirty(matLedTroffer);

            float ceilY = 4.10f;
            float roomMidY = ceilY * 0.5f;
            float backZ = 3.80f;
            float sideX = 6.80f;

            // --- A. Seamless Hospital Terrazzo Cleanroom Floor (Y = 0.00m XR Floor Origin!) ---
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CleanroomEpoxyFloor", envRoot,
                new Vector3(0f, -0.04f, -1.5f), new Vector3(14.2f, 0.08f, 11.4f), matFloor));

            // --- B. Architectural Hospital Equipment Island Pedestal (2.64m W x 2.38m D, Top Surface = Y 0.66m) ---
            // Clean architectural hospital compounding cabinet base; toggled hidden in 1.55x Walk-In Scale!
            var benchRoot = new GameObject("StainlessPharmaWorkbench_1to1");
            benchRoot.transform.SetParent(envRoot, false);
            Transform bt = benchRoot.transform;

            float islW = 2.64f, islD = 2.38f;
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Workbench_Top", bt, new Vector3(0f, 0.635f, 0f), new Vector3(islW, 0.05f, islD), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Workbench_TealTrim", bt, new Vector3(0f, 0.592f, 0f), new Vector3(islW - 0.06f, 0.036f, islD - 0.06f), matWallAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Workbench_CabinetBody", bt, new Vector3(0f, 0.315f, 0f), new Vector3(islW - 0.12f, 0.52f, islD - 0.12f), matIslandWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Workbench_ToeKick", bt, new Vector3(0f, 0.035f, 0f), new Vector3(islW - 0.24f, 0.07f, islD - 0.24f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Workbench_ESDMat", bt, new Vector3(0f, 0.662f, 0f), new Vector3(2.34f, 0.004f, 2.14f), matBenchMat));
            for (int c = -1; c <= 1; c++)
            {
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"IslandDoor_{c + 2}", bt, new Vector3(c * 0.78f, 0.32f, -(islD - 0.10f) * 0.5f), new Vector3(0.70f, 0.44f, 0.018f), matStainless));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"IslandHandle_{c + 2}", bt, new Vector3(c * 0.78f, 0.47f, -(islD - 0.06f) * 0.5f), new Vector3(0.20f, 0.016f, 0.022f), matStainlessDark));
            }

            // Sleek Free-Standing VR Controls Guide Pedestal at Left-Front (completely clear of the 2.64m island!)
            var guideStand = new GameObject("VRControlsGuideStand").transform;
            guideStand.SetParent(bt, false);
            guideStand.localPosition = new Vector3(-1.62f, 1.06f, -1.24f);
            guideStand.localRotation = Quaternion.Euler(14f, 26f, 0f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Guide_Base", guideStand, new Vector3(0f, -1.04f, 0.04f), new Vector3(0.32f, 0.014f, 0.32f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Guide_Pole", guideStand, new Vector3(0f, -0.52f, 0.04f), new Vector3(0.042f, 0.52f, 0.042f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GuideBezel", guideStand, new Vector3(0f, 0f, 0.008f), new Vector3(0.42f, 0.295f, 0.016f), matBezel));
            TheDilutionSceneBuilder.CreateEnvQuad(guideStand, "GuideFace", "vr_controls_card.png", Vector3.zero, Quaternion.identity, new Vector2(0.405f, 0.280f), 0.35f);

            // --- C. Grand Modular Hospital Pharmacy Cleanroom Walls & Ceiling (13.6m x 10.6m x 4.1m) ---
            var wallsRoot = new GameObject("CleanroomWalls_VR").transform;
            wallsRoot.SetParent(envRoot, false);

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Wall_Back", wallsRoot, new Vector3(0f, roomMidY, backZ), new Vector3(13.8f, ceilY, 0.14f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Wall_Left", wallsRoot, new Vector3(-sideX, roomMidY, -1.5f), new Vector3(0.14f, ceilY, 10.8f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Wall_Right", wallsRoot, new Vector3(sideX, roomMidY, -1.5f), new Vector3(0.14f, ceilY, 10.8f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Wall_BehindPlayer", wallsRoot, new Vector3(0f, roomMidY, -6.8f), new Vector3(13.8f, ceilY, 0.14f), matWallPanel));

            // Sanitary Stainless Cove Kickplates & Medical Teal Dado Band
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Kickplate_Back", wallsRoot, new Vector3(0f, 0.11f, backZ - 0.08f), new Vector3(13.6f, 0.22f, 0.025f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TealStripe_Back", wallsRoot, new Vector3(0f, 1.08f, backZ - 0.075f), new Vector3(13.6f, 0.11f, 0.014f), matWallAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TealStripe_Left", wallsRoot, new Vector3(-sideX + 0.075f, 1.08f, -1.5f), new Vector3(0.014f, 0.11f, 10.6f), matWallAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TealStripe_Right", wallsRoot, new Vector3(sideX - 0.075f, 1.08f, -1.5f), new Vector3(0.014f, 0.11f, 10.6f), matWallAccent));

            for (float mx = -6.0f; mx <= 6.0f; mx += 1.5f)
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"Mullion_{mx:F1}", wallsRoot, new Vector3(mx, roomMidY, backZ - 0.075f), new Vector3(0.038f, ceilY, 0.025f), matMullion));

            // Back-Left: Large Photorealistic Hospital Corridor Observation Window (3.40m x 1.92m!)
            var winRoot = new GameObject("HospitalObservationWindow").transform;
            winRoot.SetParent(wallsRoot, false);
            winRoot.localPosition = new Vector3(-3.50f, 1.96f, backZ - 0.08f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Win_FrameOuter", winRoot, new Vector3(0f, 0f, 0.02f), new Vector3(3.56f, 2.06f, 0.05f), matMullion));
            TheDilutionSceneBuilder.CreateEnvQuad(winRoot, "Win_HospitalCorridor", "hospital_corridor_window.png", new Vector3(0f, 0f, -0.012f), Quaternion.identity, new Vector2(3.40f, 1.91f), 0.42f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Win_Glass", winRoot, new Vector3(0f, 0f, -0.026f), new Vector3(3.40f, 1.91f, 0.010f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Win_Sill", winRoot, new Vector3(0f, -1.04f, -0.035f), new Vector3(3.64f, 0.07f, 0.12f), matStainless));

            // Center-Top: Backlit Hospital Pharmacy Header Plaque & Right-Back EHR Telemetry Monitor
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("ISO5_SignBezel", wallsRoot, new Vector3(0f, 3.22f, backZ - 0.09f), new Vector3(3.30f, 0.84f, 0.04f), matBezel));
            TheDilutionSceneBuilder.CreateEnvQuad(wallsRoot, "ISO5_SignFace", "hospital_pharmacy_wall_sign.png", new Vector3(0f, 3.22f, backZ - 0.115f), Quaternion.identity, new Vector2(3.20f, 0.80f), 0.36f);

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GMP_MonitorBezel", wallsRoot, new Vector3(3.40f, 2.05f, backZ - 0.09f), new Vector3(2.26f, 1.30f, 0.05f), matBezel));
            TheDilutionSceneBuilder.CreateEnvQuad(wallsRoot, "GMP_MonitorScreen", "hospital_ehr_telemetry_screen.png", new Vector3(3.40f, 2.05f, backZ - 0.120f), Quaternion.identity, new Vector2(2.16f, 1.22f), 0.48f);

            // Tidy Brushed-Stainless Back-Right Credenza below EHR Monitor
            var shelfRoot = new GameObject("PharmaReagentCredenza").transform;
            shelfRoot.SetParent(wallsRoot, false);
            shelfRoot.localPosition = new Vector3(3.40f, 0f, backZ - 0.42f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Credenza_Body", shelfRoot, new Vector3(0f, 0.44f, 0f), new Vector3(2.40f, 0.88f, 0.62f), matIslandWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Credenza_Top", shelfRoot, new Vector3(0f, 0.90f, 0f), new Vector3(2.46f, 0.04f, 0.66f), matStainless));
            for (int i = 0; i < 5; i++)
            {
                float bx = -0.80f + i * 0.40f;
                bool amber = (i % 2 == 0);
                TheDilutionSceneBuilder.CreatePharmaBottle(shelfRoot, $"WallBottle_{i + 1}", new Vector3(bx, 0.92f, 0.05f), 0.095f, 0.24f,
                    amber ? matAmberBottle : matClearBottle, amber ? matCapWhite : matCapTeal);
            }

            // Right Perimeter Wall: Authentic USP <797> Hospital Protocol Wall Placard
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("USP_Bezel", wallsRoot, new Vector3(sideX - 0.09f, 1.85f, 1.75f), new Vector3(0.035f, 1.56f, 1.18f), matMullion));
            TheDilutionSceneBuilder.CreateEnvQuad(wallsRoot, "USP_Face", "hospital_poster_usp797.png", new Vector3(sideX - 0.112f, 1.85f, 1.75f), Quaternion.Euler(0f, 90f, 0f), new Vector2(1.12f, 1.50f), 0.18f);

            // Suspended Cleanroom Ceiling + Perforated HEPA Arrays + Daylight LED Troffers
            var ceilRoot = new GameObject("CleanroomCeiling").transform;
            ceilRoot.SetParent(envRoot, false);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CeilingSlab", ceilRoot, new Vector3(0f, ceilY, -1.5f), new Vector3(14.0f, 0.10f, 11.0f), matCeiling));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HEPA_L", ceilRoot, new Vector3(-0.95f, ceilY - 0.06f, 0.05f), new Vector3(1.55f, 0.06f, 1.55f), matHepaGrille));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HEPA_R", ceilRoot, new Vector3( 0.95f, ceilY - 0.06f, 0.05f), new Vector3(1.55f, 0.06f, 1.55f), matHepaGrille));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("LED_Panel_1", ceilRoot, new Vector3(-3.4f, ceilY - 0.055f, 0.0f), new Vector3(2.2f, 0.03f, 0.45f), matLedTroffer));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("LED_Panel_2", ceilRoot, new Vector3( 3.4f, ceilY - 0.055f, 0.0f), new Vector3(2.2f, 0.03f, 0.45f), matLedTroffer));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("LED_Panel_3", ceilRoot, new Vector3( 0.0f, ceilY - 0.055f, -2.8f), new Vector3(2.8f, 0.03f, 0.45f), matLedTroffer));

            // --- D. Clean Perimeter Hospital Pharmacy Furnishings (Spacious, Organized, Zero Clutter!) ---
            BuildExpandedCleanroomLabProps(envRoot, matStainless, matStainlessDark, matBenchMat, matWallPanel, matMullion,
                matWindowGlass, matBezel, matAmberBottle, matClearBottle, matCapTeal, matCapBlue, matCapWhite, matBin, matLedTroffer);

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

            Material matWhiteBox = TheDilutionSceneBuilder.GetOrCreateMaterial("Lab_WhiteEquipment", new Color(0.92f, 0.94f, 0.96f), 0.05f, 0.55f);
            Material matDarkMetal = TheDilutionSceneBuilder.GetOrCreateMaterial("Lab_DarkHardware", new Color(0.16f, 0.19f, 0.24f), 0.60f, 0.48f);
            Material matChrome = TheDilutionSceneBuilder.GetOrCreateMaterial("Lab_Chrome", new Color(0.84f, 0.88f, 0.92f), 0.90f, 0.82f);
            Material matBioRed = TheDilutionSceneBuilder.GetOrCreateMaterial("Lab_BiohazardRed", new Color(0.84f, 0.14f, 0.14f), 0.08f, 0.52f);
            Material matSharpsYellow = TheDilutionSceneBuilder.GetOrCreateMaterial("Lab_SharpsYellow", new Color(0.92f, 0.72f, 0.06f), 0.08f, 0.50f);
            Material matIvBag = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("Lab_IVSalineBag", new Color(0.82f, 0.92f, 1.0f, 0.72f), 0.05f, 0.85f);
            Material matDoorMetal = TheDilutionSceneBuilder.GetOrCreateMaterial("Lab_AirlockDoor", new Color(0.78f, 0.83f, 0.88f), 0.52f, 0.58f);
            Material matSafetyLine = TheDilutionSceneBuilder.GetOrCreateMaterial("Lab_SafetyBorder", new Color(0.05f, 0.58f, 0.54f), 0.08f, 0.45f);
            Material matFloorMat = TheDilutionSceneBuilder.GetOrCreateMaterial("Lab_OperatorMat", new Color(0.12f, 0.16f, 0.23f), 0.04f, 0.20f);

            // 1. Center Operator Anti-Fatigue Floor Mat & Safety Perimeter Markings (Grand 2.64m x 2.38m Island)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("OperatorFloorMat", propsRoot, new Vector3(0f, 0.006f, -1.78f), new Vector3(2.60f, 0.012f, 0.80f), matFloorMat));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("SafetyLine_Front", propsRoot, new Vector3(0f, 0.002f, -2.35f), new Vector3(4.10f, 0.003f, 0.035f), matSafetyLine));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("SafetyLine_Back", propsRoot, new Vector3(0f, 0.002f, 1.75f), new Vector3(4.10f, 0.003f, 0.035f), matSafetyLine));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("SafetyLine_Left", propsRoot, new Vector3(-2.05f, 0.002f, -0.30f), new Vector3(0.035f, 0.003f, 4.14f), matSafetyLine));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("SafetyLine_Right", propsRoot, new Vector3(2.05f, 0.002f, -0.30f), new Vector3(0.035f, 0.003f, 4.14f), matSafetyLine));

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
            CreateWorldText(hood, "Hood_Label", "CLASS II BIOSAFETY HOOD\nAIRFLOW 0.45 m/s • HEPA OK", new Vector3(0.45f, 2.18f, 0.46f), Quaternion.Euler(0f, 180f, 0f), 0.008f, new Color(0.22f, 0.78f, 0.98f));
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
            CreateWorldText(fridge, "Fridge_Temp", "PHARMA FRIDGE  4.0°C OK", new Vector3(0f, 1.92f, 0.428f), Quaternion.Euler(0f, 180f, 0f), 0.009f, new Color(0.14f, 0.90f, 0.85f));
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

            // Microscope
            var micro = new GameObject("CompoundMicroscope").transform;
            micro.SetParent(rightLab, false);
            micro.localPosition = new Vector3(-0.46f, 0.88f, 0.04f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Micro_Base", micro, new Vector3(0f, 0.02f, 0f), new Vector3(0.20f, 0.04f, 0.26f), matWhiteBox));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Micro_Arm", micro, new Vector3(0f, 0.17f, -0.08f), new Vector3(0.05f, 0.30f, 0.06f), matWhiteBox));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Micro_Stage", micro, new Vector3(0f, 0.14f, 0.02f), new Vector3(0.14f, 0.015f, 0.14f), matDarkMetal));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Micro_Lens", micro, new Vector3(0f, 0.22f, 0.02f), new Vector3(0.036f, 0.05f, 0.036f), matChrome));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Micro_EyeL", micro, new Vector3(-0.026f, 0.34f, 0.02f), new Vector3(0.03f, 0.06f, 0.03f), matDarkMetal)).transform.localRotation = Quaternion.Euler(32f, 0f, 0f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Micro_EyeR", micro, new Vector3(0.026f, 0.34f, 0.02f), new Vector3(0.03f, 0.06f, 0.03f), matDarkMetal)).transform.localRotation = Quaternion.Euler(32f, 0f, 0f);

            // Analytical Balance
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Balance_Base", rightLab, new Vector3(0.05f, 0.915f, 0.02f), new Vector3(0.26f, 0.07f, 0.30f), matWhiteBox));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Balance_Shield", rightLab, new Vector3(0.05f, 1.08f, -0.01f), new Vector3(0.22f, 0.26f, 0.22f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Balance_Pan", rightLab, new Vector3(0.05f, 0.96f, -0.01f), new Vector3(0.12f, 0.005f, 0.12f), matChrome));

            // Pharmacy EHR Workstation + Stool
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("EHR_Monitor", rightLab, new Vector3(0.68f, 1.18f, -0.18f), new Vector3(0.56f, 0.34f, 0.025f), matBezel));
            CreateWorldText(rightLab, "EHR_Text", "PHARMACY EHR QUEUE\nRX-402: CEFAZOLIN 1G\nRX-403: VANCOMYCIN\nSTATUS: VERIFIED OK", new Vector3(0.68f, 1.18f, -0.162f), Quaternion.Euler(0f, 180f, 0f), 0.008f, new Color(0.14f, 0.92f, 0.82f));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("EHR_Stand", rightLab, new Vector3(0.68f, 0.99f, -0.20f), new Vector3(0.05f, 0.22f, 0.05f), matDarkMetal));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("EHR_Keyboard", rightLab, new Vector3(0.68f, 0.89f, 0.14f), new Vector3(0.42f, 0.018f, 0.14f), matBezel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Stool_Seat", rightLab, new Vector3(0.68f, 0.58f, 0.68f), new Vector3(0.38f, 0.025f, 0.38f), matBenchMat));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Stool_Post", rightLab, new Vector3(0.68f, 0.30f, 0.68f), new Vector3(0.05f, 0.26f, 0.05f), matChrome));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Stool_Base", rightLab, new Vector3(0.68f, 0.04f, 0.68f), new Vector3(0.46f, 0.015f, 0.46f), matDarkMetal));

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

            // 7. BACK-LEFT CORNER: Rolling Stainless Procedure Cart + Chrome IV Stand (tucked neatly clear of center!)
            var cart = new GameObject("MedicalProcedureCart").transform;
            cart.SetParent(propsRoot, false);
            cart.localPosition = new Vector3(-4.35f, 0f, 2.15f);
            cart.localRotation = Quaternion.Euler(0f, -20f, 0f);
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

            // 8. REAR WALL (Behind Player, Z = -6.70): Double Cleanroom Airlock Doors, Gowning Bench & Fire Extinguisher
            var airlock = new GameObject("CleanroomAirlockEntry").transform;
            airlock.SetParent(propsRoot, false);
            airlock.localPosition = new Vector3(0f, 0f, -6.70f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("DoorFrame", airlock, new Vector3(0f, 1.21f, 0f), new Vector3(2.28f, 2.42f, 0.08f), matMullion));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("DoorLeft", airlock, new Vector3(-0.54f, 1.15f, 0.03f), new Vector3(1.02f, 2.30f, 0.05f), matDoorMetal));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("DoorRight", airlock, new Vector3(0.54f, 1.15f, 0.03f), new Vector3(1.02f, 2.30f, 0.05f), matDoorMetal));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("DoorGlassL", airlock, new Vector3(-0.54f, 1.50f, 0.035f), new Vector3(0.34f, 0.72f, 0.06f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("DoorGlassR", airlock, new Vector3(0.54f, 1.50f, 0.035f), new Vector3(0.34f, 0.72f, 0.06f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("PushBarL", airlock, new Vector3(-0.54f, 1.02f, 0.08f), new Vector3(0.76f, 0.04f, 0.06f), matChrome));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("PushBarR", airlock, new Vector3(0.54f, 1.02f, 0.08f), new Vector3(0.76f, 0.04f, 0.06f), matChrome));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("AirlockHeader", airlock, new Vector3(0f, 2.66f, 0.05f), new Vector3(1.52f, 0.28f, 0.03f), matBezel));
            CreateWorldText(airlock, "AirlockText", "ISO-5 CLEANROOM AIRLOCK • POSITIVE PRESSURE +18 Pa", new Vector3(0f, 2.66f, 0.072f), Quaternion.Euler(0f, 180f, 0f), 0.008f, new Color(0.10f, 0.92f, 0.56f));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GowningBench", airlock, new Vector3(-2.35f, 0.46f, 0.35f), new Vector3(1.45f, 0.06f, 0.42f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("FireExtinguisher", propsRoot, new Vector3(6.25f, 0.28f, -6.10f), new Vector3(0.17f, 0.26f, 0.17f), matBioRed));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("FireExtNozzle", propsRoot, new Vector3(6.25f, 0.58f, -6.10f), new Vector3(0.05f, 0.045f, 0.05f), matDarkMetal));
        }

        private const string DoctorPrefabPath = "Assets/BackRock Studios/LowPoly-Doctor/Prefab/Lowpoly_Doctor.prefab";
        private const string DoctorAnimControllerPath = "Assets/BackRock Studios/LowPoly-Doctor/Animations/Doctor_AnimController.controller";
        private const string DoctorTexturesFolder = "Assets/BackRock Studios/LowPoly-Doctor/Textures";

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
            root.transform.position = new Vector3(2.52f, 0f, -0.58f);
            root.transform.rotation = Quaternion.Euler(0f, -128f, 0f); // Faces directly toward operator & grand hospital workstation
            var ctrl = root.AddComponent<VRClinicalAssistantController>();
            ctrl.authManager = authManager;
            ctrl.dilutionController = dilutionCtrl;
            ctrl.machineController = machineCtrl;
            ctrl.assistantDisplayName = "DR. ASSISTANT";

            Material matBezel = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_MonitorBezel", new Color(0.08f, 0.11f, 0.15f), 0.35f, 0.45f);

            // Clickable assistant collider
            var bodyTrigger = TheDilutionSceneBuilder.CreateBox("AssistantClickBounds", root.transform, new Vector3(0f, 0.92f, 0f), new Vector3(0.62f, 1.85f, 0.50f), null);
            var mr = bodyTrigger.GetComponent<Renderer>();
            if (mr != null) UnityEngine.Object.DestroyImmediate(mr);
            bodyTrigger.AddComponent<DigitalTwinInteractable>().actionId = "assistant_guide";

            float boardY = 2.02f;
            var doctorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DoctorPrefabPath);
            if (doctorPrefab != null)
            {
                ConvertDoctorMaterialsToUrp();

                var doctorInst = (GameObject)PrefabUtility.InstantiatePrefab(doctorPrefab, root.transform);
                doctorInst.name = "Lowpoly_Doctor_Character";
                doctorInst.transform.localPosition = Vector3.zero;
                doctorInst.transform.localRotation = Quaternion.identity;
                doctorInst.transform.localScale = Vector3.one;

                // Measure true rendered bounds and normalize cleanly to 1.72m human stature on floor Y = 0
                Bounds combinedBounds = default;
                bool hasBounds = false;
                var renderers = doctorInst.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    var smr = renderers[i] as SkinnedMeshRenderer;
                    if (smr != null) smr.updateWhenOffscreen = true;
                    Bounds b = renderers[i].bounds;
                    if (!hasBounds) { combinedBounds = b; hasBounds = true; }
                    else { combinedBounds.Encapsulate(b); }
                }

                const float targetHeightMeters = 1.72f;
                if (hasBounds && combinedBounds.size.y > 0.01f)
                {
                    float scaleFactor = targetHeightMeters / combinedBounds.size.y;
                    doctorInst.transform.localScale = Vector3.one * scaleFactor;

                    // Re-measure after scaling so feet rest flush on epoxy floor Y = 0.00m
                    float minY = float.MaxValue;
                    float maxY = float.MinValue;
                    for (int i = 0; i < renderers.Length; i++)
                    {
                        Bounds b = renderers[i].bounds;
                        if (b.min.y < minY) minY = b.min.y;
                        if (b.max.y > maxY) maxY = b.max.y;
                    }
                    if (minY < float.MaxValue)
                    {
                        float floorOffset = -minY;
                        doctorInst.transform.localPosition = new Vector3(0f, floorOffset, 0f);
                        boardY = (maxY + floorOffset) + 0.24f;
                    }
                    Debug.Log($"[TheDilution VR] Lowpoly_Doctor scaled to {scaleFactor:F3}x (height={targetHeightMeters:F2}m, boardY={boardY:F2}m)");
                }
                else
                {
                    doctorInst.transform.localScale = Vector3.one * 0.30f;
                    boardY = 1.98f;
                }

                // Wire BackRock Studios Doctor_AnimController (Blend Tree plays Idle at Speed = 0)
                var anim = doctorInst.GetComponent<Animator>() ?? doctorInst.AddComponent<Animator>();
                var animCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(DoctorAnimControllerPath);
                if (animCtrl != null)
                {
                    anim.runtimeAnimatorController = animCtrl;
                }
                anim.applyRootMotion = false;
                ctrl.characterAnimator = anim;
            }
            else
            {
                Debug.LogWarning($"[TheDilution VR] Doctor prefab not found at {DoctorPrefabPath}; falling back to procedural mannequin.");
                BuildProceduralAssistantFallback(root.transform, ctrl, matBezel);
                boardY = 1.98f;
            }

            // Floating Guidance Holo-Board above the Doctor (facing local +Z -> directly toward operator)
            var board = new GameObject("AssistantGuidanceBoard").transform;
            board.SetParent(root.transform, false);
            board.localPosition = new Vector3(0f, boardY, 0.06f);
            var boardBacking = TheDilutionSceneBuilder.CreateBox("BoardBacking", board, new Vector3(0f, 0f, -0.01f), new Vector3(0.88f, 0.28f, 0.015f), matBezel);
            boardBacking.AddComponent<DigitalTwinInteractable>().actionId = "assistant_guide";
            ctrl.headerText = CreateWorldText(board, "BoardHeader", "DR. ASSISTANT • CLINICAL GUIDE", new Vector3(0f, 0.075f, 0.005f), Quaternion.Euler(0f, 180f, 0f), 0.0085f, new Color(0.18f, 0.90f, 0.78f));
            ctrl.bodyText = CreateWorldText(board, "BoardBody", "Welcome to The Dilution ISO-5 Lab!\nSign in with your Job ID first.", new Vector3(0f, -0.03f, 0.005f), Quaternion.Euler(0f, 180f, 0f), 0.0072f, Color.white);

            return ctrl;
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
            root.transform.position = new Vector3(1.62f, 0.90f, -1.24f);
            root.transform.rotation = Quaternion.Euler(0f, 22f, 0f);
            var ctrl = root.AddComponent<VRRemoteControlController>();
            ctrl.dilutionController = dilutionCtrl;
            ctrl.machineController = machineCtrl;
            ctrl.authManager = authManager;
            ctrl.scaleSwitcher = scaleSwitcher;
            ctrl.benchPosition = new Vector3(1.62f, 0.90f, -1.24f);
            ctrl.walkthroughPosition = new Vector3(2.25f, 0.90f, -1.68f);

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

            // OLED status text on upper face (rotated +90 on X so TextMesh faces +Y normal cleanly!)
            ctrl.oledText = CreateWorldText(tilt, "RemoteOLED", "THE DILUTION REMOTE\nLOGIN REQ\nOP: LOCKED", new Vector3(0f, 0.035f, 0.102f), Quaternion.Euler(90f, 0f, 0f), 0.0046f, new Color(0.22f, 0.85f, 0.98f));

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
            CreateWorldText(pivot, "Lbl", label, new Vector3(0f, scale.y * 0.54f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.0052f, Color.white);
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

            auth.modeHeaderText = CreateWorldText(root.transform, "HeaderText", "VR CLEANROOM JOB ID LOGIN", new Vector3(0f, 0.295f, -0.016f), Quaternion.identity, 0.0075f, new Color(0.22f, 0.86f, 0.98f));

            // --- Keypad / Login & Register View ---
            var keypadRoot = new GameObject("AuthKeypadView");
            keypadRoot.transform.SetParent(root.transform, false);
            auth.keypadContainer = keypadRoot;

            auth.jobIdDisplayText = CreateWorldText(keypadRoot.transform, "JobIdText", "JOB ID : PHARM-001 ◄", new Vector3(-0.04f, 0.225f, -0.016f), Quaternion.identity, 0.0068f, Color.white);
            auth.pinDisplayText = CreateWorldText(keypadRoot.transform, "PinText", "PIN    : ----", new Vector3(-0.04f, 0.175f, -0.016f), Quaternion.identity, 0.0068f, new Color(0.85f, 0.92f, 0.98f));
            auth.statusFeedbackText = CreateWorldText(keypadRoot.transform, "FeedbackText", "Select prefix/digits or tap DEMO LOGIN", new Vector3(0f, 0.125f, -0.016f), Quaternion.identity, 0.0056f, new Color(0.58f, 0.84f, 0.98f));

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

            auth.activeSessionText = CreateWorldText(sessionRoot.transform, "SessionText", "AUTHORIZED OPERATOR", new Vector3(0f, 0.08f, -0.018f), Quaternion.identity, 0.0085f, new Color(0.14f, 0.94f, 0.62f));
            CreateAuthKey(sessionRoot.transform, "Btn_Logout", "SIGN OUT JOB ID", new Vector3(0f, -0.18f, -0.022f), new Vector3(0.36f, 0.085f, 0.025f), matRed, "auth:logout");
            sessionRoot.SetActive(false);

            return auth;
        }

        private static void CreateAuthKey(Transform parent, string name, string label, Vector3 pos, Vector3 scale, Material mat, string actionId)
        {
            var go = TheDilutionSceneBuilder.CreateBox(name, parent, pos, scale, mat);
            go.AddComponent<DigitalTwinInteractable>().actionId = actionId;
            // Parent text to parent directly (not scaled box) so font proportions stay crisp!
            CreateWorldText(parent, name + "_Lbl", label, new Vector3(pos.x, pos.y, pos.z - scale.z * 0.65f), Quaternion.identity, 0.0056f, Color.white);
        }

        private static TextMesh CreateWorldText(Transform parent, string name, string text, Vector3 localPos, Quaternion localRot, float charScale, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = Vector3.one * charScale;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 36;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            return tm;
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
            rigRoot.transform.position = new Vector3(0f, 0f, -2.38f);

            var cameraOffset = new GameObject("CameraOffset").transform;
            cameraOffset.SetParent(rigRoot.transform, false);

            // Stereo VR Main Camera
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(cameraOffset, false);
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.12f, 0.18f, 1f);
            cam.nearClipPlane = 0.02f; // Lets you lean VERY close inside The Dilution chamber without clipping!
            cam.farClipPlane = 40f;
            camObj.AddComponent<AudioListener>();

#if ENABLE_INPUT_SYSTEM
            var hmdDriver = camObj.AddComponent<TrackedPoseDriver>();
            hmdDriver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            hmdDriver.positionInput = new InputActionProperty(new InputAction("HMD Pos", InputActionType.Value, "<XRHMD>/centerEyePosition"));
            hmdDriver.rotationInput = new InputActionProperty(new InputAction("HMD Rot", InputActionType.Value, "<XRHMD>/centerEyeRotation"));
#endif

            // Tracked Left & Right Quest Controller Anchors + Laser Pointers
            var leftAnchor = CreateVRHandAnchor(cameraOffset, "LeftHandAnchor", isRight: false, out LineRenderer leftLaser);
            var rightAnchor = CreateVRHandAnchor(cameraOffset, "RightHandAnchor", isRight: true, out LineRenderer rightLaser);

            var rigCtrl = rigRoot.AddComponent<MetaQuestVRRigController>();
            rigCtrl.cameraOffset = cameraOffset;
            rigCtrl.vrCamera = cam;
            rigCtrl.leftHandAnchor = leftAnchor;
            rigCtrl.rightHandAnchor = rightAnchor;
            rigCtrl.leftLaser = leftLaser;
            rigCtrl.rightLaser = rightLaser;
            rigCtrl.scaleSwitcher = scaleSwitcher;
            rigCtrl.machineController = machineCtrl;
            rigCtrl.towerLightController = towerLightCtrl;
            rigCtrl.dilutionController = dilutionCtrl;
            rigCtrl.authManager = authManager;
            rigCtrl.clinicalAssistant = assistantCtrl;
            rigCtrl.remoteControl = remoteCtrl;
            rigCtrl.defaultRigPosition = new Vector3(0f, 0f, -2.38f);
            rigCtrl.boundsX = new Vector2(-6.1f, 6.1f);
            rigCtrl.boundsZ = new Vector2(-6.1f, 3.1f);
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

            // Sleek minimal Quest-style pointer handle mesh
            Material matGrip = TheDilutionSceneBuilder.GetOrCreateMaterial("VR_ControllerBody", new Color(0.14f, 0.16f, 0.20f), 0.25f, 0.55f);
            Material matRing = TheDilutionSceneBuilder.GetOrCreateMaterial("VR_ControllerAccent", new Color(0.05f, 0.78f, 0.72f), 0.15f, 0.65f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Handle", hand.transform, new Vector3(0f, -0.02f, -0.03f), new Vector3(0.032f, 0.055f, 0.032f), matGrip))
                .transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateSphere("TipAccent", hand.transform, new Vector3(0f, 0.005f, 0.025f), 0.022f, matRing));

            // Cleanroom Laser Ray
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

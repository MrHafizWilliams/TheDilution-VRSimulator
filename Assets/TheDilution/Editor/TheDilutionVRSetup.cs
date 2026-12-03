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
            chamberLight.color = new Color(0.94f, 0.98f, 1.0f);
            chamberLight.intensity = 0.52f;
            chamberLight.range = 1.45f;
            chamberLightObj.transform.position = new Vector3(0f, 1.38f, 0.12f);

            // 2. True 1:1 Human-Scale ISO-5 Pharmaceutical Cleanroom (Floor at Y = 0.00m, Workbench Top at Y = 0.88m)
            GameObject workbenchRoot = BuildVRCleanroomEnvironment();

            // 3. Complete The Dilution Machine + Official myCobot 280 Pi at 1:1 Real Lab Scale on Workbench (Y = 0.88m)
            var machineRoot = new GameObject("TheDilution_DigitalTwin");
            TheDilutionSceneBuilder.BuildCompleteMachineInScene(
                machineRoot.transform,
                out var machineCtrl,
                out var towerLightCtrl,
                out var robotCtrl
            );
            machineRoot.transform.position = new Vector3(0f, 0.88f, 0f);
            machineRoot.transform.localScale = Vector3.one;

            // 4. VR Scale Switcher (A / X button toggles 1:1 Real Lab Scale <-> 2.4x Walkthrough Scale!)
            var scaleSwitcherObj = new GameObject("VRScaleController");
            var scaleSwitcher = scaleSwitcherObj.AddComponent<VRScaleSwitcher>();
            scaleSwitcher.machineRoot = machineRoot.transform;
            scaleSwitcher.workbenchObject = workbenchRoot;
            scaleSwitcher.chamberInteriorLight = chamberLight;
            scaleSwitcher.towerHaloLight = towerLightCtrl.statusHaloLight;
            scaleSwitcher.labScale = 1.0f;
            scaleSwitcher.labMachinePosition = new Vector3(0f, 0.88f, 0f);
            scaleSwitcher.walkthroughScale = 2.40f;
            scaleSwitcher.walkthroughMachinePosition = new Vector3(0f, 0.0f, 0.45f);

            // 5. Meta Quest OpenXR Player Rig (6-DOF Head + Left/Right Controllers + Lasers + Locomotion)
            BuildMetaQuestRig(scaleSwitcher, machineCtrl, towerLightCtrl);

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

            Material matStainless = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_StainlessSteel", new Color(0.74f, 0.78f, 0.81f), 0.84f, 0.66f);
            Material matStainlessDark = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_StainlessFrame", new Color(0.54f, 0.58f, 0.62f), 0.78f, 0.52f);
            Material matBenchMat = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_ESDMat", new Color(0.10f, 0.17f, 0.25f), 0.08f, 0.32f);
            Material matWallPanel = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_CleanroomWall", new Color(0.86f, 0.90f, 0.93f), 0.04f, 0.42f);
            Material matWallAccent = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_TealStripe", new Color(0.05f, 0.56f, 0.55f), 0.08f, 0.48f);
            Material matMullion = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_AluMullion", new Color(0.68f, 0.73f, 0.77f), 0.78f, 0.58f);
            Material matFloor = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_EpoxyFloor", new Color(0.72f, 0.79f, 0.84f), 0.06f, 0.56f);
            Material matFloorSeam = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_EpoxySeam", new Color(0.56f, 0.64f, 0.71f), 0.05f, 0.35f);
            Material matCeiling = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_CeilingPanel", new Color(0.90f, 0.93f, 0.95f), 0.02f, 0.30f);
            Material matHepaGrille = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_HEPAGrille", new Color(0.64f, 0.70f, 0.74f), 0.68f, 0.42f);
            Material matWindowGlass = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("Pharma_CleanroomGlass", new Color(0.72f, 0.90f, 0.96f, 0.24f), 0.08f, 0.92f);
            Material matCorridorBack = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_CorridorDepth", new Color(0.16f, 0.30f, 0.40f), 0.05f, 0.35f);
            Material matBezel = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_MonitorBezel", new Color(0.08f, 0.11f, 0.15f), 0.35f, 0.45f);
            Material matAmberBottle = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("Pharma_AmberGlass", new Color(0.62f, 0.28f, 0.05f, 0.82f), 0.05f, 0.88f);
            Material matClearBottle = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("Pharma_ClearGlass", new Color(0.84f, 0.96f, 1.0f, 0.58f), 0.05f, 0.92f);
            Material matCapTeal = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_CapTeal", new Color(0.04f, 0.72f, 0.64f), 0.05f, 0.55f);
            Material matCapBlue = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_CapBlue", new Color(0.08f, 0.44f, 0.86f), 0.05f, 0.55f);
            Material matCapWhite = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_CapWhite", new Color(0.94f, 0.96f, 0.97f), 0.02f, 0.45f);
            Material matBin = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_SterileBin", new Color(0.14f, 0.48f, 0.68f), 0.05f, 0.38f);
            Material matLedTroffer = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("Pharma_LEDTroffer", Color.white);
            matLedTroffer.SetColor("_EmissionColor", new Color(0.92f, 0.97f, 1.0f) * 2.2f);
            EditorUtility.SetDirty(matLedTroffer);

            float ceilY = 3.60f;
            float roomMidY = ceilY * 0.5f;
            float backZ = 2.45f;
            float sideX = 5.20f;

            // --- A. Cleanroom Epoxy Floor (Y = 0.00m XR Floor Origin!) ---
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CleanroomEpoxyFloor", envRoot,
                new Vector3(0f, -0.04f, -0.8f), new Vector3(11.0f, 0.08f, 10.0f), matFloor));
            for (float gx = -4.5f; gx <= 4.5f; gx += 1.0f)
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"FloorSeamX_{gx:F1}", envRoot,
                    new Vector3(gx, 0.001f, -0.8f), new Vector3(0.012f, 0.002f, 9.5f), matFloorSeam));
            for (float gz = -4.5f; gz <= 2.5f; gz += 1.0f)
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"FloorSeamZ_{gz:F1}", envRoot,
                    new Vector3(0f, 0.001f, gz), new Vector3(10.5f, 0.002f, 0.012f), matFloorSeam));

            // --- B. True 1:1 Ergonomic Stainless Pharmaceutical Workbench (Top Surface = Y 0.88m) ---
            // Automatically toggled hidden when switching to 2.4x floor Walkthrough Scale!
            var benchRoot = new GameObject("StainlessPharmaWorkbench_1to1");
            benchRoot.transform.SetParent(envRoot, false);
            Transform bt = benchRoot.transform;

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Workbench_Top", bt, new Vector3(0f, 0.855f, 0.08f), new Vector3(2.20f, 0.05f, 1.24f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Workbench_Backsplash", bt, new Vector3(0f, 0.94f, 0.68f), new Vector3(2.20f, 0.14f, 0.03f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Workbench_ESDMat", bt, new Vector3(0f, 0.881f, 0.07f), new Vector3(0.92f, 0.003f, 0.98f), matBenchMat));

            Vector2[] legXZ = { new Vector2(-1.02f, -0.46f), new Vector2(1.02f, -0.46f), new Vector2(-1.02f, 0.62f), new Vector2(1.02f, 0.62f) };
            for (int i = 0; i < legXZ.Length; i++)
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder($"Workbench_Leg_{i + 1}", bt, new Vector3(legXZ[i].x, 0.42f, legXZ[i].y), new Vector3(0.055f, 0.42f, 0.055f), matStainlessDark));

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Workbench_LowerShelf", bt, new Vector3(0f, 0.24f, 0.08f), new Vector3(2.04f, 0.035f, 1.08f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("SterileSupplyBin_L", bt, new Vector3(-0.62f, 0.40f, 0.12f), new Vector3(0.45f, 0.28f, 0.40f), matBin));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("SterileSupplyBin_R", bt, new Vector3(0.62f, 0.40f, 0.12f), new Vector3(0.45f, 0.28f, 0.40f), matBin));

            // 1:1 Flanking Pharma Lab Props on the Workbench
            var rackRoot = new GameObject("SterileVialRack").transform;
            rackRoot.SetParent(bt, false);
            rackRoot.localPosition = new Vector3(-0.76f, 0.88f, 0.08f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("VialRack_Base", rackRoot, new Vector3(0f, 0.015f, 0f), new Vector3(0.28f, 0.03f, 0.18f), matStainlessDark));
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 4; c++)
                    TheDilutionSceneBuilder.CreatePharmaBottle(rackRoot, $"RackVial_{r}_{c}",
                        new Vector3(-0.09f + c * 0.06f, 0.03f, -0.04f + r * 0.08f), 0.032f, 0.095f, matClearBottle, ((r + c) % 2 == 0) ? matCapTeal : matCapBlue);

            var rightProps = new GameObject("DiluentReagentStation").transform;
            rightProps.SetParent(bt, false);
            rightProps.localPosition = new Vector3(0.76f, 0.88f, 0.10f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("StainlessTray", rightProps, new Vector3(0f, 0.01f, -0.15f), new Vector3(0.28f, 0.02f, 0.20f), matStainless));
            TheDilutionSceneBuilder.CreatePharmaBottle(rightProps, "DiluentCarboy_Saline", new Vector3(-0.06f, 0f, 0.16f), 0.11f, 0.24f, matClearBottle, matCapTeal);
            TheDilutionSceneBuilder.CreatePharmaBottle(rightProps, "DiluentCarboy_Buffer", new Vector3(0.10f, 0f, 0.18f), 0.10f, 0.21f, matAmberBottle, matCapWhite);

            // Angled VR Controls Guide Card standing on left-front corner of workbench
            var guideStand = new GameObject("VRControlsGuideStand").transform;
            guideStand.SetParent(bt, false);
            guideStand.localPosition = new Vector3(-0.82f, 1.04f, -0.34f);
            guideStand.localRotation = Quaternion.Euler(14f, 28f, 0f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GuideBezel", guideStand, new Vector3(0f, 0f, 0.008f), new Vector3(0.38f, 0.265f, 0.014f), matBezel));
            TheDilutionSceneBuilder.CreateEnvQuad(guideStand, "GuideFace", "vr_controls_card.png", Vector3.zero, Quaternion.identity, new Vector2(0.365f, 0.252f), 0.35f);

            // --- C. Modular ISO-5 Cleanroom Walls & Ceiling ---
            var wallsRoot = new GameObject("CleanroomWalls_VR").transform;
            wallsRoot.SetParent(envRoot, false);

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Wall_Back", wallsRoot, new Vector3(0f, roomMidY, backZ), new Vector3(10.6f, ceilY, 0.12f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Wall_Left", wallsRoot, new Vector3(-sideX, roomMidY, -1.3f), new Vector3(0.12f, ceilY, 8.8f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Wall_Right", wallsRoot, new Vector3(sideX, roomMidY, -1.3f), new Vector3(0.12f, ceilY, 8.8f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Wall_BehindPlayer", wallsRoot, new Vector3(0f, roomMidY, -5.6f), new Vector3(10.6f, ceilY, 0.12f), matWallPanel));

            // Sanitary Kickplates & Medical Teal Accent Band
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Kickplate_Back", wallsRoot, new Vector3(0f, 0.11f, backZ - 0.07f), new Vector3(10.4f, 0.22f, 0.025f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TealStripe_Back", wallsRoot, new Vector3(0f, 1.05f, backZ - 0.065f), new Vector3(10.4f, 0.09f, 0.012f), matWallAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TealStripe_Left", wallsRoot, new Vector3(-sideX + 0.065f, 1.05f, -1.3f), new Vector3(0.012f, 0.09f, 8.6f), matWallAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TealStripe_Right", wallsRoot, new Vector3(sideX - 0.065f, 1.05f, -1.3f), new Vector3(0.012f, 0.09f, 8.6f), matWallAccent));

            for (float mx = -4.5f; mx <= 4.5f; mx += 1.5f)
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"Mullion_{mx:F1}", wallsRoot, new Vector3(mx, roomMidY, backZ - 0.065f), new Vector3(0.038f, ceilY, 0.025f), matMullion));

            // Back-Left Cleanroom Observation Window
            var winRoot = new GameObject("ObservationWindow").transform;
            winRoot.SetParent(wallsRoot, false);
            winRoot.localPosition = new Vector3(-2.70f, 1.85f, backZ - 0.07f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Win_Corridor", winRoot, new Vector3(0f, 0f, 0.015f), new Vector3(2.30f, 1.35f, 0.02f), matCorridorBack));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Win_Light", winRoot, new Vector3(0f, 0.55f, 0.004f), new Vector3(2.00f, 0.06f, 0.02f), matLedTroffer));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Win_Glass", winRoot, new Vector3(0f, 0f, -0.01f), new Vector3(2.28f, 1.32f, 0.012f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Win_Top", winRoot, new Vector3(0f, 0.69f, -0.02f), new Vector3(2.42f, 0.06f, 0.05f), matMullion));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Win_Bot", winRoot, new Vector3(0f, -0.69f, -0.02f), new Vector3(2.42f, 0.06f, 0.05f), matMullion));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Win_Mid", winRoot, new Vector3(0f, 0f, -0.02f), new Vector3(0.045f, 1.36f, 0.045f), matMullion));

            // Center-Top ISO-5 Pharma Sign & Right-Back GMP Monitor
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("ISO5_SignBezel", wallsRoot, new Vector3(0f, 2.82f, backZ - 0.08f), new Vector3(2.58f, 0.66f, 0.035f), matBezel));
            TheDilutionSceneBuilder.CreateEnvQuad(wallsRoot, "ISO5_SignFace", "pharma_cleanroom_sign.png", new Vector3(0f, 2.82f, backZ - 0.102f), Quaternion.identity, new Vector2(2.50f, 0.625f), 0.28f);

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GMP_MonitorBezel", wallsRoot, new Vector3(2.45f, 1.98f, backZ - 0.08f), new Vector3(1.52f, 0.88f, 0.04f), matBezel));
            TheDilutionSceneBuilder.CreateEnvQuad(wallsRoot, "GMP_MonitorScreen", "pharma_monitor_screen.png", new Vector3(2.45f, 1.98f, backZ - 0.105f), Quaternion.identity, new Vector2(1.45f, 0.815f), 0.45f);

            // Wall Reagent Shelf below GMP Monitor
            var shelfRoot = new GameObject("PharmaReagentShelf").transform;
            shelfRoot.SetParent(wallsRoot, false);
            shelfRoot.localPosition = new Vector3(2.45f, 1.24f, backZ - 0.22f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("ShelfDeck", shelfRoot, Vector3.zero, new Vector3(1.55f, 0.03f, 0.28f), matStainless));
            for (int i = 0; i < 5; i++)
            {
                float bx = -0.56f + i * 0.28f;
                bool amber = (i % 2 == 0);
                TheDilutionSceneBuilder.CreatePharmaBottle(shelfRoot, $"WallBottle_{i + 1}", new Vector3(bx, 0.015f, 0f), 0.085f, 0.22f,
                    amber ? matAmberBottle : matClearBottle, amber ? matCapWhite : matCapTeal);
            }

            // Suspended Cleanroom Ceiling + HEPA Grilles + LED Troffers
            var ceilRoot = new GameObject("CleanroomCeiling").transform;
            ceilRoot.SetParent(envRoot, false);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CeilingSlab", ceilRoot, new Vector3(0f, ceilY, -1.3f), new Vector3(10.8f, 0.10f, 9.0f), matCeiling));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HEPA_L", ceilRoot, new Vector3(-0.75f, ceilY - 0.06f, 0.10f), new Vector3(1.25f, 0.06f, 1.25f), matHepaGrille));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HEPA_R", ceilRoot, new Vector3(0.75f, ceilY - 0.06f, 0.10f), new Vector3(1.25f, 0.06f, 1.25f), matHepaGrille));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("LED_Panel_1", ceilRoot, new Vector3(-2.6f, ceilY - 0.055f, 0.0f), new Vector3(1.6f, 0.03f, 0.38f), matLedTroffer));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("LED_Panel_2", ceilRoot, new Vector3(2.6f, ceilY - 0.055f, 0.0f), new Vector3(1.6f, 0.03f, 0.38f), matLedTroffer));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("LED_Panel_3", ceilRoot, new Vector3(0.0f, ceilY - 0.055f, -2.0f), new Vector3(2.2f, 0.03f, 0.38f), matLedTroffer));

            return benchRoot;
        }

        private static void BuildMetaQuestRig(VRScaleSwitcher scaleSwitcher, TheDilutionMachineController machineCtrl, TowerLightController towerLightCtrl)
        {
            var rigRoot = new GameObject("XR_Origin_MetaQuest");
            rigRoot.transform.position = new Vector3(0f, 0f, -1.18f);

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

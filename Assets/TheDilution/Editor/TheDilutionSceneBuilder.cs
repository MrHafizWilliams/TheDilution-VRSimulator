using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TheDilution.Editor
{
    /// <summary>
    /// One-click Unity 6.6 URP scene builder for The Dilution 4-Station Sterile Dilution
    /// Compounding Medicine Robot Workstation inside a White-and-Glass Cleanroom Enclosure:
    ///   - Center: Official Elephant Robotics myCobot 280 Pi + 6-Linkage Adaptive Gripper on pedestal
    ///   - 01. Empty Tray Area (Back-Left): Multi-tier racks with 24 empty small dosing bottles
    ///   - 02. Microdosing & Mixing Station (Front-Left): 8-Canister Rotary Carousel, Clamping Nest,
    ///         Built-in Load Cell Scale with digital LCD, Integrated Orbital Mixer & Inline Barcode Labeler
    ///   - 03. Prepared Bottle Area (Back-Right): 4-Slot Labeled Storage Grid (numbered 1..4)
    ///   - 04. Compartment Area (Front-Right): Transparent Pickup Hatch with hinged glass door & keypad
    /// </summary>
    public static class TheDilutionSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/TheDilutionDigitalTwin.unity";
        public const float MachineDisplayScale = 1.15f;
        public const float ArmScale = 1.90f;
        public const float PedestalTopY = 0.200f;
        private const string MaterialsFolder = "Assets/TheDilution/Materials";
        private const string UrdfBaseFolder = "Assets/TheDilution/URDF/mycobot_280_pi";
        private const string ObjMeshFolder = "Assets/TheDilution/URDF/Meshes_OBJ";
        private const string EnvTexturesFolder = "Assets/TheDilution/Textures/Environment";
        private const string GeneratedTexturesFolder = "Assets/TheDilution/Textures/Generated";

        private static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();

        [MenuItem("TheDilution/Build Complete Digital Twin Scene", false, 10)]
        public static void BuildCompleteSceneMenu()
        {
            BuildScene(interactiveDialog: true);
        }

        public static void BuildSceneBatch()
        {
            BuildScene(interactiveDialog: false);
        }

        public static void BuildScene(bool interactiveDialog)
        {
            ResetCacheAndFolders();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var studioFloorRenderer = BuildLightingAndStudio();

            var root = new GameObject("TheDilution_DigitalTwin");
            BuildCompleteMachineInScene(root.transform, out var machineCtrl, out var towerLightCtrl, out var robotCtrl);

            var orbitCam = BuildMainCamera(studioFloorRenderer);

            var bridgeObj = new GameObject("DigitalTwinBridge");
            var bridge = bridgeObj.AddComponent<DigitalTwinWebBridge>();
            bridge.robotArm = robotCtrl;
            bridge.towerLight = towerLightCtrl;
            bridge.machine = machineCtrl;
            bridge.orbitCamera = orbitCam;
            bridge.localSequencer = root.GetComponent<AutonomousDilutionController>();

            root.transform.localScale = Vector3.one * MachineDisplayScale;
            if (towerLightCtrl.statusHaloLight != null)
            {
                towerLightCtrl.statusHaloLight.range *= MachineDisplayScale;
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildSettingsScene(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[TheDilution] 4-Station Sterile Compounding Digital Twin Scene built -> {ScenePath}");
            if (interactiveDialog)
            {
                EditorUtility.DisplayDialog(
                    "TheDilution 4-Station Digital Twin Built",
                    $"Scene built at {ScenePath}\n\n" +
                    "• White-and-glass cleanroom enclosure + overhead HEPA hood\n" +
                    "• 01 Empty Tray | 02 Rotary Carousel, Scale, Orbital Mixer & Barcode Labeler\n" +
                    "• 03 Prepared Bottle Area (Slots 1-4) | 04 Transparent Pickup Hatch\n" +
                    "• Official myCobot 280 Pi + Adaptive Gripper centered with exact URDF IK",
                    "OK"
                );
            }
        }

        internal static void ResetCacheAndFolders()
        {
            MatCache.Clear();
            EnsureFolder(MaterialsFolder);
            EnsureFolder(GeneratedTexturesFolder);
            EnsureFolder("Assets/Scenes");
        }

        internal static void BuildCompleteMachineInScene(
            Transform parent,
            out TheDilutionMachineController machineCtrl,
            out TowerLightController towerLightCtrl,
            out MyCobot280PiController robotCtrl)
        {
            machineCtrl = parent.gameObject.AddComponent<TheDilutionMachineController>();
            BuildWorkstationEnclosureAndStations(parent, machineCtrl);

            towerLightCtrl = BuildUprightTowerLight(parent);
            machineCtrl.towerLight = towerLightCtrl;

            robotCtrl = BuildMyCobot280Pi(parent, machineCtrl);
            machineCtrl.robotArm = robotCtrl;

            // Attach 4-station autonomous state machine (off by default in WebGL so Dashboard drives it; VR remote enables it!)
            var seq = parent.gameObject.AddComponent<AutonomousDilutionController>();
            seq.robotArm = robotCtrl;
            seq.machine = machineCtrl;
            seq.towerLight = towerLightCtrl;
            seq.autoRunOnStart = false;

            robotCtrl.SetTargetAngles(new[] { 0f, 0f, 0f, 0f, 0f, -129f }, immediate: true);
            robotCtrl.SetGripperValue(100f, immediate: true);
            towerLightCtrl.SetModeFromString("auto");
            machineCtrl.SetRoofInterlock(false);
            machineCtrl.SetEmergencyStop(false);
            machineCtrl.SetEmptyBottleCount(24);
        }

        // =====================================================================
        // 1. Lighting & ISO-5 Pharmaceutical Cleanroom Lab Environment
        // =====================================================================
        private static Renderer BuildLightingAndStudio()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.86f, 0.94f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.61f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.30f, 0.36f);

            var keyObj = new GameObject("KeyLight");
            var key = keyObj.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(0.99f, 0.995f, 1.0f);
            key.intensity = 1.32f;
            key.shadows = LightShadows.Soft;
            keyObj.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            var fillObj = new GameObject("FillLight");
            var fill = fillObj.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.78f, 0.92f, 1.0f);
            fill.intensity = 0.58f;
            fill.shadows = LightShadows.None;
            fillObj.transform.rotation = Quaternion.Euler(30f, 135f, 0f);

            var chamberLightObj = new GameObject("ChamberInteriorLight");
            var chamberLight = chamberLightObj.AddComponent<Light>();
            chamberLight.type = LightType.Point;
            chamberLight.color = new Color(0.96f, 0.99f, 1.0f);
            chamberLight.intensity = 0.88f;
            chamberLight.range = 3.80f * MachineDisplayScale;
            chamberLightObj.transform.position = new Vector3(0.0f, 1.08f, 0.0f) * MachineDisplayScale;

            return BuildPharmaceuticalCleanroomEnvironment();
        }

        private static Renderer BuildPharmaceuticalCleanroomEnvironment()
        {
            var envRoot = new GameObject("PharmaceuticalCleanroomLab").transform;

            // Realistic Textured Hospital-Pharmaceutical PBR Materials
            Material matStainless = GetOrCreateTiledUrpMaterial("Pharma_StainlessSteel", $"{EnvTexturesFolder}/brushed_stainless_steel.png", new Color(0.88f, 0.91f, 0.93f), 0.78f, 0.64f, new Vector2(3f, 2f));
            Material matStainlessDark = GetOrCreateMaterial("Pharma_StainlessFrame", new Color(0.56f, 0.61f, 0.66f), 0.78f, 0.54f);
            Material matIslandBody = GetOrCreateMaterial("Pharma_IslandWhite", new Color(0.94f, 0.96f, 0.98f), 0.05f, 0.48f);
            Material matBenchMat = GetOrCreateMaterial("Pharma_ESDMat", new Color(0.11f, 0.19f, 0.27f), 0.08f, 0.34f);
            Material matWallPanel = GetOrCreateTiledUrpMaterial("Pharma_CleanroomWall", $"{EnvTexturesFolder}/hospital_wall_cladding.png", Color.white, 0.04f, 0.42f, new Vector2(5f, 2f));
            Material matWallAccent = GetOrCreateMaterial("Pharma_TealStripe", new Color(0.05f, 0.54f, 0.54f), 0.08f, 0.48f);
            Material matMullion = GetOrCreateMaterial("Pharma_AluMullion", new Color(0.72f, 0.77f, 0.81f), 0.76f, 0.60f);
            Material matFloor = GetOrCreateTiledUrpMaterial("Pharma_EpoxyFloor", $"{EnvTexturesFolder}/hospital_floor_terrazzo.png", Color.white, 0.06f, 0.56f, new Vector2(6f, 5f));
            Material matCeiling = GetOrCreateMaterial("Pharma_CeilingPanel", new Color(0.92f, 0.95f, 0.97f), 0.02f, 0.32f);
            Material matHepaGrille = GetOrCreateTiledUrpMaterial("Pharma_HEPAGrille", $"{EnvTexturesFolder}/hepa_perforated_grille.png", Color.white, 0.62f, 0.46f, new Vector2(2f, 2f));
            Material matWindowGlass = GetOrCreateTransparentMaterial("Pharma_CleanroomGlass", new Color(0.78f, 0.94f, 0.99f, 0.16f), 0.08f, 0.95f);
            Material matBezel = GetOrCreateMaterial("Pharma_MonitorBezel", new Color(0.08f, 0.11f, 0.15f), 0.35f, 0.48f);
            Material matAmberBottle = GetOrCreateTransparentMaterial("Pharma_AmberGlass", new Color(0.62f, 0.28f, 0.05f, 0.84f), 0.05f, 0.88f);
            Material matClearBottle = GetOrCreateTransparentMaterial("Pharma_ClearGlass", new Color(0.84f, 0.96f, 1.0f, 0.58f), 0.05f, 0.92f);
            Material matCapTeal = GetOrCreateMaterial("Pharma_CapTeal", new Color(0.04f, 0.72f, 0.64f), 0.05f, 0.55f);
            Material matCapBlue = GetOrCreateMaterial("Pharma_CapBlue", new Color(0.08f, 0.44f, 0.86f), 0.05f, 0.55f);
            Material matCapWhite = GetOrCreateMaterial("Pharma_CapWhite", new Color(0.94f, 0.96f, 0.97f), 0.02f, 0.45f);
            Material matBin = GetOrCreateMaterial("Pharma_SterileBin", new Color(0.10f, 0.46f, 0.64f), 0.05f, 0.40f);
            Material matLedTroffer = GetOrCreateEmissiveMaterial("Pharma_LEDTroffer", Color.white);
            matLedTroffer.SetColor("_EmissionColor", new Color(0.94f, 0.98f, 1.0f) * 2.1f);
            EditorUtility.SetDirty(matLedTroffer);

            float floorY = -1.25f, ceilY = 4.60f;
            float roomH = ceilY - floorY, roomMidY = (ceilY + floorY) * 0.5f;

            // --- A. Architectural Hospital Pharmacy Equipment Island Base (Clean, Zero Clutter!) ---
            var benchRoot = new GameObject("StainlessPharmaWorkbench").transform;
            benchRoot.SetParent(envRoot, false);
            float benchW = 4.40f, benchD = 3.20f;
            DestroyCollider(CreateBox("Workbench_Top", benchRoot, new Vector3(0f, -0.045f, 0f), new Vector3(benchW, 0.09f, benchD), matStainless));
            DestroyCollider(CreateBox("Workbench_TrimBand", benchRoot, new Vector3(0f, -0.11f, 0f), new Vector3(benchW - 0.08f, 0.04f, benchD - 0.08f), matWallAccent));
            DestroyCollider(CreateBox("Workbench_CabinetBody", benchRoot, new Vector3(0f, -0.64f, 0f), new Vector3(benchW - 0.14f, 1.02f, benchD - 0.14f), matIslandBody));
            DestroyCollider(CreateBox("Workbench_ToeKick", benchRoot, new Vector3(0f, -1.20f, 0f), new Vector3(benchW - 0.28f, 0.10f, benchD - 0.28f), matStainlessDark));
            DestroyCollider(CreateBox("Workbench_ESDMat", benchRoot, new Vector3(0f, -0.001f, 0f), new Vector3(2.38f * MachineDisplayScale, 0.004f, 2.18f * MachineDisplayScale), matBenchMat));
            // Flush brushed cabinet drawer reveals on front face
            for (int c = -1; c <= 1; c++)
            {
                DestroyCollider(CreateBox($"IslandDoor_{c + 2}", benchRoot, new Vector3(c * 1.28f, -0.64f, -(benchD - 0.12f) * 0.5f), new Vector3(1.16f, 0.86f, 0.02f), matStainless));
                DestroyCollider(CreateBox($"IslandHandle_{c + 2}", benchRoot, new Vector3(c * 1.28f, -0.32f, -(benchD - 0.08f) * 0.5f), new Vector3(0.32f, 0.024f, 0.028f), matStainlessDark));
            }

            // --- B. Seamless Hospital Terrazzo Floor ---
            var floorObj = CreateBox("CleanroomEpoxyFloor", envRoot, new Vector3(0f, floorY - 0.04f, 0.2f), new Vector3(18.0f, 0.08f, 16.0f), matFloor);
            DestroyCollider(floorObj);
            // Crisp cleanroom island safety perimeter outline on floor
            DestroyCollider(CreateBox("SafetyLine_F", envRoot, new Vector3(0f, floorY + 0.003f, -2.15f), new Vector3(5.40f, 0.004f, 0.04f), matWallAccent));
            DestroyCollider(CreateBox("SafetyLine_B", envRoot, new Vector3(0f, floorY + 0.003f,  2.15f), new Vector3(5.40f, 0.004f, 0.04f), matWallAccent));
            DestroyCollider(CreateBox("SafetyLine_L", envRoot, new Vector3(-2.70f, floorY + 0.003f, 0f), new Vector3(0.04f, 0.004f, 4.34f), matWallAccent));
            DestroyCollider(CreateBox("SafetyLine_R", envRoot, new Vector3( 2.70f, floorY + 0.003f, 0f), new Vector3(0.04f, 0.004f, 4.34f), matWallAccent));

            // --- C. Grand Modular Hospital Pharmacy Cleanroom Walls (16.4m x 13.8m) ---
            var wallsRoot = new GameObject("CleanroomModularWalls").transform;
            wallsRoot.SetParent(envRoot, false);
            float backZ = 4.25f, sideX = 8.20f;
            DestroyCollider(CreateBox("Wall_Back", wallsRoot, new Vector3(0f, roomMidY, backZ), new Vector3(16.6f, roomH, 0.16f), matWallPanel));
            DestroyCollider(CreateBox("Wall_Left", wallsRoot, new Vector3(-sideX, roomMidY, -1.6f), new Vector3(0.16f, roomH, 14.0f), matWallPanel));
            DestroyCollider(CreateBox("Wall_Right", wallsRoot, new Vector3(sideX, roomMidY, -1.6f), new Vector3(0.16f, roomH, 14.0f), matWallPanel));
            DestroyCollider(CreateBox("Wall_RearCameraSide", wallsRoot, new Vector3(0f, roomMidY, -8.4f), new Vector3(16.6f, roomH, 0.16f), matWallPanel));

            // Sanitary Stainless Cove Kickplates & Hospital Teal Architectural Dado Stripe
            DestroyCollider(CreateBox("Kickplate_Back", wallsRoot, new Vector3(0f, floorY + 0.12f, backZ - 0.09f), new Vector3(16.4f, 0.24f, 0.025f), matStainlessDark));
            DestroyCollider(CreateBox("TealStripe_Back", wallsRoot, new Vector3(0f, 0.28f, backZ - 0.085f), new Vector3(16.4f, 0.14f, 0.016f), matWallAccent));
            DestroyCollider(CreateBox("TealStripe_Left", wallsRoot, new Vector3(-sideX + 0.085f, 0.28f, -1.6f), new Vector3(0.016f, 0.14f, 13.8f), matWallAccent));
            DestroyCollider(CreateBox("TealStripe_Right", wallsRoot, new Vector3(sideX - 0.085f, 0.28f, -1.6f), new Vector3(0.016f, 0.14f, 13.8f), matWallAccent));
            for (float mx = -7.5f; mx <= 7.5f; mx += 1.5f)
                DestroyCollider(CreateBox($"Mullion_Back_{mx:F1}", wallsRoot, new Vector3(mx, roomMidY, backZ - 0.085f), new Vector3(0.042f, roomH, 0.028f), matMullion));

            // Back-Left: Large Photorealistic Hospital Corridor Observation Window (3.80m x 2.15m!)
            var winRoot = new GameObject("HospitalObservationWindow").transform;
            winRoot.SetParent(wallsRoot, false);
            winRoot.localPosition = new Vector3(-3.85f, 1.48f, backZ - 0.09f);
            DestroyCollider(CreateBox("Win_FrameOuter", winRoot, new Vector3(0f, 0f, 0.02f), new Vector3(3.98f, 2.30f, 0.06f), matMullion));
            CreateEnvQuad(winRoot, "Win_HospitalCorridorView", "hospital_corridor_window.png", new Vector3(0f, 0f, -0.015f), Quaternion.identity, new Vector2(3.82f, 2.14f), 0.42f);
            DestroyCollider(CreateBox("Win_GlassPane", winRoot, new Vector3(0f, 0f, -0.032f), new Vector3(3.82f, 2.14f, 0.012f), matWindowGlass));
            DestroyCollider(CreateBox("Win_Sill", winRoot, new Vector3(0f, -1.16f, -0.04f), new Vector3(4.06f, 0.08f, 0.14f), matStainless));

            // Center-Top: Backlit Hospital Sterile Compounding Pharmacy Header Plaque
            DestroyCollider(CreateBox("ISO5_SignFrame", wallsRoot, new Vector3(0f, 3.42f, backZ - 0.10f), new Vector3(4.28f, 1.08f, 0.05f), matBezel));
            CreateEnvQuad(wallsRoot, "ISO5_SignFace", "hospital_pharmacy_wall_sign.png", new Vector3(0f, 3.42f, backZ - 0.130f), Quaternion.identity, new Vector2(4.18f, 1.045f), 0.38f);

            // Back-Right: Large Clinical Pharmacy EHR & Cleanroom Telemetry Monitor + Clean Wall Cabinet
            DestroyCollider(CreateBox("GMP_MonitorBezel", wallsRoot, new Vector3(3.85f, 1.72f, backZ - 0.10f), new Vector3(2.86f, 1.62f, 0.06f), matBezel));
            CreateEnvQuad(wallsRoot, "GMP_MonitorScreen", "hospital_ehr_telemetry_screen.png", new Vector3(3.85f, 1.72f, backZ - 0.136f), Quaternion.identity, new Vector2(2.74f, 1.54f), 0.48f);
            // Tidy Back-Right Pharmaceutical Reagent Counter under EHR Monitor
            var backRightCredenza = new GameObject("HospitalPharmacyCredenza").transform;
            backRightCredenza.SetParent(wallsRoot, false);
            backRightCredenza.localPosition = new Vector3(3.85f, floorY, backZ - 0.48f);
            DestroyCollider(CreateBox("Credenza_Body", backRightCredenza, new Vector3(0f, 0.46f, 0f), new Vector3(3.10f, 0.92f, 0.72f), matIslandBody));
            DestroyCollider(CreateBox("Credenza_Top", backRightCredenza, new Vector3(0f, 0.94f, 0f), new Vector3(3.16f, 0.05f, 0.78f), matStainless));
            for (int b = 0; b < 6; b++)
            {
                bool amber = (b % 2 == 0);
                CreatePharmaBottle(backRightCredenza, $"CredenzaVial_{b + 1}", new Vector3(-1.05f + b * 0.42f, 0.965f, 0.08f), 0.12f, 0.30f, amber ? matAmberBottle : matClearBottle, amber ? matCapWhite : matCapTeal);
            }

            // Left Perimeter Wall: Clean Hospital Pharmaceutical Cold-Chain Refrigerator (4°C)
            var fridge = new GameObject("HospitalColdChainFridge").transform;
            fridge.SetParent(wallsRoot, false);
            fridge.localPosition = new Vector3(-sideX + 0.56f, floorY, 1.65f);
            fridge.localRotation = Quaternion.Euler(0f, 90f, 0f);
            DestroyCollider(CreateBox("Fridge_Body", fridge, new Vector3(0f, 1.24f, 0f), new Vector3(1.24f, 2.48f, 0.92f), matIslandBody));
            DestroyCollider(CreateBox("Fridge_Header", fridge, new Vector3(0f, 2.28f, 0.47f), new Vector3(1.16f, 0.28f, 0.03f), matBezel));
            CreateWorldText(fridge, "Fridge_Temp", "PHARMA FRIDGE  4.0°C", new Vector3(0f, 2.28f, 0.49f), Quaternion.Euler(0f, 180f, 0f), 0.010f, new Color(0.14f, 0.92f, 0.85f));
            DestroyCollider(CreateBox("Fridge_Glass", fridge, new Vector3(0f, 1.15f, 0.465f), new Vector3(1.04f, 1.78f, 0.02f), matWindowGlass));
            DestroyCollider(CreateBox("Fridge_Handle", fridge, new Vector3(0.45f, 1.25f, 0.495f), new Vector3(0.035f, 0.52f, 0.045f), matStainlessDark));
            for (int s = 0; s < 4; s++)
            {
                float sy = 0.46f + s * 0.42f;
                DestroyCollider(CreateBox($"Fridge_Shelf_{s}", fridge, new Vector3(0f, sy, 0.04f), new Vector3(1.02f, 0.025f, 0.72f), matStainless));
                for (int b = 0; b < 4; b++)
                    CreatePharmaBottle(fridge, $"ColdVial_{s}_{b}", new Vector3(-0.34f + b * 0.22f, sy + 0.015f, 0.16f), 0.09f, 0.22f, ((s + b) % 2 == 0) ? matAmberBottle : matClearBottle, (b % 2 == 0) ? matCapTeal : matCapBlue);
            }

            // Right Perimeter Wall: USP <797> Sterile Protocol Wall Placard & Clean Supply Cabinet
            DestroyCollider(CreateBox("USP_PlacardBezel", wallsRoot, new Vector3(sideX - 0.10f, 1.55f, 1.10f), new Vector3(0.04f, 1.88f, 1.40f), matMullion));
            CreateEnvQuad(wallsRoot, "USP_PlacardFace", "hospital_poster_usp797.png", new Vector3(sideX - 0.125f, 1.55f, 1.10f), Quaternion.Euler(0f, 90f, 0f), new Vector2(1.34f, 1.80f), 0.18f);

            // --- D. Clean Suspended Cleanroom Ceiling + Perforated HEPA Arrays + Daylight LED Troffers ---
            var ceilRoot = new GameObject("CleanroomCeilingHEPA").transform;
            ceilRoot.SetParent(envRoot, false);
            DestroyCollider(CreateBox("Ceiling_Slab", ceilRoot, new Vector3(0f, ceilY, -1.6f), new Vector3(16.8f, 0.12f, 14.2f), matCeiling));
            DestroyCollider(CreateBox("HEPA_Unit_L", ceilRoot, new Vector3(-1.15f, ceilY - 0.08f, 0.15f), new Vector3(1.85f, 0.08f, 1.85f), matHepaGrille));
            DestroyCollider(CreateBox("HEPA_Unit_R", ceilRoot, new Vector3( 1.15f, ceilY - 0.08f, 0.15f), new Vector3(1.85f, 0.08f, 1.85f), matHepaGrille));
            DestroyCollider(CreateBox("LED_1", ceilRoot, new Vector3(-4.2f, ceilY - 0.07f, 0.2f), new Vector3(2.8f, 0.04f, 0.55f), matLedTroffer));
            DestroyCollider(CreateBox("LED_2", ceilRoot, new Vector3( 4.2f, ceilY - 0.07f, 0.2f), new Vector3(2.8f, 0.04f, 0.55f), matLedTroffer));
            DestroyCollider(CreateBox("LED_3", ceilRoot, new Vector3( 0.0f, ceilY - 0.07f, 2.8f), new Vector3(3.6f, 0.04f, 0.50f), matLedTroffer));

            return floorObj.GetComponent<Renderer>();
        }

        // =====================================================================
        // 2. SPACIOUS White-and-Glass 4-Station Sterile Dilution Compounding Workstation
        //    1.44m W x 1.32m D x 0.86m H with generous open deck around Central 6-Axis Robot
        //    (Exact Scaled URDF IK Coordinates: ArmScale = 1.45, Z_unity = -Z_three)
        // =====================================================================
        private static Vector3 IkPosUnity(float x0, float y0, float zThree0)
        {
            return new Vector3(x0 * ArmScale, PedestalTopY + (y0 - 0.120f) * ArmScale, -zThree0 * ArmScale);
        }

        private static void BuildWorkstationEnclosureAndStations(Transform parent, TheDilutionMachineController ctrl)
        {
            var encRoot = new GameObject("SterileCompoundingWorkstation").transform;
            encRoot.SetParent(parent, false);

            Material matWhite = GetOrCreateMaterial("WS_EnclosureWhite", new Color(0.97f, 0.98f, 0.99f), 0.04f, 0.56f);
            Material matTrim = GetOrCreateMaterial("WS_EnclosureTrim", new Color(0.84f, 0.88f, 0.92f), 0.38f, 0.56f);
            Material matDeck = GetOrCreateTiledUrpMaterial("WS_SterileDeck", $"{EnvTexturesFolder}/sterile_deck_corian.png", Color.white, 0.05f, 0.48f, new Vector2(3f, 3f));
            Material matZonePad = GetOrCreateMaterial("WS_ZoneDeckPad", new Color(0.85f, 0.89f, 0.93f), 0.06f, 0.44f);
            Material matCenterRing = GetOrCreateEmissiveMaterial("WS_CenterRobotRing", new Color(0.05f, 0.58f, 0.56f));
            matCenterRing.SetColor("_EmissionColor", new Color(0.04f, 0.45f, 0.44f));
            EditorUtility.SetDirty(matCenterRing);
            Material matPedestal = GetOrCreateMaterial("WS_RobotPedestal", new Color(0.95f, 0.97f, 0.99f), 0.05f, 0.54f);
            Material matGlass = GetOrCreateTransparentMaterial("WS_ClearGlass", new Color(0.86f, 0.96f, 1.0f, 0.13f), 0.05f, 0.95f);
            Material matHatchGlass = GetOrCreateTransparentMaterial("WS_HatchGlass", new Color(0.81f, 0.97f, 1.0f, 0.22f), 0.08f, 0.95f);
            Material matChrome = GetOrCreateMaterial("BrushedChrome", new Color(0.86f, 0.89f, 0.92f), 0.90f, 0.84f);
            Material matStainless = GetOrCreateTiledUrpMaterial("WS_Stainless", $"{EnvTexturesFolder}/brushed_stainless_steel.png", new Color(0.88f, 0.91f, 0.93f), 0.78f, 0.66f, new Vector2(2f, 2f));
            Material matDarkMetal = GetOrCreateMaterial("DarkHardwareMetal", new Color(0.13f, 0.16f, 0.21f), 0.60f, 0.48f);
            Material matCable = GetOrCreateMaterial("WS_UmbilicalCable", new Color(0.10f, 0.13f, 0.17f), 0.18f, 0.34f);
            Material matBezel = GetOrCreateMaterial("Pharma_MonitorBezel", new Color(0.07f, 0.10f, 0.14f), 0.35f, 0.48f);
            Material matYellow = GetOrCreateMaterial("SafetyYellow", new Color(0.96f, 0.78f, 0.06f), 0.08f, 0.55f);
            Material matRedBtn = GetOrCreateMaterial("EmergencyRed", new Color(0.86f, 0.10f, 0.10f), 0.06f, 0.62f);
            Material matHepa = GetOrCreateTiledUrpMaterial("WS_HEPAGrille", $"{EnvTexturesFolder}/hepa_perforated_grille.png", Color.white, 0.60f, 0.46f, new Vector2(2f, 1f));
            Material matLabelPaper = GetOrCreateMaterial("WS_LabelRoll", new Color(0.99f, 0.99f, 0.99f), 0.0f, 0.35f);
            Material matBarcode = GetOrCreateBarcodeMaterial();
            Material matVialGlass = GetOrCreateTransparentMaterial("MedicineVialGlass", new Color(0.88f, 0.97f, 1.0f, 0.56f), 0.05f, 0.92f);
            Material matVialFluid = GetOrCreateEmissiveMaterial("WS_VialFluid", new Color(0.14f, 0.74f, 0.96f));
            Material matVialCap = GetOrCreateMaterial("WS_VialCapWhite", new Color(0.95f, 0.97f, 0.98f), 0.04f, 0.55f);

            // --- A. GRAND White-and-Glass Sterile Isolator Enclosure (2.24m W x 2.04m D x 1.18m H) ---
            // Wide, uncluttered sterile corridors separating the centered 6-axis robot from all 4 corner sections!
            float W = 2.24f, D = 2.04f, H = 1.18f;
            float xL = -W * 0.5f, xR = W * 0.5f;   // -1.12 .. +1.12
            float zF = -D * 0.5f, zB = D * 0.5f;   // Unity: Front = -1.02, Back = +1.02
            float yBase = 0.04f, yRoof = 1.22f, postW = 0.050f;

            // 4 Heavy-Duty Leveling Feet
            Vector2[] feet = { new Vector2(xL + 0.09f, zF + 0.09f), new Vector2(xR - 0.09f, zF + 0.09f), new Vector2(xL + 0.09f, zB - 0.09f), new Vector2(xR - 0.09f, zB - 0.09f) };
            for (int i = 0; i < feet.Length; i++)
                DestroyCollider(CreateCylinder($"Foot_{i + 1}", encRoot, new Vector3(feet[i].x, 0.020f, feet[i].y), new Vector3(0.085f, 0.020f, 0.085f), matDarkMetal));

            // Structural White Base Plinth & Corian Sterile Interior Deck (Top Y = 0.085m)
            DestroyCollider(CreateBox("BasePlinth", encRoot, new Vector3(0f, 0.060f, 0f), new Vector3(W, 0.042f, D), matWhite));
            DestroyCollider(CreateBox("SterileDeck", encRoot, new Vector3(0f, 0.082f, 0f), new Vector3(W - 0.08f, 0.008f, D - 0.08f), matDeck));

            // 4 Clean Flush Corner Zone Mats (generously spaced far from central robot!) + Teal Robot Safety Ring
            DestroyCollider(CreateBox("ZoneMat_01_EmptyTray",   encRoot, new Vector3(-0.62f, 0.087f,  0.56f), new Vector3(0.82f, 0.002f, 0.72f), matZonePad));
            DestroyCollider(CreateBox("ZoneMat_02_Microdosing", encRoot, new Vector3(-0.56f, 0.087f, -0.52f), new Vector3(0.92f, 0.002f, 0.78f), matZonePad));
            DestroyCollider(CreateBox("ZoneMat_03_Prepared",    encRoot, new Vector3( 0.62f, 0.087f,  0.56f), new Vector3(0.80f, 0.002f, 0.72f), matZonePad));
            DestroyCollider(CreateBox("ZoneMat_04_Compartment", encRoot, new Vector3( 0.62f, 0.087f, -0.54f), new Vector3(0.80f, 0.002f, 0.74f), matZonePad));
            DestroyCollider(CreateCylinder("CenterRobotSafetyRing",  encRoot, new Vector3(0f, 0.0872f, 0f), new Vector3(0.45f, 0.0012f, 0.45f), matCenterRing));
            DestroyCollider(CreateCylinder("CenterRobotSafetyInner", encRoot, new Vector3(0f, 0.0878f, 0f), new Vector3(0.42f, 0.0014f, 0.42f), matDeck));

            // 4 Vertical Corner Posts + Perimeter White Structural Frame Rails
            Vector2[] posts = { new Vector2(xL + postW / 2, zF + postW / 2), new Vector2(xR - postW / 2, zF + postW / 2), new Vector2(xL + postW / 2, zB - postW / 2), new Vector2(xR - postW / 2, zB - postW / 2) };
            for (int i = 0; i < posts.Length; i++)
                DestroyCollider(CreateBox($"CornerPost_{i + 1}", encRoot, new Vector3(posts[i].x, yBase + H / 2, posts[i].y), new Vector3(postW, H, postW), matWhite));

            DestroyCollider(CreateBox("TopRail_Front", encRoot, new Vector3(0f, yRoof - postW / 2, zF + postW / 2), new Vector3(W, postW, postW), matWhite));
            DestroyCollider(CreateBox("TopRail_Back",  encRoot, new Vector3(0f, yRoof - postW / 2, zB - postW / 2), new Vector3(W, postW, postW), matWhite));
            DestroyCollider(CreateBox("TopRail_Left",  encRoot, new Vector3(xL + postW / 2, yRoof - postW / 2, 0f), new Vector3(postW, postW, D), matWhite));
            DestroyCollider(CreateBox("TopRail_Right", encRoot, new Vector3(xR - postW / 2, yRoof - postW / 2, 0f), new Vector3(postW, postW, D), matWhite));

            DestroyCollider(CreateBox("Sill_Front", encRoot, new Vector3(0f, yBase + 0.044f, zF + postW / 2), new Vector3(W, 0.088f, postW), matWhite));
            DestroyCollider(CreateBox("Sill_Back",  encRoot, new Vector3(0f, yBase + 0.044f, zB - postW / 2), new Vector3(W, 0.088f, postW), matWhite));
            DestroyCollider(CreateBox("Sill_Left",  encRoot, new Vector3(xL + postW / 2, yBase + 0.044f, 0f), new Vector3(postW, 0.088f, D), matWhite));
            DestroyCollider(CreateBox("Sill_Right", encRoot, new Vector3(xR - postW / 2, yBase + 0.044f, 0f), new Vector3(postW, 0.088f, D), matWhite));

            // Slim Architectural Mullions (clean vertical glass dividers)
            DestroyCollider(CreateBox("Mullion_Back",  encRoot, new Vector3(0f, yBase + H / 2, zB - 0.022f), new Vector3(0.026f, H - 0.08f, 0.026f), matTrim));
            DestroyCollider(CreateBox("Mullion_Left",  encRoot, new Vector3(xL + 0.022f, yBase + H / 2, 0f), new Vector3(0.026f, H - 0.08f, 0.026f), matTrim));
            DestroyCollider(CreateBox("Mullion_Right", encRoot, new Vector3(xR - 0.022f, yBase + H / 2, 0f), new Vector3(0.026f, H - 0.08f, 0.026f), matTrim));

            // Ultra-Clear Laminated Safety Glass Panels on all 4 sides + Roof
            DestroyCollider(CreateBox("Glass_Back",  encRoot, new Vector3(0f, yBase + H / 2 + 0.02f, zB - 0.022f), new Vector3(W - 0.10f, H - 0.14f, 0.008f), matGlass));
            DestroyCollider(CreateBox("Glass_Front", encRoot, new Vector3(0f, yBase + H / 2 + 0.02f, zF + 0.022f), new Vector3(W - 0.10f, H - 0.14f, 0.008f), matGlass));
            DestroyCollider(CreateBox("Glass_Left",  encRoot, new Vector3(xL + 0.022f, yBase + H / 2 + 0.02f, 0f), new Vector3(0.008f, H - 0.14f, D - 0.10f), matGlass));
            DestroyCollider(CreateBox("Glass_Right", encRoot, new Vector3(xR - 0.022f, yBase + H / 2 + 0.02f, 0f), new Vector3(0.008f, H - 0.14f, D - 0.10f), matGlass));
            DestroyCollider(CreateBox("Glass_Roof",  encRoot, new Vector3(0f, yRoof - 0.020f, 0f), new Vector3(W - 0.10f, 0.008f, D - 0.10f), matGlass));

            // --- B. Sculpted Overhead HEPA Laminar Flow Filtration Canopy + Live Status Display ---
            var hepaRoot = new GameObject("OverheadHEPAUnit").transform;
            hepaRoot.SetParent(encRoot, false);
            hepaRoot.localPosition = new Vector3(0f, yRoof + 0.090f, 0.42f);
            DestroyCollider(CreateBox("HEPA_Housing", hepaRoot, Vector3.zero, new Vector3(0.92f, 0.165f, 0.54f), matWhite));
            DestroyCollider(CreateBox("HEPA_Intake",  hepaRoot, new Vector3(0f, 0.086f, 0f), new Vector3(0.76f, 0.018f, 0.38f), matHepa));
            DestroyCollider(CreateBox("HEPA_DisplayBezel", hepaRoot, new Vector3(0f, 0f, -0.274f), new Vector3(0.82f, 0.140f, 0.014f), matBezel));
            ctrl.hepaStatusHeader = CreateWorldText(hepaRoot, "HEPA_Header", "WORKSTATION READY", new Vector3(0f, 0.028f, -0.285f), Quaternion.identity, 0.0086f, new Color(0.22f, 0.85f, 0.98f));
            ctrl.hepaStatusDetail = CreateWorldText(hepaRoot, "HEPA_Detail", "4-Station Sterile Dilution System", new Vector3(0f, -0.026f, -0.285f), Quaternion.identity, 0.0056f, new Color(0.86f, 0.92f, 0.97f));

            // --- C. Central White Robotic Arm Pedestal (Exact Center X=0, Z=0, Top Y=0.200m) + Clean Rear Conduit ---
            DestroyCollider(CreateBox("RobotPedestal_Body", encRoot, new Vector3(0f, 0.144f, 0f), new Vector3(0.265f, 0.112f, 0.265f), matPedestal));
            DestroyCollider(CreateBox("RobotPedestal_Base", encRoot, new Vector3(0f, 0.094f, 0f), new Vector3(0.295f, 0.014f, 0.295f), matTrim));
            DestroyCollider(CreateBox("RobotPedestal_Collar", encRoot, new Vector3(0f, 0.198f, 0f), new Vector3(0.275f, 0.006f, 0.275f), matStainless));
            DestroyCollider(CreateBox("UmbilicalChase", encRoot, new Vector3(0f, 0.096f, 0.54f), new Vector3(0.056f, 0.016f, 0.82f), matCable));

            // --- D. Razor-Thin Flush Workflow Route Inlays (Minimalist when idle, glowing when active!) ---
            ctrl.routeEmptyToDispense = CreateFloorRouteStrip(encRoot, "Route_EmptyToDispense", new Vector3(-0.62f, 0.0885f,  0.02f), new Vector3(0.014f, 0.002f, 0.34f), 0f,  new Color(0.13f, 0.83f, 0.93f));
            ctrl.routeToStorage       = CreateFloorRouteStrip(encRoot, "Route_ToStorage",       new Vector3( 0.00f, 0.0885f,  0.02f), new Vector3(0.46f, 0.002f, 0.014f), 42f, new Color(0.96f, 0.62f, 0.05f));
            ctrl.routeDirectHatch     = CreateFloorRouteStrip(encRoot, "Route_DirectHatch",     new Vector3( 0.00f, 0.0885f, -0.54f), new Vector3(0.38f, 0.002f, 0.014f), 0f,  new Color(0.06f, 0.73f, 0.51f));
            ctrl.routeOnDemand        = CreateFloorRouteStrip(encRoot, "Route_OnDemandPickup",  new Vector3( 0.62f, 0.0885f,  0.02f), new Vector3(0.014f, 0.002f, 0.34f), 0f,  new Color(0.22f, 0.74f, 0.97f));

            // --- E. Clickable Front Emergency Stop Mushroom Button ---
            var estopRoot = new GameObject("EmergencyStopAssembly").transform;
            estopRoot.SetParent(encRoot, false);
            estopRoot.localPosition = new Vector3(0f, 0.105f, zF - 0.044f);
            estopRoot.gameObject.AddComponent<DigitalTwinInteractable>().actionId = "estop";
            CreateBox("EStop_Box", estopRoot, new Vector3(0f, -0.016f, 0f), new Vector3(0.115f, 0.068f, 0.088f), matWhite);
            DestroyCollider(CreateCylinder("EStop_YellowRing", estopRoot, new Vector3(0f, 0.022f, 0f), new Vector3(0.072f, 0.006f, 0.072f), matYellow));
            var eCap = CreateCylinder("EStop_MushroomCap", estopRoot, new Vector3(0f, 0.040f, 0f), new Vector3(0.052f, 0.012f, 0.052f), matRedBtn);
            ctrl.eStopCapTransform = eCap.transform;
            ctrl.eStopReleasedLocalY = 0.040f;
            ctrl.eStopPressedLocalY = 0.028f;

            // =================================================================
            // STATION 01: EMPTY TRAY AREA (Far Back-Left Corner: X < 0, Z > 0)
            //   Wide separation from central robot! Exact IK Pickup: (-0.352, 0.305, +0.333)
            // =================================================================
            var s01 = new GameObject("Station01_EmptyTrayArea").transform;
            s01.SetParent(encRoot, false);
            DestroyCollider(CreateBox("EmptyTrayShelf",     s01, new Vector3(-0.68f, 0.165f, 0.60f), new Vector3(0.64f, 0.156f, 0.50f), matWhite));
            DestroyCollider(CreateBox("EmptyTrayShelfTrim", s01, new Vector3(-0.68f, 0.246f, 0.60f), new Vector3(0.65f, 0.010f, 0.51f), matStainless));

            // Clean staging bridge extending neatly inward to exact IK pickup bottle
            Vector3 emptyPickupPos = IkPosUnity(-0.185f, 0.175f, -0.175f); // (-0.352, 0.305, +0.333)
            float pickupPedH = (emptyPickupPos.y - 0.086f) - 0.052f;
            DestroyCollider(CreateCylinder("PickupStagingPedestal", s01, new Vector3(emptyPickupPos.x, 0.086f + pickupPedH * 0.5f, emptyPickupPos.z), new Vector3(0.115f, pickupPedH * 0.5f, 0.115f), matWhite));
            DestroyCollider(CreateCylinder("PickupStagingRing",     s01, new Vector3(emptyPickupPos.x, 0.086f + pickupPedH + 0.004f, emptyPickupPos.z), new Vector3(0.095f, 0.004f, 0.095f), matStainless));

            ctrl.emptyRackBottles = new GameObject[24];
            int ebIdx = 0;
            for (int rack = 0; rack < 2; rack++)
            {
                float rx = -0.80f + rack * 0.245f;
                float rz = 0.61f;
                DestroyCollider(CreateBox($"BottleRackBase_{rack}", s01, new Vector3(rx, 0.256f, rz), new Vector3(0.215f, 0.010f, 0.37f), matStainless));
                DestroyCollider(CreateBox($"RackRailF_{rack}", s01, new Vector3(rx, 0.322f, rz - 0.180f), new Vector3(0.215f, 0.006f, 0.006f), matChrome));
                DestroyCollider(CreateBox($"RackRailB_{rack}", s01, new Vector3(rx, 0.322f, rz + 0.180f), new Vector3(0.215f, 0.006f, 0.006f), matChrome));
                for (int row = 0; row < 4; row++)
                {
                    for (int col = 0; col < 3; col++)
                    {
                        float bx = rx - 0.066f + col * 0.066f;
                        float bz = rz - 0.132f + row * 0.088f;
                        var bObj = CreateDosingBottle(s01, $"EmptyBottle_{ebIdx + 1}", new Vector3(bx, 0.312f, bz), matVialGlass, matVialCap, null, null, true, out _, out _, out _);
                        ctrl.emptyRackBottles[ebIdx++] = bObj;
                    }
                }
            }
            ctrl.pickupShelfBottle = CreateDosingBottle(s01, "ActivePickupBottle", emptyPickupPos, matVialGlass, matVialCap, null, null, true, out _, out _, out _);
            CreateStationHeaderSign(s01, "Sign_01", "station_sign_01.png", new Vector3(-0.62f, 1.04f, zB - 0.04f), Quaternion.identity);

            // =================================================================
            // STATION 02: MICRODOSING & MIXING STATION (Far Front-Left Corner)
            //   Exact Scaled IK Clamping Nest Center: (-0.371, 0.286, -0.285)
            // =================================================================
            var s02 = new GameObject("Station02_MicrodosingAndMixing").transform;
            s02.SetParent(encRoot, false);

            Vector3 nestPos = IkPosUnity(-0.195f, 0.165f, 0.150f); // (-0.371, 0.286, -0.285)
            float carouselR = 0.230f;
            Vector3 carouselCenter = new Vector3(nestPos.x - carouselR, 0.086f, nestPos.z); // (-0.601, 0.086, -0.285)

            // 2A. Flagship 8-Canister Rotary Carousel Dispenser (M1..M4 + D1..D4)
            DestroyCollider(CreateCylinder("CarouselPedestal", s02, new Vector3(carouselCenter.x, 0.240f, carouselCenter.z), new Vector3(0.365f, 0.154f, 0.365f), matWhite));
            DestroyCollider(CreateCylinder("CarouselCollar",   s02, new Vector3(carouselCenter.x, 0.400f, carouselCenter.z), new Vector3(0.380f, 0.010f, 0.380f), matStainless));
            DestroyCollider(CreateCylinder("CarouselSpindle",  s02, new Vector3(carouselCenter.x, 0.545f, carouselCenter.z), new Vector3(0.084f, 0.145f, 0.084f), matChrome));

            var turret = new GameObject("RotaryCarouselTurret").transform;
            turret.SetParent(s02, false);
            turret.localPosition = new Vector3(carouselCenter.x, 0.415f, carouselCenter.z);
            ctrl.carouselTurret = turret;

            DestroyCollider(CreateCylinder("TurretLowerPlatter", turret, Vector3.zero,                new Vector3(0.545f, 0.010f, 0.545f), matWhite));
            DestroyCollider(CreateCylinder("TurretUpperRing",    turret, new Vector3(0f, 0.220f, 0f), new Vector3(0.530f, 0.010f, 0.530f), matStainless));
            DestroyCollider(CreateCylinder("TurretHubCap",       turret, new Vector3(0f, 0.248f, 0f), new Vector3(0.155f, 0.022f, 0.155f), matDarkMetal));

            Color[] canColors = {
                new Color(0.22f, 0.74f, 0.97f), new Color(0.23f, 0.51f, 0.96f), new Color(0.66f, 0.33f, 0.97f), new Color(0.96f, 0.62f, 0.05f),
                new Color(0.08f, 0.72f, 0.65f), new Color(0.02f, 0.71f, 0.83f), new Color(0.06f, 0.73f, 0.51f), new Color(0.13f, 0.83f, 0.93f)
            };
            Color[] valveColors = {
                new Color(0.86f, 0.15f, 0.15f), new Color(0.88f, 0.11f, 0.28f), new Color(0.58f, 0.20f, 0.92f), new Color(0.85f, 0.47f, 0.03f),
                new Color(0.05f, 0.58f, 0.53f), new Color(0.01f, 0.52f, 0.78f), new Color(0.02f, 0.59f, 0.41f), new Color(0.03f, 0.57f, 0.70f)
            };
            for (int i = 0; i < 8; i++)
            {
                float rad = i * 45f * Mathf.Deg2Rad;
                var cg = new GameObject($"Canister_{i + 1}").transform;
                cg.SetParent(turret, false);
                cg.localPosition = new Vector3(Mathf.Cos(rad) * carouselR, 0f, Mathf.Sin(rad) * carouselR);

                Material bandMat = GetOrCreateMaterial($"CanisterBand_{i + 1}", canColors[i], 0.08f, 0.55f);
                Material valveMat = GetOrCreateMaterial($"CanisterValve_{i + 1}", valveColors[i], 0.20f, 0.60f);

                DestroyCollider(CreateCylinder("Body",   cg, new Vector3(0f, 0.106f, 0f), new Vector3(0.068f, 0.100f, 0.068f), matWhite));
                DestroyCollider(CreateCylinder("Band",   cg, new Vector3(0f, 0.140f, 0f), new Vector3(0.071f, 0.015f, 0.071f), bandMat));
                DestroyCollider(CreateCylinder("Valve",  cg, new Vector3(0f, 0.238f, 0f), new Vector3(0.054f, 0.020f, 0.054f), valveMat));
                DestroyCollider(CreateBox("ValveTop",    cg, new Vector3(0f, 0.266f, 0f), new Vector3(0.048f, 0.015f, 0.015f), valveMat));
                DestroyCollider(CreateCylinder("Nozzle", cg, new Vector3(0f, -0.025f, 0f), new Vector3(0.018f, 0.022f, 0.018f), matChrome));
            }

            // Glowing Micro-Dose Pouring Stream under active carousel nozzle
            Material streamMat = GetOrCreateEmissiveMaterial("WS_PourStream", new Color(0.22f, 0.74f, 0.97f));
            var streamObj = DestroyCollider(CreateCylinder("MicrodoseStream", s02, new Vector3(nestPos.x, 0.352f, nestPos.z), new Vector3(0.0105f, 0.044f, 0.0105f), streamMat));
            streamObj.SetActive(false);
            ctrl.pourStreamObject = streamObj;
            ctrl.pourStreamRenderer = streamObj.GetComponent<Renderer>();

            // 2B. Built-in Load Cell Scale + Digital LCD + Orbital Mixer Stage + Clamping Nest Jaws
            var scaleRoot = new GameObject("LoadCellScaleAndOrbitalMixer").transform;
            scaleRoot.SetParent(s02, false);
            scaleRoot.localPosition = new Vector3(nestPos.x, 0.086f, nestPos.z);
            DestroyCollider(CreateBox("ScaleChassis", scaleRoot, new Vector3(0f, 0.060f, 0f), new Vector3(0.215f, 0.120f, 0.215f), matWhite));
            DestroyCollider(CreateBox("ScaleBase",    scaleRoot, new Vector3(0f, 0.008f, 0f), new Vector3(0.225f, 0.016f, 0.225f), matTrim));
            var lcdBezel = DestroyCollider(CreateBox("ScaleLcdBezel", scaleRoot, new Vector3(0f, 0.052f, -0.110f), new Vector3(0.168f, 0.064f, 0.028f), matBezel));
            lcdBezel.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
            ctrl.scaleLcdText = CreateWorldText(lcdBezel.transform, "ScaleLcdText", "SCALE: 0.00g\nTGT 15.0g | TARE", new Vector3(0f, 0.002f, -0.016f), Quaternion.identity, 0.0046f, new Color(0.22f, 0.94f, 0.85f));

            var orbStage = new GameObject("OrbitalMixerStage").transform;
            orbStage.SetParent(s02, false);
            orbStage.localPosition = new Vector3(nestPos.x, 0.214f, nestPos.z);
            ctrl.orbitalStage = orbStage;
            ctrl.orbitalRestLocalPos = orbStage.localPosition;

            DestroyCollider(CreateBox("WeighingOrbitalPan", orbStage, Vector3.zero, new Vector3(0.175f, 0.022f, 0.175f), matStainless));
            DestroyCollider(CreateCylinder("NestCenterRing", orbStage, new Vector3(0f, 0.016f, 0f), new Vector3(0.088f, 0.007f, 0.088f), matDarkMetal));
            ctrl.clampJawLeft  = DestroyCollider(CreateBox("ClampJaw_L", orbStage, new Vector3(-0.054f, 0.036f, 0f), new Vector3(0.014f, 0.042f, 0.044f), matTrim)).transform;
            ctrl.clampJawRight = DestroyCollider(CreateBox("ClampJaw_R", orbStage, new Vector3( 0.054f, 0.036f, 0f), new Vector3(0.014f, 0.042f, 0.044f), matTrim)).transform;

            ctrl.nestBottleRoot = CreateDosingBottle(orbStage, "NestDosingBottle", new Vector3(0f, nestPos.y - 0.214f, 0f), matVialGlass, matVialCap, matVialFluid, matBarcode, true,
                out ctrl.nestBottleLiquid, out ctrl.nestBottleLiquidRenderer, out ctrl.nestBottleLabel);
            ctrl.nestBottleRoot.SetActive(false);

            // 2C. Clean Well-Spaced Inline Barcode Labeler (Front-Left clear of robot & scale)
            var labeler = new GameObject("InlineBarcodeLabeler").transform;
            labeler.SetParent(s02, false);
            labeler.localPosition = new Vector3(-0.220f, 0.086f, -0.560f);
            Vector3 toNest = new Vector3(nestPos.x - (-0.220f), 0f, nestPos.z - (-0.560f));
            labeler.localRotation = Quaternion.LookRotation(toNest.normalized, Vector3.up);

            DestroyCollider(CreateBox("LabelerHousing", labeler, new Vector3(0f, 0.084f, 0f), new Vector3(0.125f, 0.168f, 0.150f), matWhite));
            DestroyCollider(CreateBox("LabelerBase",    labeler, new Vector3(0f, 0.010f, 0f), new Vector3(0.132f, 0.020f, 0.156f), matTrim));
            DestroyCollider(CreateBox("LabelSlot",      labeler, new Vector3(0f, 0.115f, 0.076f), new Vector3(0.086f, 0.040f, 0.012f), matDarkMetal));
            var rollObj = DestroyCollider(CreateCylinder("LabelPaperRoll", labeler, new Vector3(0f, 0.200f, -0.012f), new Vector3(0.092f, 0.030f, 0.092f), matLabelPaper));
            rollObj.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var rollCore = DestroyCollider(CreateCylinder("LabelRollCore", labeler, new Vector3(0f, 0.200f, -0.012f), new Vector3(0.030f, 0.034f, 0.030f), matDarkMetal));
            rollCore.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var labelArm = new GameObject("BarcodeApplicatorArm").transform;
            labelArm.SetParent(labeler, false);
            labelArm.localPosition = new Vector3(0f, 0.200f, 0.065f);
            ctrl.labelApplicatorArm = labelArm;
            DestroyCollider(CreateBox("ApplicatorRod", labelArm, new Vector3(0f, 0f, 0.056f), new Vector3(0.018f, 0.016f, 0.115f), matChrome));
            DestroyCollider(CreateBox("ApplicatorPad", labelArm, new Vector3(0f, 0f, 0.115f), new Vector3(0.048f, 0.048f, 0.010f), matDarkMetal));
            var peelQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            peelQuad.name = "PeelBarcodeLabel";
            peelQuad.transform.SetParent(labelArm, false);
            peelQuad.transform.localPosition = new Vector3(0f, 0f, 0.121f);
            peelQuad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            peelQuad.transform.localScale = new Vector3(0.044f, 0.038f, 1f);
            DestroyCollider(peelQuad);
            peelQuad.GetComponent<Renderer>().sharedMaterial = matBarcode;
            peelQuad.SetActive(false);
            ctrl.peelLabelObject = peelQuad;

            CreateStationHeaderSign(s02, "Sign_02", "station_sign_02.png", new Vector3(xL + 0.04f, 1.04f, -0.46f), Quaternion.Euler(0f, -90f, 0f));

            // =================================================================
            // STATION 03: PREPARED BOTTLE AREA (Far Back-Right: Airy 4-Slot Grid 1..4)
            //   Exact Scaled IK Slot Positions (ArmScale = 1.90, Unity Z = -Three Z)
            // =================================================================
            var s03 = new GameObject("Station03_PreparedBottleArea").transform;
            s03.SetParent(encRoot, false);

            Vector3[] slotWorldPos = {
                IkPosUnity(0.155f, 0.245f, -0.200f), // Slot 1 (Top-Left)
                IkPosUnity(0.215f, 0.245f, -0.148f), // Slot 2 (Top-Right)
                IkPosUnity(0.155f, 0.148f, -0.200f), // Slot 3 (Bottom-Left)
                IkPosUnity(0.215f, 0.148f, -0.148f), // Slot 4 (Bottom-Right)
            };

            Vector3 cabCenter = new Vector3(
                (slotWorldPos[0].x + slotWorldPos[1].x) * 0.5f,
                0.086f,
                (slotWorldPos[0].z + slotWorldPos[1].z) * 0.5f
            );
            Vector3 slotAxisRight = new Vector3(slotWorldPos[1].x - slotWorldPos[0].x, 0f, slotWorldPos[1].z - slotWorldPos[0].z).normalized;
            Vector3 cabBackDir = Vector3.Cross(slotAxisRight, Vector3.up).normalized;
            var cabG = new GameObject("PreparedStorageCabinet_2x2").transform;
            cabG.SetParent(s03, false);
            cabG.localPosition = cabCenter;
            cabG.localRotation = Quaternion.LookRotation(cabBackDir, Vector3.up);

            float cabW = 0.370f, cabD = 0.180f;
            float botShelfY = (slotWorldPos[2].y - 0.086f) - 0.056f;
            float midShelfY = (slotWorldPos[0].y - 0.086f) - 0.056f;
            float topRoofY  = midShelfY + 0.160f;

            DestroyCollider(CreateBox("CabBaseRiser",   cabG, new Vector3(0f, botShelfY * 0.5f, 0.030f), new Vector3(cabW, botShelfY, cabD), matWhite));
            DestroyCollider(CreateBox("CabShelfBottom", cabG, new Vector3(0f, botShelfY, 0.030f), new Vector3(cabW, 0.018f, cabD), matWhite));
            DestroyCollider(CreateBox("CabShelfMid",    cabG, new Vector3(0f, midShelfY, 0.030f), new Vector3(cabW, 0.018f, cabD), matWhite));
            DestroyCollider(CreateBox("CabRoof",        cabG, new Vector3(0f, topRoofY,  0.030f), new Vector3(cabW, 0.022f, cabD), matWhite));
            DestroyCollider(CreateBox("CabWallL",       cabG, new Vector3(-cabW * 0.5f + 0.010f, topRoofY * 0.5f, 0.030f), new Vector3(0.020f, topRoofY, cabD), matWhite));
            DestroyCollider(CreateBox("CabWallR",       cabG, new Vector3( cabW * 0.5f - 0.010f, topRoofY * 0.5f, 0.030f), new Vector3(0.020f, topRoofY, cabD), matWhite));
            DestroyCollider(CreateBox("CabDivider",     cabG, new Vector3(0f, (topRoofY + botShelfY) * 0.5f, 0.030f), new Vector3(0.016f, topRoofY - botShelfY, cabD), matTrim));
            DestroyCollider(CreateBox("CabBack",        cabG, new Vector3(0f, topRoofY * 0.5f, cabD * 0.5f + 0.024f), new Vector3(cabW, topRoofY, 0.016f), matTrim));

            ctrl.traySlots = new TheDilutionMachineController.TraySlotVisual[4];
            Material matPadBase = GetOrCreateTransparentMaterial("SlotTriggerPad", new Color(0.14f, 0.22f, 0.34f, 0.22f), 0.1f, 0.4f);

            for (int i = 0; i < 4; i++)
            {
                int slotId = i + 1;
                float colX = (i % 2 == 0) ? -0.0755f : 0.0755f;
                float rowY = (i < 2) ? (slotWorldPos[0].y - 0.086f) : (slotWorldPos[2].y - 0.086f);

                var slotInteract = new GameObject($"PreparedSlotTrigger_{slotId}").transform;
                slotInteract.SetParent(cabG, false);
                slotInteract.localPosition = new Vector3(colX, rowY, 0f);
                slotInteract.gameObject.AddComponent<DigitalTwinInteractable>().actionId = $"retrieve_slot:{slotId}";

                var pad = CreateBox($"SlotPad_{slotId}", slotInteract, new Vector3(0f, -0.042f, 0f), new Vector3(0.138f, 0.016f, 0.125f), matPadBase);

                // Clean Numbered Corner Badge ("1", "2", "3", "4")
                DestroyCollider(CreateBox($"SlotNumPlate_{slotId}", cabG, new Vector3(colX - 0.048f, rowY + 0.056f, -0.058f), new Vector3(0.038f, 0.038f, 0.006f), matBezel));
                CreateWorldText(cabG, $"SlotNumTxt_{slotId}", slotId.ToString(), new Vector3(colX - 0.048f, rowY + 0.056f, -0.063f), Quaternion.identity, 0.0102f, Color.white);

                var ledMat = GetOrCreateEmissiveMaterial($"SlotLED_{slotId}", new Color(0.18f, 0.22f, 0.28f));
                var led = DestroyCollider(CreateBox($"SlotLED_{slotId}", cabG, new Vector3(colX - 0.048f, rowY - 0.044f, -0.056f), new Vector3(0.024f, 0.014f, 0.014f), ledMat));

                var storedBottle = CreateDosingBottle(s03, $"PreparedBottle_{slotId}", slotWorldPos[i], matVialGlass, matVialCap, matVialFluid, matBarcode, true,
                    out _, out var liqRend, out var lblObj);
                storedBottle.transform.localRotation = cabG.localRotation;
                storedBottle.SetActive(false);

                ctrl.traySlots[i] = new TheDilutionMachineController.TraySlotVisual
                {
                    slotId = slotId,
                    padRenderer = pad.GetComponent<Renderer>(),
                    ledRenderer = led.GetComponent<Renderer>(),
                    vialObject = storedBottle,
                    liquidRenderer = liqRend,
                    labelObject = lblObj
                };
            }
            CreateStationHeaderSign(s03, "Sign_03", "station_sign_03.png", new Vector3(0.62f, 1.04f, zB - 0.04f), Quaternion.identity);

            // =================================================================
            // STATION 04: COMPARTMENT AREA — GRAND TRANSPARENT PICKUP HATCH (Far Front-Right)
            //   Exact Scaled IK Bottle Center: (+0.357, 0.234, -0.327)
            // =================================================================
            Vector3 hatchBottlePos = IkPosUnity(0.188f, 0.138f, 0.172f); // (+0.357, 0.234, -0.327)
            var s04 = new GameObject("Station04_CompartmentPickupHatch").transform;
            s04.SetParent(encRoot, false);
            s04.localPosition = new Vector3(hatchBottlePos.x + 0.10f, 0.086f, hatchBottlePos.z - 0.10f);
            s04.gameObject.AddComponent<DigitalTwinInteractable>().actionId = "collect_hatch";

            float hW = 0.42f, hH = 0.42f, hD = 0.38f;
            DestroyCollider(CreateBox("HatchFloor", s04, new Vector3(0f, 0.012f, 0f), new Vector3(hW, 0.024f, hD), matWhite));
            DestroyCollider(CreateBox("HatchRoof",  s04, new Vector3(0f, hH - 0.012f, 0f), new Vector3(hW, 0.024f, hD), matWhite));
            float pedH = (hatchBottlePos.y - 0.086f) - 0.052f;
            DestroyCollider(CreateCylinder("HatchPedestal", s04, new Vector3(-0.10f, pedH * 0.5f + 0.016f, 0.10f), new Vector3(0.120f, pedH * 0.5f, 0.120f), matStainless));
            var hLedMat = GetOrCreateEmissiveMaterial("WS_HatchLed", new Color(0.12f, 0.22f, 0.30f));
            var hLed = CreateCylinder("HatchLedRing", s04, new Vector3(-0.10f, pedH + 0.018f, 0.10f), new Vector3(0.102f, 0.005f, 0.102f), hLedMat);
            ctrl.hatchLedRenderer = hLed.GetComponent<Renderer>();

            Vector2[] hPosts = { new Vector2(-hW/2+0.015f, -hD/2+0.015f), new Vector2(hW/2-0.015f, -hD/2+0.015f), new Vector2(-hW/2+0.015f, hD/2-0.015f), new Vector2(hW/2-0.015f, hD/2-0.015f) };
            for (int i = 0; i < hPosts.Length; i++)
                DestroyCollider(CreateBox($"HatchPost_{i+1}", s04, new Vector3(hPosts[i].x, hH/2, hPosts[i].y), new Vector3(0.026f, hH, 0.026f), matWhite));

            DestroyCollider(CreateBox("HatchGlassRight", s04, new Vector3(hW/2 - 0.014f, hH/2, 0f), new Vector3(0.007f, hH - 0.048f, hD - 0.04f), matHatchGlass));
            DestroyCollider(CreateBox("HatchGlassBack",  s04, new Vector3(0f, hH/2, hD/2 - 0.014f), new Vector3(hW - 0.04f, hH - 0.048f, 0.007f), matHatchGlass));

            // Hinged Transparent Front Pickup Door (facing -Z toward medical staff!)
            var doorPivot = new GameObject("HatchDoorPivot").transform;
            doorPivot.SetParent(s04, false);
            doorPivot.localPosition = new Vector3(hW * 0.5f - 0.020f, hH * 0.5f, -hD * 0.5f + 0.014f);
            ctrl.hatchDoorPivot = doorPivot;
            CreateBox("HatchDoorGlass",   doorPivot, new Vector3(-(hW - 0.040f) * 0.5f, 0f, 0f), new Vector3(hW - 0.040f, hH - 0.044f, 0.012f), matHatchGlass);
            DestroyCollider(CreateBox("HatchDoorTop",    doorPivot, new Vector3(-(hW - 0.040f) * 0.5f,  (hH - 0.048f) * 0.5f, 0f), new Vector3(hW - 0.034f, 0.016f, 0.020f), matTrim));
            DestroyCollider(CreateBox("HatchDoorBot",    doorPivot, new Vector3(-(hW - 0.040f) * 0.5f, -(hH - 0.048f) * 0.5f, 0f), new Vector3(hW - 0.034f, 0.016f, 0.020f), matTrim));
            DestroyCollider(CreateBox("HatchDoorEdge",   doorPivot, new Vector3(-(hW - 0.048f), 0f, 0f), new Vector3(0.016f, hH - 0.044f, 0.020f), matTrim));
            CreateBox("HatchDoorHandle", doorPivot, new Vector3(-(hW - 0.078f), 0f, -0.022f), new Vector3(0.018f, 0.115f, 0.028f), matChrome);

            // Flush Side Digital Keypad & Status Panel on right wall of Compartment Hatch
            CreateBox("HatchKeypadBezel", s04, new Vector3(hW/2 + 0.008f, hH * 0.56f, -0.03f), new Vector3(0.022f, 0.145f, 0.105f), matBezel);
            var hKeyMat = GetOrCreateEmissiveMaterial("WS_HatchKeypad", new Color(0.05f, 0.30f, 0.34f));
            var hKey = DestroyCollider(CreateBox("HatchKeypadScreen", s04, new Vector3(hW/2 + 0.020f, hH * 0.60f, -0.03f), new Vector3(0.006f, 0.095f, 0.082f), hKeyMat));
            ctrl.hatchKeypadRenderer = hKey.GetComponent<Renderer>();

            ctrl.hatchBottleObject = CreateDosingBottle(encRoot, "HatchDosingBottle", hatchBottlePos, matVialGlass, matVialCap, matVialFluid, matBarcode, true,
                out _, out ctrl.hatchBottleLiquidRenderer, out var hatchLbl);
            if (hatchLbl != null) hatchLbl.SetActive(true);
            ctrl.hatchBottleObject.SetActive(false);

            CreateStationHeaderSign(encRoot, "Sign_04", "station_sign_04.png", new Vector3(xR - 0.04f, 1.04f, -0.46f), Quaternion.Euler(0f, 90f, 0f));
        }

        internal static GameObject CreateDosingBottle(
            Transform parent, string name, Vector3 localPos,
            Material glassMat, Material capMat, Material fluidMat, Material barcodeMat, bool applyArmScale,
            out Transform fluidTransform, out Renderer fluidRenderer, out GameObject labelObj)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = applyArmScale ? Vector3.one * ArmScale : Vector3.one;

            DestroyCollider(CreateCylinder("Body",   g.transform, new Vector3(0f, -0.005f, 0f), new Vector3(0.028f, 0.022f, 0.028f), glassMat));
            DestroyCollider(CreateCylinder("Base",   g.transform, new Vector3(0f, -0.026f, 0f), new Vector3(0.028f, 0.0015f, 0.028f), capMat));
            DestroyCollider(CreateCylinder("Neck",   g.transform, new Vector3(0f,  0.020f, 0f), new Vector3(0.018f, 0.004f, 0.018f), glassMat));
            DestroyCollider(CreateCylinder("Collar", g.transform, new Vector3(0f,  0.026f, 0f), new Vector3(0.017f, 0.0035f, 0.017f), capMat));

            fluidTransform = null;
            fluidRenderer = null;
            if (fluidMat != null)
            {
                var liq = DestroyCollider(CreateCylinder("Fluid", g.transform, new Vector3(0f, -0.006f, 0f), new Vector3(0.0235f, 0.016f, 0.0235f), fluidMat));
                fluidTransform = liq.transform;
                fluidRenderer = liq.GetComponent<Renderer>();
            }

            labelObj = null;
            if (barcodeMat != null)
            {
                var lbl = DestroyCollider(CreateCylinder("BarcodeLabel", g.transform, new Vector3(0f, -0.005f, 0f), new Vector3(0.0294f, 0.0115f, 0.0294f), barcodeMat));
                lbl.SetActive(false);
                labelObj = lbl;
            }

            return g;
        }

        internal static Renderer CreateFloorRouteStrip(Transform parent, string name, Vector3 pos, Vector3 scale, float yawDeg, Color col)
        {
            Material m = GetOrCreateEmissiveMaterial("WS_" + name, col);
            var go = DestroyCollider(CreateBox(name, parent, pos, scale, m));
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            return go.GetComponent<Renderer>();
        }

        internal static void CreateStationHeaderSign(Transform parent, string name, string pngFileName, Vector3 pos, Quaternion rot)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            g.localRotation = rot;
            Material frame = GetOrCreateMaterial("WS_EnclosureTrim", new Color(0.84f, 0.88f, 0.92f), 0.38f, 0.56f);
            DestroyCollider(CreateBox("Backing", g, new Vector3(0f, 0f, 0.005f), new Vector3(0.49f, 0.128f, 0.008f), frame));
            CreateEnvQuad(g, "Face", pngFileName, new Vector3(0f, 0f, -0.001f), Quaternion.identity, new Vector2(0.48f, 0.120f), 0.14f);
        }

        internal static TextMesh CreateWorldText(Transform parent, string name, string text, Vector3 localPos, Quaternion localRot, float scale, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = Vector3.one * scale;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 36;
            tm.characterSize = 0.08f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            return tm;
        }

        // =====================================================================
        // 3. Upright Controllable Industrial Red/Amber/Green Tower Light
        // =====================================================================
        internal static TowerLightController BuildUprightTowerLight(Transform parent)
        {
            var root = new GameObject("TowerLight_Upright").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(1.06f, 1.226f, 0.96f);

            var ctrl = root.gameObject.AddComponent<TowerLightController>();
            root.gameObject.AddComponent<DigitalTwinInteractable>().actionId = "tower_cycle";

            Material matChrome = GetOrCreateMaterial("BrushedChrome", new Color(0.86f, 0.89f, 0.92f), 0.90f, 0.84f);
            Material matWhitePlastic = GetOrCreateMaterial("TowerWhiteBody", new Color(0.95f, 0.96f, 0.97f), 0.04f, 0.65f);
            Material matDarkRing = GetOrCreateMaterial("TowerDividerRing", new Color(0.18f, 0.20f, 0.22f), 0.35f, 0.45f);

            DestroyCollider(CreateCylinder("MountFlange", root, new Vector3(0f, 0.008f, 0f), new Vector3(0.066f, 0.008f, 0.066f), matDarkRing));
            DestroyCollider(CreateCylinder("ChromePole",  root, new Vector3(0f, 0.105f, 0f), new Vector3(0.020f, 0.100f, 0.020f), matChrome));

            var segGreen = CreateCylinder("Segment_Green", root, new Vector3(0f, 0.230f, 0f), new Vector3(0.066f, 0.028f, 0.066f), GetOrCreateEmissiveMaterial("TowerGreenSeg", ctrl.greenOffColor));
            var segAmber = CreateCylinder("Segment_Amber", root, new Vector3(0f, 0.292f, 0f), new Vector3(0.066f, 0.028f, 0.066f), GetOrCreateEmissiveMaterial("TowerAmberSeg", ctrl.amberOffColor));
            var segRed   = CreateCylinder("Segment_Red",   root, new Vector3(0f, 0.354f, 0f), new Vector3(0.066f, 0.028f, 0.066f), GetOrCreateEmissiveMaterial("TowerRedSeg",   ctrl.redOffColor));
            DestroyCollider(CreateCylinder("TopCap",       root, new Vector3(0f, 0.392f, 0f), new Vector3(0.064f, 0.009f, 0.064f), matWhitePlastic));

            var haloObj = new GameObject("TowerHaloLight");
            haloObj.transform.SetParent(root, false);
            haloObj.transform.localPosition = new Vector3(0f, 0.29f, 0f);
            var haloLight = haloObj.AddComponent<Light>();
            haloLight.type = LightType.Point;
            haloLight.range = 1.65f;
            haloLight.intensity = 1.1f;
            haloLight.color = ctrl.greenOnColor;

            ctrl.greenSegmentRenderer = segGreen.GetComponent<Renderer>();
            ctrl.amberSegmentRenderer = segAmber.GetComponent<Renderer>();
            ctrl.redSegmentRenderer = segRed.GetComponent<Renderer>();
            ctrl.statusHaloLight = haloLight;
            return ctrl;
        }

        // =====================================================================
        // 4. Official Elephant Robotics myCobot 280 Pi + Adaptive Gripper (Center Pedestal)
        // =====================================================================
        internal static MyCobot280PiController BuildMyCobot280Pi(Transform parent, TheDilutionMachineController machineCtrl)
        {
            return BuildMyCobot280PiConfigured(parent, machineCtrl, ArmScale, PedestalTopY, 30f, false);
        }

        internal static MyCobot280PiController BuildMyCobot280PiConfigured(
            Transform parent,
            TheDilutionMachineController machineCtrl,
            float armScale,
            float pedestalTopY,
            float rootYawDeg,
            bool invertCarriedBottleY)
        {
            var robotRoot = new GameObject("myCobot_280_Pi").transform;
            robotRoot.SetParent(parent, false);
            robotRoot.localPosition = new Vector3(0f, pedestalTopY + 0.030f * armScale, 0f);
            robotRoot.localRotation = Quaternion.Euler(0f, rootYawDeg, 0f);
            robotRoot.localScale = Vector3.one * armScale;

            var ctrl = robotRoot.gameObject.AddComponent<MyCobot280PiController>();
            Quaternion meshAlign = Quaternion.identity;

            Material matBaseDark = GetOrCreateMaterial("MyCobot_GBase", new Color(0.16f, 0.18f, 0.21f), 0.35f, 0.45f);
            Material matGripperDark = GetOrCreateMaterial("MyCobot_GripperDark", new Color(0.18f, 0.20f, 0.23f), 0.25f, 0.48f);
            Material matGripperWhite = GetOrCreateMaterial("MyCobot_GripperWhite", new Color(0.92f, 0.93f, 0.95f), 0.08f, 0.55f);

            Material[] linkMats = new Material[8];
            for (int i = 1; i <= 7; i++)
                linkMats[i] = GetOrCreateTexturedUrpMaterial($"MyCobot_Link{i}", $"{UrdfBaseFolder}/joint{i}.png", new Color(0.96f, 0.97f, 0.98f), 0.08f, 0.52f);

            var linkGBase = CreateUrdfFrame(robotRoot, "g_base", Vector3.zero, Vector3.zero);
            var gBaseVisual = AttachUrdfMesh(linkGBase, $"{ObjMeshFolder}/G_base.obj", new Vector3(0f, 0f, -0.03f), new Vector3(0f, 0f, 1.5708f), meshAlign, matBaseDark);

            var linkJ1 = CreateUrdfFrame(linkGBase, "joint1", Vector3.zero, Vector3.zero);
            AttachUrdfMesh(linkJ1, $"{ObjMeshFolder}/joint1_pi.obj", Vector3.zero, Vector3.zero, meshAlign, linkMats[1]);

            var j1Pivot = CreateUrdfFrame(linkJ1, "joint2_to_joint1", new Vector3(0f, 0f, 0.13956f), Vector3.zero);
            AttachUrdfMesh(j1Pivot, $"{ObjMeshFolder}/joint2.obj", new Vector3(0f, 0f, -0.06096f), new Vector3(0f, 0f, -1.5708f), meshAlign, linkMats[2]);

            var j2Pivot = CreateUrdfFrame(j1Pivot, "joint3_to_joint2", new Vector3(0f, 0f, -0.001f), new Vector3(0f, 1.5708f, -1.5708f));
            AttachUrdfMesh(j2Pivot, $"{ObjMeshFolder}/joint3.obj", new Vector3(0f, 0f, 0.03256f), new Vector3(0f, -1.5708f, 0f), meshAlign, linkMats[3]);

            var j3Pivot = CreateUrdfFrame(j2Pivot, "joint4_to_joint3", new Vector3(-0.1104f, 0f, 0f), Vector3.zero);
            AttachUrdfMesh(j3Pivot, $"{ObjMeshFolder}/joint4.obj", new Vector3(0f, 0f, 0.03056f), new Vector3(0f, -1.5708f, 0f), meshAlign, linkMats[4]);

            var j4Pivot = CreateUrdfFrame(j3Pivot, "joint5_to_joint4", new Vector3(-0.096f, 0f, 0.06462f), new Vector3(0f, 0f, -1.5708f));
            AttachUrdfMesh(j4Pivot, $"{ObjMeshFolder}/joint5.obj", new Vector3(0f, -0.001f, -0.0345f), new Vector3(0f, -1.5708f, 1.5708f), meshAlign, linkMats[5]);

            var j5Pivot = CreateUrdfFrame(j4Pivot, "joint6_to_joint5", new Vector3(0f, -0.07318f, -0.001f), new Vector3(1.5708f, -1.5708f, 0f));
            AttachUrdfMesh(j5Pivot, $"{ObjMeshFolder}/joint6.obj", new Vector3(0f, 0f, -0.038f), Vector3.zero, meshAlign, linkMats[6]);

            var j6Pivot = CreateUrdfFrame(j5Pivot, "joint6output_to_joint6", new Vector3(0f, 0.0456f, 0f), new Vector3(-1.5708f, 0f, 0f));
            AttachUrdfMesh(j6Pivot, $"{ObjMeshFolder}/joint7.obj", new Vector3(0f, 0f, -0.012f), Vector3.zero, meshAlign, linkMats[7]);

            var gripperBase = CreateUrdfFrame(j6Pivot, "gripper_base", new Vector3(0f, 0f, 0.034f), new Vector3(1.579f, 0f, 0f));
            AttachUrdfMesh(gripperBase, $"{ObjMeshFolder}/gripper_base.obj", new Vector3(0f, 0f, -0.012f), Vector3.zero, meshAlign, matGripperWhite);

            var gLeft3 = CreateUrdfFrame(gripperBase, "gripper_controller", new Vector3(-0.012f, 0.005f, 0f), Vector3.zero);
            AttachUrdfMesh(gLeft3, $"{ObjMeshFolder}/gripper_left3.obj", new Vector3(0.012f, 0.0025f, -0.012f), Vector3.zero, meshAlign, matGripperDark);
            var gLeft2 = CreateUrdfFrame(gripperBase, "gripper_base_to_gripper_left2", new Vector3(-0.005f, 0.027f, 0f), Vector3.zero);
            AttachUrdfMesh(gLeft2, $"{ObjMeshFolder}/gripper_left2.obj", new Vector3(0.005f, -0.0195f, -0.012f), Vector3.zero, meshAlign, matGripperDark);
            var gLeft1 = CreateUrdfFrame(gLeft3, "gripper_left3_to_gripper_left1", new Vector3(-0.027f, 0.016f, 0f), Vector3.zero);
            AttachUrdfMesh(gLeft1, $"{ObjMeshFolder}/gripper_left1.obj", new Vector3(0.039f, -0.0133f, -0.012f), Vector3.zero, meshAlign, matGripperWhite);

            var gRight3 = CreateUrdfFrame(gripperBase, "gripper_base_to_gripper_right3", new Vector3(0.012f, 0.005f, 0f), Vector3.zero);
            AttachUrdfMesh(gRight3, $"{ObjMeshFolder}/gripper_right3.obj", new Vector3(-0.012f, 0.0025f, -0.012f), Vector3.zero, meshAlign, matGripperDark);
            var gRight2 = CreateUrdfFrame(gripperBase, "gripper_base_to_gripper_right2", new Vector3(0.005f, 0.027f, 0f), Vector3.zero);
            AttachUrdfMesh(gRight2, $"{ObjMeshFolder}/gripper_right2.obj", new Vector3(-0.005f, -0.0195f, -0.012f), Vector3.zero, meshAlign, matGripperDark);
            var gRight1 = CreateUrdfFrame(gRight3, "gripper_right3_to_gripper_right1", new Vector3(0.027f, 0.016f, 0f), Vector3.zero);
            AttachUrdfMesh(gRight1, $"{ObjMeshFolder}/gripper_right1.obj", new Vector3(-0.039f, -0.0133f, -0.012f), Vector3.zero, meshAlign, matGripperWhite);

            // TCP & Carried Dosing Bottle with dynamic liquid & barcode label!
            var tcp = new GameObject("TCP").transform;
            tcp.SetParent(gripperBase, false);
            tcp.localPosition = UrdfMath.PosRosToUnity(0f, 0.055f, 0f);
            ctrl.toolCenterPoint = tcp;

            Material matVialGlass = GetOrCreateTransparentMaterial("MedicineVialGlass", new Color(0.88f, 0.97f, 1.0f, 0.56f), 0.05f, 0.92f);
            Material matVialCap = GetOrCreateMaterial("WS_VialCapWhite", new Color(0.95f, 0.97f, 0.98f), 0.04f, 0.55f);
            Material matVialFluid = GetOrCreateEmissiveMaterial("WS_VialFluid", new Color(0.14f, 0.74f, 0.96f));
            Material matBarcode = GetOrCreateBarcodeMaterial();

            // Carried bottle is under robotRoot (already scaled by armScale), so applyArmScale = false!
            var carriedVial = CreateDosingBottle(tcp, "CarriedDosingBottle", Vector3.zero, matVialGlass, matVialCap, matVialFluid, matBarcode, false,
                out var cLiqT, out var cLiqR, out var cLbl);
            if (invertCarriedBottleY)
            {
                carriedVial.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            }
            carriedVial.SetActive(false);
            ctrl.carriedVialObject = carriedVial;
            if (machineCtrl != null)
            {
                machineCtrl.carriedLiquidColumn = cLiqT;
                machineCtrl.carriedLiquidRenderer = cLiqR;
                machineCtrl.carriedBarcodeLabel = cLbl;
            }

            ctrl.joints = new[]
            {
                MakeJointBinding("J1 Base Waist", j1Pivot, -165f, 165f),
                MakeJointBinding("J2 Shoulder", j2Pivot, -135f, 135f),
                MakeJointBinding("J3 Elbow", j3Pivot, -150f, 150f),
                MakeJointBinding("J4 Wrist Pitch", j4Pivot, -145f, 145f),
                MakeJointBinding("J5 Wrist Roll", j5Pivot, -165f, 165f),
                MakeJointBinding("J6 Gripper Flange", j6Pivot, -175f, 175f),
            };
            ctrl.gripperJoints = new[]
            {
                MakeGripperBinding("gripper_left3", gLeft3, 1f),
                MakeGripperBinding("gripper_left2", gLeft2, 1f),
                MakeGripperBinding("gripper_left1", gLeft1, -1f),
                MakeGripperBinding("gripper_right3", gRight3, -1f),
                MakeGripperBinding("gripper_right2", gRight2, -1f),
                MakeGripperBinding("gripper_right1", gRight1, 1f),
            };

            // Snap scaled G_base flush onto the central white pedestal top (Y = 0.160m)
            if (gBaseVisual != null)
            {
                Bounds baseBounds = new Bounds();
                bool hasBaseBounds = false;
                foreach (var r in gBaseVisual.GetComponentsInChildren<Renderer>(true))
                {
                    if (!hasBaseBounds) { baseBounds = r.bounds; hasBaseBounds = true; }
                    else baseBounds.Encapsulate(r.bounds);
                }
                if (hasBaseBounds)
                {
                    float deltaY = pedestalTopY - baseBounds.min.y;
                    robotRoot.localPosition += new Vector3(0f, deltaY, 0f);
                }
            }
            return ctrl;
        }

        // =====================================================================
        // Helpers: Camera, URDF Frames, Procedural Barcode Texture & URP Materials
        // =====================================================================
        private static OrbitCameraController BuildMainCamera(Renderer studioFloor)
        {
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.12f, 0.18f, 1f);
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 42f;

            var orbit = camObj.AddComponent<OrbitCameraController>();
            orbit.studioFloorRenderer = studioFloor;
            orbit.SetPreset("iso");
            return orbit;
        }

        internal static Material GetOrCreateBarcodeMaterial()
        {
            const string texAssetPath = GeneratedTexturesFolder + "/sterile_barcode_label.png";
            if (!File.Exists(texAssetPath))
            {
                var tex = new Texture2D(256, 128, TextureFormat.RGBA32, false);
                Color[] px = new Color[256 * 128];
                Color white = Color.white;
                Color dark = new Color(0.06f, 0.09f, 0.14f, 1f);
                Color teal = new Color(0.05f, 0.58f, 0.53f, 1f);
                for (int y = 0; y < 128; y++)
                {
                    for (int x = 0; x < 256; x++)
                    {
                        Color c = white;
                        if (y >= 104) c = teal;
                        else if (y >= 24 && y <= 94 && x >= 18 && x <= 238)
                        {
                            int bar = (x / 4);
                            bool stripe = ((bar * 7 + 3) % 3 == 0) || (bar % 5 == 0);
                            if (stripe) c = dark;
                        }
                        px[y * 256 + x] = c;
                    }
                }
                tex.SetPixels(px);
                tex.Apply();
                File.WriteAllBytes(texAssetPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texAssetPath, ImportAssetOptions.ForceSynchronousImport);
            }
            return GetOrCreateTexturedUrpMaterial("WS_BarcodeLabel", texAssetPath, Color.white, 0f, 0.45f);
        }

        internal static void CreatePharmaBottle(Transform parent, string name, Vector3 basePos, float diameter, float height, Material glassMat, Material capMat)
        {
            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            go.localPosition = basePos;
            float bodyH = height * 0.72f, neckH = height * 0.14f, capH = height * 0.14f;
            DestroyCollider(CreateCylinder("Body", go, new Vector3(0f, bodyH * 0.5f, 0f), new Vector3(diameter, bodyH * 0.5f, diameter), glassMat));
            DestroyCollider(CreateCylinder("Neck", go, new Vector3(0f, bodyH + neckH * 0.5f, 0f), new Vector3(diameter * 0.48f, neckH * 0.5f, diameter * 0.48f), glassMat));
            DestroyCollider(CreateCylinder("Cap",  go, new Vector3(0f, bodyH + neckH + capH * 0.5f, 0f), new Vector3(diameter * 0.54f, capH * 0.5f, diameter * 0.54f), capMat));
        }

        internal static void CreateEnvQuad(Transform parent, string name, string pngFileName, Vector3 localPos, Quaternion localRot, Vector2 sizeMeters, float emissiveBoost)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = new Vector3(sizeMeters.x, sizeMeters.y, 1f);
            DestroyCollider(go);
            var mat = GetOrCreateTexturedUrpMaterial($"Env_{Path.GetFileNameWithoutExtension(pngFileName)}", $"{EnvTexturesFolder}/{pngFileName}", Color.white, 0f, 0.35f);
            if (emissiveBoost > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{EnvTexturesFolder}/{pngFileName}");
                if (tex != null) mat.SetTexture("_EmissionMap", tex);
                mat.SetColor("_EmissionColor", Color.white * emissiveBoost);
                EditorUtility.SetDirty(mat);
            }
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Transform CreateUrdfFrame(Transform parent, string name, Vector3 rosOriginXyz, Vector3 rosOriginRpy)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = UrdfMath.PosRosToUnity(rosOriginXyz);
            go.transform.localRotation = UrdfMath.RpyRosToUnity(rosOriginRpy.x, rosOriginRpy.y, rosOriginRpy.z);
            return go.transform;
        }

        private static GameObject AttachUrdfMesh(Transform linkFrame, string assetPath, Vector3 visualXyzRos, Vector3 visualRpyRos, Quaternion meshAlign, Material overrideMat)
        {
            var visualHolder = new GameObject("Visual");
            visualHolder.transform.SetParent(linkFrame, false);
            visualHolder.transform.localPosition = UrdfMath.PosRosToUnity(visualXyzRos);
            visualHolder.transform.localRotation = UrdfMath.RpyRosToUnity(visualRpyRos.x, visualRpyRos.y, visualRpyRos.z);

            var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (modelPrefab == null)
            {
                Debug.LogWarning($"[TheDilution] Missing URDF mesh asset: {assetPath}");
                return visualHolder;
            }

            var alignHolder = new GameObject("Align");
            alignHolder.transform.SetParent(visualHolder.transform, false);
            alignHolder.transform.localPosition = Vector3.zero;
            alignHolder.transform.localRotation = meshAlign;
            alignHolder.transform.localScale = Vector3.one;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab);
            instance.name = Path.GetFileNameWithoutExtension(assetPath);
            instance.transform.SetParent(alignHolder.transform, false);
            foreach (var cam in instance.GetComponentsInChildren<Camera>(true)) UnityEngine.Object.DestroyImmediate(cam.gameObject);
            foreach (var l in instance.GetComponentsInChildren<Light>(true)) UnityEngine.Object.DestroyImmediate(l.gameObject);
            if (overrideMat != null)
            {
                foreach (var rend in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = new Material[Mathf.Max(1, rend.sharedMaterials.Length)];
                    for (int i = 0; i < mats.Length; i++) mats[i] = overrideMat;
                    rend.sharedMaterials = mats;
                }
            }
            return visualHolder;
        }

        private static MyCobot280PiController.RevoluteJointBinding MakeJointBinding(string name, Transform pivot, float minDeg, float maxDeg) =>
            new MyCobot280PiController.RevoluteJointBinding { jointName = name, pivot = pivot, rosAxis = Vector3.forward, zeroLocalRotation = pivot.localRotation, minAngleDeg = minDeg, maxAngleDeg = maxDeg, directionSign = 1f };

        private static MyCobot280PiController.MimicJointBinding MakeGripperBinding(string name, Transform pivot, float multiplier) =>
            new MyCobot280PiController.MimicJointBinding { jointName = name, pivot = pivot, rosAxis = Vector3.forward, zeroLocalRotation = pivot.localRotation, multiplier = multiplier, offsetRad = 0f };

        internal static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        internal static GameObject CreateCylinder(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        internal static GameObject CreateSphere(string name, Transform parent, Vector3 localPos, float diameter, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * diameter;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        internal static GameObject DestroyCollider(GameObject go)
        {
            if (go == null) return null;
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            return go;
        }

        internal static Shader GetUrpLitShader() => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        internal static Material GetOrCreateMaterial(string matName, Color color, float metallic, float smoothness)
        {
            if (MatCache.TryGetValue(matName, out var cached) && cached != null) return cached;
            string path = $"{MaterialsFolder}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(GetUrpLitShader()); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = GetUrpLitShader();
            mat.SetColor("_BaseColor", color);
            mat.SetColor("_Color", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            MatCache[matName] = mat;
            return mat;
        }

        internal static Material GetOrCreateEmissiveMaterial(string matName, Color baseColor)
        {
            var mat = GetOrCreateMaterial(matName, baseColor, 0.05f, 0.72f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static Material GetOrCreateTransparentMaterial(string matName, Color color, float metallic, float smoothness)
        {
            var mat = GetOrCreateMaterial(matName, color, metallic, smoothness);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static Material GetOrCreateTiledUrpMaterial(string matName, string textureAssetPath, Color tint, float metallic, float smoothness, Vector2 tiling)
        {
            var mat = GetOrCreateTexturedUrpMaterial(matName, textureAssetPath, tint, metallic, smoothness);
            mat.SetTextureScale("_BaseMap", tiling);
            mat.SetTextureScale("_MainTex", tiling);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateTexturedUrpMaterial(string matName, string textureAssetPath, Color tint, float metallic, float smoothness)
        {
            var mat = GetOrCreateMaterial(matName, tint, metallic, smoothness);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(textureAssetPath);
            if (tex != null) { mat.SetTexture("_BaseMap", tex); mat.SetTexture("_MainTex", tex); }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static void SetBuildSettingsScene(string scenePath)
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        }
    }
}

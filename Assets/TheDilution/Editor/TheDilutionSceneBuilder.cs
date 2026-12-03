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
    /// One-click Unity 6.6 URP scene builder for The Dilution 3D Digital Twin.
    /// Constructs:
    ///   1. Full L-shaped T-slot aluminum enclosure, acrylic left panel, white panels, blue stepped deck,
    ///      top pump housing, 3 vertical dispensing tubes + 3 dilution cups + 3 load cells (LC1-LC3),
    ///      left breadboard/Arduino/DHT11 module, upper-left linear actuator, front E-Stop button,
    ///      purple USM/Cortex Maker/The Dilution signage decals, 6-slot Smart Pickup Tray, and upright Tower Light.
    ///   2. Official Elephant Robotics myCobot 280 Pi + 6-linkage Adaptive Electric Gripper
    ///      assembled with exact URDF kinematic transforms from elephantrobotics/mycobot_ros2.
    ///   3. Studio lighting, URP materials, OrbitCameraController, and DigitalTwinWebBridge.
    /// </summary>
    public static class TheDilutionSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/TheDilutionDigitalTwin.unity";
        /// <summary>
        /// Uniform display scale applied to TheDilution_DigitalTwin (machine + myCobot 280 Pi together)
        /// so both the enclosure and robot arm appear larger and easier to inspect in Unity & WebGL.
        /// </summary>
        public const float MachineDisplayScale = 2.40f;
        private const string MaterialsFolder = "Assets/TheDilution/Materials";
        private const string UrdfBaseFolder = "Assets/TheDilution/URDF/mycobot_280_pi";
        private const string ObjMeshFolder = "Assets/TheDilution/URDF/Meshes_OBJ";
        private const string DecalsFolder = "Assets/TheDilution/Textures/Decals";
        private const string EnvTexturesFolder = "Assets/TheDilution/Textures/Environment";

        private static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();

        [MenuItem("TheDilution/Build Complete Digital Twin Scene", false, 10)]
        public static void BuildCompleteSceneMenu()
        {
            BuildScene(interactiveDialog: true);
        }

        /// <summary>
        /// Entry point for headless Unity batchmode:
        /// -executeMethod TheDilution.Editor.TheDilutionSceneBuilder.BuildSceneBatch
        /// </summary>
        public static void BuildSceneBatch()
        {
            BuildScene(interactiveDialog: false);
        }

        public static void BuildScene(bool interactiveDialog)
        {
            MatCache.Clear();
            EnsureFolder(MaterialsFolder);
            EnsureFolder("Assets/Scenes");

            // Ensure URDF .dae models are imported cleanly with MyCobotModelPostprocessor settings
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Lighting & Studio Backdrop
            var studioFloorRenderer = BuildLightingAndStudio();

            // 2. Root hierarchy
            var root = new GameObject("TheDilution_DigitalTwin");
            var machineCtrl = root.AddComponent<TheDilutionMachineController>();

            // 3. Machine Enclosure, Panels, Extrusions, Decals, Dispensing Station, Electronics, Actuator, E-Stop, Tray
            BuildEnclosureAndHardware(root.transform, machineCtrl);

            // 4. Upright Controllable Red/Amber/Green Tower Light (mounted at upper-right near "Tower Light" decal)
            var towerLightCtrl = BuildUprightTowerLight(root.transform);
            machineCtrl.towerLight = towerLightCtrl;

            // 5. Official myCobot 280 Pi + Adaptive Gripper (Exact URDF kinematic rig)
            var robotCtrl = BuildMyCobot280Pi(root.transform);
            machineCtrl.robotArm = robotCtrl;

            // 6. Camera with OrbitCameraController
            var orbitCam = BuildMainCamera(studioFloorRenderer);

            // 7. WebGL Bridge ("DigitalTwinBridge" — exact name targeted by Dashboard JS SendMessage!)
            var bridgeObj = new GameObject("DigitalTwinBridge");
            var bridge = bridgeObj.AddComponent<DigitalTwinWebBridge>();
            bridge.robotArm = robotCtrl;
            bridge.towerLight = towerLightCtrl;
            bridge.machine = machineCtrl;
            bridge.orbitCamera = orbitCam;

            // Initialize default poses & tray state for clean editor preview
            robotCtrl.SetTargetAngles(new[] { 0f, 0f, 0f, 0f, 0f, -129f }, immediate: true);
            robotCtrl.SetGripperValue(100f, immediate: true);
            towerLightCtrl.SetModeFromString("green");
            machineCtrl.SetRoofInterlock(false);
            machineCtrl.SetEmergencyStop(false);

            // Uniformly enlarge the entire machine + myCobot 280 Pi assembly from floor level (Y = 0)
            root.transform.localScale = Vector3.one * MachineDisplayScale;
            if (towerLightCtrl.statusHaloLight != null)
            {
                towerLightCtrl.statusHaloLight.range *= MachineDisplayScale;
            }

            // Save Scene & Add as Primary Build Scene
            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildSettingsScene(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[TheDilution] Complete Digital Twin Scene built and saved to {ScenePath}");
            if (interactiveDialog)
            {
                EditorUtility.DisplayDialog(
                    "TheDilution Digital Twin Built",
                    $"Scene created successfully at:\n{ScenePath}\n\n" +
                    "• Official myCobot 280 Pi URDF + Adaptive Gripper assembled\n" +
                    "• Full Dilution enclosure, decals, 6-slot tray, and upright Tower Light ready\n\n" +
                    "Next: Press Play to preview live, or run 'TheDilution → Build & Publish WebGL to Dashboard'.",
                    "Awesome!"
                );
            }
        }

        // =====================================================================
        // 1. Lighting & ISO-5 Industrial Pharmaceutical Cleanroom Environment
        // =====================================================================

        private static Renderer BuildLightingAndStudio()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.76f, 0.85f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.58f, 0.65f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.28f, 0.34f);

            // Key Directional Light (crisp sterile overhead cleanroom illumination)
            var keyObj = new GameObject("KeyLight");
            var key = keyObj.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(0.98f, 0.99f, 1.0f);
            key.intensity = 1.35f;
            key.shadows = LightShadows.Soft;
            keyObj.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            // Cool Cleanroom Fill Light
            var fillObj = new GameObject("FillLight");
            var fill = fillObj.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.78f, 0.92f, 1.0f);
            fill.intensity = 0.55f;
            fill.shadows = LightShadows.None;
            fillObj.transform.rotation = Quaternion.Euler(30f, 135f, 0f);

            // Balanced Chamber Interior LED Light (no white blowout on cups/panels)
            var chamberLightObj = new GameObject("ChamberInteriorLight");
            var chamberLight = chamberLightObj.AddComponent<Light>();
            chamberLight.type = LightType.Point;
            chamberLight.color = new Color(0.94f, 0.98f, 1.0f);
            chamberLight.intensity = 0.52f;
            chamberLight.range = 1.45f * MachineDisplayScale;
            chamberLightObj.transform.position = new Vector3(0.0f, 0.50f, 0.12f) * MachineDisplayScale;

            return BuildPharmaceuticalCleanroomEnvironment();
        }

        private static Renderer BuildPharmaceuticalCleanroomEnvironment()
        {
            var envRoot = new GameObject("PharmaceuticalCleanroomLab").transform;

            // Industrial Pharmaceutical Cleanroom URP Materials
            Material matStainless = GetOrCreateMaterial("Pharma_StainlessSteel", new Color(0.74f, 0.78f, 0.81f), 0.84f, 0.66f);
            Material matStainlessDark = GetOrCreateMaterial("Pharma_StainlessFrame", new Color(0.54f, 0.58f, 0.62f), 0.78f, 0.52f);
            Material matBenchMat = GetOrCreateMaterial("Pharma_ESDMat", new Color(0.10f, 0.17f, 0.25f), 0.08f, 0.32f);
            Material matWallPanel = GetOrCreateMaterial("Pharma_CleanroomWall", new Color(0.86f, 0.90f, 0.93f), 0.04f, 0.42f);
            Material matWallAccent = GetOrCreateMaterial("Pharma_TealStripe", new Color(0.05f, 0.56f, 0.55f), 0.08f, 0.48f);
            Material matMullion = GetOrCreateMaterial("Pharma_AluMullion", new Color(0.68f, 0.73f, 0.77f), 0.78f, 0.58f);
            Material matFloor = GetOrCreateMaterial("Pharma_EpoxyFloor", new Color(0.72f, 0.79f, 0.84f), 0.06f, 0.56f);
            Material matFloorSeam = GetOrCreateMaterial("Pharma_EpoxySeam", new Color(0.56f, 0.64f, 0.71f), 0.05f, 0.35f);
            Material matCeiling = GetOrCreateMaterial("Pharma_CeilingPanel", new Color(0.90f, 0.93f, 0.95f), 0.02f, 0.30f);
            Material matHepaGrille = GetOrCreateMaterial("Pharma_HEPAGrille", new Color(0.64f, 0.70f, 0.74f), 0.68f, 0.42f);
            Material matWindowGlass = GetOrCreateTransparentMaterial("Pharma_CleanroomGlass", new Color(0.72f, 0.90f, 0.96f, 0.24f), 0.08f, 0.92f);
            Material matCorridorBack = GetOrCreateMaterial("Pharma_CorridorDepth", new Color(0.16f, 0.30f, 0.40f), 0.05f, 0.35f);
            Material matBezel = GetOrCreateMaterial("Pharma_MonitorBezel", new Color(0.08f, 0.11f, 0.15f), 0.35f, 0.45f);
            Material matAmberBottle = GetOrCreateTransparentMaterial("Pharma_AmberGlass", new Color(0.62f, 0.28f, 0.05f, 0.82f), 0.05f, 0.88f);
            Material matClearBottle = GetOrCreateTransparentMaterial("Pharma_ClearGlass", new Color(0.84f, 0.96f, 1.0f, 0.58f), 0.05f, 0.92f);
            Material matCapTeal = GetOrCreateMaterial("Pharma_CapTeal", new Color(0.04f, 0.72f, 0.64f), 0.05f, 0.55f);
            Material matCapBlue = GetOrCreateMaterial("Pharma_CapBlue", new Color(0.08f, 0.44f, 0.86f), 0.05f, 0.55f);
            Material matCapWhite = GetOrCreateMaterial("Pharma_CapWhite", new Color(0.94f, 0.96f, 0.97f), 0.02f, 0.45f);
            Material matBin = GetOrCreateMaterial("Pharma_SterileBin", new Color(0.14f, 0.48f, 0.68f), 0.05f, 0.38f);

            // Emissive Cleanroom LED Light Panels
            Material matLedTroffer = GetOrCreateEmissiveMaterial("Pharma_LEDTroffer", Color.white);
            matLedTroffer.SetColor("_EmissionColor", new Color(0.92f, 0.97f, 1.0f) * 2.2f);
            EditorUtility.SetDirty(matLedTroffer);

            float floorY = -1.45f;
            float ceilY = 4.40f;
            float roomH = ceilY - floorY;
            float roomMidY = (ceilY + floorY) * 0.5f;

            // --- A. Stainless-Steel Pharmaceutical Workbench (Top Surface = Y 0.00m) ---
            var benchRoot = new GameObject("StainlessPharmaWorkbench").transform;
            benchRoot.SetParent(envRoot, false);

            // Main stainless steel tabletop (4.8m wide x 2.6m deep)
            DestroyCollider(CreateBox("Workbench_Top", benchRoot, new Vector3(0f, -0.045f, 0.16f), new Vector3(4.80f, 0.09f, 2.65f), matStainless));
            // Rear sanitary stainless backsplash
            DestroyCollider(CreateBox("Workbench_Backsplash", benchRoot, new Vector3(0f, 0.12f, 1.46f), new Vector3(4.80f, 0.24f, 0.05f), matStainless));
            // Subtle anti-static ESD workpad directly beneath The Dilution machine
            DestroyCollider(CreateBox("Workbench_ESDMat", benchRoot, new Vector3(0f, -0.001f, 0.15f),
                new Vector3(0.86f * MachineDisplayScale, 0.005f, 0.94f * MachineDisplayScale), matBenchMat));

            // 4 Tubular stainless legs + crossbars + lower storage shelf
            float legH = 1.40f;
            float legY = -0.05f - legH * 0.5f;
            Vector2[] legXZ = { new Vector2(-2.22f, -1.00f), new Vector2(2.22f, -1.00f), new Vector2(-2.22f, 1.32f), new Vector2(2.22f, 1.32f) };
            for (int i = 0; i < legXZ.Length; i++)
            {
                DestroyCollider(CreateCylinder($"Workbench_Leg_{i + 1}", benchRoot, new Vector3(legXZ[i].x, legY, legXZ[i].y), new Vector3(0.085f, legH * 0.5f, 0.085f), matStainlessDark));
            }
            DestroyCollider(CreateBox("Workbench_LowerShelf", benchRoot, new Vector3(0f, -1.08f, 0.16f), new Vector3(4.45f, 0.05f, 2.30f), matStainlessDark));
            // Sterile storage totes on lower shelf
            DestroyCollider(CreateBox("SterileSupplyBin_L", benchRoot, new Vector3(-1.35f, -0.82f, 0.25f), new Vector3(0.75f, 0.45f, 0.65f), matBin));
            DestroyCollider(CreateBox("SterileSupplyBin_R", benchRoot, new Vector3(1.35f, -0.82f, 0.25f), new Vector3(0.75f, 0.45f, 0.65f), matBin));

            // --- B. Anti-Static Cleanroom Epoxy Floor & Grid Seams ---
            var floorObj = CreateBox("CleanroomEpoxyFloor", envRoot, new Vector3(0f, floorY - 0.04f, 0.2f), new Vector3(16.0f, 0.08f, 14.0f), matFloor);
            DestroyCollider(floorObj);
            for (float gx = -6.0f; gx <= 6.0f; gx += 1.5f)
            {
                DestroyCollider(CreateBox($"FloorSeamX_{gx:F1}", envRoot, new Vector3(gx, floorY + 0.002f, 0.2f), new Vector3(0.018f, 0.003f, 13.0f), matFloorSeam));
            }
            for (float gz = -5.5f; gz <= 4.5f; gz += 1.5f)
            {
                DestroyCollider(CreateBox($"FloorSeamZ_{gz:F1}", envRoot, new Vector3(0f, floorY + 0.002f, gz), new Vector3(15.0f, 0.003f, 0.018f), matFloorSeam));
            }

            // --- C. Modular Pharmaceutical Cleanroom Walls (Back, Left, Right) ---
            var wallsRoot = new GameObject("CleanroomModularWalls").transform;
            wallsRoot.SetParent(envRoot, false);

            float backZ = 2.95f;
            float sideX = 7.0f;

            // Back Wall + Left Wall + Right Wall + Front-behind-camera backdrop wall (so 360° orbiting stays inside the cleanroom!)
            DestroyCollider(CreateBox("Wall_Back", wallsRoot, new Vector3(0f, roomMidY, backZ), new Vector3(14.2f, roomH, 0.14f), matWallPanel));
            DestroyCollider(CreateBox("Wall_Left", wallsRoot, new Vector3(-sideX, roomMidY, -1.0f), new Vector3(0.14f, roomH, 12.0f), matWallPanel));
            DestroyCollider(CreateBox("Wall_Right", wallsRoot, new Vector3(sideX, roomMidY, -1.0f), new Vector3(0.14f, roomH, 12.0f), matWallPanel));
            DestroyCollider(CreateBox("Wall_RearCameraSide", wallsRoot, new Vector3(0f, roomMidY, -6.9f), new Vector3(14.2f, roomH, 0.14f), matWallPanel));

            // Sanitary Stainless Kickplates & Medical Teal Stripe along back & side walls
            DestroyCollider(CreateBox("Kickplate_Back", wallsRoot, new Vector3(0f, floorY + 0.14f, backZ - 0.08f), new Vector3(14.0f, 0.28f, 0.03f), matStainlessDark));
            DestroyCollider(CreateBox("Kickplate_Left", wallsRoot, new Vector3(-sideX + 0.08f, floorY + 0.14f, -1.0f), new Vector3(0.03f, 0.28f, 11.8f), matStainlessDark));
            DestroyCollider(CreateBox("Kickplate_Right", wallsRoot, new Vector3(sideX - 0.08f, floorY + 0.14f, -1.0f), new Vector3(0.03f, 0.28f, 11.8f), matStainlessDark));

            DestroyCollider(CreateBox("TealStripe_Back", wallsRoot, new Vector3(0f, 0.22f, backZ - 0.075f), new Vector3(14.0f, 0.12f, 0.015f), matWallAccent));
            DestroyCollider(CreateBox("TealStripe_Left", wallsRoot, new Vector3(-sideX + 0.075f, 0.22f, -1.0f), new Vector3(0.015f, 0.12f, 11.8f), matWallAccent));
            DestroyCollider(CreateBox("TealStripe_Right", wallsRoot, new Vector3(sideX - 0.075f, 0.22f, -1.0f), new Vector3(0.015f, 0.12f, 11.8f), matWallAccent));

            // Vertical Aluminum Cleanroom Panel Mullions on Back Wall
            for (float mx = -6.0f; mx <= 6.0f; mx += 1.5f)
            {
                DestroyCollider(CreateBox($"Mullion_Back_{mx:F1}", wallsRoot, new Vector3(mx, roomMidY, backZ - 0.075f), new Vector3(0.045f, roomH, 0.03f), matMullion));
            }

            // --- D. Back-Left Cleanroom Observation Window (looks into sterile corridor) ---
            var winRoot = new GameObject("ObservationWindow").transform;
            winRoot.SetParent(wallsRoot, false);
            winRoot.localPosition = new Vector3(-3.35f, 1.55f, backZ - 0.08f);

            DestroyCollider(CreateBox("Win_CorridorDepth", winRoot, new Vector3(0f, 0f, 0.02f), new Vector3(2.90f, 1.75f, 0.02f), matCorridorBack));
            DestroyCollider(CreateBox("Win_CorridorLightBar", winRoot, new Vector3(0f, 0.72f, 0.005f), new Vector3(2.50f, 0.08f, 0.02f), matLedTroffer));
            DestroyCollider(CreateBox("Win_Glass", winRoot, new Vector3(0f, 0f, -0.01f), new Vector3(2.88f, 1.72f, 0.015f), matWindowGlass));
            // Window Aluminum Frame & Center Divider
            DestroyCollider(CreateBox("Win_TopBar", winRoot, new Vector3(0f, 0.89f, -0.02f), new Vector3(3.04f, 0.08f, 0.06f), matMullion));
            DestroyCollider(CreateBox("Win_BotBar", winRoot, new Vector3(0f, -0.89f, -0.02f), new Vector3(3.04f, 0.08f, 0.06f), matMullion));
            DestroyCollider(CreateBox("Win_LeftBar", winRoot, new Vector3(-1.48f, 0f, -0.02f), new Vector3(0.08f, 1.84f, 0.06f), matMullion));
            DestroyCollider(CreateBox("Win_RightBar", winRoot, new Vector3(1.48f, 0f, -0.02f), new Vector3(0.08f, 1.84f, 0.06f), matMullion));
            DestroyCollider(CreateBox("Win_CenterBar", winRoot, new Vector3(0f, 0f, -0.02f), new Vector3(0.055f, 1.76f, 0.05f), matMullion));

            // --- E. Wall-Mounted ISO-5 Cleanroom Signage & GMP Environmental Monitor ---
            // Center-top ISO-5 Sign (directly visible above The Dilution machine!)
            var signBezel = CreateBox("ISO5_SignFrame", wallsRoot, new Vector3(0f, 3.22f, backZ - 0.10f), new Vector3(3.52f, 0.90f, 0.04f), matBezel);
            DestroyCollider(signBezel);
            CreateEnvQuad(wallsRoot, "ISO5_SignFace", "pharma_cleanroom_sign.png",
                new Vector3(0f, 3.22f, backZ - 0.125f), Quaternion.identity, new Vector2(3.42f, 0.855f), emissiveBoost: 0.25f);

            // Right-back GMP Environmental Monitor Display
            var monBezel = CreateBox("GMP_MonitorBezel", wallsRoot, new Vector3(3.25f, 1.85f, backZ - 0.10f), new Vector3(2.05f, 1.18f, 0.05f), matBezel);
            DestroyCollider(monBezel);
            CreateEnvQuad(wallsRoot, "GMP_MonitorScreen", "pharma_monitor_screen.png",
                new Vector3(3.25f, 1.85f, backZ - 0.130f), Quaternion.identity, new Vector2(1.96f, 1.10f), emissiveBoost: 0.45f);

            // --- F. Back-Right Stainless Reagent Wall Shelf + Pharmaceutical Bottles ---
            var shelfRoot = new GameObject("PharmaReagentShelf").transform;
            shelfRoot.SetParent(wallsRoot, false);
            shelfRoot.localPosition = new Vector3(3.25f, 0.78f, backZ - 0.26f);
            DestroyCollider(CreateBox("ReagentShelf_Deck", shelfRoot, Vector3.zero, new Vector3(2.10f, 0.04f, 0.38f), matStainless));
            DestroyCollider(CreateBox("ReagentShelf_BracketL", shelfRoot, new Vector3(-0.82f, -0.14f, 0.12f), new Vector3(0.04f, 0.24f, 0.12f), matStainlessDark));
            DestroyCollider(CreateBox("ReagentShelf_BracketR", shelfRoot, new Vector3(0.82f, -0.14f, 0.12f), new Vector3(0.04f, 0.24f, 0.12f), matStainlessDark));

            float[] bx = { -0.78f, -0.46f, -0.14f, 0.18f, 0.50f, 0.80f };
            for (int i = 0; i < bx.Length; i++)
            {
                bool amber = (i % 2 == 0);
                float h = (i % 3 == 0) ? 0.30f : 0.24f;
                CreatePharmaBottle(shelfRoot, $"ShelfBottle_{i + 1}", new Vector3(bx[i], 0.02f, 0f), 0.11f, h,
                    amber ? matAmberBottle : matClearBottle, amber ? matCapWhite : (i % 3 == 1 ? matCapTeal : matCapBlue));
            }

            // --- G. Suspended Cleanroom Ceiling, HEPA Filters & Linear LED Troffers ---
            var ceilRoot = new GameObject("CleanroomCeilingHEPA").transform;
            ceilRoot.SetParent(envRoot, false);
            DestroyCollider(CreateBox("Ceiling_Slab", ceilRoot, new Vector3(0f, ceilY, -1.0f), new Vector3(14.4f, 0.12f, 12.2f), matCeiling));

            // 2 Central Laminar-Flow HEPA Filter Units right over the workcell
            DestroyCollider(CreateBox("HEPA_Unit_L", ceilRoot, new Vector3(-0.95f, ceilY - 0.08f, 0.25f), new Vector3(1.55f, 0.08f, 1.55f), matHepaGrille));
            DestroyCollider(CreateBox("HEPA_Unit_R", ceilRoot, new Vector3(0.95f, ceilY - 0.08f, 0.25f), new Vector3(1.55f, 0.08f, 1.55f), matHepaGrille));

            // 4 Linear Cleanroom Recessed LED Light Panels
            Vector3[] troffers = {
                new Vector3(-3.3f, ceilY - 0.07f, 0.3f),
                new Vector3(3.3f, ceilY - 0.07f, 0.3f),
                new Vector3(-1.5f, ceilY - 0.07f, -2.2f),
                new Vector3(1.5f, ceilY - 0.07f, -2.2f)
            };
            for (int i = 0; i < troffers.Length; i++)
            {
                DestroyCollider(CreateBox($"Ceiling_LEDTroffer_{i + 1}", ceilRoot, troffers[i], new Vector3(2.2f, 0.04f, 0.45f), matLedTroffer));
            }

            // --- H. Flanking Pharmaceutical Lab Props on Stainless Workbench ---
            var propsRoot = new GameObject("PharmaWorkbenchProps").transform;
            propsRoot.SetParent(envRoot, false);

            // Left side: Sterile Glass Vial Rack (2 rows x 4 vials)
            var rackRoot = new GameObject("SterileVialRack").transform;
            rackRoot.SetParent(propsRoot, false);
            rackRoot.localPosition = new Vector3(-1.68f, 0.0f, 0.10f);
            DestroyCollider(CreateBox("VialRack_Base", rackRoot, new Vector3(0f, 0.025f, 0f), new Vector3(0.56f, 0.05f, 0.34f), matStainlessDark));
            DestroyCollider(CreateBox("VialRack_TopBar", rackRoot, new Vector3(0f, 0.13f, 0f), new Vector3(0.54f, 0.015f, 0.32f), matStainless));
            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    float vx = -0.18f + c * 0.12f;
                    float vz = -0.075f + r * 0.15f;
                    Material capM = ((r + c) % 2 == 0) ? matCapTeal : matCapBlue;
                    CreatePharmaBottle(rackRoot, $"RackVial_{r}_{c}", new Vector3(vx, 0.05f, vz), 0.055f, 0.15f, matClearBottle, capM);
                }
            }

            // Right side: Stainless Instrument Tray + 2 Large Sterile Diluent Carboys
            var rightProps = new GameObject("DiluentReagentStation").transform;
            rightProps.SetParent(propsRoot, false);
            rightProps.localPosition = new Vector3(1.68f, 0.0f, 0.15f);
            DestroyCollider(CreateBox("StainlessInstrumentTray", rightProps, new Vector3(0f, 0.018f, -0.25f), new Vector3(0.54f, 0.036f, 0.36f), matStainless));
            CreatePharmaBottle(rightProps, "DiluentCarboy_Saline", new Vector3(-0.12f, 0.0f, 0.32f), 0.20f, 0.44f, matClearBottle, matCapTeal);
            CreatePharmaBottle(rightProps, "DiluentCarboy_Buffer", new Vector3(0.16f, 0.0f, 0.36f), 0.18f, 0.38f, matAmberBottle, matCapWhite);

            return floorObj.GetComponent<Renderer>();
        }

        internal static void ResetCacheAndFolders()
        {
            MatCache.Clear();
            EnsureFolder(MaterialsFolder);
            EnsureFolder("Assets/Scenes");
        }

        internal static void BuildCompleteMachineInScene(
            Transform parent,
            out TheDilutionMachineController machineCtrl,
            out TowerLightController towerLightCtrl,
            out MyCobot280PiController robotCtrl)
        {
            machineCtrl = parent.gameObject.AddComponent<TheDilutionMachineController>();
            BuildEnclosureAndHardware(parent, machineCtrl);
            towerLightCtrl = BuildUprightTowerLight(parent);
            machineCtrl.towerLight = towerLightCtrl;
            robotCtrl = BuildMyCobot280Pi(parent);
            machineCtrl.robotArm = robotCtrl;

            var autoCtrl = parent.gameObject.AddComponent<AutonomousDilutionController>();
            autoCtrl.robotArm = robotCtrl;
            autoCtrl.machine = machineCtrl;
            autoCtrl.towerLight = towerLightCtrl;
            autoCtrl.autoRunOnStart = true;

            robotCtrl.SetTargetAngles(new[] { 0f, 0f, 0f, 0f, 0f, -129f }, immediate: true);
            robotCtrl.SetGripperValue(100f, immediate: true);
            towerLightCtrl.SetModeFromString("auto");
            machineCtrl.SetRoofInterlock(false);
            machineCtrl.SetEmergencyStop(false);
        }

        internal static void CreatePharmaBottle(Transform parent, string name, Vector3 basePos, float diameter, float height, Material glassMat, Material capMat)
        {
            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            go.localPosition = basePos;

            float bodyH = height * 0.72f;
            float neckH = height * 0.14f;
            float capH = height * 0.14f;
            DestroyCollider(CreateCylinder("Body", go, new Vector3(0f, bodyH * 0.5f, 0f), new Vector3(diameter, bodyH * 0.5f, diameter), glassMat));
            DestroyCollider(CreateCylinder("Neck", go, new Vector3(0f, bodyH + neckH * 0.5f, 0f), new Vector3(diameter * 0.48f, neckH * 0.5f, diameter * 0.48f), glassMat));
            DestroyCollider(CreateCylinder("Cap", go, new Vector3(0f, bodyH + neckH + capH * 0.5f, 0f), new Vector3(diameter * 0.54f, capH * 0.5f, diameter * 0.54f), capMat));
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

            var mat = GetOrCreateTexturedUrpMaterial($"Env_{Path.GetFileNameWithoutExtension(pngFileName)}",
                $"{EnvTexturesFolder}/{pngFileName}", Color.white, 0f, 0.35f);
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

        private static OrbitCameraController BuildMainCamera(Renderer studioFloor)
        {
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.14f, 0.20f, 1f);
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 40f;

            var orbit = camObj.AddComponent<OrbitCameraController>();
            orbit.studioFloorRenderer = studioFloor;
            orbit.SetPreset("iso");
            return orbit;
        }

        // =====================================================================
        // 2. Physical Enclosure, Frame, Panels, Decals, Hardware & 6-Slot Tray
        // =====================================================================

        private static void BuildEnclosureAndHardware(Transform parent, TheDilutionMachineController ctrl)
        {
            var encRoot = new GameObject("MachineEnclosure").transform;
            encRoot.SetParent(parent, false);

            // Shared URP Materials
            Material matAlu = GetOrCreateMaterial("AluminumExtrusion", new Color(0.76f, 0.79f, 0.82f), 0.82f, 0.62f);
            Material matAluSlot = GetOrCreateMaterial("AluminumSlotDark", new Color(0.28f, 0.31f, 0.35f), 0.55f, 0.35f);
            Material matWhitePanel = GetOrCreateMaterial("WhiteEnclosurePanel", new Color(0.94f, 0.95f, 0.96f), 0.02f, 0.42f);
            Material matWhiteBox = GetOrCreateMaterial("WhiteTopBox", new Color(0.92f, 0.93f, 0.94f), 0.0f, 0.25f);
            Material matBlueDeck = GetOrCreateMaterial("BlueInternalDeck", new Color(0.14f, 0.36f, 0.84f), 0.04f, 0.38f);
            Material matAcrylic = GetOrCreateTransparentMaterial("ClearAcrylic", new Color(0.84f, 0.94f, 1.0f, 0.16f), 0.05f, 0.92f);
            Material matDarkMetal = GetOrCreateMaterial("DarkHardwareMetal", new Color(0.14f, 0.16f, 0.19f), 0.65f, 0.48f);
            Material matChrome = GetOrCreateMaterial("BrushedChrome", new Color(0.85f, 0.88f, 0.91f), 0.92f, 0.82f);
            Material matTube = GetOrCreateTransparentMaterial("SiliconeTubing", new Color(0.88f, 0.95f, 1.0f, 0.55f), 0.0f, 0.75f);
            Material matCup = GetOrCreateMaterial("WhiteDilutionCup", new Color(0.96f, 0.96f, 0.95f), 0.0f, 0.32f);
            Material matLiquid = GetOrCreateTransparentMaterial("DilutionLiquid", new Color(0.18f, 0.72f, 0.92f, 0.68f), 0.0f, 0.88f);
            Material matStrap = GetOrCreateMaterial("BlackStrap", new Color(0.08f, 0.08f, 0.09f), 0.05f, 0.20f);
            Material matYellow = GetOrCreateMaterial("SafetyYellow", new Color(0.96f, 0.78f, 0.06f), 0.08f, 0.55f);
            Material matRedBtn = GetOrCreateMaterial("EmergencyRed", new Color(0.86f, 0.10f, 0.10f), 0.06f, 0.62f);

            // Dimensions (meters):
            // X: [-0.37, +0.37] (0.74m wide)
            // Main Upper Chamber Z: [-0.08, +0.48] (0.56m deep), Y: [0.00, 0.58]
            // Front Lower Console Z: [-0.34, -0.08] (0.26m deep), Y: [0.00, 0.22]
            float b = 0.022f; // 2020 T-slot profile thickness
            float xL = -0.36f, xR = 0.36f;
            float yBot = 0.011f, yMid = 0.21f, yTop = 0.569f;
            float zFront = -0.33f, zStep = -0.08f, zBack = 0.47f;

            // --- A. T-Slot Aluminum Extrusion Frame ---
            var frameRoot = new GameObject("AluminumFrame").transform;
            frameRoot.SetParent(encRoot, false);

            // Vertical columns
            CreateBeam(frameRoot, "Col_BackLeft", new Vector3(xL, 0.29f, zBack), new Vector3(b, 0.58f, b), matAlu, matAluSlot);
            CreateBeam(frameRoot, "Col_BackRight", new Vector3(xR, 0.29f, zBack), new Vector3(b, 0.58f, b), matAlu, matAluSlot);
            CreateBeam(frameRoot, "Col_MidLeft", new Vector3(xL, 0.29f, zStep), new Vector3(b, 0.58f, b), matAlu, matAluSlot);
            CreateBeam(frameRoot, "Col_MidRight", new Vector3(xR, 0.29f, zStep), new Vector3(b, 0.58f, b), matAlu, matAluSlot);
            CreateBeam(frameRoot, "Col_FrontLeft", new Vector3(xL, 0.11f, zFront), new Vector3(b, 0.22f, b), matAlu, matAluSlot);
            CreateBeam(frameRoot, "Col_FrontRight", new Vector3(xR, 0.11f, zFront), new Vector3(b, 0.22f, b), matAlu, matAluSlot);

            // Horizontal X rails (width = 0.74m)
            CreateBeam(frameRoot, "RailX_TopFront", new Vector3(0f, yTop, zStep), new Vector3(0.742f, b, b), matAlu, matAluSlot);
            CreateBeam(frameRoot, "RailX_TopBack", new Vector3(0f, yTop, zBack), new Vector3(0.742f, b, b), matAlu, matAluSlot);
            CreateBeam(frameRoot, "RailX_BotBack", new Vector3(0f, yBot, zBack), new Vector3(0.742f, b, b), matAlu, matAluSlot);
            CreateBeam(frameRoot, "RailX_MidStep", new Vector3(0f, yMid, zStep), new Vector3(0.742f, b, b), matAlu, matAluSlot);
            CreateBeam(frameRoot, "RailX_ConsoleTop", new Vector3(0f, yMid, zFront), new Vector3(0.742f, b, b), matAlu, matAluSlot);
            CreateBeam(frameRoot, "RailX_ConsoleBot", new Vector3(0f, yBot, zFront), new Vector3(0.742f, b, b), matAlu, matAluSlot);

            // Horizontal Z rails
            CreateBeam(frameRoot, "RailZ_TopLeft", new Vector3(xL, yTop, 0.195f), new Vector3(b, b, 0.572f), matAlu, matAluSlot);
            CreateBeam(frameRoot, "RailZ_TopRight", new Vector3(xR, yTop, 0.195f), new Vector3(b, b, 0.572f), matAlu, matAluSlot);
            CreateBeam(frameRoot, "RailZ_BotLeft", new Vector3(xL, yBot, 0.07f), new Vector3(b, b, 0.822f), matAlu, matAluSlot);
            CreateBeam(frameRoot, "RailZ_BotRight", new Vector3(xR, yBot, 0.07f), new Vector3(b, b, 0.822f), matAlu, matAluSlot);
            CreateBeam(frameRoot, "RailZ_ConsoleLeft", new Vector3(xL, yMid, -0.205f), new Vector3(b, b, 0.272f), matAlu, matAluSlot);
            CreateBeam(frameRoot, "RailZ_ConsoleRight", new Vector3(xR, yMid, -0.205f), new Vector3(b, b, 0.272f), matAlu, matAluSlot);

            // --- B. Exterior White & Clear Acrylic Panels ---
            var panelsRoot = new GameObject("EnclosurePanels").transform;
            panelsRoot.SetParent(encRoot, false);

            // Solid base bottom plate
            DestroyCollider(CreateBox("Panel_Bottom", panelsRoot, new Vector3(0f, 0.005f, 0.07f), new Vector3(0.72f, 0.008f, 0.80f), matWhitePanel));
            // Solid white back panel
            DestroyCollider(CreateBox("Panel_Back", panelsRoot, new Vector3(0f, 0.29f, 0.478f), new Vector3(0.74f, 0.58f, 0.006f), matWhitePanel));
            // Solid white roof panel
            DestroyCollider(CreateBox("Panel_Roof", panelsRoot, new Vector3(0f, 0.582f, 0.195f), new Vector3(0.74f, 0.008f, 0.57f), matWhitePanel));
            // Front console top white deck
            DestroyCollider(CreateBox("Panel_ConsoleTop", panelsRoot, new Vector3(0f, 0.222f, -0.205f), new Vector3(0.73f, 0.008f, 0.265f), matWhitePanel));
            // Front console vertical white face
            DestroyCollider(CreateBox("Panel_ConsoleFront", panelsRoot, new Vector3(0f, 0.11f, -0.342f), new Vector3(0.74f, 0.222f, 0.006f), matWhitePanel));

            // Right side L-shaped solid white panels (Upper main + Lower front console, leaving rear cable cutout detail)
            DestroyCollider(CreateBox("Panel_RightUpper", panelsRoot, new Vector3(0.372f, 0.39f, 0.195f), new Vector3(0.006f, 0.38f, 0.57f), matWhitePanel));
            DestroyCollider(CreateBox("Panel_RightLowerFront", panelsRoot, new Vector3(0.372f, 0.11f, -0.02f), new Vector3(0.006f, 0.22f, 0.65f), matWhitePanel));
            // Rear-right hinged cable access flap (seen in Photo 2!)
            var cableFlap = CreateBox("Panel_RightCableFlap", panelsRoot, new Vector3(0.395f, 0.11f, 0.40f), new Vector3(0.006f, 0.17f, 0.11f), matWhitePanel);
            cableFlap.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            DestroyCollider(cableFlap);

            // Clear Acrylic Left Side Panels (Upper + Lower Console, matching Photo 1!)
            DestroyCollider(CreateBox("Panel_LeftAcrylicUpper", panelsRoot, new Vector3(-0.372f, 0.29f, 0.195f), new Vector3(0.005f, 0.55f, 0.54f), matAcrylic));
            DestroyCollider(CreateBox("Panel_LeftAcrylicConsole", panelsRoot, new Vector3(-0.372f, 0.11f, -0.205f), new Vector3(0.005f, 0.19f, 0.24f), matAcrylic));

            // Top White Pump & Electronics Box sitting on top of the frame (visible in both photos)
            DestroyCollider(CreateBox("TopHousingBox", panelsRoot, new Vector3(0.02f, 0.658f, 0.21f), new Vector3(0.56f, 0.145f, 0.42f), matWhiteBox));

            // --- C. Purple Machine Signage Decals ---
            var decalsRoot = new GameObject("MachineDecals").transform;
            decalsRoot.SetParent(encRoot, false);

            // Front console vertical face (facing -Z toward operator)
            CreateDecalQuad(decalsRoot, "Decal_CortexMaker", "decal_cortex_maker.png",
                new Vector3(-0.185f, 0.155f, -0.3465f), Quaternion.identity, new Vector2(0.28f, 0.068f));
            CreateDecalQuad(decalsRoot, "Decal_TheDilution", "decal_the_dilution.png",
                new Vector3(0.215f, 0.155f, -0.3465f), Quaternion.identity, new Vector2(0.22f, 0.056f));
            CreateDecalQuad(decalsRoot, "Decal_USM_CS", "decal_usm_cs.png",
                new Vector3(0.02f, 0.045f, -0.3465f), Quaternion.identity, new Vector2(0.26f, 0.042f));

            // Front console top deck around Emergency Stop (facing +Y up)
            CreateDecalQuad(decalsRoot, "Decal_Emergency", "decal_emergency.png",
                new Vector3(0.18f, 0.227f, -0.145f), Quaternion.Euler(90f, 0f, 0f), new Vector2(0.14f, 0.042f));
            CreateDecalQuad(decalsRoot, "Decal_Button", "decal_button.png",
                new Vector3(0.23f, 0.227f, -0.275f), Quaternion.Euler(90f, 0f, 0f), new Vector2(0.12f, 0.038f));

            // Right side upper-front exterior ("Tower Light", facing +X right)
            CreateDecalQuad(decalsRoot, "Decal_TowerLight", "decal_tower_light.png",
                new Vector3(0.3765f, 0.505f, 0.02f), Quaternion.Euler(0f, -90f, 0f), new Vector2(0.17f, 0.050f));

            // --- D. Internal Blue Stepped Base Deck ---
            var deckRoot = new GameObject("InternalBlueDeck").transform;
            deckRoot.SetParent(encRoot, false);

            // Main recessed robot mounting floor (lower bay gives ~50cm headroom for myCobot 280 Pi + gripper at 1:1 scale)
            DestroyCollider(CreateBox("BlueDeck_Center", deckRoot, new Vector3(-0.08f, 0.065f, 0.19f), new Vector3(0.30f, 0.015f, 0.52f), matBlueDeck));
            // Left elevated electronics ledge
            DestroyCollider(CreateBox("BlueDeck_LeftShelf", deckRoot, new Vector3(-0.28f, 0.205f, 0.19f), new Vector3(0.14f, 0.018f, 0.52f), matBlueDeck));
            // Right elevated mixing/load-cell platform
            DestroyCollider(CreateBox("BlueDeck_RightPlatform", deckRoot, new Vector3(0.19f, 0.205f, 0.22f), new Vector3(0.30f, 0.018f, 0.46f), matBlueDeck));
            // Support risers connecting recessed center bay up to left/right blue shelves
            DestroyCollider(CreateBox("BlueDeck_LeftRiser", deckRoot, new Vector3(-0.21f, 0.135f, 0.19f), new Vector3(0.012f, 0.14f, 0.52f), matBlueDeck));
            DestroyCollider(CreateBox("BlueDeck_RightRiser", deckRoot, new Vector3(0.04f, 0.135f, 0.22f), new Vector3(0.012f, 0.14f, 0.46f), matBlueDeck));

            // --- E. 3-Pump Mixing & Load Cell Station (3 Slots Aligned Vertically Back-to-Front along Z) ---
            var mixingRoot = new GameObject("MixingAndWeighingStation").transform;
            mixingRoot.SetParent(encRoot, false);

            // Aligned vertically (back-to-front along Z) on the right blue platform, matching the physical machine:
            // Right column = 3 white mixing cups + 3 dispensing tubes/straps; Left column = 3 load cells (LC1..LC3)
            float[] slotZs = { 0.365f, 0.230f, 0.095f };
            float cupX = 0.265f;
            float lcX = 0.125f;
            ctrl.mixingCupLiquids = new Transform[3];

            for (int i = 0; i < 3; i++)
            {
                float sz = slotZs[i];

                // White Mixing Cup (right column, aligned back-to-front)
                var cupObj = CreateCylinder($"DilutionCup_{i + 1}", mixingRoot, new Vector3(cupX, 0.262f, sz), new Vector3(0.072f, 0.048f, 0.072f), matCup);
                DestroyCollider(cupObj);

                // Rim ring
                var rim = CreateCylinder($"DilutionCupRim_{i + 1}", mixingRoot, new Vector3(cupX, 0.308f, sz), new Vector3(0.078f, 0.005f, 0.078f), matCup);
                DestroyCollider(rim);

                // Translucent liquid surface inside cup
                var liq = CreateCylinder($"DilutionLiquid_{i + 1}", mixingRoot, new Vector3(cupX, 0.278f, sz), new Vector3(0.064f, 0.025f, 0.064f), matLiquid);
                DestroyCollider(liq);
                ctrl.mixingCupLiquids[i] = liq.transform;

                // Vertical Dispensing Support Rod descending from ceiling into cup
                DestroyCollider(CreateCylinder($"DispenserRod_{i + 1}", mixingRoot, new Vector3(cupX + 0.015f, 0.465f, sz), new Vector3(0.012f, 0.115f, 0.012f), matWhitePanel));
                // Silicone Tubing bundled alongside rod
                DestroyCollider(CreateCylinder($"DispenserTube_{i + 1}", mixingRoot, new Vector3(cupX, 0.445f, sz), new Vector3(0.008f, 0.135f, 0.008f), matTube));
                // Black Velcro Strap holding tubing
                DestroyCollider(CreateBox($"DispenserStrap_{i + 1}", mixingRoot, new Vector3(cupX + 0.007f, 0.455f, sz), new Vector3(0.028f, 0.018f, 0.022f), matStrap));

                // White Circular Load Cell Platform (LC1, LC2, LC3) in parallel vertical column facing the robot arm
                DestroyCollider(CreateCylinder($"LoadCellBase_{i + 1}", mixingRoot, new Vector3(lcX, 0.222f, sz), new Vector3(0.058f, 0.009f, 0.058f), matCup));
                DestroyCollider(CreateCylinder($"LoadCellRim_{i + 1}", mixingRoot, new Vector3(lcX, 0.233f, sz), new Vector3(0.050f, 0.004f, 0.050f), matWhitePanel));
            }

            // --- F. Left-Side Electronics Breadboard, Controller & Blue DHT11 Sensor ---
            var elecRoot = new GameObject("LeftElectronicsModule").transform;
            elecRoot.SetParent(encRoot, false);

            Material matPcb = GetOrCreateMaterial("ArduinoPCB", new Color(0.06f, 0.32f, 0.48f), 0.15f, 0.45f);
            Material matDht = GetOrCreateMaterial("DHT11Blue", new Color(0.12f, 0.58f, 0.92f), 0.05f, 0.42f);

            DestroyCollider(CreateBox("Breadboard", elecRoot, new Vector3(-0.28f, 0.221f, 0.08f), new Vector3(0.065f, 0.012f, 0.14f), matWhitePanel));
            DestroyCollider(CreateBox("MicrocontrollerBoard", elecRoot, new Vector3(-0.285f, 0.224f, 0.23f), new Vector3(0.055f, 0.014f, 0.085f), matPcb));
            DestroyCollider(CreateBox("DHT11Sensor", elecRoot, new Vector3(-0.275f, 0.238f, 0.06f), new Vector3(0.016f, 0.020f, 0.012f), matDht));

            // --- G. Upper-Left Horizontal Linear Actuator (Roof Interlock Mechanism) ---
            var actRoot = new GameObject("LinearActuator").transform;
            actRoot.SetParent(encRoot, false);
            actRoot.localPosition = new Vector3(-0.315f, 0.495f, -0.02f);

            // Gearbox housing + green QC sticker accent
            DestroyCollider(CreateBox("ActuatorGearbox", actRoot, new Vector3(0f, -0.015f, 0f), new Vector3(0.046f, 0.085f, 0.048f), matWhitePanel));
            DestroyCollider(CreateCylinder("ActuatorQCBadge", actRoot, new Vector3(0f, -0.018f, -0.025f), new Vector3(0.016f, 0.002f, 0.016f),
                GetOrCreateMaterial("QCGreen", new Color(0.18f, 0.72f, 0.34f), 0f, 0.3f))).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // Outer actuator tube along +Z
            var barrel = CreateCylinder("ActuatorBarrel", actRoot, new Vector3(0f, 0.01f, 0.11f), new Vector3(0.036f, 0.095f, 0.036f), matAlu);
            barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            DestroyCollider(barrel);

            // Extending steel piston rod
            var rodObj = CreateCylinder("ActuatorPistonRod", actRoot, new Vector3(0f, 0.01f, 0.22f), new Vector3(0.016f, 0.075f, 0.016f), matChrome);
            rodObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            DestroyCollider(rodObj);
            ctrl.linearActuatorRod = rodObj.transform;
            ctrl.actuatorClosedLocalPos = new Vector3(0f, 0.01f, 0.21f);
            ctrl.actuatorOpenLocalPos = new Vector3(0f, 0.01f, 0.29f);

            // Safety interlock status LED on gearbox
            var ilLed = CreateSphere("InterlockStatusLED", actRoot, new Vector3(0.025f, 0.012f, -0.01f), 0.012f,
                GetOrCreateEmissiveMaterial("InterlockLEDMat", new Color(0.08f, 0.92f, 0.55f)));
            DestroyCollider(ilLed);
            ctrl.interlockStatusLed = ilLed.GetComponent<Renderer>();

            // --- H. Front Emergency Stop Button (Clickable!) ---
            var estopRoot = new GameObject("EmergencyStopAssembly").transform;
            estopRoot.SetParent(encRoot, false);
            estopRoot.localPosition = new Vector3(0.21f, 0.226f, -0.21f);
            var estopInteract = estopRoot.gameObject.AddComponent<DigitalTwinInteractable>();
            estopInteract.actionId = "estop";

            // Yellow base collar + black ring + clickable collider
            CreateCylinder("EStop_YellowRing", estopRoot, new Vector3(0f, 0.005f, 0f), new Vector3(0.068f, 0.005f, 0.068f), matYellow);
            DestroyCollider(CreateCylinder("EStop_Stem", estopRoot, new Vector3(0f, 0.018f, 0f), new Vector3(0.024f, 0.014f, 0.024f), matDarkMetal));
            var eCap = CreateCylinder("EStop_MushroomCap", estopRoot, new Vector3(0f, 0.032f, 0f), new Vector3(0.048f, 0.010f, 0.048f), matRedBtn);
            ctrl.eStopCapTransform = eCap.transform;
            ctrl.eStopReleasedLocalY = 0.032f;
            ctrl.eStopPressedLocalY = 0.021f;

            // --- I. 6-Slot Smart Medicine Pickup Tray (2 Rows x 3 Columns, Clickable!) ---
            BuildSmartPickupTray(encRoot, ctrl);
        }

        private static void BuildSmartPickupTray(Transform parent, TheDilutionMachineController ctrl)
        {
            var trayRoot = new GameObject("SmartPickupTray_6Slot").transform;
            trayRoot.SetParent(parent, false);
            // Mounted neatly on the front-left/center console deck, clear of the right-side E-Stop
            trayRoot.localPosition = new Vector3(-0.135f, 0.226f, -0.205f);

            Material matTrayBase = GetOrCreateMaterial("SmartTrayBase", new Color(0.09f, 0.14f, 0.24f), 0.25f, 0.45f);
            Material matTrayTrim = GetOrCreateMaterial("SmartTrayTrim", new Color(0.02f, 0.52f, 0.78f), 0.35f, 0.55f);
            Material matSlotPad = GetOrCreateMaterial("SlotSensorPad", new Color(0.14f, 0.24f, 0.42f), 0.15f, 0.40f);
            Material matVialGlass = GetOrCreateTransparentMaterial("MedicineVialGlass", new Color(0.86f, 0.96f, 1.0f, 0.62f), 0.05f, 0.90f);
            Material matVialCap = GetOrCreateMaterial("MedicineVialCap", new Color(0.04f, 0.78f, 0.62f), 0.1f, 0.55f);
            Material matVialFluid = GetOrCreateMaterial("MedicineVialFluid", new Color(0.12f, 0.68f, 0.95f), 0.0f, 0.75f);

            DestroyCollider(CreateBox("TrayChassis", trayRoot, new Vector3(0f, 0.008f, 0f), new Vector3(0.29f, 0.016f, 0.185f), matTrayBase));
            DestroyCollider(CreateBox("TrayAccentBorder", trayRoot, new Vector3(0f, 0.004f, -0.093f), new Vector3(0.292f, 0.008f, 0.005f), matTrayTrim));

            ctrl.traySlots = new TheDilutionMachineController.TraySlotVisual[6];

            // 2 Rows x 3 Columns (Slots 1..3 back row, Slots 4..6 front row)
            float[] colXs = { -0.092f, 0f, 0.092f };
            float[] rowZs = { 0.042f, -0.042f };

            int slotIndex = 0;
            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    int slotId = slotIndex + 1;
                    var slotObj = new GameObject($"TraySlot_{slotId}").transform;
                    slotObj.SetParent(trayRoot, false);
                    slotObj.localPosition = new Vector3(colXs[c], 0.017f, rowZs[r]);

                    var interact = slotObj.gameObject.AddComponent<DigitalTwinInteractable>();
                    interact.actionId = $"slot:{slotId}";

                    // Clickable presence pad
                    var pad = CreateBox($"SlotPad_{slotId}", slotObj, new Vector3(0f, 0.002f, 0f), new Vector3(0.072f, 0.005f, 0.066f), matSlotPad);

                    // Bi-color status LED indicator in front corner of slot
                    var ledMat = GetOrCreateEmissiveMaterial($"SlotLED_{slotId}", new Color(0.16f, 0.20f, 0.25f));
                    var led = CreateCylinder($"SlotLED_{slotId}", slotObj, new Vector3(0.025f, 0.006f, -0.023f), new Vector3(0.011f, 0.003f, 0.011f), ledMat);
                    DestroyCollider(led);

                    // Medicine Vial Container (toggled visible when status == READY)
                    var vialGroup = new GameObject($"MedicineVial_{slotId}");
                    vialGroup.transform.SetParent(slotObj, false);
                    vialGroup.transform.localPosition = new Vector3(-0.004f, 0.005f, 0.002f);

                    DestroyCollider(CreateCylinder("VialBody", vialGroup.transform, new Vector3(0f, 0.026f, 0f), new Vector3(0.032f, 0.026f, 0.032f), matVialGlass));
                    DestroyCollider(CreateCylinder("VialFluid", vialGroup.transform, new Vector3(0f, 0.018f, 0f), new Vector3(0.027f, 0.016f, 0.027f), matVialFluid));
                    DestroyCollider(CreateCylinder("VialCap", vialGroup.transform, new Vector3(0f, 0.056f, 0f), new Vector3(0.024f, 0.007f, 0.024f), matVialCap));
                    vialGroup.SetActive(false);

                    ctrl.traySlots[slotIndex] = new TheDilutionMachineController.TraySlotVisual
                    {
                        slotId = slotId,
                        padRenderer = pad.GetComponent<Renderer>(),
                        ledRenderer = led.GetComponent<Renderer>(),
                        vialObject = vialGroup
                    };

                    slotIndex++;
                }
            }
        }

        // =====================================================================
        // 3. Upright Controllable Industrial Red/Amber/Green Tower Light
        // =====================================================================

        private static TowerLightController BuildUprightTowerLight(Transform parent)
        {
            var root = new GameObject("TowerLight_Upright").transform;
            root.SetParent(parent, false);
            // Mounted upright right at the upper-right front frame corner above the "Tower Light" decal!
            root.localPosition = new Vector3(0.355f, 0.586f, -0.03f);

            var ctrl = root.gameObject.AddComponent<TowerLightController>();
            var interact = root.gameObject.AddComponent<DigitalTwinInteractable>();
            interact.actionId = "tower_cycle";

            Material matChrome = GetOrCreateMaterial("BrushedChrome", new Color(0.85f, 0.88f, 0.91f), 0.92f, 0.82f);
            Material matWhitePlastic = GetOrCreateMaterial("TowerWhiteBody", new Color(0.94f, 0.95f, 0.96f), 0.04f, 0.65f);
            Material matDarkRing = GetOrCreateMaterial("TowerDividerRing", new Color(0.18f, 0.20f, 0.22f), 0.35f, 0.45f);

            // Base mounting flange + chrome vertical mast
            DestroyCollider(CreateCylinder("MountFlange", root, new Vector3(0f, 0.005f, 0f), new Vector3(0.052f, 0.005f, 0.052f), matDarkRing));
            DestroyCollider(CreateCylinder("ChromePole", root, new Vector3(0f, 0.085f, 0f), new Vector3(0.014f, 0.080f, 0.014f), matChrome));
            // White base collar of signal stack
            DestroyCollider(CreateCylinder("StackWhiteCollar", root, new Vector3(0f, 0.185f, 0f), new Vector3(0.048f, 0.025f, 0.048f), matWhitePlastic));

            // Green (bottom), Amber (middle), Red (top) glowing stack segments — matching physical tower light!
            var greenMat = GetOrCreateEmissiveMaterial("TowerGreenSeg", ctrl.greenOffColor);
            var amberMat = GetOrCreateEmissiveMaterial("TowerAmberSeg", ctrl.amberOffColor);
            var redMat = GetOrCreateEmissiveMaterial("TowerRedSeg", ctrl.redOffColor);

            var segGreen = CreateCylinder("Segment_Green", root, new Vector3(0f, 0.235f, 0f), new Vector3(0.050f, 0.022f, 0.050f), greenMat);
            DestroyCollider(CreateCylinder("Ring_G_A", root, new Vector3(0f, 0.258f, 0f), new Vector3(0.051f, 0.0025f, 0.051f), matDarkRing));

            var segAmber = CreateCylinder("Segment_Amber", root, new Vector3(0f, 0.282f, 0f), new Vector3(0.050f, 0.022f, 0.050f), amberMat);
            DestroyCollider(CreateCylinder("Ring_A_R", root, new Vector3(0f, 0.305f, 0f), new Vector3(0.051f, 0.0025f, 0.051f), matDarkRing));

            var segRed = CreateCylinder("Segment_Red", root, new Vector3(0f, 0.329f, 0f), new Vector3(0.050f, 0.022f, 0.050f), redMat);

            // Top cap
            DestroyCollider(CreateCylinder("TopCap", root, new Vector3(0f, 0.356f, 0f), new Vector3(0.049f, 0.006f, 0.049f), matWhitePlastic));

            // Local status halo light
            var haloObj = new GameObject("TowerHaloLight");
            haloObj.transform.SetParent(root, false);
            haloObj.transform.localPosition = new Vector3(0f, 0.30f, 0f);
            var haloLight = haloObj.AddComponent<Light>();
            haloLight.type = LightType.Point;
            haloLight.range = 0.65f;
            haloLight.intensity = 1.2f;
            haloLight.color = ctrl.greenOnColor;

            ctrl.greenSegmentRenderer = segGreen.GetComponent<Renderer>();
            ctrl.amberSegmentRenderer = segAmber.GetComponent<Renderer>();
            ctrl.redSegmentRenderer = segRed.GetComponent<Renderer>();
            ctrl.statusHaloLight = haloLight;

            return ctrl;
        }

        // =====================================================================
        // 4. Official Elephant Robotics myCobot 280 Pi + Adaptive Gripper (URDF)
        // =====================================================================

        private static MyCobot280PiController BuildMyCobot280Pi(Transform parent)
        {
            var robotRoot = new GameObject("myCobot_280_Pi").transform;
            robotRoot.SetParent(parent, false);
            // Mounted inside the recessed center-left blue bay (deck top Y = 0.0725m; G_base bottom is at local Y = -0.030m -> root Y = 0.1025m)
            robotRoot.localPosition = new Vector3(-0.085f, 0.1025f, 0.16f);
            robotRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            robotRoot.localScale = Vector3.one;

            var ctrl = robotRoot.gameObject.AddComponent<MyCobot280PiController>();

            // Pre-converted metric OBJ meshes are already in exact ROS->Unity coordinates (no extra rotation or scale offset needed!)
            Quaternion meshAlign = Quaternion.identity;

            // URP Materials for official myCobot 280 Pi links & adaptive gripper
            Material matBaseDark = GetOrCreateMaterial("MyCobot_GBase", new Color(0.16f, 0.18f, 0.21f), 0.35f, 0.45f);
            Material matGripperDark = GetOrCreateMaterial("MyCobot_GripperDark", new Color(0.18f, 0.20f, 0.23f), 0.25f, 0.48f);
            Material matGripperWhite = GetOrCreateMaterial("MyCobot_GripperWhite", new Color(0.92f, 0.93f, 0.95f), 0.08f, 0.55f);

            Material[] linkMats = new Material[8];
            for (int i = 1; i <= 7; i++)
            {
                linkMats[i] = GetOrCreateTexturedUrpMaterial($"MyCobot_Link{i}", $"{UrdfBaseFolder}/joint{i}.png", new Color(0.95f, 0.96f, 0.97f), 0.08f, 0.52f);
            }

            // --- Link: g_base ---
            var linkGBase = CreateUrdfFrame(robotRoot, "g_base", Vector3.zero, Vector3.zero);
            var gBaseVisual = AttachUrdfMesh(linkGBase, $"{ObjMeshFolder}/G_base.obj",
                new Vector3(0f, 0f, -0.03f), new Vector3(0f, 0f, 1.5708f), meshAlign, matBaseDark);

            // --- Joint g_base_to_joint1 (fixed) -> Link: joint1 ---
            var linkJ1 = CreateUrdfFrame(linkGBase, "joint1", Vector3.zero, Vector3.zero);
            AttachUrdfMesh(linkJ1, $"{ObjMeshFolder}/joint1_pi.obj",
                Vector3.zero, Vector3.zero, meshAlign, linkMats[1]);

            // --- Joint 1: joint2_to_joint1 (revolute, axis 0 0 1) -> Link: joint2 ---
            var j1Pivot = CreateUrdfFrame(linkJ1, "joint2_to_joint1", new Vector3(0f, 0f, 0.13956f), Vector3.zero);
            AttachUrdfMesh(j1Pivot, $"{ObjMeshFolder}/joint2.obj",
                new Vector3(0f, 0f, -0.06096f), new Vector3(0f, 0f, -1.5708f), meshAlign, linkMats[2]);

            // --- Joint 2: joint3_to_joint2 (revolute, axis 0 0 1) -> Link: joint3 ---
            var j2Pivot = CreateUrdfFrame(j1Pivot, "joint3_to_joint2", new Vector3(0f, 0f, -0.001f), new Vector3(0f, 1.5708f, -1.5708f));
            AttachUrdfMesh(j2Pivot, $"{ObjMeshFolder}/joint3.obj",
                new Vector3(0f, 0f, 0.03256f), new Vector3(0f, -1.5708f, 0f), meshAlign, linkMats[3]);

            // --- Joint 3: joint4_to_joint3 (revolute, axis 0 0 1) -> Link: joint4 ---
            var j3Pivot = CreateUrdfFrame(j2Pivot, "joint4_to_joint3", new Vector3(-0.1104f, 0f, 0f), Vector3.zero);
            AttachUrdfMesh(j3Pivot, $"{ObjMeshFolder}/joint4.obj",
                new Vector3(0f, 0f, 0.03056f), new Vector3(0f, -1.5708f, 0f), meshAlign, linkMats[4]);

            // --- Joint 4: joint5_to_joint4 (revolute, axis 0 0 1) -> Link: joint5 ---
            var j4Pivot = CreateUrdfFrame(j3Pivot, "joint5_to_joint4", new Vector3(-0.096f, 0f, 0.06462f), new Vector3(0f, 0f, -1.5708f));
            AttachUrdfMesh(j4Pivot, $"{ObjMeshFolder}/joint5.obj",
                new Vector3(0f, -0.001f, -0.0345f), new Vector3(0f, -1.5708f, 1.5708f), meshAlign, linkMats[5]);

            // --- Joint 5: joint6_to_joint5 (revolute, axis 0 0 1) -> Link: joint6 ---
            var j5Pivot = CreateUrdfFrame(j4Pivot, "joint6_to_joint5", new Vector3(0f, -0.07318f, -0.001f), new Vector3(1.5708f, -1.5708f, 0f));
            AttachUrdfMesh(j5Pivot, $"{ObjMeshFolder}/joint6.obj",
                new Vector3(0f, 0f, -0.038f), Vector3.zero, meshAlign, linkMats[6]);

            // --- Joint 6: joint6output_to_joint6 (revolute, axis 0 0 1) -> Link: joint6_flange ---
            var j6Pivot = CreateUrdfFrame(j5Pivot, "joint6output_to_joint6", new Vector3(0f, 0.0456f, 0f), new Vector3(-1.5708f, 0f, 0f));
            AttachUrdfMesh(j6Pivot, $"{ObjMeshFolder}/joint7.obj",
                new Vector3(0f, 0f, -0.012f), Vector3.zero, meshAlign, linkMats[7]);

            // --- Fixed Joint: joint6output_to_gripper_base -> Link: gripper_base ---
            var gripperBase = CreateUrdfFrame(j6Pivot, "gripper_base", new Vector3(0f, 0f, 0.034f), new Vector3(1.579f, 0f, 0f));
            AttachUrdfMesh(gripperBase, $"{ObjMeshFolder}/gripper_base.obj",
                new Vector3(0f, 0f, -0.012f), Vector3.zero, meshAlign, matGripperWhite);

            // --- 6-Linkage Parallel Adaptive Gripper ---
            var gLeft3 = CreateUrdfFrame(gripperBase, "gripper_controller", new Vector3(-0.012f, 0.005f, 0f), Vector3.zero);
            AttachUrdfMesh(gLeft3, $"{ObjMeshFolder}/gripper_left3.obj",
                new Vector3(0.012f, 0.0025f, -0.012f), Vector3.zero, meshAlign, matGripperDark);

            var gLeft2 = CreateUrdfFrame(gripperBase, "gripper_base_to_gripper_left2", new Vector3(-0.005f, 0.027f, 0f), Vector3.zero);
            AttachUrdfMesh(gLeft2, $"{ObjMeshFolder}/gripper_left2.obj",
                new Vector3(0.005f, -0.0195f, -0.012f), Vector3.zero, meshAlign, matGripperDark);

            var gLeft1 = CreateUrdfFrame(gLeft3, "gripper_left3_to_gripper_left1", new Vector3(-0.027f, 0.016f, 0f), Vector3.zero);
            AttachUrdfMesh(gLeft1, $"{ObjMeshFolder}/gripper_left1.obj",
                new Vector3(0.039f, -0.0133f, -0.012f), Vector3.zero, meshAlign, matGripperWhite);

            var gRight3 = CreateUrdfFrame(gripperBase, "gripper_base_to_gripper_right3", new Vector3(0.012f, 0.005f, 0f), Vector3.zero);
            AttachUrdfMesh(gRight3, $"{ObjMeshFolder}/gripper_right3.obj",
                new Vector3(-0.012f, 0.0025f, -0.012f), Vector3.zero, meshAlign, matGripperDark);

            var gRight2 = CreateUrdfFrame(gripperBase, "gripper_base_to_gripper_right2", new Vector3(0.005f, 0.027f, 0f), Vector3.zero);
            AttachUrdfMesh(gRight2, $"{ObjMeshFolder}/gripper_right2.obj",
                new Vector3(-0.005f, -0.0195f, -0.012f), Vector3.zero, meshAlign, matGripperDark);

            var gRight1 = CreateUrdfFrame(gRight3, "gripper_right3_to_gripper_right1", new Vector3(0.027f, 0.016f, 0f), Vector3.zero);
            AttachUrdfMesh(gRight1, $"{ObjMeshFolder}/gripper_right1.obj",
                new Vector3(-0.039f, -0.0133f, -0.012f), Vector3.zero, meshAlign, matGripperWhite);

            // Tool Center Point (TCP) & Carried Vial inside gripper jaws
            var tcp = new GameObject("TCP").transform;
            tcp.SetParent(gripperBase, false);
            tcp.localPosition = UrdfMath.PosRosToUnity(0f, 0.055f, 0f);
            ctrl.toolCenterPoint = tcp;

            var carriedVial = new GameObject("CarriedMedicineVial");
            carriedVial.transform.SetParent(tcp, false);
            Material matVialGlass = GetOrCreateTransparentMaterial("MedicineVialGlass", new Color(0.86f, 0.96f, 1.0f, 0.62f), 0.05f, 0.90f);
            Material matVialCap = GetOrCreateMaterial("MedicineVialCap", new Color(0.04f, 0.78f, 0.62f), 0.1f, 0.55f);
            Material matVialFluid = GetOrCreateMaterial("MedicineVialFluid", new Color(0.12f, 0.68f, 0.95f), 0.0f, 0.75f);
            DestroyCollider(CreateCylinder("VialBody", carriedVial.transform, Vector3.zero, new Vector3(0.030f, 0.025f, 0.030f), matVialGlass));
            DestroyCollider(CreateCylinder("VialFluid", carriedVial.transform, new Vector3(0f, -0.006f, 0f), new Vector3(0.025f, 0.015f, 0.025f), matVialFluid));
            DestroyCollider(CreateCylinder("VialCap", carriedVial.transform, new Vector3(0f, 0.029f, 0f), new Vector3(0.022f, 0.006f, 0.022f), matVialCap));
            carriedVial.SetActive(false);
            ctrl.carriedVialObject = carriedVial;

            // Bind 6 revolute manipulator joints (with exact hardware limits from server.py)
            ctrl.joints = new[]
            {
                MakeJointBinding("J1 Base Waist", j1Pivot, -165f, 165f),
                MakeJointBinding("J2 Shoulder", j2Pivot, -135f, 135f),
                MakeJointBinding("J3 Elbow", j3Pivot, -150f, 150f),
                MakeJointBinding("J4 Wrist Pitch", j4Pivot, -145f, 145f),
                MakeJointBinding("J5 Wrist Roll", j5Pivot, -165f, 165f),
                MakeJointBinding("J6 Gripper Flange", j6Pivot, -175f, 175f),
            };

            // Bind 6 mimic gripper linkages
            ctrl.gripperJoints = new[]
            {
                MakeGripperBinding("gripper_left3", gLeft3, 1f),
                MakeGripperBinding("gripper_left2", gLeft2, 1f),
                MakeGripperBinding("gripper_left1", gLeft1, -1f),
                MakeGripperBinding("gripper_right3", gRight3, -1f),
                MakeGripperBinding("gripper_right2", gRight2, -1f),
                MakeGripperBinding("gripper_right1", gRight1, 1f),
            };

            // Auto-snap ONLY g_base's own visual mesh flush onto the recessed blue center deck (top surface Y = 0.0725m)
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
                    float deckTopY = 0.0725f;
                    float deltaY = deckTopY - baseBounds.min.y;
                    robotRoot.localPosition += new Vector3(0f, deltaY, 0f);
                    Debug.Log($"[TheDilution] myCobot G_base size={baseBounds.size:F4}m, snapped flush to deck Y={deckTopY:F4}m (deltaY={deltaY:F4}m)");
                }
            }

            return ctrl;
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

            // Remove any leftover cameras/lights and assign clean URP Lit materials
            foreach (var cam in instance.GetComponentsInChildren<Camera>(true))
                UnityEngine.Object.DestroyImmediate(cam.gameObject);
            foreach (var l in instance.GetComponentsInChildren<Light>(true))
                UnityEngine.Object.DestroyImmediate(l.gameObject);

            if (overrideMat != null)
            {
                foreach (var rend in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    int matCount = Mathf.Max(1, rend.sharedMaterials.Length);
                    var mats = new Material[matCount];
                    for (int i = 0; i < matCount; i++) mats[i] = overrideMat;
                    rend.sharedMaterials = mats;
                }
            }

            return visualHolder;
        }

        private static MyCobot280PiController.RevoluteJointBinding MakeJointBinding(string name, Transform pivot, float minDeg, float maxDeg)
        {
            return new MyCobot280PiController.RevoluteJointBinding
            {
                jointName = name,
                pivot = pivot,
                rosAxis = Vector3.forward, // URDF axis (0, 0, 1)
                zeroLocalRotation = pivot.localRotation,
                minAngleDeg = minDeg,
                maxAngleDeg = maxDeg,
                directionSign = 1f
            };
        }

        private static MyCobot280PiController.MimicJointBinding MakeGripperBinding(string name, Transform pivot, float multiplier)
        {
            return new MyCobot280PiController.MimicJointBinding
            {
                jointName = name,
                pivot = pivot,
                rosAxis = Vector3.forward,
                zeroLocalRotation = pivot.localRotation,
                multiplier = multiplier,
                offsetRad = 0f
            };
        }

        // =====================================================================
        // Geometry, Decal & URP Material Helpers
        // =====================================================================

        private static void CreateBeam(Transform parent, string name, Vector3 pos, Vector3 scale, Material aluMat, Material slotMat)
        {
            var main = CreateBox(name, parent, pos, scale, aluMat);
            DestroyCollider(main);
            // Subtle center T-slot accent strip for realistic 2020 extrusion silhouette
            if (scale.x > scale.y && scale.x > scale.z)
            {
                var slot = CreateBox(name + "_Slot", main.transform, Vector3.zero, new Vector3(0.995f, 0.24f, 1.02f), slotMat);
                DestroyCollider(slot);
            }
            else if (scale.y > scale.x && scale.y > scale.z)
            {
                var slot = CreateBox(name + "_Slot", main.transform, Vector3.zero, new Vector3(0.24f, 0.995f, 1.02f), slotMat);
                DestroyCollider(slot);
            }
        }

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

        private static void CreateDecalQuad(Transform parent, string name, string pngFileName, Vector3 localPos, Quaternion localRot, Vector2 sizeMeters)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = new Vector3(sizeMeters.x, sizeMeters.y, 1f);
            DestroyCollider(go);

            var mat = GetOrCreateTexturedUrpMaterial($"Decal_{Path.GetFileNameWithoutExtension(pngFileName)}",
                $"{DecalsFolder}/{pngFileName}", Color.white, 0f, 0.25f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        internal static GameObject DestroyCollider(GameObject go)
        {
            if (go == null) return null;
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            return go;
        }

        internal static Shader GetUrpLitShader()
        {
            return Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        }

        internal static Material GetOrCreateMaterial(string matName, Color color, float metallic, float smoothness)
        {
            if (MatCache.TryGetValue(matName, out var cached) && cached != null)
                return cached;

            string path = $"{MaterialsFolder}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(GetUrpLitShader());
                AssetDatabase.CreateAsset(mat, path);
            }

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
            // Configure URP Lit Transparent Surface
            mat.SetFloat("_Surface", 1f); // 1 = Transparent
            mat.SetFloat("_Blend", 0f);   // 0 = Alpha
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateTexturedUrpMaterial(string matName, string textureAssetPath, Color tint, float metallic, float smoothness)
        {
            var mat = GetOrCreateMaterial(matName, tint, metallic, smoothness);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(textureAssetPath);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTexture("_MainTex", tex);
            }
            else
            {
                Debug.LogWarning($"[TheDilution] Texture not found at {textureAssetPath}");
            }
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
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static void SetBuildSettingsScene(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(scenePath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}

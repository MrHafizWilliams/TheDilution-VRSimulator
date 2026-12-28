using TMPro;
using UnityEditor;
using UnityEngine;

namespace TheDilution.Editor
{
    /// <summary>
    /// Flagship Cardinal Cross VR Workstation Builder for TheDilutionDigitalTwin_VR.unity.
    /// Symmetrical, generously spaced, visually refined ISO-5 Pharmaceutical Compounding Isolator:
    ///   - Center (0, 0):           Elephant Robotics myCobot 280 Pi + 6-Linkage Adaptive Gripper (2.15x, 0.00mm URDF IK)
    ///   - Top Center (0, +Z):      01 Empty Tray Area (2x12 sterile bottle racks + front staging pickup pedestal)
    ///   - Left Center (-X, 0):     02 Microdosing & Mixing Station (8-Canister Rotary Carousel, Clamping Nest, Load Cell Scale + LCD, Orbital Mixer & Inline Barcode Labeler)
    ///   - Right Center (+X, 0):    03 Prepared Bottle Area (2x2 numbered 1..4 labeled storage grid with glass front viewing & LEDs)
    ///   - Bottom Center (0, -Z):   04 Compartment Area (flush front pass-through Transparent Pickup Hatch with hinged glass door & side keypad)
    /// </summary>
    public static class TheDilutionCardinalWorkstationBuilder
    {
        public const float CardinalArmScale = 2.15f;
        public const float CardinalPedestalTopY = 0.210f;
        public const float CardinalRootYawDeg = 68.0f;

        private const string EnvTexturesFolder = "Assets/TheDilution/Textures/Environment";

        // Exact 0.00mm URDF-Solved Station Coordinates (Machine Local Space, Interior Deck Top = 0.086m)
        public static readonly Vector3 EmptyPickupPos = new Vector3(0.000f, 0.340f, 0.545f);
        public static readonly Vector3 NestPos        = new Vector3(-0.540f, 0.315f, 0.000f);
        public static readonly Vector3 HatchBottlePos = new Vector3(0.000f, 0.285f, -0.545f);
        public static readonly Vector3[] PreparedSlotPos =
        {
            new Vector3(0.555f, 0.495f,  0.095f), // Slot 1 (Top-Back)
            new Vector3(0.555f, 0.495f, -0.095f), // Slot 2 (Top-Front)
            new Vector3(0.555f, 0.305f,  0.095f), // Slot 3 (Bottom-Back)
            new Vector3(0.555f, 0.305f, -0.095f), // Slot 4 (Bottom-Front)
        };

        public static void BuildCardinalCrossWorkstationInScene(
            Transform parent,
            out TheDilutionMachineController machineCtrl,
            out TowerLightController towerLightCtrl,
            out MyCobot280PiController robotCtrl)
        {
            machineCtrl = parent.gameObject.AddComponent<TheDilutionMachineController>();
            BuildCardinalEnclosureAndStations(parent, machineCtrl);

            towerLightCtrl = TheDilutionSceneBuilder.BuildUprightTowerLight(parent);
            // Reposition upright tower light cleanly onto Rear-Right top corner post of the 2.40m x 2.16m enclosure
            towerLightCtrl.transform.localPosition = new Vector3(1.14f, 1.285f, 1.02f);
            machineCtrl.towerLight = towerLightCtrl;

            robotCtrl = TheDilutionSceneBuilder.BuildMyCobot280PiConfigured(
                parent,
                machineCtrl,
                CardinalArmScale,
                CardinalPedestalTopY,
                CardinalRootYawDeg,
                invertCarriedBottleY: true);
            machineCtrl.robotArm = robotCtrl;

            // Attach 4-station autonomous state machine configured for exact Cardinal Cross 0.00mm IK waypoints
            var seq = parent.gameObject.AddComponent<AutonomousDilutionController>();
            seq.layoutMode = AutonomousDilutionController.WorkstationLayout.CardinalCross;
            seq.robotArm = robotCtrl;
            seq.machine = machineCtrl;
            seq.towerLight = towerLightCtrl;
            seq.autoRunOnStart = false;

            // Spatial AudioSource for crisp clinical machine feedback
            var audioSrc = parent.gameObject.AddComponent<AudioSource>();
            audioSrc.spatialBlend = 0.85f;
            audioSrc.minDistance = 1.2f;
            audioSrc.maxDistance = 12f;
            audioSrc.playOnAwake = false;
            audioSrc.volume = 0.72f;
            machineCtrl.machineAudioSource = audioSrc;
            machineCtrl.sfxPositiveChime = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TerminalUISfxPackLiteEdition/TerminalFeedback/Positive/PosHigh/UIBeep_PositiveHighM_HA_TerminalUI_07.wav");
            machineCtrl.sfxBatchComplete = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TerminalUISfxPackLiteEdition/TerminalFeedback/Positive/PosArpHigh/UIBeep_PositiveArpHighB_HA_TerminalUI_02.wav");
            machineCtrl.sfxAlertBeep     = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TerminalUISfxPackLiteEdition/TerminalFeedback/Negative/NegHigh/UIBeep_NegativeHighM_HA_TerminalUI_05.wav");
            machineCtrl.sfxUiClick       = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TerminalUISfxPackLiteEdition/Navigation/Clicks/UIClick_Digital_HA_TerminalUI_121.wav");

            robotCtrl.SetTargetAngles(new[] { 0f, 0f, 0f, 0f, 0f, 0f }, immediate: true);
            robotCtrl.SetGripperValue(100f, immediate: true);
            towerLightCtrl.SetModeFromString("auto");
            machineCtrl.SetRoofInterlock(false);
            machineCtrl.SetEmergencyStop(false);
            machineCtrl.SetEmptyBottleCount(24);
        }

        private static void BuildCardinalEnclosureAndStations(Transform parent, TheDilutionMachineController ctrl)
        {
            var encRoot = new GameObject("SterileCompoundingWorkstation_Cardinal").transform;
            encRoot.SetParent(parent, false);

            // Art-Bible Harmonized Full-PBR Cleanroom Materials (Albedo + Normal + Metallic/Smoothness + AO)
            Material matWhite      = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("WS_EnclosureWhite", "pbr_medical_polymer", new Color(0.98f, 0.99f, 1.0f), new Vector2(3f, 3f), bumpScale: 0.45f, smoothnessScale: 0.96f, occlusionStrength: 0.6f, fallbackMetallic: 0.05f, fallbackSmoothness: 0.62f);
            Material matTrim       = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("WS_EnclosureTrim",  "pbr_stainless",       new Color(0.84f, 0.89f, 0.94f), new Vector2(3f, 3f), bumpScale: 0.55f, smoothnessScale: 0.88f, occlusionStrength: 0.7f, fallbackMetallic: 0.65f, fallbackSmoothness: 0.72f);
            Material matTealAccent = TheDilutionSceneBuilder.GetOrCreateMaterial("WS_MedicalTealAccent", new Color(0.05f, 0.58f, 0.54f), 0.16f, 0.68f);
            Material matDeck       = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("WS_SterileDeck",    "pbr_corian",          Color.white,                     new Vector2(3.5f, 3.2f), bumpScale: 0.35f, smoothnessScale: 0.95f, occlusionStrength: 0.55f, fallbackMetallic: 0.04f, fallbackSmoothness: 0.62f);
            Material matZonePad    = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("WS_ZoneDeckPad",    "pbr_corian",          new Color(0.86f, 0.90f, 0.94f),  new Vector2(2f, 2f), bumpScale: 0.30f, smoothnessScale: 0.88f, occlusionStrength: 0.5f, fallbackMetallic: 0.05f, fallbackSmoothness: 0.54f);
            Material matPedestal   = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("WS_RobotPedestal",  "pbr_medical_polymer", new Color(0.96f, 0.98f, 1.0f),   new Vector2(2f, 2f), bumpScale: 0.45f, smoothnessScale: 0.95f, occlusionStrength: 0.6f, fallbackMetallic: 0.06f, fallbackSmoothness: 0.62f);
            Material matGlass      = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("WS_ClearGlass", new Color(0.86f, 0.96f, 1.0f, 0.12f), 0.08f, 0.97f);
            Material matHatchGlass = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("WS_HatchGlass", new Color(0.80f, 0.97f, 1.0f, 0.22f), 0.10f, 0.97f);
            Material matChrome     = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("BrushedChrome",     "pbr_stainless",       new Color(0.94f, 0.96f, 0.99f),  new Vector2(2f, 2f), bumpScale: 0.30f, smoothnessScale: 1.0f, occlusionStrength: 0.5f, fallbackMetallic: 0.92f, fallbackSmoothness: 0.90f);
            Material matStainless  = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("WS_Stainless",      "pbr_stainless",       new Color(0.92f, 0.95f, 0.98f),  new Vector2(2.4f, 2.4f), bumpScale: 0.70f, smoothnessScale: 0.96f, occlusionStrength: 0.75f, fallbackMetallic: 0.86f, fallbackSmoothness: 0.78f);
            Material matDarkMetal  = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("DarkHardwareMetal", "pbr_stainless",       new Color(0.14f, 0.17f, 0.22f),  new Vector2(2f, 2f), bumpScale: 0.55f, smoothnessScale: 0.76f, occlusionStrength: 0.7f, fallbackMetallic: 0.68f, fallbackSmoothness: 0.58f);
            Material matCable      = TheDilutionSceneBuilder.GetOrCreateMaterial("WS_UmbilicalCable", new Color(0.09f, 0.12f, 0.16f), 0.18f, 0.40f);
            Material matBezel      = TheDilutionSceneBuilder.GetOrCreateMaterial("Pharma_MonitorBezel", new Color(0.06f, 0.09f, 0.13f), 0.35f, 0.60f);
            Material matYellow     = TheDilutionSceneBuilder.GetOrCreateMaterial("SafetyYellow", new Color(0.96f, 0.78f, 0.06f), 0.08f, 0.64f);
            Material matRedBtn     = TheDilutionSceneBuilder.GetOrCreateMaterial("EmergencyRed", new Color(0.88f, 0.10f, 0.12f), 0.08f, 0.72f);
            Material matHepa       = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial("WS_HEPAGrille",     "pbr_hepa_grille",     Color.white,                     new Vector2(3.0f, 1.5f), bumpScale: 1.15f, smoothnessScale: 0.90f, occlusionStrength: 0.95f, fallbackMetallic: 0.68f, fallbackSmoothness: 0.56f);
            Material matLabelPaper = TheDilutionSceneBuilder.GetOrCreateMaterial("WS_LabelRoll", new Color(0.99f, 0.99f, 0.99f), 0.0f, 0.35f);
            Material matBarcode    = TheDilutionSceneBuilder.GetOrCreateBarcodeMaterial();
            Material matVialGlass  = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("MedicineVialGlass", new Color(0.88f, 0.97f, 1.0f, 0.56f), 0.05f, 0.93f);
            Material matVialFluid  = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("WS_VialFluid", new Color(0.14f, 0.74f, 0.96f));
            Material matVialCap    = TheDilutionSceneBuilder.GetOrCreateMaterial("WS_VialCapWhite", new Color(0.95f, 0.97f, 0.99f), 0.04f, 0.56f);
            Material matCanGlass   = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("WS_CanisterGlass", new Color(0.90f, 0.96f, 1.0f, 0.42f), 0.06f, 0.90f);
            Material matInteriorLed = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("WS_InteriorStripLED", Color.white);
            matInteriorLed.SetColor("_EmissionColor", new Color(0.92f, 0.98f, 1.0f) * 2.2f);
            EditorUtility.SetDirty(matInteriorLed);

            // --- A. Flagship Symmetrical White-and-Glass Sterile Isolator (2.40m W x 2.16m D x 1.24m H) ---
            float W = 2.40f, D = 2.16f, H = 1.24f;
            float xL = -W * 0.5f, xR = W * 0.5f;   // -1.20 .. +1.20
            float zF = -D * 0.5f, zB = D * 0.5f;   // Front = -1.08, Back = +1.08
            float yBase = 0.04f, yRoof = 1.28f, postW = 0.052f;

            // 4 Heavy-Duty Leveling Feet + Brushed Stainless Bumper Collars
            Vector2[] feet = { new Vector2(xL + 0.10f, zF + 0.10f), new Vector2(xR - 0.10f, zF + 0.10f), new Vector2(xL + 0.10f, zB - 0.10f), new Vector2(xR - 0.10f, zB - 0.10f) };
            for (int i = 0; i < feet.Length; i++)
            {
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder($"Foot_{i + 1}", encRoot, new Vector3(feet[i].x, 0.018f, feet[i].y), new Vector3(0.090f, 0.018f, 0.090f), matDarkMetal));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder($"FootRing_{i + 1}", encRoot, new Vector3(feet[i].x, 0.036f, feet[i].y), new Vector3(0.072f, 0.006f, 0.072f), matChrome));
            }

            // Structural White Base Plinth, Teal Perimeter Reveal Band & Corian Sterile Interior Deck (Top Y = 0.086m)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("BasePlinth", encRoot, new Vector3(0f, 0.062f, 0f), new Vector3(W, 0.046f, D), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("BaseTealTrim", encRoot, new Vector3(0f, 0.042f, 0f), new Vector3(W + 0.008f, 0.010f, D + 0.008f), matTealAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("SterileDeck", encRoot, new Vector3(0f, 0.083f, 0f), new Vector3(W - 0.08f, 0.006f, D - 0.08f), matDeck));

            // 4 Cardinal Station Flush Zone Mats + Highlight Trim Rings (generously separated from center robot!)
            ctrl.stationHighlightRings = new Renderer[5];
            ctrl.stationAnchors = new Transform[5];

            ctrl.stationAnchors[0] = CreateAnchor(encRoot, "Anchor_00_CenterRobot", new Vector3(0f, 0.56f, 0f));
            ctrl.stationAnchors[1] = CreateAnchor(encRoot, "Anchor_01_EmptyTray",   new Vector3(0f, 0.42f, 0.78f));
            ctrl.stationAnchors[2] = CreateAnchor(encRoot, "Anchor_02_Microdosing", new Vector3(-0.74f, 0.45f, 0f));
            ctrl.stationAnchors[3] = CreateAnchor(encRoot, "Anchor_03_Prepared",    new Vector3(0.68f, 0.44f, 0f));
            ctrl.stationAnchors[4] = CreateAnchor(encRoot, "Anchor_04_Compartment", new Vector3(0f, 0.34f, -0.74f));

            // Center Robot Glowing Safety Halo Ring
            Material matCenterRing = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("WS_CenterRobotRing", new Color(0.05f, 0.58f, 0.56f));
            matCenterRing.SetColor("_EmissionColor", new Color(0.04f, 0.42f, 0.40f));
            EditorUtility.SetDirty(matCenterRing);
            var centerRingObj = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("CenterRobotSafetyRing", encRoot, new Vector3(0f, 0.0872f, 0f), new Vector3(0.56f, 0.0014f, 0.56f), matCenterRing));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("CenterRobotSafetyInner", encRoot, new Vector3(0f, 0.0878f, 0f), new Vector3(0.525f, 0.0016f, 0.525f), matDeck));
            ctrl.stationHighlightRings[0] = centerRingObj.GetComponent<Renderer>();

            // 4 Cardinal Station Zone Pads + Subtle Illuminated Highlight Frames
            ctrl.stationHighlightRings[1] = CreateZonePadWithBorder(encRoot, "Zone_01_EmptyTray",   new Vector3(0f,     0.0868f,  0.76f), new Vector3(0.96f, 0.002f, 0.54f), matZonePad);
            ctrl.stationHighlightRings[2] = CreateZonePadWithBorder(encRoot, "Zone_02_Microdosing", new Vector3(-0.75f, 0.0868f, -0.06f), new Vector3(0.72f, 0.002f, 0.96f), matZonePad);
            ctrl.stationHighlightRings[3] = CreateZonePadWithBorder(encRoot, "Zone_03_Prepared",    new Vector3( 0.72f, 0.0868f,  0.00f), new Vector3(0.56f, 0.002f, 0.74f), matZonePad);
            ctrl.stationHighlightRings[4] = CreateZonePadWithBorder(encRoot, "Zone_04_Compartment", new Vector3(0f,     0.0868f, -0.74f), new Vector3(0.66f, 0.002f, 0.60f), matZonePad);

            // 4 Corner Posts + Brushed Aluminum Corner Caps + Structural Top & Bottom Frame Rails
            Vector2[] posts = { new Vector2(xL + postW / 2, zF + postW / 2), new Vector2(xR - postW / 2, zF + postW / 2), new Vector2(xL + postW / 2, zB - postW / 2), new Vector2(xR - postW / 2, zB - postW / 2) };
            for (int i = 0; i < posts.Length; i++)
            {
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"CornerPost_{i + 1}", encRoot, new Vector3(posts[i].x, yBase + H / 2, posts[i].y), new Vector3(postW, H, postW), matWhite));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"CornerCapTop_{i + 1}", encRoot, new Vector3(posts[i].x, yRoof - 0.006f, posts[i].y), new Vector3(postW + 0.008f, 0.014f, postW + 0.008f), matTrim));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"CornerCapBot_{i + 1}", encRoot, new Vector3(posts[i].x, yBase + 0.048f, posts[i].y), new Vector3(postW + 0.008f, 0.016f, postW + 0.008f), matTrim));
            }

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TopRail_Front", encRoot, new Vector3(0f, yRoof - postW / 2, zF + postW / 2), new Vector3(W, postW, postW), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TopRail_Back",  encRoot, new Vector3(0f, yRoof - postW / 2, zB - postW / 2), new Vector3(W, postW, postW), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TopRail_Left",  encRoot, new Vector3(xL + postW / 2, yRoof - postW / 2, 0f), new Vector3(postW, postW, D), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TopRail_Right", encRoot, new Vector3(xR - postW / 2, yRoof - postW / 2, 0f), new Vector3(postW, postW, D), matWhite));

            // 4 Interior Perimeter Daylight LED Diffuser Bars (makes cleanroom isolator shine cleanly in VR!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("InteriorLED_Front", encRoot, new Vector3(0f, yRoof - 0.056f, zF + 0.062f), new Vector3(W - 0.24f, 0.012f, 0.020f), matInteriorLed));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("InteriorLED_Back",  encRoot, new Vector3(0f, yRoof - 0.056f, zB - 0.062f), new Vector3(W - 0.24f, 0.012f, 0.020f), matInteriorLed));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("InteriorLED_Left",  encRoot, new Vector3(xL + 0.062f, yRoof - 0.056f, 0f), new Vector3(0.020f, 0.012f, D - 0.24f), matInteriorLed));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("InteriorLED_Right", encRoot, new Vector3(xR - 0.062f, yRoof - 0.056f, 0f), new Vector3(0.020f, 0.012f, D - 0.24f), matInteriorLed));

            // Bottom Perimeter Sills (front sill split cleanly around Bottom-Center Pickup Hatch!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Sill_Back",    encRoot, new Vector3(0f, yBase + 0.044f, zB - postW / 2), new Vector3(W, 0.088f, postW), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Sill_Left",    encRoot, new Vector3(xL + postW / 2, yBase + 0.044f, 0f), new Vector3(postW, 0.088f, D), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Sill_Right",   encRoot, new Vector3(xR - postW / 2, yBase + 0.044f, 0f), new Vector3(postW, 0.088f, D), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Sill_Front_L", encRoot, new Vector3(-0.73f, yBase + 0.044f, zF + postW / 2), new Vector3(0.94f, 0.088f, postW), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Sill_Front_R", encRoot, new Vector3( 0.73f, yBase + 0.044f, zF + postW / 2), new Vector3(0.94f, 0.088f, postW), matWhite));

            // Slim Architectural Mullions (cleanly framing each cardinal view window)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Mullion_Front_HatchL", encRoot, new Vector3(-0.26f, yBase + H / 2, zF + 0.022f), new Vector3(0.024f, H - 0.08f, 0.024f), matTrim));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Mullion_Front_HatchR", encRoot, new Vector3( 0.26f, yBase + H / 2, zF + 0.022f), new Vector3(0.024f, H - 0.08f, 0.024f), matTrim));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Mullion_Front_Transom",encRoot, new Vector3( 0.00f, 0.556f, zF + 0.022f), new Vector3(0.52f, 0.024f, 0.024f), matTrim));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Mullion_Back_L",       encRoot, new Vector3(-0.56f, yBase + H / 2, zB - 0.022f), new Vector3(0.022f, H - 0.08f, 0.022f), matTrim));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Mullion_Back_R",       encRoot, new Vector3( 0.56f, yBase + H / 2, zB - 0.022f), new Vector3(0.022f, H - 0.08f, 0.022f), matTrim));

            // Crystal-Clear Laminated Safety Glass Panels (front wall cleanly cut out for Bottom-Center Pickup Hatch!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Glass_Back",        encRoot, new Vector3(0f, yBase + H / 2 + 0.02f, zB - 0.022f), new Vector3(W - 0.10f, H - 0.14f, 0.008f), matGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Glass_Left",        encRoot, new Vector3(xL + 0.022f, yBase + H / 2 + 0.02f, 0f), new Vector3(0.008f, H - 0.14f, D - 0.10f), matGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Glass_Right",       encRoot, new Vector3(xR - 0.022f, yBase + H / 2 + 0.02f, 0f), new Vector3(0.008f, H - 0.14f, D - 0.10f), matGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Glass_Roof",        encRoot, new Vector3(0f, yRoof - 0.020f, 0f), new Vector3(W - 0.10f, 0.008f, D - 0.10f), matGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Glass_Front_Left",  encRoot, new Vector3(-0.71f, yBase + H / 2 + 0.02f, zF + 0.022f), new Vector3(0.88f, H - 0.14f, 0.008f), matGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Glass_Front_Right", encRoot, new Vector3( 0.71f, yBase + H / 2 + 0.02f, zF + 0.022f), new Vector3(0.88f, H - 0.14f, 0.008f), matGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Glass_Front_Upper", encRoot, new Vector3( 0.00f, 0.895f, zF + 0.022f), new Vector3(0.50f, 0.65f, 0.008f), matGlass));

            // --- B. Sculpted Centered Overhead HEPA Laminar Flow Canopy + Wide Telemetry Banner ---
            var hepaRoot = new GameObject("OverheadHEPAUnit").transform;
            hepaRoot.SetParent(encRoot, false);
            hepaRoot.localPosition = new Vector3(0f, yRoof + 0.095f, 0.06f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HEPA_Housing",      hepaRoot, Vector3.zero, new Vector3(1.12f, 0.175f, 0.58f), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HEPA_TealStripe",   hepaRoot, new Vector3(0f, -0.072f, 0f), new Vector3(1.13f, 0.016f, 0.59f), matTealAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HEPA_Intake",       hepaRoot, new Vector3(0f,  0.092f, 0f), new Vector3(0.94f, 0.018f, 0.42f), matHepa));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HEPA_DiffuserBot",  hepaRoot, new Vector3(0f, -0.090f, 0f), new Vector3(0.86f, 0.010f, 0.38f), matInteriorLed));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HEPA_DisplayBezel", hepaRoot, new Vector3(0f,  0.006f, -0.294f), new Vector3(0.96f, 0.135f, 0.016f), matBezel));
            ctrl.hepaStatusHeaderTmp = TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                hepaRoot, "HEPA_Header", "WORKSTATION READY",
                new Vector3(0f, 0.035f, -0.304f), Quaternion.identity,
                new Vector2(0.90f, 0.056f), fontSize: 0.34f, new Color(0.20f, 0.88f, 0.98f),
                TextAlignmentOptions.Center, useMono: false, bold: true, wordWrap: false, enableAutoSize: false, padX: 0.02f, padY: 0.004f);
            ctrl.hepaStatusDetailTmp = TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                hepaRoot, "HEPA_Detail", "Cardinal 4-Station Sterile Dilution System",
                new Vector3(0f, -0.022f, -0.304f), Quaternion.identity,
                new Vector2(0.90f, 0.044f), fontSize: 0.20f, new Color(0.88f, 0.94f, 0.98f),
                TextAlignmentOptions.Center, useMono: false, bold: false, wordWrap: false, enableAutoSize: false, padX: 0.02f, padY: 0.004f);

            // --- C. Central White & Stainless Robotic Arm Pedestal (Exact Center X=0, Z=0, Top Y=0.210m) ---
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("RobotPedestal_Base",   encRoot, new Vector3(0f, 0.096f, 0f), new Vector3(0.320f, 0.018f, 0.320f), matTrim));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("RobotPedestal_Body",   encRoot, new Vector3(0f, 0.152f, 0f), new Vector3(0.280f, 0.106f, 0.280f), matPedestal));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("RobotPedestal_Accent", encRoot, new Vector3(0f, 0.194f, 0f), new Vector3(0.286f, 0.010f, 0.286f), matTealAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("RobotPedestal_Collar", encRoot, new Vector3(0f, 0.206f, 0f), new Vector3(0.292f, 0.008f, 0.292f), matStainless));
            // Tidy recessed cable duct exiting toward back-left
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("UmbilicalChase",       encRoot, new Vector3(-0.34f, 0.094f, 0.34f), new Vector3(0.052f, 0.014f, 0.86f), matCable)).transform.localRotation = Quaternion.Euler(0f, -45f, 0f);

            // --- D. Illuminated Multi-Segment Curved Cardinal Workflow Floor Routes (matching diagram!) ---
            Color cCyan  = new Color(0.13f, 0.83f, 0.93f); // 01 Top -> 02 Left
            Color cGreen = new Color(0.06f, 0.78f, 0.54f); // 02 Left -> 04 Bottom (Ready for Pickup)
            Color cAmber = new Color(0.96f, 0.62f, 0.05f); // 02 Left -> 03 Right (Not Ready -> Storage)
            Color cBlue  = new Color(0.22f, 0.74f, 0.97f); // 03 Right -> 04 Bottom (On-Demand Pickup)

            ctrl.routeEmptySegments = CreateFloorRouteArc(encRoot, "Route_01to02", new[]
            {
                new Vector2(-0.18f,  0.56f),
                new Vector2(-0.36f,  0.48f),
                new Vector2(-0.48f,  0.34f),
                new Vector2(-0.54f,  0.18f),
            }, cCyan);
            ctrl.routeEmptyToDispense = ctrl.routeEmptySegments[0];

            ctrl.routeDirectSegments = CreateFloorRouteArc(encRoot, "Route_02to04", new[]
            {
                new Vector2(-0.54f, -0.18f),
                new Vector2(-0.48f, -0.36f),
                new Vector2(-0.34f, -0.50f),
                new Vector2(-0.18f, -0.56f),
            }, cGreen);
            ctrl.routeDirectHatch = ctrl.routeDirectSegments[0];

            ctrl.routeStorageSegments = CreateFloorRouteArc(encRoot, "Route_02to03", new[]
            {
                new Vector2(-0.36f,  0.04f),
                new Vector2(-0.24f,  0.27f),
                new Vector2( 0.00f,  0.35f),
                new Vector2( 0.24f,  0.27f),
                new Vector2( 0.38f,  0.04f),
            }, cAmber);
            ctrl.routeToStorage = ctrl.routeStorageSegments[0];

            ctrl.routeOnDemandSegments = CreateFloorRouteArc(encRoot, "Route_03to04", new[]
            {
                new Vector2( 0.54f, -0.18f),
                new Vector2( 0.46f, -0.36f),
                new Vector2( 0.34f, -0.50f),
                new Vector2( 0.18f, -0.56f),
            }, cBlue);
            ctrl.routeOnDemand = ctrl.routeOnDemandSegments[0];

            // --- E. Clickable Front-Left Emergency Stop Mushroom Button (clear of Bottom-Center Hatch!) ---
            var estopRoot = new GameObject("EmergencyStopAssembly").transform;
            estopRoot.SetParent(encRoot, false);
            estopRoot.localPosition = new Vector3(-0.84f, 0.105f, zF - 0.048f);
            estopRoot.gameObject.AddComponent<DigitalTwinInteractable>().actionId = "estop";
            TheDilutionSceneBuilder.CreateBox("EStop_Box", estopRoot, new Vector3(0f, -0.016f, 0f), new Vector3(0.125f, 0.072f, 0.092f), matWhite);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("EStop_YellowRing", estopRoot, new Vector3(0f, 0.024f, 0f), new Vector3(0.076f, 0.006f, 0.076f), matYellow));
            var eCap = TheDilutionSceneBuilder.CreateCylinder("EStop_MushroomCap", estopRoot, new Vector3(0f, 0.042f, 0f), new Vector3(0.056f, 0.013f, 0.056f), matRedBtn);
            TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                estopRoot, "EStop_Lbl", "E-STOP",
                new Vector3(0f, -0.016f, -0.0475f), Quaternion.identity,
                new Vector2(0.112f, 0.054f), fontSize: 0.22f, new Color(0.88f, 0.12f, 0.12f),
                TextAlignmentOptions.Center, useMono: false, bold: true, wordWrap: false, enableAutoSize: true, autoSizeMin: 0.10f, padX: 0.006f, padY: 0.004f);
            ctrl.eStopCapTransform = eCap.transform;
            ctrl.eStopReleasedLocalY = 0.042f;
            ctrl.eStopPressedLocalY = 0.030f;

            // =================================================================
            // STATION 01: EMPTY TRAY AREA (TOP CENTER: X = 0, Z > 0)
            //   Exact IK Pickup Bottle: (0.000, 0.340, +0.545)
            // =================================================================
            var s01 = new GameObject("Station01_EmptyTrayArea").transform;
            s01.SetParent(encRoot, false);

            // Wide cleanroom shelf bay at Back-Center holding 2x12 = 24 sterile dosing bottles
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("EmptyTrayShelf",      s01, new Vector3(0f, 0.165f, 0.84f), new Vector3(0.86f, 0.156f, 0.34f), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("EmptyTrayShelfTrim",  s01, new Vector3(0f, 0.246f, 0.84f), new Vector3(0.87f, 0.010f, 0.35f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("EmptyTrayBackRail",   s01, new Vector3(0f, 0.295f, 1.00f), new Vector3(0.86f, 0.095f, 0.014f), matTrim));

            // Staging pickup bridge extending cleanly forward to exact IK pickup bottle (0, 0.340, +0.545)
            float bottleHalfH = 0.0275f * CardinalArmScale; // 0.0591m
            float pickupPedTop = EmptyPickupPos.y - bottleHalfH; // 0.281m
            float pickupPedH = pickupPedTop - 0.086f;
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("PickupStagingPedestal", s01, new Vector3(EmptyPickupPos.x, 0.086f + pickupPedH * 0.5f, EmptyPickupPos.z), new Vector3(0.130f, pickupPedH * 0.5f, 0.130f), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("PickupStagingRing",     s01, new Vector3(EmptyPickupPos.x, pickupPedTop - 0.002f, EmptyPickupPos.z), new Vector3(0.112f, 0.005f, 0.112f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("PickupBridgeStrip",          s01, new Vector3(0f, 0.140f, 0.635f), new Vector3(0.11f, 0.105f, 0.14f), matTrim));

            ctrl.emptyRackBottles = new GameObject[24];
            int ebIdx = 0;
            for (int rack = 0; rack < 2; rack++)
            {
                float rx = -0.210f + rack * 0.420f;
                float rz = 0.84f;
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"BottleRackBase_{rack}",  s01, new Vector3(rx, 0.256f, rz), new Vector3(0.365f, 0.010f, 0.275f), matStainless));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"RackRailF_{rack}",       s01, new Vector3(rx, 0.326f, rz - 0.134f), new Vector3(0.365f, 0.007f, 0.007f), matChrome));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"RackRailB_{rack}",       s01, new Vector3(rx, 0.326f, rz + 0.134f), new Vector3(0.365f, 0.007f, 0.007f), matChrome));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"RackRailL_{rack}",       s01, new Vector3(rx - 0.180f, 0.326f, rz), new Vector3(0.007f, 0.007f, 0.275f), matChrome));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"RackRailR_{rack}",       s01, new Vector3(rx + 0.180f, 0.326f, rz), new Vector3(0.007f, 0.007f, 0.275f), matChrome));
                // 4 columns x 3 rows = 12 sterile dosing bottles per rack
                for (int row = 0; row < 3; row++)
                {
                    for (int col = 0; col < 4; col++)
                    {
                        float bx = rx - 0.126f + col * 0.084f;
                        float bz = rz - 0.084f + row * 0.084f;
                        var bObj = CreateCardinalBottle(s01, $"EmptyBottle_{ebIdx + 1}", new Vector3(bx, 0.261f + bottleHalfH, bz), matVialGlass, matVialCap, null, null, out _, out _, out _);
                        ctrl.emptyRackBottles[ebIdx++] = bObj;
                    }
                }
            }
            ctrl.pickupShelfBottle = CreateCardinalBottle(s01, "ActivePickupBottle", EmptyPickupPos, matVialGlass, matVialCap, null, null, out _, out _, out _);
            TheDilutionSceneBuilder.CreateStationHeaderSign(s01, "Sign_01", "station_sign_01.png", new Vector3(0f, 1.09f, zB - 0.042f), Quaternion.identity);

            // =================================================================
            // STATION 02: MICRODOSING & MIXING STATION (LEFT CENTER: X < 0, Z = 0)
            //   Exact IK Clamping Nest: (-0.540, 0.315, 0.000)
            // =================================================================
            var s02 = new GameObject("Station02_MicrodosingAndMixing").transform;
            s02.SetParent(encRoot, false);

            float carouselR = 0.235f;
            Vector3 carouselCenter = new Vector3(NestPos.x - carouselR, 0.086f, NestPos.z); // (-0.775, 0.086, 0.000)

            // 2A. Flagship 8-Canister Rotary Carousel Dispenser (M1..M4 + D1..D4)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("CarouselBasePlinth", s02, new Vector3(carouselCenter.x, 0.102f, carouselCenter.z), new Vector3(0.410f, 0.016f, 0.410f), matTrim));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("CarouselPedestal",   s02, new Vector3(carouselCenter.x, 0.268f, carouselCenter.z), new Vector3(0.375f, 0.156f, 0.375f), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("CarouselTealBand",   s02, new Vector3(carouselCenter.x, 0.415f, carouselCenter.z), new Vector3(0.382f, 0.008f, 0.382f), matTealAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("CarouselCollar",     s02, new Vector3(carouselCenter.x, 0.432f, carouselCenter.z), new Vector3(0.392f, 0.010f, 0.392f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("CarouselSpindle",    s02, new Vector3(carouselCenter.x, 0.585f, carouselCenter.z), new Vector3(0.088f, 0.152f, 0.088f), matChrome));

            var turret = new GameObject("RotaryCarouselTurret").transform;
            turret.SetParent(s02, false);
            turret.localPosition = new Vector3(carouselCenter.x, 0.452f, carouselCenter.z);
            ctrl.carouselTurret = turret;

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("TurretLowerPlatter", turret, Vector3.zero,                new Vector3(0.560f, 0.011f, 0.560f), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("TurretUpperRing",    turret, new Vector3(0f, 0.235f, 0f), new Vector3(0.545f, 0.011f, 0.545f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("TurretHubCap",       turret, new Vector3(0f, 0.264f, 0f), new Vector3(0.165f, 0.024f, 0.165f), matDarkMetal));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("TurretHubRing",      turret, new Vector3(0f, 0.289f, 0f), new Vector3(0.125f, 0.004f, 0.125f), matTealAccent));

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

                Material bandMat = TheDilutionSceneBuilder.GetOrCreateMaterial($"CanisterBand_{i + 1}", canColors[i], 0.08f, 0.60f);
                Material valveMat = TheDilutionSceneBuilder.GetOrCreateMaterial($"CanisterValve_{i + 1}", valveColors[i], 0.22f, 0.64f);

                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("OuterGlass", cg, new Vector3(0f, 0.114f, 0f), new Vector3(0.074f, 0.108f, 0.074f), matCanGlass));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("CoreReagent",cg, new Vector3(0f, 0.104f, 0f), new Vector3(0.056f, 0.082f, 0.056f), bandMat));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("UpperCollar",cg, new Vector3(0f, 0.224f, 0f), new Vector3(0.076f, 0.012f, 0.076f), matStainless));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Valve",      cg, new Vector3(0f, 0.256f, 0f), new Vector3(0.056f, 0.022f, 0.056f), valveMat));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("ValveActuator",   cg, new Vector3(0f, 0.285f, 0f), new Vector3(0.052f, 0.015f, 0.016f), valveMat));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("Nozzle",     cg, new Vector3(0f, -0.028f, 0f), new Vector3(0.018f, 0.026f, 0.018f), matChrome));
            }

            // Glowing Micro-Dose Pouring Stream dropping directly from active +X nozzle into Clamping Nest bottle neck!
            Material streamMat = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("WS_PourStream", new Color(0.22f, 0.74f, 0.97f));
            var streamObj = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("MicrodoseStream", s02, new Vector3(NestPos.x, 0.395f, NestPos.z), new Vector3(0.011f, 0.042f, 0.011f), streamMat));
            streamObj.SetActive(false);
            ctrl.pourStreamObject = streamObj;
            ctrl.pourStreamRenderer = streamObj.GetComponent<Renderer>();

            // 2B. Built-in Load Cell Scale + Front-Facing Digital LCD + Integrated Orbital Mixer + Clamping Nest Jaws
            var scaleRoot = new GameObject("LoadCellScaleAndOrbitalMixer").transform;
            scaleRoot.SetParent(s02, false);
            scaleRoot.localPosition = new Vector3(NestPos.x, 0.086f, NestPos.z);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("ScaleBase",    scaleRoot, new Vector3(0f, 0.010f, 0f), new Vector3(0.240f, 0.020f, 0.240f), matTrim));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("ScaleChassis", scaleRoot, new Vector3(0f, 0.080f, 0f), new Vector3(0.225f, 0.132f, 0.225f), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("ScaleTrim",    scaleRoot, new Vector3(0f, 0.144f, 0f), new Vector3(0.230f, 0.008f, 0.230f), matTealAccent));

            // Angled Digital Scale LCD facing Front (-Z) so VR operator reads live grams clearly!
            var lcdBezel = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("ScaleLcdBezel", scaleRoot, new Vector3(0f, 0.072f, -0.118f), new Vector3(0.184f, 0.070f, 0.030f), matBezel));
            lcdBezel.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            ctrl.scaleLcdTmp = TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                lcdBezel.transform, "ScaleLcdText", "SCALE: 0.00g\nTGT 15.0g | TARE",
                new Vector3(0f, 0.001f, -0.0165f), Quaternion.identity,
                new Vector2(0.168f, 0.058f), fontSize: 0.145f, new Color(0.22f, 0.96f, 0.86f),
                TextAlignmentOptions.Center, useMono: true, bold: true, wordWrap: true, enableAutoSize: false, padX: 0.008f, padY: 0.004f);

            float orbStageY = NestPos.y - bottleHalfH - 0.014f; // 0.242m -> top surface 0.256m touches bottle bottom flush!
            var orbStage = new GameObject("OrbitalMixerStage").transform;
            orbStage.SetParent(s02, false);
            orbStage.localPosition = new Vector3(NestPos.x, orbStageY, NestPos.z);
            ctrl.orbitalStage = orbStage;
            ctrl.orbitalRestLocalPos = orbStage.localPosition;

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WeighingOrbitalPan", orbStage, Vector3.zero, new Vector3(0.188f, 0.022f, 0.188f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("NestCenterRing", orbStage, new Vector3(0f, 0.014f, 0f), new Vector3(0.102f, 0.006f, 0.102f), matDarkMetal));
            ctrl.clampJawLeft  = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("ClampJaw_L", orbStage, new Vector3(-0.060f, 0.038f, 0f), new Vector3(0.015f, 0.046f, 0.048f), matTrim)).transform;
            ctrl.clampJawRight = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("ClampJaw_R", orbStage, new Vector3( 0.060f, 0.038f, 0f), new Vector3(0.015f, 0.046f, 0.048f), matTrim)).transform;
            ctrl.clampJawOpenX = 0.060f;
            ctrl.clampJawClosedX = 0.038f;

            ctrl.nestBottleRoot = CreateCardinalBottle(orbStage, "NestDosingBottle", new Vector3(0f, NestPos.y - orbStageY, 0f), matVialGlass, matVialCap, matVialFluid, matBarcode,
                out ctrl.nestBottleLiquid, out ctrl.nestBottleLiquidRenderer, out ctrl.nestBottleLabel);
            ctrl.nestBottleRoot.SetActive(false);

            // 2C. Clean Well-Spaced Inline Barcode Labeler (Front side of Station 02, facing +Z directly toward nest!)
            var labeler = new GameObject("InlineBarcodeLabeler").transform;
            labeler.SetParent(s02, false);
            labeler.localPosition = new Vector3(NestPos.x, 0.086f, -0.355f);
            labeler.localRotation = Quaternion.identity; // +Z points straight toward NestPos (-0.540, y, 0)!

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("LabelerBase",    labeler, new Vector3(0f, 0.012f, 0f), new Vector3(0.145f, 0.024f, 0.168f), matTrim));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("LabelerHousing", labeler, new Vector3(0f, 0.104f, 0f), new Vector3(0.136f, 0.175f, 0.156f), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("LabelSlot",      labeler, new Vector3(0f, 0.145f, 0.080f), new Vector3(0.092f, 0.044f, 0.012f), matDarkMetal));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("LabelerAccent",  labeler, new Vector3(0f, 0.186f, 0f), new Vector3(0.140f, 0.008f, 0.160f), matTealAccent));
            var rollObj = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("LabelPaperRoll", labeler, new Vector3(0f, 0.232f, -0.012f), new Vector3(0.098f, 0.032f, 0.098f), matLabelPaper));
            rollObj.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var rollCore = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("LabelRollCore", labeler, new Vector3(0f, 0.232f, -0.012f), new Vector3(0.032f, 0.036f, 0.032f), matDarkMetal));
            rollCore.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var labelArm = new GameObject("BarcodeApplicatorArm").transform;
            labelArm.SetParent(labeler, false);
            labelArm.localPosition = new Vector3(0f, 0.228f, 0.068f);
            ctrl.labelApplicatorArm = labelArm;
            ctrl.labelerRestLocalZ = 0.068f;
            ctrl.labelerStrokeMeters = 0.145f;
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("ApplicatorRod", labelArm, new Vector3(0f, 0f, 0.056f), new Vector3(0.018f, 0.016f, 0.115f), matChrome));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("ApplicatorPad", labelArm, new Vector3(0f, 0f, 0.115f), new Vector3(0.052f, 0.052f, 0.010f), matDarkMetal));
            var peelQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            peelQuad.name = "PeelBarcodeLabel";
            peelQuad.transform.SetParent(labelArm, false);
            peelQuad.transform.localPosition = new Vector3(0f, 0f, 0.121f);
            peelQuad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            peelQuad.transform.localScale = new Vector3(0.048f, 0.042f, 1f);
            TheDilutionSceneBuilder.DestroyCollider(peelQuad);
            peelQuad.GetComponent<Renderer>().sharedMaterial = matBarcode;
            peelQuad.SetActive(false);
            ctrl.peelLabelObject = peelQuad;

            TheDilutionSceneBuilder.CreateStationHeaderSign(s02, "Sign_02", "station_sign_02.png", new Vector3(xL + 0.042f, 1.09f, 0f), Quaternion.Euler(0f, -90f, 0f));

            // =================================================================
            // STATION 03: PREPARED BOTTLE AREA (RIGHT CENTER: X > 0, Z = 0)
            //   2x2 Labeled Storage Grid facing inward (-X) with glass front viewing wall!
            // =================================================================
            var s03 = new GameObject("Station03_PreparedBottleArea").transform;
            s03.SetParent(encRoot, false);

            // Cabinet centered at X = +0.625, Z = 0, rotated so local -Z faces -X (toward robot!), local +X faces +Z, local -X faces -Z (front!)
            var cabG = new GameObject("PreparedStorageCabinet_2x2").transform;
            cabG.SetParent(s03, false);
            cabG.localPosition = new Vector3(0.625f, 0.086f, 0.000f);
            cabG.localRotation = Quaternion.Euler(0f, 90f, 0f); // local +Z -> +X (back wall), local -Z -> -X (open face toward robot), local -X -> +Z (back), local +X -> -Z (front glass!)

            float cabW = 0.420f, cabD = 0.230f;
            float botShelfY = (PreparedSlotPos[2].y - 0.086f) - bottleHalfH - 0.008f; // ~0.152m
            float midShelfY = (PreparedSlotPos[0].y - 0.086f) - bottleHalfH - 0.008f; // ~0.342m
            float topRoofY  = midShelfY + 0.195f;                                      // ~0.537m

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CabBaseRiser",   cabG, new Vector3(0f, botShelfY * 0.5f, 0.015f), new Vector3(cabW, botShelfY, cabD), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CabBaseTeal",    cabG, new Vector3(0f, 0.012f, 0.015f), new Vector3(cabW + 0.008f, 0.014f, cabD + 0.008f), matTealAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CabShelfBottom", cabG, new Vector3(0f, botShelfY, 0.015f), new Vector3(cabW, 0.018f, cabD), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CabShelfMid",    cabG, new Vector3(0f, midShelfY, 0.015f), new Vector3(cabW, 0.018f, cabD), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CabRoof",        cabG, new Vector3(0f, topRoofY,  0.015f), new Vector3(cabW, 0.024f, cabD), matWhite));
            // Back side wall (local -X -> World +Z) solid white; Front side wall (local +X -> World -Z) CLEAR GLASS so operator sees all 4 slots!
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CabWallBackSide",   cabG, new Vector3(-cabW * 0.5f + 0.010f, topRoofY * 0.5f, 0.015f), new Vector3(0.020f, topRoofY, cabD), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CabWallFrontGlass", cabG, new Vector3( cabW * 0.5f - 0.008f, (topRoofY + botShelfY) * 0.5f, 0.015f), new Vector3(0.008f, topRoofY - botShelfY - 0.02f, cabD - 0.03f), matHatchGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CabFrontPostF",     cabG, new Vector3( cabW * 0.5f - 0.010f, topRoofY * 0.5f, -cabD * 0.5f + 0.026f), new Vector3(0.020f, topRoofY, 0.020f), matTrim));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CabFrontPostB",     cabG, new Vector3( cabW * 0.5f - 0.010f, topRoofY * 0.5f,  cabD * 0.5f + 0.004f), new Vector3(0.020f, topRoofY, 0.020f), matTrim));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CabDivider",        cabG, new Vector3(0f, (topRoofY + botShelfY) * 0.5f, 0.015f), new Vector3(0.016f, topRoofY - botShelfY, cabD), matTrim));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("CabBackWall",       cabG, new Vector3(0f, topRoofY * 0.5f, cabD * 0.5f + 0.010f), new Vector3(cabW, topRoofY, 0.018f), matWhite));

            ctrl.traySlots = new TheDilutionMachineController.TraySlotVisual[4];
            Material matPadBase = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("SlotTriggerPad", new Color(0.14f, 0.22f, 0.34f, 0.24f), 0.1f, 0.45f);

            for (int i = 0; i < 4; i++)
            {
                int slotId = i + 1;
                // Because cabG is rotated +90° Y: local X = -world Z, local Z = world X - 0.625
                float localX = -PreparedSlotPos[i].z; // Slot 1 & 3 (+0.095 world Z -> -0.095 local X); Slot 2 & 4 (-0.095 world Z -> +0.095 local X)
                float localY = PreparedSlotPos[i].y - 0.086f;
                float localZ = PreparedSlotPos[i].x - 0.625f; // -0.070m

                var slotInteract = new GameObject($"PreparedSlotTrigger_{slotId}").transform;
                slotInteract.SetParent(cabG, false);
                slotInteract.localPosition = new Vector3(localX, localY, localZ);
                slotInteract.gameObject.AddComponent<DigitalTwinInteractable>().actionId = $"retrieve_slot:{slotId}";

                var pad = TheDilutionSceneBuilder.CreateBox($"SlotPad_{slotId}", slotInteract, new Vector3(0f, -bottleHalfH + 0.004f, 0f), new Vector3(0.158f, 0.016f, 0.150f), matPadBase);

                // Numbered Corner Badge ("1", "2", "3", "4") visible both from inside robot side & front!
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"SlotNumPlate_{slotId}", cabG, new Vector3(localX - 0.056f, localY + 0.072f, -0.096f), new Vector3(0.042f, 0.042f, 0.008f), matBezel));
                TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                    cabG, $"SlotNumTxt_{slotId}", slotId.ToString(),
                    new Vector3(localX - 0.056f, localY + 0.072f, -0.1015f), Quaternion.identity,
                    new Vector2(0.036f, 0.036f), fontSize: 0.28f, Color.white,
                    TextAlignmentOptions.Center, useMono: true, bold: true, wordWrap: false, enableAutoSize: true, autoSizeMin: 0.14f, padX: 0.002f, padY: 0.002f);

                var ledMat = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial($"SlotLED_{slotId}", new Color(0.18f, 0.22f, 0.28f));
                var led = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"SlotLED_{slotId}", cabG, new Vector3(localX - 0.056f, localY - 0.052f, -0.094f), new Vector3(0.028f, 0.014f, 0.014f), ledMat));

                var storedBottle = CreateCardinalBottle(s03, $"PreparedBottle_{slotId}", PreparedSlotPos[i], matVialGlass, matVialCap, matVialFluid, matBarcode,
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
            TheDilutionSceneBuilder.CreateStationHeaderSign(s03, "Sign_03", "station_sign_03.png", new Vector3(xR - 0.042f, 1.09f, 0f), Quaternion.Euler(0f, 90f, 0f));

            // =================================================================
            // STATION 04: COMPARTMENT AREA — FLUSH FRONT PICKUP HATCH (BOTTOM CENTER: X = 0, Z < 0)
            //   Exact IK Bottle Center: (0.000, 0.285, -0.545)
            //   Chamber spans Z = -0.46 .. -1.04 (flush with Front Wall cutout!)
            // =================================================================
            var s04 = new GameObject("Station04_CompartmentPickupHatch").transform;
            s04.SetParent(encRoot, false);
            s04.localPosition = new Vector3(0f, 0.086f, -0.75f); // Local Z = +0.205 corresponds to World Z = -0.545!
            s04.gameObject.AddComponent<DigitalTwinInteractable>().actionId = "collect_hatch";

            float hW = 0.50f, hH = 0.46f, hD = 0.58f;
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HatchFloor",    s04, new Vector3(0f, 0.012f, 0f), new Vector3(hW, 0.024f, hD), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HatchRoof",     s04, new Vector3(0f, hH - 0.012f, 0f), new Vector3(hW, 0.024f, hD), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HatchRoofTrim", s04, new Vector3(0f, hH + 0.002f, -hD * 0.5f + 0.014f), new Vector3(hW, 0.012f, 0.024f), matTealAccent));

            // Pedestal directly under exact IK hatch bottle position (local X=0, local Z = -0.545 - (-0.75) = +0.205)
            float hatchPedTop = (HatchBottlePos.y - 0.086f) - bottleHalfH; // ~0.140m
            float hatchPedH = Mathf.Max(0.04f, hatchPedTop - 0.020f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("HatchPedestal", s04, new Vector3(0f, 0.020f + hatchPedH * 0.5f, 0.205f), new Vector3(0.132f, hatchPedH * 0.5f, 0.132f), matStainless));
            var hLedMat = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("WS_HatchLed", new Color(0.12f, 0.22f, 0.30f));
            var hLed = TheDilutionSceneBuilder.CreateCylinder("HatchLedRing", s04, new Vector3(0f, hatchPedTop - 0.002f, 0.205f), new Vector3(0.116f, 0.005f, 0.116f), hLedMat);
            ctrl.hatchLedRenderer = hLed.GetComponent<Renderer>();

            // 4 Crisp White Hatch Corner Posts + Clear Glass Left & Right Side Walls (Open +Z back toward central robot!)
            Vector2[] hPosts = { new Vector2(-hW / 2 + 0.015f, -hD / 2 + 0.015f), new Vector2(hW / 2 - 0.015f, -hD / 2 + 0.015f), new Vector2(-hW / 2 + 0.015f, hD / 2 - 0.015f), new Vector2(hW / 2 - 0.015f, hD / 2 - 0.015f) };
            for (int i = 0; i < hPosts.Length; i++)
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"HatchPost_{i + 1}", s04, new Vector3(hPosts[i].x, hH / 2, hPosts[i].y), new Vector3(0.028f, hH, 0.028f), matWhite));

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HatchGlassLeft",  s04, new Vector3(-hW / 2 + 0.014f, hH / 2, 0f), new Vector3(0.007f, hH - 0.048f, hD - 0.04f), matHatchGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HatchGlassRight", s04, new Vector3( hW / 2 - 0.014f, hH / 2, 0f), new Vector3(0.007f, hH - 0.048f, hD - 0.04f), matHatchGlass));

            // Hinged Transparent Front Pickup Door (at local -Z = -0.29 -> World Z = -1.04, flush with front glass cutout!)
            var doorPivot = new GameObject("HatchDoorPivot").transform;
            doorPivot.SetParent(s04, false);
            doorPivot.localPosition = new Vector3(hW * 0.5f - 0.020f, hH * 0.5f, -hD * 0.5f + 0.014f);
            ctrl.hatchDoorPivot = doorPivot;
            ctrl.hatchDoorOpenYawDeg = -86f;
            TheDilutionSceneBuilder.CreateBox("HatchDoorGlass", doorPivot, new Vector3(-(hW - 0.040f) * 0.5f, 0f, 0f), new Vector3(hW - 0.040f, hH - 0.048f, 0.012f), matHatchGlass);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HatchDoorTop",  doorPivot, new Vector3(-(hW - 0.040f) * 0.5f,  (hH - 0.048f) * 0.5f, 0f), new Vector3(hW - 0.034f, 0.016f, 0.022f), matTrim));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HatchDoorBot",  doorPivot, new Vector3(-(hW - 0.040f) * 0.5f, -(hH - 0.048f) * 0.5f, 0f), new Vector3(hW - 0.034f, 0.016f, 0.022f), matTrim));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HatchDoorEdge", doorPivot, new Vector3(-(hW - 0.048f), 0f, 0f), new Vector3(0.018f, hH - 0.048f, 0.022f), matTrim));
            TheDilutionSceneBuilder.CreateBox("HatchDoorHandle", doorPivot, new Vector3(-(hW - 0.082f), 0f, -0.024f), new Vector3(0.018f, 0.130f, 0.030f), matChrome);

            // Flush Front-Facing Digital Keypad & Status Display right beside the Hatch Door (faces -Z toward operator!)
            TheDilutionSceneBuilder.CreateBox("HatchKeypadBezel", s04, new Vector3(hW * 0.5f + 0.072f, hH * 0.52f, -hD * 0.5f + 0.014f), new Vector3(0.118f, 0.170f, 0.028f), matBezel);
            var hKeyMat = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("WS_HatchKeypad", new Color(0.05f, 0.34f, 0.38f));
            var hKey = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HatchKeypadScreen", s04, new Vector3(hW * 0.5f + 0.072f, hH * 0.56f, -hD * 0.5f - 0.002f), new Vector3(0.094f, 0.105f, 0.006f), hKeyMat));
            TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                s04, "HatchKeypadLbl", "PICKUP\nHATCH\nTAP OPEN",
                new Vector3(hW * 0.5f + 0.072f, hH * 0.56f, -hD * 0.5f - 0.0065f), Quaternion.identity,
                new Vector2(0.086f, 0.096f), fontSize: 0.145f, Color.white,
                TextAlignmentOptions.Center, useMono: false, bold: true, wordWrap: true, enableAutoSize: true, autoSizeMin: 0.08f, padX: 0.004f, padY: 0.004f);
            ctrl.hatchKeypadRenderer = hKey.GetComponent<Renderer>();

            ctrl.hatchBottleObject = CreateCardinalBottle(encRoot, "HatchDosingBottle", HatchBottlePos, matVialGlass, matVialCap, matVialFluid, matBarcode,
                out _, out ctrl.hatchBottleLiquidRenderer, out var hatchLbl);
            if (hatchLbl != null) hatchLbl.SetActive(true);
            ctrl.hatchBottleObject.SetActive(false);

            TheDilutionSceneBuilder.CreateStationHeaderSign(encRoot, "Sign_04", "station_sign_04.png", new Vector3(0f, 1.09f, zF + 0.042f), Quaternion.identity);
        }

        private static GameObject CreateCardinalBottle(
            Transform parent, string name, Vector3 localPos,
            Material glassMat, Material capMat, Material fluidMat, Material barcodeMat,
            out Transform fluidTransform, out Renderer fluidRenderer, out GameObject labelObj)
        {
            var g = TheDilutionSceneBuilder.CreateDosingBottle(parent, name, localPos, glassMat, capMat, fluidMat, barcodeMat, false,
                out fluidTransform, out fluidRenderer, out labelObj);
            g.transform.localScale = Vector3.one * CardinalArmScale;
            return g;
        }

        private static Transform CreateAnchor(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static Renderer CreateZonePadWithBorder(Transform parent, string name, Vector3 pos, Vector3 size, Material padMat)
        {
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox(name + "_Pad", parent, pos, size, padMat));
            Material borderMat = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("WS_" + name + "_Ring", new Color(0.68f, 0.78f, 0.86f));
            var border = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox(name + "_GlowBorder", parent,
                new Vector3(pos.x, pos.y - 0.0006f, pos.z),
                new Vector3(size.x + 0.024f, 0.0014f, size.z + 0.024f),
                borderMat));
            return border.GetComponent<Renderer>();
        }

        private static Renderer[] CreateFloorRouteArc(Transform parent, string baseName, Vector2[] pts, Color col)
        {
            var list = new Renderer[pts.Length - 1];
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[i + 1];
                Vector2 mid = (a + b) * 0.5f;
                Vector2 d = b - a;
                float len = d.magnitude;
                float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                list[i] = TheDilutionSceneBuilder.CreateFloorRouteStrip(
                    parent,
                    $"{baseName}_Seg{i + 1}",
                    new Vector3(mid.x, 0.0884f, mid.y),
                    new Vector3(0.018f, 0.0022f, len + 0.012f),
                    yaw,
                    col);
            }
            return list;
        }
    }
}

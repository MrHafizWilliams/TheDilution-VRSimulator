using TheDilution.VR;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace TheDilution.Editor
{
    /// <summary>
    /// Builds the walkable multi-room Hospital & Pharmaceutical Compounding Complex AND lush
    /// landscaped Hospital Campus surrounding the central ISO-5 Sterile Compounding Suite:
    ///   - Room 2 (North, Z=+3.8..+10.2): Hospital Pharmacy Main Corridor, Polished Marble Walkway & Open Courtyard Terrace Portal
    ///   - Room 3 (South, Z=-11.4..-6.8): ISO-7 Gowning Ante-Room & Scrub Airlock Vestibule
    ///   - Room 4 (West,  X=-13.4..-6.8): Outpatient Pharmacy Dispensary, Stone Feature Wall & Panoramic Garden Window
    ///   - Room 5 (East,  X=+6.8..+13.0): Analytical QC, Cold-Storage Vault Lab & Panoramic Park Window
    ///   - Exterior (Z=+10.2..+165.0):    Walkable Teak Healing Terrace, Animated Shimmering Reflection Fountain Pond,
    ///                                    Lush Park Trees, Park Benches, Campus Streetlamps, Asphalt Medical Avenue + Ambulance,
    ///                                    Hospital Campus Buildings, 360° Sculpted Rolling Emerald Hills & Sunlit Clouds!
    /// </summary>
    public static class TheDilutionHospitalComplexBuilder
    {
        private const string PrefabChair31    = "Assets/Furniture Mega Pack/Prefabs/Chairs/Chair31.prefab";
        private const string PrefabSofa36     = "Assets/Furniture Mega Pack/Prefabs/Sofas/Sofa36.prefab";
        private const string PrefabTable49    = "Assets/Furniture Mega Pack/Prefabs/Tables/Table49.prefab";
        private const string PrefabCabinetA1  = "Assets/Furniture Mega Pack/Prefabs/Kitchen/CabinetA01.prefab";
        private const string PrefabDesk03     = "Assets/DesksCollection-Mavi3D/Prefabs/URP/Desk03.prefab";
        private const string PrefabPlant12    = "Assets/Ornamental Flower Set/Resources/Furniture01/FurniturePrefab/Furniture_foliageplant_12_lod_set.prefab";
        private const string PrefabBldg3A     = "Assets/3DFFS - Demo Optimized city buildings/Prefabs/SM_DemoBuilding_3_A.prefab";
        private const string PrefabMicroscope = "Assets/room/Cosmic_Retro_Laboratory_2_Demo/Prefabs/Props/CR_Lab2_Microscope.prefab";
        private const string PrefabLabStool   = "Assets/room/Cosmic_Retro_Laboratory_2_Demo/Prefabs/Props/CR_Lab2_Stool.prefab";
        private const string PrefabParkTree   = "Assets/Gwangju_3D asset/Common_Assets/Trees_URP/Prefabs/TreeC_01.prefab";
        private const string PrefabParkBench  = "Assets/Urban_Props_Pack_Rozity/Prefabs/URP/SM_Park_Bench_01.prefab";
        private const string PrefabStreetLamp = "Assets/Sat Productions/G-01/Street Lights Pack 01/Prefabs/Street_Light_A_05.prefab";
        private const string TerrainMeshAsset = "Assets/TheDilution/Materials/HospitalCampus_RollingHills.asset";

        public static void BuildSurroundingHospitalComplex(
            Transform envRoot,
            Material matStainless,
            Material matStainlessDark,
            Material matWallPanel,
            Material matWallAccent,
            Material matMullion,
            Material matWindowGlass,
            Material matBezel,
            Material matLedTroffer,
            Material matAmberBottle,
            Material matClearBottle,
            Material matCapTeal,
            Material matCapBlue,
            Material matCapWhite)
        {
            var complexRoot = new GameObject("HospitalPharmaceuticalComplex_VR").transform;
            complexRoot.SetParent(envRoot, false);

            // Dedicated Full-PBR Architectural Materials for Adjacent Rooms & Exterior Buildings
            Material matCorridorFloor = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_CorridorPorcelainFloor", "pbr_corridor_tile", Color.white, new Vector2(10f, 3.2f),
                bumpScale: 0.9f, smoothnessScale: 0.95f, occlusionStrength: 0.75f, fallbackMetallic: 0.04f, fallbackSmoothness: 0.72f);
            Material matSideRoomFloor = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_SideRoomPorcelainFloor", "pbr_corridor_tile", new Color(0.96f, 0.97f, 0.98f), new Vector2(3.4f, 5.2f),
                bumpScale: 0.85f, smoothnessScale: 0.92f, occlusionStrength: 0.75f, fallbackMetallic: 0.04f, fallbackSmoothness: 0.70f);
            Material matAnteFloor = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_AnteRoomTerrazzo", "pbr_terrazzo", new Color(0.95f, 0.97f, 0.99f), new Vector2(4.4f, 2.4f),
                bumpScale: 0.85f, smoothnessScale: 0.96f, occlusionStrength: 0.75f, fallbackMetallic: 0.04f, fallbackSmoothness: 0.76f);
            Material matCeilingAcoustic = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_AcousticCeiling", "pbr_ceiling_acoustic", Color.white, new Vector2(10f, 5f),
                bumpScale: 0.9f, smoothnessScale: 0.80f, occlusionStrength: 0.80f, fallbackMetallic: 0.06f, fallbackSmoothness: 0.30f);
            Material matClinicalOak = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_ClinicalOak", "pbr_clinical_oak", Color.white, new Vector2(2.4f, 1.4f),
                bumpScale: 0.75f, smoothnessScale: 0.88f, occlusionStrength: 0.65f, fallbackMetallic: 0.02f, fallbackSmoothness: 0.52f);
            Material matWhitePolymer = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_WhitePolymer", "pbr_medical_polymer", Color.white, new Vector2(2f, 2f),
                bumpScale: 0.45f, smoothnessScale: 0.94f, occlusionStrength: 0.60f, fallbackMetallic: 0.05f, fallbackSmoothness: 0.60f);
            Material matExtConcrete = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_ExteriorConcrete", "pbr_exterior_concrete", Color.white, new Vector2(6f, 4f),
                bumpScale: 1.0f, smoothnessScale: 0.82f, occlusionStrength: 0.80f, fallbackMetallic: 0.03f, fallbackSmoothness: 0.30f);
            Material matPavers = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_CourtyardPavers", "pbr_courtyard_pavers", Color.white, new Vector2(18f, 12f),
                bumpScale: 1.1f, smoothnessScale: 0.85f, occlusionStrength: 0.85f, fallbackMetallic: 0.02f, fallbackSmoothness: 0.34f);
            Material matLawn = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_CourtyardLawn", "pbr_grass_lawn", Color.white, new Vector2(14f, 14f),
                bumpScale: 1.15f, smoothnessScale: 0.82f, occlusionStrength: 0.85f, fallbackMetallic: 0.01f, fallbackSmoothness: 0.24f);
            Material matHillTerrain = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_RollingHillsGrass", "pbr_grass_lawn", new Color(0.86f, 0.96f, 0.82f), new Vector2(28f, 28f),
                bumpScale: 1.0f, smoothnessScale: 0.72f, occlusionStrength: 0.85f, fallbackMetallic: 0.01f, fallbackSmoothness: 0.20f);
            Material matAsphalt = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_CampusAsphaltRoad", "pbr_asphalt_road", Color.white, new Vector2(16f, 2.4f),
                bumpScale: 1.25f, smoothnessScale: 0.90f, occlusionStrength: 0.85f, fallbackMetallic: 0.03f, fallbackSmoothness: 0.34f);
            Material matStoneWall = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_TravertineStoneWall", "pbr_stone_wall", Color.white, new Vector2(4f, 1.5f),
                bumpScale: 1.20f, smoothnessScale: 0.86f, occlusionStrength: 0.85f, fallbackMetallic: 0.02f, fallbackSmoothness: 0.38f);
            Material matWoodDeck = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_TeakWoodDeck", "pbr_wood_deck", Color.white, new Vector2(4f, 3f),
                bumpScale: 1.05f, smoothnessScale: 0.90f, occlusionStrength: 0.85f, fallbackMetallic: 0.02f, fallbackSmoothness: 0.48f);
            Material matLobbyMarble = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_PolishedLobbyMarble", "pbr_marble_lobby", Color.white, new Vector2(8f, 2f),
                bumpScale: 0.60f, smoothnessScale: 1.0f, occlusionStrength: 0.65f, fallbackMetallic: 0.05f, fallbackSmoothness: 0.88f);
            Material matPondWater = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Hosp_ReflectionPondWater", "pbr_water_pond", new Color(0.75f, 0.96f, 1.0f), new Vector2(3.2f, 2.0f),
                bumpScale: 0.85f, smoothnessScale: 1.0f, occlusionStrength: 0.20f, fallbackMetallic: 0.06f, fallbackSmoothness: 0.96f);
            Material matFountainSpray = TheDilutionSceneBuilder.GetOrCreateTransparentMaterial("Hosp_FountainSpray", new Color(0.84f, 0.97f, 1.0f, 0.62f), 0.05f, 0.95f);
            Material matPoolGlow = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("Hosp_PoolUnderwaterLED", new Color(0.08f, 0.88f, 0.92f));
            matPoolGlow.SetColor("_EmissionColor", new Color(0.06f, 0.82f, 0.88f) * 1.45f);
            EditorUtility.SetDirty(matPoolGlow);
            Material matCloud = TheDilutionSceneBuilder.GetOrCreateMaterial("Hosp_SunlitCloud", new Color(0.98f, 0.99f, 1.0f), 0.0f, 0.12f);
            Material matRoadLine = TheDilutionSceneBuilder.GetOrCreateMaterial("Hosp_RoadPaintWhite", new Color(0.95f, 0.96f, 0.97f), 0.02f, 0.35f);
            Material matFacadeGlass = TheDilutionSceneBuilder.GetOrCreateMaterial("Hosp_CurtainGlassReflect", new Color(0.16f, 0.34f, 0.46f), 0.55f, 0.92f);
            Material matTackyMat = TheDilutionSceneBuilder.GetOrCreateMaterial("Hosp_TackyCleanMat", new Color(0.10f, 0.54f, 0.84f), 0.04f, 0.72f);
            Material matCrossRed = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("Hosp_BeaconCrossRed", new Color(0.92f, 0.14f, 0.16f));
            matCrossRed.SetColor("_EmissionColor", new Color(0.96f, 0.16f, 0.18f) * 1.6f);
            EditorUtility.SetDirty(matCrossRed);

            float ceilY = 4.10f;

            // =================================================================
            // ROOM 2: HOSPITAL PHARMACY MAIN CORRIDOR (North: Z = +3.80 .. +10.20, X = -13.4 .. +13.0)
            //   Visible directly through the ISO-5 Back-Left Observation Window!
            // =================================================================
            var corr = new GameObject("Room02_HospitalPharmacyCorridor").transform;
            corr.SetParent(complexRoot, false);

            // Floor (Porcelain + Polished Veined Marble Central Feature Walkway!) & Acoustic Ceiling
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Corridor_Floor", corr, new Vector3(-0.2f, -0.04f, 7.00f), new Vector3(26.6f, 0.08f, 6.45f), matCorridorFloor));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Corridor_MarbleInlay", corr, new Vector3(-0.2f, 0.002f, 7.00f), new Vector3(25.2f, 0.004f, 2.35f), matLobbyMarble));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Corridor_Ceiling", corr, new Vector3(-0.2f, ceilY, 7.00f), new Vector3(26.6f, 0.10f, 6.45f), matCeilingAcoustic));

            // End Walls (West X=-13.4, East X=+13.0)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Corridor_WallW", corr, new Vector3(-13.40f, ceilY * 0.5f, 7.00f), new Vector3(0.16f, ceilY, 6.50f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Corridor_WallE", corr, new Vector3( 13.00f, ceilY * 0.5f, 7.00f), new Vector3(0.16f, ceilY, 6.50f), matWallPanel));

            // North Panoramic Curtain-Wall Window (Z = +10.20) with OPEN WALKABLE TERRACE GLASS PORTAL at X ∈ [-1.25, +1.25]!
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("NorthCurtain_KneeL",   corr, new Vector3(-7.325f, 0.44f, 10.20f), new Vector3(12.15f, 0.88f, 0.18f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("NorthCurtain_KneeR",   corr, new Vector3( 7.125f, 0.44f, 10.20f), new Vector3(11.75f, 0.88f, 0.18f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("NorthCurtain_SillL",   corr, new Vector3(-7.325f, 0.90f, 10.18f), new Vector3(12.15f, 0.05f, 0.24f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("NorthCurtain_SillR",   corr, new Vector3( 7.125f, 0.90f, 10.18f), new Vector3(11.75f, 0.05f, 0.24f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("NorthCurtain_Header",  corr, new Vector3(-0.20f, 3.74f, 10.20f), new Vector3(26.40f, 0.72f, 0.18f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("NorthCurtain_DoorTop", corr, new Vector3( 0.00f, 2.98f, 10.20f), new Vector3( 2.50f, 0.82f, 0.016f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("NorthCurtain_GlassL",  corr, new Vector3(-7.325f, 2.16f, 10.20f), new Vector3(12.10f, 2.50f, 0.016f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("NorthCurtain_GlassR",  corr, new Vector3( 7.125f, 2.16f, 10.20f), new Vector3(11.70f, 2.50f, 0.016f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TerracePortal_PostL",  corr, new Vector3(-1.26f, 1.70f, 10.18f), new Vector3(0.09f, 3.40f, 0.18f), matMullion));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TerracePortal_PostR",  corr, new Vector3( 1.26f, 1.70f, 10.18f), new Vector3(0.09f, 3.40f, 0.18f), matMullion));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TerracePortal_Bar",    corr, new Vector3( 0.00f, 2.56f, 10.18f), new Vector3(2.60f, 0.10f, 0.18f), matMullion));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("TerracePortal_Sign",   corr, new Vector3( 0.00f, 2.82f, 10.08f), new Vector3(2.10f, 0.28f, 0.04f), matBezel));
            TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                corr, "TerracePortal_Lbl", "HEALING GARDEN TERRACE  •  OUTDOOR WALKWAY",
                new Vector3(0f, 2.82f, 10.054f), Quaternion.identity,
                new Vector2(2.00f, 0.22f), fontSize: 0.44f, new Color(0.24f, 0.96f, 0.82f),
                TextAlignmentOptions.Center, useMono: false, bold: true, wordWrap: false, enableAutoSize: true, autoSizeMin: 0.20f, padX: 0.04f, padY: 0.01f);
            for (float mx = -12.0f; mx <= 12.0f; mx += 2.4f)
            {
                if (Mathf.Abs(mx) < 1.3f) continue; // Keep walkable terrace doorway completely clear!
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"NorthMullion_{mx:F1}", corr, new Vector3(mx, 2.16f, 10.18f), new Vector3(0.07f, 2.54f, 0.09f), matMullion));
            }

            // Corridor Teal Dado Band & Brushed Stainless Handrail flanking Terrace Portal
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Corridor_HandrailL", corr, new Vector3(-7.32f, 0.78f, 10.04f), new Vector3(11.8f, 0.055f, 0.055f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Corridor_HandrailR", corr, new Vector3( 7.12f, 0.78f, 10.04f), new Vector3(11.4f, 0.055f, 0.055f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Corridor_TealL",     corr, new Vector3(-7.32f, 0.62f, 10.10f), new Vector3(12.0f, 0.10f, 0.016f), matWallAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Corridor_TealR",     corr, new Vector3( 7.12f, 0.62f, 10.10f), new Vector3(11.6f, 0.10f, 0.016f), matWallAccent));

            // Corridor Linear Overhead LED Troffers & Fill Point Lights
            for (float lx = -9.6f; lx <= 9.6f; lx += 4.8f)
            {
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"CorrLED_{lx:F1}", corr, new Vector3(lx, ceilY - 0.055f, 7.00f), new Vector3(2.8f, 0.03f, 0.36f), matLedTroffer));
            }
            AddRoomPointLight(corr, "CorridorLight_W", new Vector3(-4.2f, 3.35f, 6.80f), new Color(0.95f, 0.98f, 1.0f), 1.05f, 11.5f);
            AddRoomPointLight(corr, "CorridorLight_E", new Vector3( 4.4f, 3.35f, 6.80f), new Color(0.95f, 0.98f, 1.0f), 0.95f, 11.5f);

            // Suspended Hospital Corridor Wayfinding Sign (right in view through the ISO-5 observation window!)
            var waySign = new GameObject("CorridorWayfindingSign").transform;
            waySign.SetParent(corr, false);
            waySign.localPosition = new Vector3(-3.50f, 3.24f, 6.95f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("WayRod_L", waySign, new Vector3(-1.35f, 0.56f, 0f), new Vector3(0.018f, 0.42f, 0.018f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("WayRod_R", waySign, new Vector3( 1.35f, 0.56f, 0f), new Vector3(0.018f, 0.42f, 0.018f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("WayBezel", waySign, Vector3.zero, new Vector3(3.26f, 0.68f, 0.05f), matBezel));
            TheDilutionSceneBuilder.CreateEnvQuad(waySign, "WayFaceFront", "sign_room_corridor_wayfinding.png", new Vector3(0f, 0f, -0.028f), Quaternion.identity, new Vector2(3.16f, 0.64f), 0.42f);
            TheDilutionSceneBuilder.CreateEnvQuad(waySign, "WayFaceBack",  "sign_room_corridor_wayfinding.png", new Vector3(0f, 0f,  0.028f), Quaternion.Euler(0f, 180f, 0f), new Vector2(3.16f, 0.64f), 0.42f);

            // Corridor Architectural Seating & Potted Foliage (clear of central terrace doorway X ∈ [-1.25, +1.25]!)
            TryPlaceAsset(PrefabSofa36, "Corridor_VisitorSofa_1", corr, new Vector3(-6.40f, 0f, 9.15f), Quaternion.Euler(0f, 180f, 0f), 0.86f);
            TryPlaceAsset(PrefabSofa36, "Corridor_VisitorSofa_2", corr, new Vector3( 3.60f, 0f, 9.15f), Quaternion.Euler(0f, 180f, 0f), 0.86f);
            TryPlaceAsset(PrefabPlant12, "Corridor_Plant_1",      corr, new Vector3(-8.40f, 0f, 9.35f), Quaternion.identity, 1.55f);
            TryPlaceAsset(PrefabPlant12, "Corridor_Plant_2",      corr, new Vector3(-2.15f, 0f, 9.35f), Quaternion.Euler(0f, 45f, 0f), 1.55f);
            TryPlaceAsset(PrefabPlant12, "Corridor_Plant_3",      corr, new Vector3( 2.15f, 0f, 9.35f), Quaternion.Euler(0f, -30f, 0f), 1.55f);
            TryPlaceAsset(PrefabPlant12, "Corridor_Plant_4",      corr, new Vector3( 6.95f, 0f, 9.35f), Quaternion.Euler(0f, 20f, 0f), 1.55f);

            // Rolling Stainless Corridor Medication Transport Cart (with proper 4 corner legs + casters!)
            BuildRollingMedicationCart(corr, "CorridorMedCart", new Vector3(-3.20f, 0f, 8.10f), Quaternion.Euler(0f, -14f, 0f),
                matStainless, matStainlessDark, matWhitePolymer, matClearBottle, matAmberBottle, matCapTeal, matCapBlue);

            // =================================================================
            // ROOM 3: ISO-7 GOWNING ANTE-ROOM & SCRUB AIRLOCK (South: Z = -11.40 .. -6.80, X = -4.40 .. +4.40)
            //   Connected straight through the open Right Airlock Glass Door behind the player!
            // =================================================================
            var ante = new GameObject("Room03_ISO7_GowningAnteRoom").transform;
            ante.SetParent(complexRoot, false);

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Ante_Floor",   ante, new Vector3(0f, -0.04f, -9.10f), new Vector3(8.90f, 0.08f, 4.65f), matAnteFloor));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Ante_Ceiling", ante, new Vector3(0f, ceilY, -9.10f), new Vector3(8.90f, 0.10f, 4.65f), matCeilingAcoustic));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Ante_WallS",   ante, new Vector3(0f, ceilY * 0.5f, -11.40f), new Vector3(8.90f, ceilY, 0.16f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Ante_WallW",   ante, new Vector3(-4.40f, ceilY * 0.5f, -9.10f), new Vector3(0.16f, ceilY, 4.65f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Ante_WallE",   ante, new Vector3( 4.40f, ceilY * 0.5f, -9.10f), new Vector3(0.16f, ceilY, 4.65f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Ante_TealS",   ante, new Vector3(0f, 1.08f, -11.30f), new Vector3(8.70f, 0.11f, 0.015f), matWallAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Ante_LED",     ante, new Vector3(0f, ceilY - 0.055f, -9.10f), new Vector3(3.2f, 0.03f, 0.42f), matLedTroffer));
            AddRoomPointLight(ante, "AnteRoomLight", new Vector3(0f, 3.35f, -9.10f), new Color(0.96f, 0.99f, 1.0f), 0.95f, 9.5f);

            // Tacky Cleanroom Floor Mat right at the Airlock entrance
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Ante_TackyMat", ante, new Vector3(0.54f, 0.004f, -7.55f), new Vector3(1.18f, 0.008f, 0.78f), matTackyMat));

            // Backlit ISO-7 Gowning Ante-Room Sign on South Wall (visible when turning around in VR!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("AnteSign_Bezel", ante, new Vector3(0f, 2.48f, -11.29f), new Vector3(2.96f, 0.80f, 0.04f), matBezel));
            TheDilutionSceneBuilder.CreateEnvQuad(ante, "AnteSign_Face", "sign_room_anteroom_airlock.png", new Vector3(0f, 2.48f, -11.262f), Quaternion.Euler(0f, 180f, 0f), new Vector2(2.88f, 0.75f), 0.36f);

            // Stainless Surgical Scrub Handwash Sink + Mirror (West wall of Ante-Room)
            var sink = new GameObject("SurgicalScrubSink").transform;
            sink.SetParent(ante, false);
            sink.localPosition = new Vector3(-3.92f, 0f, -9.10f);
            sink.localRotation = Quaternion.Euler(0f, 90f, 0f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Sink_Basin",   sink, new Vector3(0f, 0.84f, 0f), new Vector3(1.56f, 0.24f, 0.56f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Sink_Back",    sink, new Vector3(0f, 1.12f, -0.25f), new Vector3(1.56f, 0.38f, 0.05f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Sink_Apron",   sink, new Vector3(0f, 0.42f, -0.05f), new Vector3(1.42f, 0.62f, 0.44f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Sink_Mirror",  sink, new Vector3(0f, 1.72f, -0.26f), new Vector3(1.48f, 0.76f, 0.02f), matFacadeGlass));
            for (int f = -1; f <= 1; f += 2)
            {
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder($"FaucetStem_{f}", sink, new Vector3(f * 0.42f, 1.06f, -0.18f), new Vector3(0.026f, 0.12f, 0.026f), matStainless));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"FaucetSpout_{f}", sink, new Vector3(f * 0.42f, 1.18f, -0.09f), new Vector3(0.024f, 0.024f, 0.18f), matStainless));
            }

            // PPE Gowning Lockers & Step-Over Bench (East side of Ante-Room)
            TryPlaceAsset(PrefabCabinetA1, "Ante_PPELocker_1", ante, new Vector3(3.85f, 0f, -8.35f), Quaternion.Euler(0f, -90f, 0f), 1.82f);
            TryPlaceAsset(PrefabCabinetA1, "Ante_PPELocker_2", ante, new Vector3(3.85f, 0f, -9.25f), Quaternion.Euler(0f, -90f, 0f), 1.82f);
            TryPlaceAsset(PrefabCabinetA1, "Ante_PPELocker_3", ante, new Vector3(3.85f, 0f, -10.15f), Quaternion.Euler(0f, -90f, 0f), 1.82f);

            var stepBench = new GameObject("GowningStepOverBench").transform;
            stepBench.SetParent(ante, false);
            stepBench.localPosition = new Vector3(-0.35f, 0f, -9.55f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Bench_Top", stepBench, new Vector3(0f, 0.45f, 0f), new Vector3(1.85f, 0.055f, 0.42f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Bench_LegL", stepBench, new Vector3(-0.78f, 0.22f, 0f), new Vector3(0.06f, 0.44f, 0.36f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Bench_LegR", stepBench, new Vector3( 0.78f, 0.22f, 0f), new Vector3(0.06f, 0.44f, 0.36f), matStainlessDark));

            // =================================================================
            // ROOM 4: WEST WING — OUTPATIENT PHARMACY DISPENSARY & CONSULTATION LOUNGE
            //   X ∈ [-13.40, -6.80], Z ∈ [-6.80, +3.80], open portal to North Corridor at Z = +3.80!
            // =================================================================
            var disp = new GameObject("Room04_OutpatientPharmacyDispensary").transform;
            disp.SetParent(complexRoot, false);

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Disp_Floor",   disp, new Vector3(-10.10f, -0.04f, -1.50f), new Vector3(6.65f, 0.08f, 10.65f), matSideRoomFloor));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Disp_Ceiling", disp, new Vector3(-10.10f, ceilY, -1.50f), new Vector3(6.65f, 0.10f, 10.65f), matCeilingAcoustic));
            // West Exterior Wall with Real Panoramic Park Window at Z ∈ [-6.20, -3.90] so lush trees shine into the Dispensary!
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Disp_WallW_North",  disp, new Vector3(-13.40f, ceilY * 0.5f, -0.05f), new Vector3(0.16f, ceilY, 7.70f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Disp_WallW_WinBot", disp, new Vector3(-13.40f, 0.45f, -5.05f), new Vector3(0.16f, 0.90f, 2.30f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Disp_WallW_WinTop", disp, new Vector3(-13.40f, 3.50f, -5.05f), new Vector3(0.16f, 1.20f, 2.30f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Disp_WallW_South",  disp, new Vector3(-13.40f, ceilY * 0.5f, -6.50f), new Vector3(0.16f, ceilY, 0.60f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Disp_WallW_Glass",  disp, new Vector3(-13.40f, 1.90f, -5.05f), new Vector3(0.016f, 2.00f, 2.30f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Disp_WallS",        disp, new Vector3(-10.10f, ceilY * 0.5f, -6.80f), new Vector3(6.65f, ceilY, 0.16f), matStoneWall));
            // North Partition Wall (Z = +3.80) with wide 2.4m walkable archway into Hospital Corridor!
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Disp_WallN_L",   disp, new Vector3(-12.25f, ceilY * 0.5f, 3.80f), new Vector3(2.30f, ceilY, 0.14f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Disp_WallN_R",   disp, new Vector3( -7.75f, ceilY * 0.5f, 3.80f), new Vector3(1.90f, ceilY, 0.14f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Disp_WallN_Top", disp, new Vector3( -9.90f, 3.30f, 3.80f), new Vector3(2.50f, 1.60f, 0.14f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Disp_TealW",     disp, new Vector3(-13.30f, 1.08f, -1.50f), new Vector3(0.015f, 0.11f, 10.4f), matWallAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Disp_LED_1",     disp, new Vector3(-10.10f, ceilY - 0.055f,  0.50f), new Vector3(2.2f, 0.03f, 0.42f), matLedTroffer));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Disp_LED_2",     disp, new Vector3(-10.10f, ceilY - 0.055f, -3.60f), new Vector3(2.2f, 0.03f, 0.42f), matLedTroffer));
            AddRoomPointLight(disp, "DispensaryLight", new Vector3(-10.0f, 3.35f, -1.6f), new Color(1.0f, 0.97f, 0.93f), 1.05f, 11.0f);

            // Warm Clinical Oak & White Corian Pharmacy Dispensing Counter (along West Wall)
            var counter = new GameObject("PharmacyDispensingCounter").transform;
            counter.SetParent(disp, false);
            counter.localPosition = new Vector3(-11.45f, 0f, -1.20f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Cnt_Front",  counter, new Vector3(0.45f, 0.52f, 0f), new Vector3(0.14f, 1.04f, 4.40f), matClinicalOak));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Cnt_Top",    counter, new Vector3(0.28f, 1.06f, 0f), new Vector3(0.76f, 0.055f, 4.50f), matWhitePolymer));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Cnt_Glass",  counter, new Vector3(0.56f, 1.44f, 0f), new Vector3(0.014f, 0.70f, 4.30f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Cnt_Header", counter, new Vector3(0.45f, 2.95f, 0f), new Vector3(0.32f, 0.34f, 4.50f), matWallAccent));
            TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                counter, "Cnt_Title", "PHARMACY DISPENSARY  •  PICKUP & COUNSELING",
                new Vector3(0.625f, 2.95f, 0f), Quaternion.Euler(0f, -90f, 0f),
                new Vector2(4.20f, 0.28f), fontSize: 1.05f, Color.white,
                TextAlignmentOptions.Center, useMono: false, bold: true, wordWrap: false, enableAutoSize: true, autoSizeMin: 0.45f, padX: 0.08f, padY: 0.02f);

            // Backlit Pharmacy Queue Display on South Wall (clearly visible from ISO-5 West Observation Glass!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("DispQueue_Bezel", disp, new Vector3(-10.10f, 2.22f, -6.68f), new Vector3(2.48f, 1.42f, 0.05f), matBezel));
            TheDilutionSceneBuilder.CreateEnvQuad(disp, "DispQueue_Face", "sign_room_dispensary_queue.png", new Vector3(-10.10f, 2.22f, -6.65f), Quaternion.Euler(0f, 180f, 0f), new Vector2(2.38f, 1.34f), 0.46f);

            // Stocked Apothecary Wall Shelving behind the counter (West Wall)
            for (int tier = 0; tier < 3; tier++)
            {
                float sy = 1.24f + tier * 0.44f;
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"ApothShelf_{tier}", disp, new Vector3(-13.10f, sy, -1.20f), new Vector3(0.38f, 0.032f, 4.20f), matWhitePolymer));
                for (int b = 0; b < 8; b++)
                {
                    float bz = -2.95f + b * 0.50f;
                    bool amb = (tier + b) % 2 == 0;
                    TheDilutionSceneBuilder.CreatePharmaBottle(disp, $"DispBottle_{tier}_{b}", new Vector3(-13.06f, sy + 0.016f, bz), 0.085f, 0.21f,
                        amb ? matAmberBottle : matClearBottle, (b % 3 == 0) ? matCapTeal : (b % 3 == 1 ? matCapBlue : matCapWhite));
                }
            }

            // Modern Outpatient Waiting Lounge & Consultation Desk (Asset Store URP Prefabs)
            TryPlaceAsset(PrefabDesk03,  "Disp_ConsultDesk",   disp, new Vector3(-8.40f, 0f, -4.65f), Quaternion.Euler(0f, 90f, 0f), 0.78f);
            TryPlaceAsset(PrefabChair31, "Disp_PharmChair",    disp, new Vector3(-12.25f, 0f, -1.20f), Quaternion.Euler(0f, 90f, 0f), 1.02f);
            TryPlaceAsset(PrefabChair31, "Disp_ConsultChair",  disp, new Vector3(-9.15f, 0f, -4.65f), Quaternion.Euler(0f, 90f, 0f), 1.02f);
            TryPlaceAsset(PrefabSofa36,  "Disp_WaitingSofa",   disp, new Vector3(-8.15f, 0f,  0.65f), Quaternion.Euler(0f, -90f, 0f), 0.86f);
            TryPlaceAsset(PrefabTable49, "Disp_WaitingTable",  disp, new Vector3(-9.35f, 0f,  0.65f), Quaternion.identity, 0.68f);
            TryPlaceAsset(PrefabPlant12, "Disp_CornerPlant",   disp, new Vector3(-7.65f, 0f, -5.85f), Quaternion.identity, 1.50f);

            // =================================================================
            // ROOM 5: EAST WING — ANALYTICAL QC, MICROBIOLOGY & COLD-STORAGE VAULT LAB
            //   X ∈ [+6.80, +13.00], Z ∈ [-6.80, +3.80], open portal to North Corridor at Z = +3.80!
            // =================================================================
            var qclab = new GameObject("Room05_AnalyticalQCLab").transform;
            qclab.SetParent(complexRoot, false);

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QC_Floor",   qclab, new Vector3(9.90f, -0.04f, -1.50f), new Vector3(6.25f, 0.08f, 10.65f), matSideRoomFloor));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QC_Ceiling", qclab, new Vector3(9.90f, ceilY, -1.50f), new Vector3(6.25f, 0.10f, 10.65f), matCeilingAcoustic));
            // East Exterior Wall with Real Panoramic Park Window at Z ∈ [+0.95, +3.35] overlooking sunlit trees & hills!
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QC_WallE_North",  qclab, new Vector3(13.00f, ceilY * 0.5f,  3.575f), new Vector3(0.16f, ceilY, 0.45f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QC_WallE_WinBot", qclab, new Vector3(13.00f, 0.45f,  2.15f), new Vector3(0.16f, 0.90f, 2.40f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QC_WallE_WinTop", qclab, new Vector3(13.00f, 3.50f,  2.15f), new Vector3(0.16f, 1.20f, 2.40f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QC_WallE_South",  qclab, new Vector3(13.00f, ceilY * 0.5f, -2.925f), new Vector3(0.16f, ceilY, 7.75f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QC_WallE_Glass",  qclab, new Vector3(13.00f, 1.90f,  2.15f), new Vector3(0.016f, 2.00f, 2.40f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QC_WallS",        qclab, new Vector3(9.90f, ceilY * 0.5f, -6.80f), new Vector3(6.25f, ceilY, 0.16f), matWallPanel));
            // North Partition Wall (Z = +3.80) with 2.2m archway into Hospital Corridor
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QC_WallN_L",   qclab, new Vector3(7.75f, ceilY * 0.5f, 3.80f), new Vector3(1.90f, ceilY, 0.14f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QC_WallN_R",   qclab, new Vector3(11.95f, ceilY * 0.5f, 3.80f), new Vector3(2.10f, ceilY, 0.14f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QC_WallN_Top", qclab, new Vector3(9.80f, 3.30f, 3.80f), new Vector3(2.30f, 1.60f, 0.14f), matWallPanel));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QC_TealE",     qclab, new Vector3(12.90f, 1.08f, -1.50f), new Vector3(0.015f, 0.11f, 10.4f), matWallAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QC_LED_1",     qclab, new Vector3(9.90f, ceilY - 0.055f,  0.40f), new Vector3(2.2f, 0.03f, 0.42f), matLedTroffer));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QC_LED_2",     qclab, new Vector3(9.90f, ceilY - 0.055f, -3.60f), new Vector3(2.2f, 0.03f, 0.42f), matLedTroffer));
            AddRoomPointLight(qclab, "QCLabLight", new Vector3(9.90f, 3.35f, -1.40f), new Color(0.94f, 0.98f, 1.0f), 1.00f, 11.0f);

            // Backlit Analytical QC Lab Status Board on East Wall (visible through ISO-5 East Observation Glass!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("QCBoard_Bezel", qclab, new Vector3(12.88f, 2.24f, -0.75f), new Vector3(0.05f, 1.42f, 2.48f), matBezel));
            TheDilutionSceneBuilder.CreateEnvQuad(qclab, "QCBoard_Face", "sign_room_qclab_panel.png", new Vector3(12.845f, 2.24f, -0.75f), Quaternion.Euler(0f, 90f, 0f), new Vector2(2.38f, 1.34f), 0.46f);

            // Walk-In 2-8C Pharmaceutical Cold-Storage Vault Facade (South-East Corner)
            var vault = new GameObject("ColdStorageVault_2to8C").transform;
            vault.SetParent(qclab, false);
            vault.localPosition = new Vector3(10.65f, 0f, -5.55f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Vault_Body",   vault, new Vector3(0f, 1.48f, 0f), new Vector3(3.80f, 2.96f, 2.20f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Vault_Door",   vault, new Vector3(-0.35f, 1.15f, 1.11f), new Vector3(1.08f, 2.24f, 0.06f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Vault_Win",    vault, new Vector3(-0.35f, 1.48f, 1.145f), new Vector3(0.56f, 0.72f, 0.02f), matWindowGlass));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Vault_Header", vault, new Vector3(0f, 2.66f, 1.11f), new Vector3(3.40f, 0.34f, 0.04f), matBezel));
            TheDilutionFontAndMaterialFactory.CreateBoundedWorldTMP(
                vault, "Vault_Lbl", "WALK-IN COLD VAULT  •  4.0°C  |  USP <797> MONITORED",
                new Vector3(0f, 2.66f, 1.138f), Quaternion.Euler(0f, 180f, 0f),
                new Vector2(3.25f, 0.28f), fontSize: 0.72f, new Color(0.20f, 0.92f, 0.98f),
                TextAlignmentOptions.Center, useMono: true, bold: true, wordWrap: false, enableAutoSize: true, autoSizeMin: 0.30f, padX: 0.06f, padY: 0.02f);

            // QC Lab Analytical Furniture (Asset Store URP Prefabs)
            TryPlaceAsset(PrefabDesk03,    "QC_ReviewDesk",     qclab, new Vector3(11.65f, 0f,  1.25f), Quaternion.Euler(0f, -90f, 0f), 0.78f);
            TryPlaceAsset(PrefabChair31,   "QC_ReviewChair",    qclab, new Vector3(10.85f, 0f,  1.25f), Quaternion.Euler(0f,  90f, 0f), 1.02f);
            TryPlaceAsset(PrefabCabinetA1, "QC_ReagentCab_1",   qclab, new Vector3(12.35f, 0f, -2.55f), Quaternion.Euler(0f, -90f, 0f), 0.92f);
            TryPlaceAsset(PrefabCabinetA1, "QC_ReagentCab_2",   qclab, new Vector3(12.35f, 0f, -3.45f), Quaternion.Euler(0f, -90f, 0f), 0.92f);
            TryPlaceAsset(PrefabMicroscope,"QC_BenchMicroscope",qclab, new Vector3(12.25f, 0.92f, -2.55f), Quaternion.Euler(0f, -90f, 0f), 0.38f);
            TryPlaceAsset(PrefabLabStool,  "QC_LabStool",       qclab, new Vector3(11.45f, 0f, -2.55f), Quaternion.identity, 0.62f);

            // =================================================================
            // EXTERIOR: WALKABLE HEALING GARDEN TERRACE, REFLECTION FOUNTAIN POND,
            //           MEDICAL AVENUE, LUSH PARK TREES, 360° ROLLING HILLS & CAMPUS!
            // =================================================================
            var ext = new GameObject("Exterior_HospitalPharmaCampus").transform;
            ext.SetParent(complexRoot, false);

            // 1. Expansive Sunlit Courtyard Granite Plaza & Lush Mowed Park Lawns (all 4 sides around building!)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Campus_CourtyardPlaza", ext, new Vector3(0f, -0.08f, 15.2f), new Vector3(44.0f, 0.10f, 10.8f), matPavers));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Campus_ParkLawnNorth",  ext, new Vector3(0f, -0.10f, 36.0f), new Vector3(92.0f, 0.12f, 34.0f), matLawn));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Campus_ParkLawnWest",   ext, new Vector3(-28.0f, -0.10f, 0.0f), new Vector3(30.0f, 0.12f, 44.0f), matLawn));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Campus_ParkLawnEast",   ext, new Vector3( 28.0f, -0.10f, 0.0f), new Vector3(30.0f, 0.12f, 44.0f), matLawn));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Campus_ParkLawnSouth",  ext, new Vector3( 0.0f, -0.10f, -24.0f), new Vector3(86.0f, 0.12f, 26.0f), matLawn));

            // 2. Walkable Warm Teak Wood Healing Terrace directly outside the North Corridor Glass Portal!
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HealingTerrace_WoodDeck",  ext, new Vector3(0f, -0.015f, 12.65f), new Vector3(11.6f, 0.045f, 4.90f), matWoodDeck));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("HealingTerrace_WalkStrip", ext, new Vector3(0f, -0.020f, 17.60f), new Vector3(4.20f, 0.040f, 5.40f), matLobbyMarble));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GardenLawn_West",          ext, new Vector3(-12.5f, -0.02f, 14.8f), new Vector3(13.0f, 0.08f, 8.6f), matLawn));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GardenLawn_East",          ext, new Vector3( 12.5f, -0.02f, 14.8f), new Vector3(13.0f, 0.08f, 8.6f), matLawn));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GardenStoneCurb_W",        ext, new Vector3(-12.5f, 0.16f, 10.65f), new Vector3(13.3f, 0.36f, 0.36f), matStoneWall));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("GardenStoneCurb_E",        ext, new Vector3( 12.5f, 0.16f, 10.65f), new Vector3(13.3f, 0.36f, 0.36f), matStoneWall));

            // 3. Animated Shimmering Reflection Fountain Pond Centerpiece (Z = +16.4, clearly visible from ISO-5 window & terrace!)
            BuildAnimatedHealingGardenPond(ext, new Vector3(-3.80f, 0f, 16.45f), matStoneWall, matPondWater, matFountainSpray, matPoolGlow, matStainless);

            // 4. Paved Asphalt Medical Campus Avenue + Crosswalk + Curbs + Parked Emergency Ambulance (Z = +20.2 .. +25.0)
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Campus_AsphaltRoad", ext, new Vector3(0f, -0.055f, 22.4f), new Vector3(88.0f, 0.08f, 5.20f), matAsphalt));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Road_CurbSouth",     ext, new Vector3(0f,  0.03f, 19.75f), new Vector3(88.0f, 0.16f, 0.24f), matExtConcrete));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Road_CurbNorth",     ext, new Vector3(0f,  0.03f, 25.05f), new Vector3(88.0f, 0.16f, 0.24f), matExtConcrete));
            for (float rx = -34f; rx <= 34f; rx += 5.0f)
            {
                if (Mathf.Abs(rx) < 2.8f) continue;
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"RoadDash_{rx:F0}", ext, new Vector3(rx, -0.011f, 22.4f), new Vector3(2.4f, 0.006f, 0.16f), matRoadLine));
            }
            for (int zc = -2; zc <= 2; zc++)
            {
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"Crosswalk_{zc + 3}", ext, new Vector3(zc * 0.72f, -0.011f, 22.4f), new Vector3(0.42f, 0.006f, 3.80f), matRoadLine));
            }
            BuildParkedHospitalAmbulance(ext, new Vector3(10.8f, 0f, 21.8f), Quaternion.Euler(0f, -90f, 0f), matWhitePolymer, matCrossRed, matFacadeGlass, matStainlessDark, matWallAccent);

            // 5. Curated Asset Store Park Benches, Campus Streetlamps & Lush Park Trees (TreeC_01 + Ornamental Foliage!)
            TryPlaceAsset(PrefabParkBench, "Terrace_Bench_L", ext, new Vector3(-4.10f, 0.01f, 12.10f), Quaternion.Euler(0f,  15f, 0f), 0.92f);
            TryPlaceAsset(PrefabParkBench, "Terrace_Bench_R", ext, new Vector3( 4.10f, 0.01f, 12.10f), Quaternion.Euler(0f, -15f, 0f), 0.92f);
            TryPlaceAsset(PrefabParkBench, "Garden_Bench_E",  ext, new Vector3( 5.20f, 0.01f, 16.80f), Quaternion.Euler(0f, -90f, 0f), 0.92f);

            float[] lampXs = { -16.0f, -8.0f, 8.0f, 16.0f };
            for (int i = 0; i < lampXs.Length; i++)
            {
                TryPlaceAsset(PrefabStreetLamp, $"Campus_LampS_{i + 1}", ext, new Vector3(lampXs[i], 0.0f, 19.35f), Quaternion.identity, 5.20f);
                TryPlaceAsset(PrefabStreetLamp, $"Campus_LampN_{i + 1}", ext, new Vector3(lampXs[i], 0.0f, 25.45f), Quaternion.Euler(0f, 180f, 0f), 5.20f);
            }

            // Lush Grove of Realistic URP Deciduous Park Trees framing Courtyard, West Dispensary Window & East QC Lab Window!
            Vector3[] treeSpots =
            {
                new Vector3(-11.2f, 0f, 15.2f), new Vector3(-16.8f, 0f, 13.4f), new Vector3( 9.8f, 0f, 14.6f), new Vector3( 16.4f, 0f, 16.2f),
                new Vector3(-19.5f, 0f, -4.8f), new Vector3(-18.2f, 0f,  2.5f), new Vector3(18.5f, 0f,  2.4f), new Vector3( 19.2f, 0f, -3.5f),
                new Vector3(-28.0f, 0f, 22.0f), new Vector3( 28.5f, 0f, 22.5f), new Vector3(-14.0f, 0f, 34.0f), new Vector3( 24.0f, 0f, 33.5f)
            };
            float[] treeHeights = { 6.8f, 8.2f, 7.2f, 8.6f, 7.5f, 6.4f, 7.8f, 8.4f, 9.2f, 8.8f, 9.5f, 9.0f };
            for (int i = 0; i < treeSpots.Length; i++)
            {
                TryPlaceAsset(PrefabParkTree, $"Campus_ParkTree_{i + 1}", ext, treeSpots[i], Quaternion.Euler(0f, i * 47f, 0f), treeHeights[i]);
            }

            // Ornamental Garden Shrubs & Planters lining Terrace & Pond
            TryPlaceAsset(PrefabPlant12, "Courtyard_Shrub_1", ext, new Vector3(-6.2f, 0.01f, 13.8f), Quaternion.identity, 1.85f);
            TryPlaceAsset(PrefabPlant12, "Courtyard_Shrub_2", ext, new Vector3( 6.2f, 0.01f, 13.8f), Quaternion.Euler(0f, 65f, 0f), 1.85f);
            TryPlaceAsset(PrefabPlant12, "Courtyard_Shrub_3", ext, new Vector3(-8.4f, 0.01f, 17.8f), Quaternion.Euler(0f, 110f, 0f), 2.10f);
            TryPlaceAsset(PrefabPlant12, "Courtyard_Shrub_4", ext, new Vector3( 8.4f, 0.01f, 17.8f), Quaternion.Euler(0f, -40f, 0f), 2.10f);

            // 6. Hero Modern Hospital & Pharmaceutical Compounding Research Wing across the Avenue (Z = +31.5m)
            var heroBldg = new GameObject("UniversityMedicalCenter_PharmaWing").transform;
            heroBldg.SetParent(ext, false);
            heroBldg.localPosition = new Vector3(-2.5f, 0f, 31.5f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Bldg_MainCore",    heroBldg, new Vector3(0f, 7.5f, 0f), new Vector3(22.0f, 15.0f, 9.5f), matExtConcrete));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Bldg_TealCrown",   heroBldg, new Vector3(0f, 14.7f, -4.82f), new Vector3(22.2f, 0.55f, 0.25f), matWallAccent));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Bldg_Canopy",      heroBldg, new Vector3(0f, 3.5f, -5.85f), new Vector3(9.4f, 0.34f, 2.4f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Bldg_Penthouse",   heroBldg, new Vector3(0f, 16.6f, 0.5f), new Vector3(11.0f, 3.2f, 5.2f), matWhitePolymer));

            for (int fl = 0; fl < 3; fl++)
            {
                float fy = 5.4f + fl * 3.4f;
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"Bldg_GlassBand_{fl}", heroBldg, new Vector3(0f, fy, -4.78f), new Vector3(19.6f, 2.15f, 0.14f), matFacadeGlass));
                for (float wx = -8.4f; wx <= 8.4f; wx += 2.8f)
                {
                    TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"Bldg_Fin_{fl}_{wx:F1}", heroBldg, new Vector3(wx, fy, -4.88f), new Vector3(0.22f, 2.35f, 0.28f), matWhitePolymer));
                }
            }

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Bldg_SignBezel", heroBldg, new Vector3(0f, 12.2f, -4.86f), new Vector3(11.6f, 2.95f, 0.18f), matBezel));
            TheDilutionSceneBuilder.CreateEnvQuad(heroBldg, "Bldg_SignFace", "sign_building_hospital_facade.png", new Vector3(0f, 12.2f, -4.96f), Quaternion.identity, new Vector2(11.2f, 2.80f), 0.50f);

            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Bldg_CrossV", heroBldg, new Vector3(0f, 16.6f, -2.18f), new Vector3(0.64f, 2.05f, 0.16f), matCrossRed));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Bldg_CrossH", heroBldg, new Vector3(0f, 16.6f, -2.18f), new Vector3(2.05f, 0.64f, 0.16f), matCrossRed));

            // Flanking Modern White-and-Glass Hospital Campus Buildings (Curated Asset Store URP Prefab!)
            TryPlaceAsset(PrefabBldg3A, "Campus_EastMedicalPavilion",  ext, new Vector3( 21.5f, 0f, 32.0f), Quaternion.Euler(0f, -15f, 0f), 17.5f);
            TryPlaceAsset(PrefabBldg3A, "Campus_WestResearchPavilion", ext, new Vector3(-24.5f, 0f, 32.5f), Quaternion.Euler(0f,  15f, 0f), 16.5f);
            TryPlaceAsset(PrefabBldg3A, "Campus_NorthClinicalTower",   ext, new Vector3( 11.5f, 0f, 45.0f), Quaternion.Euler(0f,  90f, 0f), 22.0f);

            // 7. 360° Sculpted Rolling Emerald Hills & Distant Landscape Horizon (zero empty void anywhere!)
            BuildRollingCampusHillsMesh(ext, matHillTerrain);

            // 8. Soft Sunlit Floating Cumulus Cloud Clusters overhead
            BuildSunlitCloudDeck(ext, matCloud);
        }

        private static void BuildAnimatedHealingGardenPond(
            Transform parent, Vector3 pos,
            Material matStone, Material matWater, Material matSpray, Material matPoolGlow, Material matStainless)
        {
            var pond = new GameObject("HealingGarden_ReflectionFountainPond").transform;
            pond.SetParent(parent, false);
            pond.localPosition = pos;

            float w = 5.4f, d = 3.2f;
            // Travertine Stone Perimeter Basin Wall
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Pond_WallN", pond, new Vector3(0f, 0.22f,  d * 0.5f), new Vector3(w + 0.36f, 0.44f, 0.36f), matStone));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Pond_WallS", pond, new Vector3(0f, 0.22f, -d * 0.5f), new Vector3(w + 0.36f, 0.44f, 0.36f), matStone));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Pond_WallW", pond, new Vector3(-w * 0.5f, 0.22f, 0f), new Vector3(0.36f, 0.44f, d), matStone));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Pond_WallE", pond, new Vector3( w * 0.5f, 0.22f, 0f), new Vector3(0.36f, 0.44f, d), matStone));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Pond_GlowRim", pond, new Vector3(0f, 0.28f, 0f), new Vector3(w - 0.14f, 0.04f, d - 0.14f), matPoolGlow));

            var waterObj = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Pond_WaterSurface", pond, new Vector3(0f, 0.34f, 0f), new Vector3(w - 0.12f, 0.04f, d - 0.12f), matWater));

            var anim = pond.gameObject.AddComponent<VRAnimatedWaterAndFountain>();
            anim.waterSurfaceRenderer = waterObj.GetComponent<Renderer>();
            anim.fountainJetColumns = new Transform[3];
            anim.rippleRings = new Transform[3];

            for (int i = 0; i < 3; i++)
            {
                float jx = (i - 1) * 1.45f;
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder($"Nozzle_{i + 1}", pond, new Vector3(jx, 0.37f, 0f), new Vector3(0.14f, 0.04f, 0.14f), matStainless));
                float jetH = (i == 1) ? 0.72f : 0.50f;
                var jet = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder($"FountainJet_{i + 1}", pond, new Vector3(jx, 0.38f + jetH * 0.5f, 0f), new Vector3(0.085f, jetH * 0.5f, 0.085f), matSpray));
                var plume = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateSphere($"FountainPlume_{i + 1}", jet.transform, new Vector3(0f, 1.0f, 0f), 2.2f, matSpray));
                plume.transform.localScale = new Vector3(2.2f, 0.55f, 2.2f);
                var ring = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder($"RippleRing_{i + 1}", pond, new Vector3(jx, 0.365f, 0f), new Vector3(0.55f, 0.004f, 0.55f), matSpray));
                anim.fountainJetColumns[i] = jet.transform;
                anim.rippleRings[i] = ring.transform;
            }
        }

        private static void BuildParkedHospitalAmbulance(
            Transform parent, Vector3 pos, Quaternion rot,
            Material matWhite, Material matRed, Material matGlass, Material matDark, Material matTeal)
        {
            var amb = new GameObject("Campus_HospitalAmbulance").transform;
            amb.SetParent(parent, false);
            amb.localPosition = pos;
            amb.localRotation = rot;

            // Patient Box Body + Cab + Medical Stripes + Cross + Emergency Lightbar + 4 Wheels
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Amb_PatientBox",  amb, new Vector3(0f, 1.48f, -0.78f), new Vector3(2.15f, 1.82f, 3.40f), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Amb_RedStripe",   amb, new Vector3(0f, 1.24f, -0.78f), new Vector3(2.18f, 0.24f, 3.42f), matRed));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Amb_TealStripe",  amb, new Vector3(0f, 0.98f, -0.78f), new Vector3(2.18f, 0.14f, 3.42f), matTeal));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Amb_Cab",         amb, new Vector3(0f, 1.22f,  1.52f), new Vector3(1.98f, 1.32f, 1.42f), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Amb_Hood",        amb, new Vector3(0f, 0.88f,  2.42f), new Vector3(1.92f, 0.66f, 0.84f), matWhite));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Amb_Windshield",  amb, new Vector3(0f, 1.42f,  2.14f), new Vector3(1.82f, 0.66f, 0.10f), matGlass)).transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Amb_LightBar",    amb, new Vector3(0f, 2.46f,  0.76f), new Vector3(1.42f, 0.16f, 0.24f), matRed));
            // Medical Cross on both sides
            for (int s = -1; s <= 1; s += 2)
            {
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"Amb_CrossV_{s}", amb, new Vector3(s * 1.095f, 1.78f, -0.85f), new Vector3(0.03f, 0.62f, 0.20f), matRed));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox($"Amb_CrossH_{s}", amb, new Vector3(s * 1.095f, 1.78f, -0.85f), new Vector3(0.03f, 0.20f, 0.62f), matRed));
            }
            Vector2[] wheels = { new Vector2(-1.02f, 1.90f), new Vector2(1.02f, 1.90f), new Vector2(-1.02f, -1.52f), new Vector2(1.02f, -1.52f) };
            for (int i = 0; i < wheels.Length; i++)
            {
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder($"Amb_Wheel_{i}", amb, new Vector3(wheels[i].x, 0.40f, wheels[i].y), new Vector3(0.76f, 0.16f, 0.76f), matDark)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }

        private static void BuildRollingCampusHillsMesh(Transform parent, Material matHills)
        {
            const int rings = 18;
            const int segs = 64;
            float rMin = 38f, rMax = 165f;

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(TerrainMeshAsset);
            if (mesh != null) AssetDatabase.DeleteAsset(TerrainMeshAsset);
            mesh = new Mesh { name = "HospitalCampus_RollingHills" };

            var verts = new Vector3[(rings + 1) * (segs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[rings * segs * 6];

            for (int r = 0; r <= rings; r++)
            {
                float t = (float)r / rings;
                float radius = Mathf.Lerp(rMin, rMax, t * t * 0.55f + t * 0.45f);
                // Smoothly rise from flat campus grade (Y = -0.18) into scenic rolling hills & mountain ridges!
                float riseMask = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.08f) / 0.92f));
                for (int s = 0; s <= segs; s++)
                {
                    float a = ((float)s / segs) * Mathf.PI * 2f;
                    float x = Mathf.Cos(a) * radius;
                    float z = Mathf.Sin(a) * radius + 8f;
                    float hillWave =
                        0.48f * Mathf.Sin(a * 3f + 0.6f) +
                        0.28f * Mathf.Cos(a * 5f - 1.1f) +
                        0.20f * Mathf.Sin(a * 9f + t * 4.0f) +
                        0.55f;
                    float y = -0.18f + riseMask * (4.5f + t * 22.0f * Mathf.Max(0.15f, hillWave));
                    int idx = r * (segs + 1) + s;
                    verts[idx] = new Vector3(x, y, z);
                    uvs[idx] = new Vector2((float)s / segs * 6f, t * 4f);
                }
            }

            int ti = 0;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * (segs + 1) + s;
                    int b = a + 1;
                    int c = a + (segs + 1);
                    int d = c + 1;
                    // Clockwise winding in Unity left-handed coords -> normals face UP (+Y)!
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = b; tris[ti++] = d; tris[ti++] = c;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, TerrainMeshAsset);
            AssetDatabase.SaveAssets();

            var go = new GameObject("Campus_360RollingEmeraldHills");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = matHills;
        }

        private static void BuildSunlitCloudDeck(Transform parent, Material matCloud)
        {
            var clouds = new GameObject("Campus_SunlitClouds").transform;
            clouds.SetParent(parent, false);
            Vector3[] centers =
            {
                new Vector3(-34f, 44f, 62f),
                new Vector3( 18f, 48f, 78f),
                new Vector3( 52f, 42f, 48f),
                new Vector3(-56f, 46f, 24f),
                new Vector3( -6f, 52f, 92f),
            };
            for (int i = 0; i < centers.Length; i++)
            {
                var cl = new GameObject($"CloudCluster_{i + 1}").transform;
                cl.SetParent(clouds, false);
                cl.localPosition = centers[i];
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateSphere("Puff_C", cl, Vector3.zero, 14f, matCloud)).transform.localScale = new Vector3(18f, 5.5f, 11f);
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateSphere("Puff_L", cl, new Vector3(-8f, -0.6f, 1.5f), 11f, matCloud)).transform.localScale = new Vector3(13f, 4.4f, 9f);
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateSphere("Puff_R", cl, new Vector3( 8f, -0.8f, -1.2f), 11f, matCloud)).transform.localScale = new Vector3(14f, 4.6f, 9f);
            }
        }

        private static void BuildRollingMedicationCart(
            Transform parent, string name, Vector3 pos, Quaternion rot,
            Material matStainless, Material matStainlessDark, Material matWhite,
            Material matClearBottle, Material matAmberBottle, Material matCapTeal, Material matCapBlue)
        {
            var cart = new GameObject(name).transform;
            cart.SetParent(parent, false);
            cart.localPosition = pos;
            cart.localRotation = rot;

            // 4 Structural Vertical Corner Legs + Dark Swivel Casters (no floating shelves!)
            Vector2[] legs = { new Vector2(-0.34f, -0.21f), new Vector2(0.34f, -0.21f), new Vector2(-0.34f, 0.21f), new Vector2(0.34f, 0.21f) };
            for (int i = 0; i < legs.Length; i++)
            {
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder($"Leg_{i}", cart, new Vector3(legs[i].x, 0.46f, legs[i].y), new Vector3(0.026f, 0.42f, 0.026f), matStainlessDark));
                TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder($"Wheel_{i}", cart, new Vector3(legs[i].x, 0.04f, legs[i].y), new Vector3(0.072f, 0.028f, 0.072f), matStainlessDark)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            // Push Handle
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder("PushHandle", cart, new Vector3(0.36f, 0.90f, 0f), new Vector3(0.024f, 0.22f, 0.024f), matStainless)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Cart_Top", cart, new Vector3(0f, 0.84f, 0f), new Vector3(0.74f, 0.032f, 0.48f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Cart_Mid", cart, new Vector3(0f, 0.48f, 0f), new Vector3(0.74f, 0.030f, 0.48f), matStainless));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Cart_Bot", cart, new Vector3(0f, 0.14f, 0f), new Vector3(0.74f, 0.032f, 0.48f), matStainlessDark));
            TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox("Cart_Tray", cart, new Vector3(-0.14f, 0.875f, 0f), new Vector3(0.30f, 0.04f, 0.24f), matWhite));
            TheDilutionSceneBuilder.CreatePharmaBottle(cart, "CartVial_1", new Vector3(0.14f, 0.856f, 0.06f), 0.065f, 0.15f, matClearBottle, matCapTeal);
            TheDilutionSceneBuilder.CreatePharmaBottle(cart, "CartVial_2", new Vector3(0.24f, 0.856f, -0.05f), 0.060f, 0.14f, matAmberBottle, matCapBlue);
        }

        private static void AddRoomPointLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None; // Keeps Quest VR smooth while illuminating adjacent rooms warmly
        }

        private static bool TryPlaceAsset(string assetPath, string instanceName, Transform parent, Vector3 localFloorPos, Quaternion localRot, float targetHeight)
        {
            return TheDilutionVRSetup.TryPlaceNormalizedAssetPrefab(assetPath, instanceName, parent, localFloorPos, localRot, targetHeight, stripColliders: true);
        }
    }
}

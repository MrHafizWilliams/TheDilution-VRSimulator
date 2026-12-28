using TheDilution.VR;
using UnityEditor;
using UnityEngine;

namespace TheDilution.Editor
{
    /// <summary>
    /// Constructs a full-body, anatomically proportioned, PBR-textured First-Person VR Pharmacist Avatar
    /// attached to the Meta Quest / PC XR Origin:
    ///   - Lab coat torso + teal surgical scrubs + staff badge (no head mesh blocking eye camera!)
    ///   - Both Left & Right articulated arms with white lab coat sleeves, teal cuffs, cleanroom wrist dosimeter,
    ///     and sculpted medical nitrile-gloved hands with individual articulating fingers
    ///   - Both Left & Right articulated legs (thigh, knee, shin, ankle, cleanroom shoes) driven by 2-Bone IK
    /// Zero colliders on body geometry so VR lasers and PC raycasts never self-intersect.
    /// </summary>
    public static class TheDilutionVRAvatarBuilder
    {
        public static VRFirstPersonBodyController BuildFirstPersonPharmacistAvatar(
            Transform rigRoot,
            Transform headCamera,
            Transform leftHandAnchor,
            Transform rightHandAnchor)
        {
            var bodyRoot = new GameObject("FirstPerson_PharmacistBody").transform;
            bodyRoot.SetParent(rigRoot, false);

            var ctrl = rigRoot.gameObject.GetComponent<VRFirstPersonBodyController>()
                    ?? rigRoot.gameObject.AddComponent<VRFirstPersonBodyController>();
            ctrl.headCamera = headCamera;
            ctrl.leftHandAnchor = leftHandAnchor;
            ctrl.rightHandAnchor = rightHandAnchor;
            ctrl.bodyRoot = bodyRoot;

            // Full-PBR Tactile Clinical Avatar Materials
            Material matLabCoat = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Avatar_LabCoatWhite", "pbr_lab_fabric", new Color(0.97f, 0.985f, 1.0f), new Vector2(3f, 3f),
                bumpScale: 0.70f, smoothnessScale: 0.85f, occlusionStrength: 0.70f, fallbackMetallic: 0.01f, fallbackSmoothness: 0.22f);
            Material matScrubsTeal = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Avatar_ScrubsTeal", "pbr_lab_fabric", new Color(0.08f, 0.44f, 0.46f), new Vector2(3f, 3f),
                bumpScale: 0.75f, smoothnessScale: 0.80f, occlusionStrength: 0.72f, fallbackMetallic: 0.01f, fallbackSmoothness: 0.20f);
            Material matGlove = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Avatar_NitrileGlove", "pbr_nitrile_glove", new Color(0.56f, 0.84f, 0.94f), new Vector2(2f, 2f),
                bumpScale: 0.65f, smoothnessScale: 0.92f, occlusionStrength: 0.50f, fallbackMetallic: 0.04f, fallbackSmoothness: 0.58f);
            Material matShoeUpper = TheDilutionFontAndMaterialFactory.GetOrCreateFullPbrMaterial(
                "Avatar_CleanroomShoe", "pbr_medical_polymer", new Color(0.93f, 0.96f, 0.98f), new Vector2(2f, 2f),
                bumpScale: 0.45f, smoothnessScale: 0.88f, occlusionStrength: 0.55f, fallbackMetallic: 0.04f, fallbackSmoothness: 0.52f);
            Material matShoeSole = TheDilutionSceneBuilder.GetOrCreateMaterial("Avatar_ShoeSoleDark", new Color(0.11f, 0.14f, 0.19f), 0.08f, 0.30f);
            Material matWatchBezel = TheDilutionSceneBuilder.GetOrCreateMaterial("Avatar_DosimeterBezel", new Color(0.09f, 0.12f, 0.17f), 0.45f, 0.62f);
            Material matWatchGlow = TheDilutionSceneBuilder.GetOrCreateEmissiveMaterial("Avatar_DosimeterScreen", new Color(0.08f, 0.86f, 0.82f));
            matWatchGlow.SetColor("_EmissionColor", new Color(0.06f, 0.72f, 0.76f) * 1.4f);
            EditorUtility.SetDirty(matWatchGlow);

            // 1. Torso & Pelvis (kept cleanly below eye camera — zero collar/neck mesh near lens!)
            var pelvis = new GameObject("Pelvis").transform;
            pelvis.SetParent(bodyRoot, false);
            pelvis.localPosition = new Vector3(0f, 0.85f, -0.14f);
            ctrl.pelvisTransform = pelvis;
            CreateBodyBox("Pelvis_Core", pelvis, Vector3.zero, new Vector3(0.31f, 0.14f, 0.18f), matScrubsTeal);
            CreateBodyBox("Belt_Trim",   pelvis, new Vector3(0f, 0.058f, 0f), new Vector3(0.320f, 0.030f, 0.192f), matWatchBezel);

            var torso = new GameObject("Torso").transform;
            torso.SetParent(bodyRoot, false);
            torso.localPosition = new Vector3(0f, 1.09f, -0.14f);
            ctrl.torsoTransform = torso;
            // White Cleanroom Lab Coat Jacket + Teal Scrub Undershirt + Lanyard Badge (top ends cleanly below shoulders)
            CreateBodyBox("LabCoat_ChestL",   torso, new Vector3(-0.090f, 0.00f, 0.004f), new Vector3(0.168f, 0.39f, 0.190f), matLabCoat);
            CreateBodyBox("LabCoat_ChestR",   torso, new Vector3( 0.090f, 0.00f, 0.004f), new Vector3(0.168f, 0.39f, 0.190f), matLabCoat);
            CreateBodyBox("LabCoat_Back",     torso, new Vector3( 0.000f, 0.00f, -0.045f), new Vector3(0.345f, 0.40f, 0.105f), matLabCoat);
            CreateBodyBox("Scrub_CenterV",    torso, new Vector3( 0.000f, 0.02f,  0.014f), new Vector3(0.102f, 0.32f, 0.175f), matScrubsTeal);
            CreateBodyBox("LabCoat_PocketL",  torso, new Vector3(-0.096f, 0.08f,  0.101f), new Vector3(0.068f, 0.072f, 0.008f), matLabCoat);
            CreateBodyBox("StaffID_Badge",    torso, new Vector3(-0.096f, 0.115f, 0.106f), new Vector3(0.054f, 0.036f, 0.006f), matWatchGlow);
            CreateBodyBox("LabCoat_SkirtL",   torso, new Vector3(-0.115f, -0.25f, -0.012f), new Vector3(0.135f, 0.22f, 0.180f), matLabCoat);
            CreateBodyBox("LabCoat_SkirtR",   torso, new Vector3( 0.115f, -0.25f, -0.012f), new Vector3(0.135f, 0.22f, 0.180f), matLabCoat);

            // 2. Both Left & Right Articulated Arms + Sculpted Surgical-Gloved Hands
            BuildArticulatedArm(bodyRoot, isLeft: true,  ctrl.leftArm,  ctrl.leftFingers,  matLabCoat, matScrubsTeal, matGlove, matWatchBezel, matWatchGlow);
            BuildArticulatedArm(bodyRoot, isLeft: false, ctrl.rightArm, ctrl.rightFingers, matLabCoat, matScrubsTeal, matGlove, matWatchBezel, matWatchGlow);

            // 3. Both Left & Right Articulated Legs + Cleanroom Shoes
            BuildArticulatedLeg(bodyRoot, isLeft: true,  ctrl.leftLeg,  matScrubsTeal, matShoeUpper, matShoeSole, matLabCoat);
            BuildArticulatedLeg(bodyRoot, isLeft: false, ctrl.rightLeg, matScrubsTeal, matShoeUpper, matShoeSole, matLabCoat);

            // 4. Soft Footstep Spatial AudioSource
            var footAudio = bodyRoot.gameObject.AddComponent<AudioSource>();
            footAudio.spatialBlend = 0.45f;
            footAudio.playOnAwake = false;
            footAudio.volume = 0.28f;
            ctrl.footstepAudioSource = footAudio;
            ctrl.footstepClickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TerminalUISfxPackLiteEdition/Navigation/Clicks/UIClick_Digital_HA_TerminalUI_121.wav");

            return ctrl;
        }

        private static void BuildArticulatedArm(
            Transform parent, bool isLeft,
            VRFirstPersonBodyController.LimbRig limb,
            VRFirstPersonBodyController.HandFingerRig fingers,
            Material matLabCoat, Material matCuff, Material matGlove,
            Material matWatchBezel, Material matWatchGlow)
        {
            string side = isLeft ? "Left" : "Right";
            float uLen = limb.upperLength;
            float lLen = limb.lowerLength;

            var shoulder = new GameObject($"{side}Arm_Shoulder").transform;
            shoulder.SetParent(parent, false);
            var elbow = new GameObject($"{side}Arm_Elbow").transform;
            elbow.SetParent(parent, false);
            var wrist = new GameObject($"{side}Arm_WristHand").transform;
            wrist.SetParent(parent, false);

            limb.rootJoint = shoulder;
            limb.midJoint = elbow;
            limb.endJoint = wrist;

            // Upper Arm visual extends along local +Z (0 .. uLen)
            CreateBodySphere($"{side}ShoulderCap", shoulder, Vector3.zero, 0.098f, matLabCoat);
            CreateOrientedCylinder($"{side}UpperSleeve", shoulder, new Vector3(0f, 0f, uLen * 0.5f), new Vector3(0.088f, uLen * 0.5f, 0.088f), matLabCoat);

            // Forearm visual extends along local +Z (0 .. lLen)
            CreateBodySphere($"{side}ElbowCap", elbow, Vector3.zero, 0.082f, matLabCoat);
            CreateOrientedCylinder($"{side}ForearmSleeve", elbow, new Vector3(0f, 0f, lLen * 0.44f), new Vector3(0.074f, lLen * 0.44f, 0.074f), matLabCoat);
            CreateOrientedCylinder($"{side}TealCuff",      elbow, new Vector3(0f, 0f, lLen * 0.90f), new Vector3(0.068f, lLen * 0.11f, 0.068f), matCuff);

            // Left Wrist: Cleanroom ISO-5 Wrist Dosimeter / Telemetry Watch (mounted on wrist +Y so glowing face ALWAYS faces user!)
            if (isLeft)
            {
                CreateBodyBox("WristDosimeter_Band",   wrist, new Vector3(0f, 0.000f, -0.016f), new Vector3(0.070f, 0.056f, 0.028f), matWatchBezel);
                CreateBodyBox("WristDosimeter_Bezel",  wrist, new Vector3(0f, 0.030f, -0.016f), new Vector3(0.044f, 0.010f, 0.036f), matWatchBezel);
                CreateBodyBox("WristDosimeter_Screen", wrist, new Vector3(0f, 0.036f, -0.016f), new Vector3(0.034f, 0.003f, 0.026f), matWatchGlow);
            }

            // Sculpted Medical Nitrile-Gloved Hand (local +Z = fingers forward, +Y = back of hand!)
            fingers.handRoot = wrist;
            float s = isLeft ? 1f : -1f; // Thumb sits on medial side (+X on Left hand, -X on Right hand)
            CreateOrientedCylinder($"{side}GloveWrist", wrist, new Vector3(0f, 0f, 0.012f), new Vector3(0.060f, 0.024f, 0.046f), matGlove);
            // Rounded anatomical metacarpal palm + knuckle bridge (eliminates boxy silhouette in close-up FPS!)
            var palmMain = CreateBodySphere($"{side}PalmCore", wrist, new Vector3(0f, 0f, 0.054f), 1f, matGlove);
            palmMain.transform.localScale = new Vector3(0.084f, 0.030f, 0.094f);
            var palmKnuckle = CreateBodySphere($"{side}KnuckleRidge", wrist, new Vector3(0f, 0.003f, 0.088f), 1f, matGlove);
            palmKnuckle.transform.localScale = new Vector3(0.082f, 0.025f, 0.028f);
            var thumbPad = CreateBodySphere($"{side}ThenarPad", wrist, new Vector3(s * 0.028f, -0.006f, 0.040f), 1f, matGlove);
            thumbPad.transform.localScale = new Vector3(0.040f, 0.026f, 0.052f);

            // Thumb
            fingers.thumbPivot = CreateFingerPivot(wrist, $"{side}Thumb", new Vector3(s * 0.042f, -0.004f, 0.042f), 0.058f, 0.019f, matGlove);
            // Index Finger (laser-pointing finger!)
            fingers.indexPivot = CreateFingerPivot(wrist, $"{side}Index", new Vector3(s * 0.028f, 0.002f, 0.094f), 0.074f, 0.0165f, matGlove);
            // Middle Finger
            fingers.middlePivot = CreateFingerPivot(wrist, $"{side}Middle", new Vector3(s * 0.005f, 0.003f, 0.097f), 0.080f, 0.0165f, matGlove);
            // Ring + Pinky Grouped Pivot
            var rpPivot = new GameObject($"{side}RingPinky_Pivot").transform;
            rpPivot.SetParent(wrist, false);
            rpPivot.localPosition = new Vector3(-s * 0.022f, 0.001f, 0.093f);
            BuildFingerMesh(rpPivot, $"{side}Ring",  new Vector3( s * 0.008f, 0f, 0f), 0.074f, 0.0155f, matGlove);
            BuildFingerMesh(rpPivot, $"{side}Pinky", new Vector3(-s * 0.012f, -0.002f, -0.006f), 0.060f, 0.014f, matGlove);
            fingers.ringPinkyPivot = rpPivot;
        }

        private static Transform CreateFingerPivot(Transform parent, string name, Vector3 localPos, float length, float thickness, Material mat)
        {
            var p = new GameObject(name + "_Pivot").transform;
            p.SetParent(parent, false);
            p.localPosition = localPos;
            BuildFingerMesh(p, name, Vector3.zero, length, thickness, mat);
            return p;
        }

        private static void BuildFingerMesh(Transform parent, string name, Vector3 offset, float length, float thickness, Material mat)
        {
            CreateOrientedCylinder(name + "_Seg1", parent, offset + new Vector3(0f, 0f, length * 0.28f), new Vector3(thickness, length * 0.28f, thickness), mat);
            CreateBodySphere(name + "_Knuckle",    parent, offset + new Vector3(0f, 0f, length * 0.54f), thickness * 0.96f, mat);
            CreateOrientedCylinder(name + "_Seg2", parent, offset + new Vector3(0f, -0.003f, length * 0.77f), new Vector3(thickness * 0.88f, length * 0.24f, thickness * 0.88f), mat);
            CreateBodySphere(name + "_Tip",        parent, offset + new Vector3(0f, -0.004f, length * 0.98f), thickness * 0.84f, mat);
        }

        private static void BuildArticulatedLeg(
            Transform parent, bool isLeft,
            VRFirstPersonBodyController.LimbRig limb,
            Material matScrubs, Material matShoeUpper, Material matShoeSole, Material matTrim)
        {
            string side = isLeft ? "Left" : "Right";
            float uLen = limb.upperLength;
            float lLen = limb.lowerLength;

            var hip = new GameObject($"{side}Leg_Hip").transform;
            hip.SetParent(parent, false);
            var knee = new GameObject($"{side}Leg_Knee").transform;
            knee.SetParent(parent, false);
            var ankle = new GameObject($"{side}Leg_AnkleFoot").transform;
            ankle.SetParent(parent, false);

            limb.rootJoint = hip;
            limb.midJoint = knee;
            limb.endJoint = ankle;

            // Thigh visual extends along local +Z (0 .. uLen)
            CreateBodySphere($"{side}HipCap", hip, Vector3.zero, 0.132f, matScrubs);
            CreateOrientedCylinder($"{side}Thigh", hip, new Vector3(0f, 0f, uLen * 0.5f), new Vector3(0.132f, uLen * 0.5f, 0.132f), matScrubs);

            // Knee & Shin visual extends along local +Z (0 .. lLen)
            CreateBodySphere($"{side}KneeCap", knee, Vector3.zero, 0.112f, matScrubs);
            CreateOrientedCylinder($"{side}Shin", knee, new Vector3(0f, 0f, lLen * 0.48f), new Vector3(0.104f, lLen * 0.48f, 0.104f), matScrubs);
            CreateOrientedCylinder($"{side}PantHem", knee, new Vector3(0f, 0f, lLen * 0.93f), new Vector3(0.108f, 0.028f, 0.108f), matTrim);

            // Cleanroom Sterile Shoe (local +Z = toe forward, -Y = sole resting on floor!)
            CreateBodySphere($"{side}AnkleJoint", ankle, Vector3.zero, 0.082f, matShoeUpper);
            CreateBodyBox($"{side}ShoeBody", ankle, new Vector3(0f, -0.022f, 0.055f), new Vector3(0.098f, 0.062f, 0.215f), matShoeUpper);
            CreateBodyBox($"{side}ShoeToe",  ankle, new Vector3(0f, -0.030f, 0.155f), new Vector3(0.092f, 0.044f, 0.065f), matShoeUpper);
            CreateBodyBox($"{side}ShoeSole", ankle, new Vector3(0f, -0.050f, 0.065f), new Vector3(0.104f, 0.018f, 0.245f), matShoeSole);
            CreateBodyBox($"{side}ShoeAccent", ankle, new Vector3(0f, -0.032f, 0.055f), new Vector3(0.102f, 0.014f, 0.145f), matScrubs);
        }

        private static GameObject CreateBodyBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            return TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateBox(name, parent, pos, scale, mat));
        }

        private static GameObject CreateBodySphere(string name, Transform parent, Vector3 pos, float diam, Material mat)
        {
            return TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateSphere(name, parent, pos, diam, mat));
        }

        private static GameObject CreateOrientedCylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = TheDilutionSceneBuilder.DestroyCollider(TheDilutionSceneBuilder.CreateCylinder(name, parent, pos, scale, mat));
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // Align cylinder Y-length cleanly along local +Z bone axis!
            return go;
        }
    }
}

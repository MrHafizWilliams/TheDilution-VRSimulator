using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheDilution
{
    /// <summary>
    /// Standalone 4-Station Sterile Dilution Compounding State Machine for Unity 6.6 Digital Twin & OpenXR VR.
    /// Automatically yields to external Dashboard telemetry when driven via DigitalTwinWebBridge.
    ///
    /// Workflow:
    ///   1. Pick empty small dosing bottle from Station 01 (Empty Tray Area) & clamp onto Station 02 nest
    ///   2. Rotate 8-canister Rotary Carousel to dispense up to 4 medicines + diluent while Load Cell Scale verifies weight
    ///   3. Blend evenly with Integrated Orbital Mixer -> apply barcode with Inline Barcode Labeler
    ///   4. Branch:
    ///      - If Staff Ready for Pickup == true  -> transfer directly into Station 04 Transparent Pickup Hatch
    ///      - If Staff Ready for Pickup == false -> store in first open numbered slot (1..4) in Station 03 Prepared Bottle Area
    ///   5. On-Demand Pickup: retrieve matching bottle from Prepared Slot (1..4) -> place in Station 04 Pickup Hatch
    /// </summary>
    public class AutonomousDilutionController : MonoBehaviour
    {
        [Header("Subsystem Links")]
        public MyCobot280PiController robotArm;
        public TheDilutionMachineController machine;
        public TowerLightController towerLight;

        public enum WorkstationLayout
        {
            LegacyCorner4Station = 0,
            CardinalCross = 1
        }

        [Header("Playback & Workflow Settings")]
        public WorkstationLayout layoutMode = WorkstationLayout.LegacyCorner4Station;
        public bool autoRunOnStart = false;
        public bool externalDashboardOverride = false;
        public bool staffReadyForPickup = false;
        public float speedMultiplier = 1.0f;

        public enum RunState
        {
            Standby,
            Running,
            Paused,
            Completed
        }

        public RunState CurrentState { get; private set; } = RunState.Standby;
        public int BatchCount { get; private set; } = 1;
        public string CurrentStageTitle { get; private set; } = "WORKSTATION READY";
        public string CurrentStageDetail { get; private set; } = "4-Station Compounding System in Standby";
        public int CurrentActiveStation { get; private set; } = 0; // 0=Center/Standby, 1=EmptyTray, 2=Microdosing, 3=Prepared, 4=Hatch
        public float CurrentFillPct { get; private set; } = 0f;
        public bool IsRunning => CurrentState == RunState.Running;

        // Legacy 4-Corner URDF Waypoints (used by WebGL Digital Twin scene)
        private static readonly float[] P_HOME                 = {    0.00f,   0.00f,   0.00f,   0.00f,   0.00f, -129.00f };
        private static readonly float[] P_EMPTY_TRAY_APPROACH  = { -155.56f,  -0.01f, 146.00f,  25.26f, -24.61f,  -88.60f };
        private static readonly float[] P_EMPTY_TRAY_GRIP      = { -142.72f,  56.67f, 112.88f,  -8.85f, -30.62f,  -75.26f };
        private static readonly float[] P_EMPTY_TRAY_LIFT      = { -145.91f,   4.77f, 131.89f,  13.18f, -33.36f,  -63.42f };
        private static readonly float[] P_TRANSIT_LEFT         = { -109.09f,  -0.01f, 127.52f,  54.90f, -21.78f, -100.42f };
        private static readonly float[] P_NEST_APPROACH        = {  -63.85f,  10.80f, 128.64f,  10.86f, -33.24f,  -63.93f };
        private static readonly float[] P_NEST_PLACE           = {  -63.26f,  61.31f, 115.48f, -13.61f, -29.94f,  -77.94f };
        private static readonly float[] P_NEST_RETREAT         = {  -76.90f,   6.59f, 146.00f,  58.57f,  -7.46f, -133.64f };
        private static readonly float[] P_TRANSIT_CENTER       = {  -23.02f,   0.00f, 134.74f,  72.05f,  -7.92f, -130.11f };
        private static readonly float[] P_TRANSIT_RIGHT        = {   70.13f,  -0.01f, 136.18f,  39.92f, -23.21f,  -93.78f };
        private static readonly float[] P_HATCH_APPROACH       = {   25.20f,  24.09f, 146.00f,  10.00f, -24.04f,  -97.08f };
        private static readonly float[] P_HATCH_PLACE          = {   38.28f,  76.76f, 101.41f, -17.02f, -30.47f,  -75.75f };
        private static readonly float[] P_HATCH_RETREAT        = {   21.29f,  20.89f, 146.00f,  39.84f, -11.13f, -128.01f };

        private static readonly float[][] P_PREP_APPROACH =
        {
            new[] { 119.89f, -0.01f, 142.50f,  37.32f, -21.43f, -98.33f },
            new[] { 103.61f, -0.01f, 142.19f,  32.75f, -22.95f, -92.89f },
            new[] { 119.26f, 74.41f, 138.02f, -33.87f, -25.42f, -94.74f },
            new[] { 103.45f, 72.45f, 136.05f, -32.10f, -26.13f, -92.34f },
        };
        private static readonly float[][] P_PREP_PLACE =
        {
            new[] { 132.20f, 17.19f, 123.74f,   9.97f, -33.13f, -64.62f },
            new[] { 115.91f, 20.85f, 119.06f,   9.34f, -33.52f, -62.86f },
            new[] { 132.68f, 71.19f, 105.70f, -14.75f, -30.22f, -76.84f },
            new[] { 116.31f, 72.01f, 101.28f, -13.64f, -30.88f, -74.14f },
        };

        // Exact 0.00mm URDF-Solved Cardinal Cross Waypoints (ArmScale=2.15, RootYaw=68°, PedestalTopY=0.21m)
        //   01 Empty Tray (Top Center +Z) | 02 Microdosing & Mixing (Left Center -X)
        //   03 Prepared Bottle Area (Right Center +X) | 04 Compartment Hatch (Bottom Center -Z)
        private static readonly float[] CC_HOME                = {    0.00f,   0.00f,   0.00f,   0.00f,   0.00f,    0.00f };
        private static readonly float[] CC_EMPTY_APPROACH      = { -156.37f,  -3.65f, 135.75f,  47.25f, -44.36f,    0.46f };
        private static readonly float[] CC_EMPTY_GRIP          = { -144.35f,  56.98f, 118.74f,   3.72f, -32.35f,    0.30f };
        private static readonly float[] CC_EMPTY_LIFT          = { -151.37f,   5.09f, 130.69f,  43.62f, -39.37f,    0.39f };
        private static readonly float[] CC_TRANSIT_NW          = { -110.55f,  -5.78f, 132.24f,  52.90f, -43.55f,    0.45f };
        private static readonly float[] CC_NEST_APPROACH       = {  -66.37f,   1.48f, 138.80f,  39.06f, -44.36f,    0.46f };
        private static readonly float[] CC_NEST_PLACE          = {  -55.08f,  63.78f, 117.46f,  -1.80f, -33.08f,    0.31f };
        private static readonly float[] CC_NEST_RETREAT        = {  -83.52f, -30.47f, 142.10f,  67.39f, -61.51f,    0.87f };
        private static readonly float[] CC_NEST_WATCH          = {  -55.00f, -10.00f,  72.00f,  32.00f, -32.00f,    0.00f };
        private static readonly float[] CC_TRANSIT_SW          = {  -20.55f,  -5.78f, 132.24f,  52.90f, -43.55f,    0.45f };
        private static readonly float[] CC_TRANSIT_SOUTH       = {   14.71f, -20.79f, 137.69f,  62.31f, -53.29f,    0.63f };
        private static readonly float[] CC_TRANSIT_SE          = {   69.45f,  -5.78f, 132.24f,  52.90f, -43.55f,    0.45f };
        private static readonly float[] CC_HATCH_APPROACH      = {   20.53f,   1.15f, 143.71f,  34.44f, -47.47f,    0.51f };
        private static readonly float[] CC_HATCH_PLACE         = {   35.65f,  71.67f, 111.36f,  -3.59f, -32.35f,    0.30f };
        private static readonly float[] CC_HATCH_RETREAT       = {    6.48f, -28.85f, 144.52f,  63.35f, -61.52f,    0.87f };

        private static readonly float[][] CC_PREP_APPROACH =
        {
            new[] { 143.66f,  4.24f, 135.80f,  39.48f, -14.34f, 0.12f }, // Slot 1 (Top-Back)
            new[] {  88.17f,  3.71f, 136.41f,  38.52f, -69.83f, 1.28f }, // Slot 2 (Top-Front)
            new[] { 143.17f, 70.59f, 132.14f, -23.21f, -14.83f, 0.12f }, // Slot 3 (Bottom-Back)
            new[] {  86.35f, 70.96f, 132.76f, -25.21f, -71.65f, 1.42f }, // Slot 4 (Bottom-Front)
        };
        private static readonly float[][] CC_PREP_PLACE =
        {
            new[] { 148.68f, 23.18f, 109.40f,  46.94f,  -9.32f, 0.08f }, // Slot 1
            new[] { 109.32f, 23.06f, 109.60f,  46.62f, -48.68f, 0.54f }, // Slot 2
            new[] { 148.68f, 66.90f, 105.56f,   7.06f,  -9.32f, 0.08f }, // Slot 3
            new[] { 109.32f, 66.88f, 105.76f,   6.66f, -48.68f, 0.53f }, // Slot 4
        };

        private bool IsCardinal => layoutMode == WorkstationLayout.CardinalCross;
        private float[] PoseHome => IsCardinal ? CC_HOME : P_HOME;
        private float[] PoseEmptyApproach => IsCardinal ? CC_EMPTY_APPROACH : P_EMPTY_TRAY_APPROACH;
        private float[] PoseEmptyGrip => IsCardinal ? CC_EMPTY_GRIP : P_EMPTY_TRAY_GRIP;
        private float[] PoseEmptyLift => IsCardinal ? CC_EMPTY_LIFT : P_EMPTY_TRAY_LIFT;
        private float[] PoseTransitLeft => IsCardinal ? CC_TRANSIT_NW : P_TRANSIT_LEFT;
        private float[] PoseNestApproach => IsCardinal ? CC_NEST_APPROACH : P_NEST_APPROACH;
        private float[] PoseNestPlace => IsCardinal ? CC_NEST_PLACE : P_NEST_PLACE;
        private float[] PoseNestRetreat => IsCardinal ? CC_NEST_RETREAT : P_NEST_RETREAT;
        private float[] PoseNestWatch => IsCardinal ? CC_NEST_WATCH : P_NEST_RETREAT;
        private float[] PoseTransitCenter => IsCardinal ? CC_TRANSIT_SW : P_TRANSIT_CENTER;
        private float[] PoseTransitSouth => IsCardinal ? CC_TRANSIT_SOUTH : P_TRANSIT_CENTER;
        private float[] PoseTransitRight => IsCardinal ? CC_TRANSIT_SE : P_TRANSIT_RIGHT;
        private float[] PoseHatchApproach => IsCardinal ? CC_HATCH_APPROACH : P_HATCH_APPROACH;
        private float[] PoseHatchPlace => IsCardinal ? CC_HATCH_PLACE : P_HATCH_PLACE;
        private float[] PoseHatchRetreat => IsCardinal ? CC_HATCH_RETREAT : P_HATCH_RETREAT;
        private float[] PosePrepApproach(int idx) => IsCardinal ? CC_PREP_APPROACH[idx] : P_PREP_APPROACH[idx];
        private float[] PosePrepPlace(int idx) => IsCardinal ? CC_PREP_PLACE[idx] : P_PREP_PLACE[idx];

        private class Step
        {
            public float dur;
            public float[] pose;
            public float grip;
            public string route;
            public int station;
            public string title;
            public string detail;
            public Action onEnter;
            public Action<float> onTick;
            public Action onExit;
            public bool entered;
        }

        private readonly List<Step> _steps = new List<Step>();
        private int _stepIdx;
        private float _stepTime;
        private int _emptyCount = 24;
        private float _carouselDeg;
        private bool _nestClamped;
        private bool _dispensing;
        private Color _streamColor = new Color(0.22f, 0.74f, 0.97f, 0.85f);
        private bool _orbitalMixing;
        private bool _labeling;
        private float _labelExt;
        private float _scaleWeight;
        private float _scaleTarget = 15f;
        private bool _scaleVerified;
        private string _bottleLoc = "NONE";
        private float _bottleFill;
        private Color _bottleColor = new Color(0.22f, 0.74f, 0.97f, 0.85f);
        private bool _bottleLabeled;
        private string _activeBarcode = "DIL-001";
        private float _hatchDoorCloseTimer;

        private void Start()
        {
            if (autoRunOnStart && !externalDashboardOverride)
            {
                RemoteStartOrResume();
            }
            else if (!externalDashboardOverride)
            {
                ApplyStandbyPose();
            }
        }

        public void ToggleStaffReady()
        {
            staffReadyForPickup = !staffReadyForPickup;
            CurrentStageDetail = staffReadyForPickup
                ? "Staff Ready ON -> Direct to Pickup Hatch"
                : "Staff Ready OFF -> Store in Prepared Area (1-4)";
            machine?.UpdateHepaBanner(CurrentStageTitle, CurrentStageDetail);
        }

        public void RemoteStartOrResume()
        {
            externalDashboardOverride = false;
            if (machine != null && machine.IsEmergencyStopActive) machine.SetEmergencyStop(false);

            if (CurrentState == RunState.Paused)
            {
                CurrentState = RunState.Running;
                return;
            }
            if (CurrentState == RunState.Running) return;

            if (CurrentState == RunState.Completed) BatchCount++;
            BuildCompoundingTimeline(BatchCount);
            _stepIdx = 0;
            _stepTime = 0f;
            CurrentState = RunState.Running;
        }

        public void RequestOnDemandPickup(int slotId)
        {
            externalDashboardOverride = false;
            if (machine == null || slotId < 1 || slotId > 4 || CurrentState == RunState.Running) return;
            var slot = machine.traySlots[slotId - 1];
            if (slot == null || !slot.occupied) return;
            if (machine.IsHatchOccupied) CollectFromHatch();

            string code = string.IsNullOrEmpty(slot.barcode) ? $"DIL-S{slotId}" : slot.barcode;
            Color col = slot.liquidColor;
            float wt = slot.weightGrams > 0.1f ? slot.weightGrams : 15f;

            _steps.Clear();
            _steps.Add(new Step { dur = 0.90f, pose = PosePrepApproach(slotId - 1), grip = 100f, station = 3, route = "ON_DEMAND_PICKUP", title = $"ON-DEMAND • SLOT {slotId}", detail = $"Approaching {code} in Prepared Area" });
            _steps.Add(new Step { dur = 0.85f, pose = PosePrepPlace(slotId - 1),    grip = 100f, station = 3, route = "ON_DEMAND_PICKUP", title = $"ON-DEMAND • SLOT {slotId}", detail = $"Engaging {code}" });
            _steps.Add(new Step { dur = 0.55f, pose = PosePrepPlace(slotId - 1),    grip =  48f, station = 3, route = "ON_DEMAND_PICKUP", title = $"ON-DEMAND • GRIPPED", detail = $"Retrieved {code} from Slot {slotId}", onEnter = () => {
                machine.UpdatePreparedSlot(slotId, false, "", "", 0f, col);
                _bottleLoc = "GRIPPER"; _bottleFill = 0.85f; _bottleColor = col; _bottleLabeled = true; _activeBarcode = code;
                machine.SetBottleState(_bottleLoc, _bottleFill, _bottleColor, true);
                machine.PlayMachineCue("positive");
            }});
            _steps.Add(new Step { dur = 0.80f, pose = PosePrepApproach(slotId - 1), grip =  48f, station = 3, route = "ON_DEMAND_PICKUP", title = "03 -> 04 ON-DEMAND PICKUP", detail = "Carrying labeled bottle to Hatch" });
            _steps.Add(new Step { dur = 0.85f, pose = PoseTransitRight,             grip =  48f, station = 4, route = "ON_DEMAND_PICKUP", title = "03 -> 04 ON-DEMAND TRANSFER", detail = "Sweeping toward Compartment Area" });
            _steps.Add(new Step { dur = 0.85f, pose = PoseHatchApproach,            grip =  48f, station = 4, route = "ON_DEMAND_PICKUP", title = "04 PICKUP HATCH • ALIGN", detail = "Entering Transparent Pickup Hatch" });
            _steps.Add(new Step { dur = 0.90f, pose = PoseHatchPlace,               grip =  48f, station = 4, route = "ON_DEMAND_PICKUP", title = "04 PICKUP HATCH • PLACE", detail = $"Placing {code} inside Pickup Hatch" });
            _steps.Add(new Step { dur = 0.55f, pose = PoseHatchPlace,               grip = 100f, station = 4, route = "ON_DEMAND_PICKUP", title = "04 HATCH READY FOR STAFF", detail = $"{code} ({wt:F1}g) ready in Pickup Hatch", onEnter = () => {
                _bottleLoc = "HATCH";
                machine.SetBottleState("HATCH", 0.85f, col, true);
                machine.SetHatchState(true, false, col);
                machine.PlayMachineCue("complete");
            }});
            _steps.Add(new Step { dur = 0.80f, pose = PoseHatchRetreat,             grip = 100f, station = 4, route = "ON_DEMAND_PICKUP", title = "04 HATCH • RETRACTING", detail = "Returning central arm to Standby" });
            _steps.Add(new Step { dur = 0.95f, pose = PoseHome,                     grip = 100f, station = 0, route = "ON_DEMAND_PICKUP", title = "ON-DEMAND COMPLETE", detail = $"{code} waiting in Transparent Hatch" });

            _stepIdx = 0;
            _stepTime = 0f;
            CurrentState = RunState.Running;
        }

        public void CollectFromHatch()
        {
            if (machine == null || !machine.IsHatchOccupied) return;
            machine.SetHatchState(false, true, _bottleColor);
            if (_bottleLoc == "HATCH")
            {
                _bottleLoc = "NONE";
                machine.SetBottleState("NONE", 0f, _bottleColor, false);
            }
            _hatchDoorCloseTimer = 2.4f;
            CurrentStageTitle = "STAFF PICKUP COMPLETE";
            CurrentStageDetail = "Nurse/Doctor collected bottle from Pickup Hatch";
            CurrentActiveStation = 4;
            machine.PlayMachineCue("complete");
            machine.UpdateHepaBanner(CurrentStageTitle, CurrentStageDetail);
        }

        public void RemotePause()
        {
            if (CurrentState == RunState.Running)
            {
                CurrentState = RunState.Paused;
                CurrentStageTitle = "PAUSED BY OPERATOR";
                CurrentStageDetail = "Press Remote START to resume";
                _dispensing = false;
                _orbitalMixing = false;
                PushMicrodosingVisuals();
            }
        }

        public void RemoteResetToStandby()
        {
            externalDashboardOverride = false;
            if (machine != null) machine.SetEmergencyStop(false);
            _steps.Clear();
            _stepIdx = 0;
            _stepTime = 0f;
            ApplyStandbyPose();
        }

        private void ApplyStandbyPose()
        {
            CurrentState = RunState.Standby;
            CurrentFillPct = 0f;
            CurrentActiveStation = 0;
            CurrentStageTitle = "WORKSTATION READY";
            CurrentStageDetail = "Press START to run 4-station compounding";
            _dispensing = false;
            _orbitalMixing = false;
            _labeling = false;
            _labelExt = 0f;
            _nestClamped = false;
            _bottleLoc = "NONE";
            if (robotArm != null)
            {
                robotArm.SetTargetAngles(PoseHome);
                robotArm.SetGripperValue(100f);
                robotArm.SetHoldingVial(false);
            }
            if (machine != null)
            {
                machine.SetActiveRoute("NONE");
                machine.SetActiveWorkflowStation(0);
                machine.SetBottleState("NONE", 0f, _bottleColor, false);
                PushMicrodosingVisuals();
                machine.UpdateHepaBanner(CurrentStageTitle, CurrentStageDetail);
            }
            if (towerLight != null) towerLight.UpdateAutomaticState(false, false, false, "IDLE", true);
        }

        private void BuildCompoundingTimeline(int batchNum)
        {
            _steps.Clear();
            string code = $"DIL-U6-{batchNum:000}";
            _activeBarcode = code;
            const float totalG = 15.0f;

            var reagents = new (float angle, string id, string name, float dose, Color col)[]
            {
                (  0f, "M1", "Amoxicillin",    2.5f, new Color(0.22f, 0.74f, 0.97f, 0.85f)),
                ( 45f, "M2", "Vancomycin",     1.5f, new Color(0.23f, 0.51f, 0.96f, 0.85f)),
                ( 90f, "M3", "Cefazolin",      1.0f, new Color(0.66f, 0.33f, 0.97f, 0.85f)),
                (180f, "D1", "Sterile Saline", 10.0f, new Color(0.08f, 0.72f, 0.65f, 0.85f)),
            };

            _steps.Add(new Step { dur = 0.95f, pose = PoseEmptyApproach, grip = 100f, station = 1, route = "EMPTY_TO_DISPENSE", title = "01 EMPTY TRAY • APPROACH", detail = $"Targeting empty bottle ({code})" });
            _steps.Add(new Step { dur = 0.85f, pose = PoseEmptyGrip,     grip = 100f, station = 1, route = "EMPTY_TO_DISPENSE", title = "01 EMPTY TRAY • ENGAGE",   detail = "Aligning adaptive gripper" });
            _steps.Add(new Step { dur = 0.55f, pose = PoseEmptyGrip,     grip =  48f, station = 1, route = "EMPTY_TO_DISPENSE", title = "01 EMPTY TRAY • GRIPPED",  detail = "Picked empty small dosing bottle", onEnter = () => {
                _emptyCount = Mathf.Max(1, _emptyCount - 1);
                _bottleLoc = "GRIPPER"; _bottleFill = 0f; _bottleLabeled = false; _scaleWeight = 0f; _scaleTarget = totalG; _scaleVerified = false;
                machine?.SetEmptyBottleCount(_emptyCount);
                machine?.SetBottleState("GRIPPER", 0f, reagents[0].col, false);
                machine?.UpdateScaleLcd(0f, totalG, "TARE 0.00g");
                machine?.PlayMachineCue("click");
            }});
            _steps.Add(new Step { dur = 0.80f, pose = PoseEmptyLift,     grip =  48f, station = 1, route = "EMPTY_TO_DISPENSE", title = "01 -> 02 TRANSIT", detail = "Lifting empty bottle to Microdoser" });
            _steps.Add(new Step { dur = 0.85f, pose = PoseTransitLeft,   grip =  48f, station = 2, route = "EMPTY_TO_DISPENSE", title = "01 -> 02 TRANSIT", detail = "Moving to Microdosing & Mixing Station" });
            _steps.Add(new Step { dur = 0.80f, pose = PoseNestApproach,  grip =  48f, station = 2, route = "EMPTY_TO_DISPENSE", title = "02 MICRODOSER • ALIGN", detail = "Aligning over Clamping Nest & Scale" });
            _steps.Add(new Step { dur = 0.85f, pose = PoseNestPlace,     grip =  48f, station = 2, route = "EMPTY_TO_DISPENSE", title = "02 MICRODOSER • SEAT",  detail = "Seating bottle beneath Rotary Carousel" });
            _steps.Add(new Step { dur = 0.50f, pose = PoseNestPlace,     grip = 100f, station = 2, route = "EMPTY_TO_DISPENSE", title = "02 CLAMP NEST LOCKED",  detail = "Bottle clamped • Load Cell tared", onEnter = () => {
                _nestClamped = true; _bottleLoc = "NEST";
                machine?.SetBottleState("NEST", 0f, reagents[0].col, false);
                machine?.UpdateScaleLcd(0f, totalG, "CLAMPED");
                machine?.PlayMachineCue("click");
            }});
            _steps.Add(new Step { dur = 0.80f, pose = PoseNestRetreat,   grip = 100f, station = 2, route = "EMPTY_TO_DISPENSE", title = "02 ARM CLEAR", detail = "Retracting arm for rotary dispensing" });

            float cumW = 0f;
            foreach (var r in reagents)
            {
                float sw = cumW, ew = cumW + r.dose;
                var rr = r;
                _steps.Add(new Step { dur = 0.80f, pose = PoseNestWatch, grip = 100f, station = 2, route = "EMPTY_TO_DISPENSE", title = $"02 CAROUSEL -> {rr.id}", detail = $"Rotating {rr.name} over bottle", onEnter = () => { _carouselDeg = rr.angle; _dispensing = false; }});
                _steps.Add(new Step { dur = 1.45f, pose = PoseNestWatch, grip = 100f, station = 2, route = "EMPTY_TO_DISPENSE", title = $"02 DOSING {rr.id} ({rr.name})", detail = $"Microdosing +{rr.dose:F1}g • Scale verifying",
                    onEnter = () => { _dispensing = true; _streamColor = rr.col; },
                    onTick = p => {
                        _scaleWeight = Mathf.Lerp(sw, ew, p);
                        _bottleFill = Mathf.Min(0.86f, (_scaleWeight / totalG) * 0.85f);
                        _bottleColor = rr.col;
                        CurrentFillPct = _bottleFill;
                        machine?.SetBottleState("NEST", _bottleFill, _bottleColor, false);
                        machine?.UpdateScaleLcd(_scaleWeight, totalG, $"DOSING {rr.id}");
                    },
                    onExit = () => { _dispensing = false; _scaleWeight = ew; }
                });
                cumW = ew;
            }

            _steps.Add(new Step { dur = 0.65f, pose = PoseNestWatch, grip = 100f, station = 2, route = "EMPTY_TO_DISPENSE", title = "02 WEIGHT VERIFIED", detail = $"Load Cell Scale confirmed {totalG:F2}g PASS", onEnter = () => {
                _scaleVerified = true; _scaleWeight = totalG;
                machine?.UpdateScaleLcd(totalG, totalG, "VERIFIED OK");
                machine?.PlayMachineCue("positive");
            }});
            _steps.Add(new Step { dur = 2.20f, pose = PoseNestWatch, grip = 100f, station = 2, route = "EMPTY_TO_DISPENSE", title = "02 ORBITAL MIXING", detail = "Integrated orbital mixer blending evenly",
                onEnter = () => { _orbitalMixing = true; machine?.UpdateScaleLcd(totalG, totalG, "ORBITAL MIX"); },
                onTick = p => {
                    if (p > 0.45f) { _bottleColor = new Color(0.08f, 0.72f, 0.65f, 0.86f); machine?.SetBottleState("NEST", _bottleFill, _bottleColor, false); }
                },
                onExit = () => { _orbitalMixing = false; }
            });
            _steps.Add(new Step { dur = 1.55f, pose = PoseNestWatch, grip = 100f, station = 2, route = "EMPTY_TO_DISPENSE", title = "02 INLINE BARCODE LABELER", detail = $"Applying barcode label [{code}]",
                onEnter = () => { _labeling = true; machine?.UpdateScaleLcd(totalG, totalG, "LABELING..."); },
                onTick = p => {
                    _labelExt = p < 0.55f ? (p / 0.55f) : Mathf.Max(0f, 1f - (p - 0.55f) / 0.45f);
                    if (p >= 0.52f && !_bottleLabeled) { _bottleLabeled = true; machine?.SetBottleState("NEST", _bottleFill, _bottleColor, true); machine?.PlayMachineCue("click"); }
                },
                onExit = () => { _labeling = false; _labelExt = 0f; _bottleLabeled = true; machine?.SetBottleState("NEST", _bottleFill, _bottleColor, true); }
            });

            _steps.Add(new Step { dur = 0.80f, pose = PoseNestApproach, grip = 100f, station = 2, title = "02 UNCLAMPING BOTTLE", detail = "Approaching finished labeled bottle" });
            _steps.Add(new Step { dur = 0.80f, pose = PoseNestPlace,    grip = 100f, station = 2, title = "02 ENGAGING BOTTLE",   detail = "Positioning jaws around labeled bottle" });
            _steps.Add(new Step { dur = 0.55f, pose = PoseNestPlace,    grip =  48f, station = 2, title = "02 RELEASING CLAMP",   detail = "Gripped labeled bottle", onEnter = () => {
                _nestClamped = false; _bottleLoc = "GRIPPER";
                machine?.SetBottleState("GRIPPER", _bottleFill, _bottleColor, true);
            }});
            _steps.Add(new Step { dur = 0.80f, pose = PoseNestApproach, grip =  48f, station = 2, title = "02 ROUTING DECISION",  detail = "Checking Nurse/Doctor pickup readiness", onExit = () => AppendDestinationSteps(code, totalG) });
        }

        private void AppendDestinationSteps(string code, float totalG)
        {
            int openSlot = -1;
            if (machine != null && machine.traySlots != null)
            {
                for (int i = 0; i < machine.traySlots.Length; i++)
                {
                    if (machine.traySlots[i] != null && !machine.traySlots[i].occupied)
                    {
                        openSlot = i + 1;
                        break;
                    }
                }
            }

            bool hatchBusy = machine != null && machine.IsHatchOccupied;
            bool goDirectHatch = (staffReadyForPickup && !hatchBusy) || (openSlot < 0 && !hatchBusy);

            if (goDirectHatch)
            {
                _steps.Add(new Step { dur = 0.85f, pose = PoseTransitCenter, grip = 48f, station = 4, route = "DIRECT_HATCH", title = "02 -> 04 DIRECT PICKUP HATCH", detail = $"Staff ready -> transferring {code} directly" });
                _steps.Add(new Step { dur = 0.85f, pose = PoseHatchApproach, grip = 48f, station = 4, route = "DIRECT_HATCH", title = "04 PICKUP HATCH • ALIGN", detail = "Entering Transparent Pickup Hatch" });
                _steps.Add(new Step { dur = 0.90f, pose = PoseHatchPlace,    grip = 48f, station = 4, route = "DIRECT_HATCH", title = "04 PICKUP HATCH • PLACE", detail = "Seating bottle inside Hatch" });
                _steps.Add(new Step { dur = 0.55f, pose = PoseHatchPlace,    grip = 100f, station = 4, route = "DIRECT_HATCH", title = "04 READY IN PICKUP HATCH", detail = $"{code} waiting for medical staff!", onEnter = () => {
                    _bottleLoc = "HATCH";
                    machine?.SetBottleState("HATCH", _bottleFill, _bottleColor, true);
                    machine?.SetHatchState(true, false, _bottleColor);
                    machine?.PlayMachineCue("complete");
                }});
                _steps.Add(new Step { dur = 0.80f, pose = PoseHatchRetreat,  grip = 100f, station = 4, route = "DIRECT_HATCH", title = "04 HATCH • RETRACT", detail = "Returning arm to Standby" });
                _steps.Add(new Step { dur = 0.95f, pose = PoseHome,          grip = 100f, station = 0, route = "DIRECT_HATCH", title = "READY FOR STAFF PICKUP", detail = $"Collect {code} from Compartment Hatch" });
            }
            else if (openSlot >= 1 && openSlot <= 4)
            {
                int sid = openSlot;
                _steps.Add(new Step { dur = 0.80f, pose = PoseTransitCenter,         grip = 48f, station = 3, route = "TO_STORAGE", title = $"02 -> 03 PREPARED SLOT {sid}", detail = $"Staff not ready -> storing {code} in Slot {sid}" });
                if (IsCardinal)
                {
                    _steps.Add(new Step { dur = 0.75f, pose = PoseTransitSouth,      grip = 48f, station = 3, route = "TO_STORAGE", title = $"02 -> 03 TRANSIT", detail = "Sweeping smoothly across center corridor" });
                }
                _steps.Add(new Step { dur = 0.85f, pose = PoseTransitRight,          grip = 48f, station = 3, route = "TO_STORAGE", title = $"03 PREPARED AREA • SLOT {sid}", detail = "Moving to 4-Slot Labeled Storage Grid" });
                _steps.Add(new Step { dur = 0.85f, pose = PosePrepApproach(sid - 1), grip = 48f, station = 3, route = "TO_STORAGE", title = $"03 SLOT {sid} • ALIGNING", detail = $"Aligning {code} with Slot {sid}" });
                _steps.Add(new Step { dur = 0.90f, pose = PosePrepPlace(sid - 1),    grip = 48f, station = 3, route = "TO_STORAGE", title = $"03 SLOT {sid} • STORING",  detail = $"Storing labeled bottle in Slot {sid}" });
                _steps.Add(new Step { dur = 0.55f, pose = PosePrepPlace(sid - 1),    grip = 100f, station = 3, route = "TO_STORAGE", title = $"03 STORED IN SLOT {sid}", detail = $"{code} stored • Click Slot {sid} for On-Demand", onEnter = () => {
                    _bottleLoc = "NONE";
                    machine?.SetBottleState("NONE", 0f, _bottleColor, false);
                    machine?.UpdatePreparedSlot(sid, true, code, $"Compounded Batch #{BatchCount}", totalG, _bottleColor);
                    machine?.PlayMachineCue("complete");
                }});
                _steps.Add(new Step { dur = 0.80f, pose = PosePrepApproach(sid - 1), grip = 100f, station = 3, route = "TO_STORAGE", title = "03 RETRACTING", detail = "Returning arm to Standby" });
                _steps.Add(new Step { dur = 0.95f, pose = PoseHome,                  grip = 100f, station = 0, route = "TO_STORAGE", title = $"BATCH #{BatchCount} STORED (SLOT {sid})", detail = "Ready for On-Demand Pickup or next batch" });
            }
            else
            {
                _steps.Add(new Step { dur = 0.95f, pose = PoseHome, grip = 100f, station = 0, title = "WORKSTATION FULL", detail = "Collect Hatch or retrieve a Prepared Slot" });
            }
        }

        private void PushMicrodosingVisuals()
        {
            machine?.SetMicrodosingState(_carouselDeg, _nestClamped, _dispensing, _streamColor, _orbitalMixing, _labeling, _labelExt);
        }

        private void Update()
        {
            if (externalDashboardOverride) return;

            if (_hatchDoorCloseTimer > 0f)
            {
                _hatchDoorCloseTimer = Mathf.Max(0f, _hatchDoorCloseTimer - Time.deltaTime);
                if (_hatchDoorCloseTimer <= 0f && machine != null && !machine.IsHatchOccupied)
                {
                    machine.SetHatchState(false, false, _bottleColor);
                }
            }

            if (robotArm == null) return;

            if (machine != null && (machine.IsEmergencyStopActive || machine.IsRoofInterlockOpen))
            {
                CurrentStageTitle = "EMERGENCY STOP ACTIVE";
                CurrentStageDetail = "Clear E-Stop or press Reset";
                _dispensing = false; _orbitalMixing = false; _labeling = false;
                PushMicrodosingVisuals();
                machine.UpdateHepaBanner(CurrentStageTitle, CurrentStageDetail);
                return;
            }

            if (CurrentState != RunState.Running)
            {
                if (towerLight != null)
                {
                    bool paused = CurrentState == RunState.Paused;
                    towerLight.UpdateAutomaticState(false, false, false, paused ? "IDLE" : "READY", !paused);
                }
                return;
            }

            if (_stepIdx >= _steps.Count)
            {
                CurrentState = RunState.Completed;
                return;
            }

            Step st = _steps[_stepIdx];
            if (!st.entered)
            {
                st.entered = true;
                st.onEnter?.Invoke();
                if (!string.IsNullOrEmpty(st.route)) machine?.SetActiveRoute(st.route);
                CurrentActiveStation = st.station;
                machine?.SetActiveWorkflowStation(st.station);
                CurrentStageTitle = st.title ?? CurrentStageTitle;
                CurrentStageDetail = st.detail ?? CurrentStageDetail;
                machine?.UpdateHepaBanner(CurrentStageTitle, CurrentStageDetail);
            }

            _stepTime += Time.deltaTime * Mathf.Max(0.1f, speedMultiplier);
            float p = Mathf.Clamp01(_stepTime / Mathf.Max(0.05f, st.dur));

            if (st.pose != null) robotArm.SetTargetAngles(st.pose);
            robotArm.SetGripperValue(st.grip);
            st.onTick?.Invoke(p);
            PushMicrodosingVisuals();

            if (towerLight != null)
            {
                towerLight.UpdateAutomaticState(false, false, true, "PLACING", true);
            }

            if (_stepTime >= st.dur)
            {
                st.onExit?.Invoke();
                _stepTime = 0f;
                _stepIdx++;
                if (_stepIdx >= _steps.Count)
                {
                    CurrentState = RunState.Completed;
                    towerLight?.UpdateAutomaticState(false, false, false, "READY", true);
                }
            }
        }
    }
}

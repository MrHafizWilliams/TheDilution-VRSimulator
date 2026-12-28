using System;
using TMPro;
using UnityEngine;

namespace TheDilution
{
    /// <summary>
    /// Controls all physical & animated subsystems of the 4-Station White-and-Glass
    /// Sterile Dilution Compounding Medicine Robot Workstation:
    ///   01. Empty Tray Area (24 empty dosing bottles + front pickup bottle)
    ///   02. Microdosing & Mixing Station (8-canister Rotary Carousel, Clamping Nest jaws,
    ///       Built-in Load Cell Scale with live LCD, Integrated Orbital Mixer, Inline Barcode Labeler)
    ///   03. Prepared Bottle Area (4-Slot Numbered Storage Grid 1..4 with LEDs & labeled bottles)
    ///   04. Compartment Area (Transparent Pickup Hatch with hinged glass door & keypad)
    /// </summary>
    public class TheDilutionMachineController : MonoBehaviour
    {
        [Serializable]
        public class TraySlotVisual
        {
            public int slotId;
            public Renderer ledRenderer;
            public GameObject vialObject;
            public Renderer liquidRenderer;
            public GameObject labelObject;
            public Renderer padRenderer;
            [HideInInspector] public bool occupied;
            [HideInInspector] public bool ledOn;
            [HideInInspector] public string medicineName;
            [HideInInspector] public string barcode;
            [HideInInspector] public float weightGrams;
            [HideInInspector] public Color liquidColor = new Color(0.08f, 0.72f, 0.65f, 0.85f);
        }

        [Header("Core Subsystems")]
        public MyCobot280PiController robotArm;
        public TowerLightController towerLight;

        [Header("Station 01: Empty Tray Area")]
        public GameObject[] emptyRackBottles = new GameObject[24];
        public GameObject pickupShelfBottle;

        [Header("Station 02: Microdosing & Mixing Station")]
        public Transform carouselTurret;
        public Transform orbitalStage;
        public Vector3 orbitalRestLocalPos = new Vector3(-0.371f, 0.214f, -0.285f);
        public Transform clampJawLeft;
        public Transform clampJawRight;
        public GameObject nestBottleRoot;
        public Transform nestBottleLiquid;
        public Renderer nestBottleLiquidRenderer;
        public GameObject nestBottleLabel;
        public GameObject pourStreamObject;
        public Renderer pourStreamRenderer;
        public TextMesh scaleLcdText;
        public TMP_Text scaleLcdTmp;
        public Transform labelApplicatorArm;
        public GameObject peelLabelObject;

        [Header("Carried Bottle Inside Adaptive Gripper")]
        public Transform carriedLiquidColumn;
        public Renderer carriedLiquidRenderer;
        public GameObject carriedBarcodeLabel;

        [Header("Station 03: Prepared Bottle Area (4 Numbered Slots 1..4)")]
        public TraySlotVisual[] traySlots = new TraySlotVisual[4];

        [Header("Station 04: Compartment Area (Transparent Pickup Hatch)")]
        public Transform hatchDoorPivot;
        public GameObject hatchBottleObject;
        public Renderer hatchBottleLiquidRenderer;
        public Renderer hatchLedRenderer;
        public Renderer hatchKeypadRenderer;

        [Header("HEPA Overhead Display & Workflow Floor Strips")]
        public TextMesh hepaStatusHeader;
        public TextMesh hepaStatusDetail;
        public TMP_Text hepaStatusHeaderTmp;
        public TMP_Text hepaStatusDetailTmp;
        public Renderer routeEmptyToDispense;
        public Renderer routeToStorage;
        public Renderer routeDirectHatch;
        public Renderer routeOnDemand;
        public Renderer[] routeEmptySegments = new Renderer[0];
        public Renderer[] routeStorageSegments = new Renderer[0];
        public Renderer[] routeDirectSegments = new Renderer[0];
        public Renderer[] routeOnDemandSegments = new Renderer[0];

        [Header("Station Highlight Rings & Anchors (0=Center, 1..4=Stations)")]
        public Renderer[] stationHighlightRings = new Renderer[5];
        public Transform[] stationAnchors = new Transform[5];

        [Header("Actuator & Hatch Motion Calibration")]
        public float labelerRestLocalZ = 0.065f;
        public float labelerStrokeMeters = 0.102f;
        public float hatchDoorOpenYawDeg = -82f;
        public float clampJawOpenX = 0.054f;
        public float clampJawClosedX = 0.033f;

        [Header("Spatial Audio Feedback (Optional)")]
        public AudioSource machineAudioSource;
        public AudioClip sfxPositiveChime;
        public AudioClip sfxBatchComplete;
        public AudioClip sfxAlertBeep;
        public AudioClip sfxUiClick;

        [Header("Safety Controls (E-Stop & Interlock)")]
        public Transform eStopCapTransform;
        public float eStopReleasedLocalY = 0.035f;
        public float eStopPressedLocalY = 0.025f;
        public Transform linearActuatorRod;
        public Vector3 actuatorClosedLocalPos = new Vector3(0f, 0.01f, 0.21f);
        public Vector3 actuatorOpenLocalPos = new Vector3(0f, 0.01f, 0.29f);
        public Renderer interlockStatusLed;

        [Header("Legacy Compat")]
        public Transform[] mixingCupLiquids = new Transform[0];

        [Header("Indicator Colors")]
        public Color slotLedOffColor = new Color(0.18f, 0.22f, 0.28f, 1f);
        public Color slotLedReadyColor = new Color(0.96f, 0.62f, 0.05f, 1f);
        public Color slotPadEmptyColor = new Color(0.14f, 0.20f, 0.30f, 0.30f);
        public Color slotPadOccupiedColor = new Color(0.10f, 0.56f, 0.44f, 0.45f);

        private bool _emergencyStopActive;
        private bool _roofInterlockOpen;

        // Animated workstation targets
        private float _targetCarouselDeg;
        private float _currentCarouselDeg;
        private bool _nestClamped;
        private bool _orbitalMixing;
        private bool _dispensingStream;
        private Color _streamColor = new Color(0.22f, 0.74f, 0.97f, 0.85f);
        private float _labelArmExtension;
        private bool _labelingActive;
        private bool _hatchOccupied;
        private bool _hatchDoorOpen;
        private Color _hatchColor = new Color(0.08f, 0.72f, 0.65f, 0.85f);
        private string _activeRoute = "NONE";
        private string _bottleLocation = "NONE";
        private float _bottleFill;
        private Color _bottleColor = new Color(0.22f, 0.74f, 0.97f, 0.85f);
        private bool _bottleLabeled;
        private int _emptyBottleCount = 24;
        private int _highlightedStationIndex = -1;
        private int _activeWorkflowStation = 0;

        private MaterialPropertyBlock _mpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public bool IsEmergencyStopActive => _emergencyStopActive;
        public bool IsRoofInterlockOpen => _roofInterlockOpen;
        public bool IsHatchOccupied => _hatchOccupied;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            RefreshAllSlotVisuals();
            ApplyBottleState();
            UpdateScaleLcd(0f, 15f, "TARE 0.00g OK");
            UpdateHepaBanner("WORKSTATION READY", "4-Station Sterile Dilution System");
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float smooth = 1f - Mathf.Exp(-10f * dt);

            // 1. E-Stop cap depression
            if (eStopCapTransform != null)
            {
                Vector3 pos = eStopCapTransform.localPosition;
                pos.y = Mathf.Lerp(pos.y, _emergencyStopActive ? eStopPressedLocalY : eStopReleasedLocalY, 1f - Mathf.Exp(-14f * dt));
                eStopCapTransform.localPosition = pos;
            }

            // 2. Rotary Carousel Canister Dispenser smooth rotation
            if (carouselTurret != null)
            {
                float diff = Mathf.DeltaAngle(_currentCarouselDeg, _targetCarouselDeg);
                _currentCarouselDeg = (_currentCarouselDeg + diff * (1f - Mathf.Exp(-7f * dt)) + 360f) % 360f;
                // Positive canister angle -> rotate turret smoothly so active canister sits directly over clamping nest (+X)
                carouselTurret.localRotation = Quaternion.Euler(0f, _currentCarouselDeg, 0f);
            }

            // 3. Clamping Nest Jaws
            float jawX = _nestClamped ? clampJawClosedX : clampJawOpenX;
            if (clampJawLeft != null)
            {
                Vector3 p = clampJawLeft.localPosition;
                p.x = Mathf.Lerp(p.x, -jawX, 1f - Mathf.Exp(-12f * dt));
                clampJawLeft.localPosition = p;
            }
            if (clampJawRight != null)
            {
                Vector3 p = clampJawRight.localPosition;
                p.x = Mathf.Lerp(p.x, jawX, 1f - Mathf.Exp(-12f * dt));
                clampJawRight.localPosition = p;
            }

            // 4. Integrated Orbital Mixer circular stage shaking
            if (orbitalStage != null)
            {
                if (_orbitalMixing)
                {
                    float t = Time.time * 26f;
                    float r = 0.012f;
                    orbitalStage.localPosition = orbitalRestLocalPos + new Vector3(Mathf.Cos(t) * r, 0f, Mathf.Sin(t) * r);
                }
                else
                {
                    orbitalStage.localPosition = Vector3.Lerp(orbitalStage.localPosition, orbitalRestLocalPos, smooth);
                }
            }

            // 5. Micro-dose dispensing liquid stream pulse
            if (pourStreamObject != null)
            {
                pourStreamObject.SetActive(_dispensingStream);
                if (_dispensingStream)
                {
                    float pulse = 0.85f + 0.22f * Mathf.Sin(Time.time * 32f);
                    pourStreamObject.transform.localScale = new Vector3(0.0105f * pulse, 0.044f, 0.0105f * pulse);
                    if (pourStreamRenderer != null)
                    {
                        ApplyColor(pourStreamRenderer, _streamColor, _streamColor * 1.4f);
                    }
                }
            }

            // 6. Inline Barcode Labeler applicator arm extension
            if (labelApplicatorArm != null)
            {
                Vector3 lp = labelApplicatorArm.localPosition;
                float targetZ = labelerRestLocalZ + Mathf.Clamp01(_labelArmExtension) * labelerStrokeMeters;
                lp.z = Mathf.Lerp(lp.z, targetZ, 1f - Mathf.Exp(-14f * dt));
                labelApplicatorArm.localPosition = lp;
            }
            if (peelLabelObject != null)
            {
                peelLabelObject.SetActive(_labelingActive && !_bottleLabeled);
            }

            // 7. Station 04 Transparent Pickup Hatch hinged door animation
            if (hatchDoorPivot != null)
            {
                float targetYaw = _hatchDoorOpen ? hatchDoorOpenYawDeg : 0f;
                Quaternion targetQ = Quaternion.Euler(0f, targetYaw, 0f);
                hatchDoorPivot.localRotation = Quaternion.Slerp(hatchDoorPivot.localRotation, targetQ, 1f - Mathf.Exp(-7f * dt));
            }
            if (hatchBottleObject != null)
            {
                hatchBottleObject.SetActive(_hatchOccupied);
                if (_hatchOccupied && hatchBottleLiquidRenderer != null)
                {
                    ApplyColor(hatchBottleLiquidRenderer, _hatchColor, _hatchColor * 0.35f);
                }
            }
            if (hatchLedRenderer != null)
            {
                Color c = _hatchOccupied ? new Color(0.06f, 0.85f, 0.52f) : new Color(0.12f, 0.22f, 0.30f);
                ApplyColor(hatchLedRenderer, c, _hatchOccupied ? c * 1.8f : Color.black);
            }
            if (hatchKeypadRenderer != null)
            {
                Color kc = _hatchOccupied ? new Color(0.06f, 0.85f, 0.52f) : (_hatchDoorOpen ? new Color(0.22f, 0.74f, 0.97f) : new Color(0.05f, 0.32f, 0.34f));
                ApplyColor(hatchKeypadRenderer, kc, kc * 0.9f);
            }

            // 8. Workflow floor route strips glow (single & multi-segment curved cardinal paths)
            UpdateRouteGroupHighlight(routeEmptyToDispense, routeEmptySegments, _activeRoute == "EMPTY_TO_DISPENSE", new Color(0.13f, 0.83f, 0.93f));
            UpdateRouteGroupHighlight(routeToStorage,       routeStorageSegments, _activeRoute == "TO_STORAGE",        new Color(0.96f, 0.62f, 0.05f));
            UpdateRouteGroupHighlight(routeDirectHatch,     routeDirectSegments,  _activeRoute == "DIRECT_HATCH",      new Color(0.06f, 0.73f, 0.51f));
            UpdateRouteGroupHighlight(routeOnDemand,        routeOnDemandSegments,_activeRoute == "ON_DEMAND_PICKUP",  new Color(0.22f, 0.74f, 0.97f));

            // 9. Station highlight rings (AI Doctor Guided Tour & active compounding focus)
            UpdateStationHighlightRings();
        }

        private void UpdateRouteGroupHighlight(Renderer primary, Renderer[] segments, bool active, Color col)
        {
            UpdateRouteHighlight(primary, active, col);
            if (segments == null) return;
            for (int i = 0; i < segments.Length; i++)
            {
                UpdateRouteHighlight(segments[i], active, col);
            }
        }

        private void UpdateStationHighlightRings()
        {
            if (stationHighlightRings == null) return;
            int focusStation = _highlightedStationIndex >= 0 ? _highlightedStationIndex : _activeWorkflowStation;
            for (int i = 0; i < stationHighlightRings.Length; i++)
            {
                var rend = stationHighlightRings[i];
                if (rend == null) continue;
                bool isTourFocus = (_highlightedStationIndex == i);
                bool isWorkflowFocus = (_highlightedStationIndex < 0 && _activeWorkflowStation == i && i > 0);
                if (isTourFocus)
                {
                    float pulse = 1.15f + 0.55f * Mathf.Sin(Time.time * 5.5f);
                    Color c = new Color(0.10f, 0.88f, 0.96f, 0.95f);
                    ApplyColor(rend, c, c * pulse);
                }
                else if (isWorkflowFocus)
                {
                    float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 4.0f);
                    Color c = new Color(0.06f, 0.76f, 0.68f, 0.85f);
                    ApplyColor(rend, c, c * pulse);
                }
                else
                {
                    Color idleC = (i == 0) ? new Color(0.05f, 0.58f, 0.56f, 0.90f) : new Color(0.68f, 0.78f, 0.86f, 0.35f);
                    Color idleE = (i == 0) ? new Color(0.03f, 0.34f, 0.34f) : Color.black;
                    ApplyColor(rend, idleC, idleE);
                }
            }
        }

        public void SetGuidedTourHighlight(int stationIndex)
        {
            _highlightedStationIndex = stationIndex;
        }

        public void SetActiveWorkflowStation(int stationIndex)
        {
            _activeWorkflowStation = Mathf.Clamp(stationIndex, 0, 4);
        }

        public Vector3 GetStationWorldPosition(int stationIndex)
        {
            if (stationAnchors != null && stationIndex >= 0 && stationIndex < stationAnchors.Length && stationAnchors[stationIndex] != null)
            {
                return stationAnchors[stationIndex].position;
            }
            return transform.position + Vector3.up * 0.45f;
        }

        public void PlayMachineCue(string cueType)
        {
            if (machineAudioSource == null) return;
            AudioClip clip = null;
            float vol = 0.55f;
            switch (cueType)
            {
                case "complete": clip = sfxBatchComplete ?? sfxPositiveChime; vol = 0.68f; break;
                case "alert":    clip = sfxAlertBeep; vol = 0.72f; break;
                case "click":    clip = sfxUiClick; vol = 0.42f; break;
                default:         clip = sfxPositiveChime; vol = 0.50f; break;
            }
            if (clip != null) machineAudioSource.PlayOneShot(clip, vol);
        }

        private void UpdateRouteHighlight(Renderer rend, bool active, Color col)
        {
            if (rend == null) return;
            float pulse = active ? (0.85f + 0.35f * Mathf.Sin(Time.time * 6f)) : 0.05f;
            Color baseC = active ? new Color(col.r, col.g, col.b, 0.82f) : new Color(0.76f, 0.82f, 0.88f, 0.28f);
            ApplyColor(rend, baseC, active ? col * (pulse * 1.35f) : Color.black);
        }

        public void SetEmergencyStop(bool active)
        {
            bool changed = (_emergencyStopActive != active);
            _emergencyStopActive = active;
            if (active)
            {
                _dispensingStream = false;
                _orbitalMixing = false;
                _labelingActive = false;
                if (changed) PlayMachineCue("alert");
            }
        }

        public void SetRoofInterlock(bool isOpen)
        {
            _roofInterlockOpen = isOpen;
            if (interlockStatusLed != null)
            {
                Color c = isOpen ? new Color(1f, 0.2f, 0.15f) : new Color(0.08f, 0.92f, 0.55f);
                ApplyColor(interlockStatusLed, c, c * 2.2f);
            }
        }

        public void SetDeliveryPhase(string status, float gripperValue)
        {
            // Kept for legacy compatibility; detailed compounding snapshot takes precedence
        }

        public void SetEmptyBottleCount(int count)
        {
            _emptyBottleCount = Mathf.Clamp(count, 0, emptyRackBottles != null ? emptyRackBottles.Length : 24);
            if (emptyRackBottles != null)
            {
                for (int i = 0; i < emptyRackBottles.Length; i++)
                {
                    if (emptyRackBottles[i] != null)
                    {
                        emptyRackBottles[i].SetActive(i < _emptyBottleCount);
                    }
                }
            }
            if (pickupShelfBottle != null)
            {
                bool showShelf = (_bottleLocation == "NONE" || _bottleLocation == "HATCH") && _emptyBottleCount > 0;
                pickupShelfBottle.SetActive(showShelf);
            }
        }

        public void SetMicrodosingState(
            float carouselAngleDeg,
            bool nestClamped,
            bool dispensingStream,
            Color streamColor,
            bool orbitalMixing,
            bool labelingActive,
            float labelArmExt)
        {
            _targetCarouselDeg = carouselAngleDeg;
            _nestClamped = nestClamped;
            _dispensingStream = dispensingStream;
            _streamColor = streamColor;
            _orbitalMixing = orbitalMixing;
            _labelingActive = labelingActive;
            _labelArmExtension = labelArmExt;
        }

        public void SetBottleState(string location, float fill01, Color fluidColor, bool labeled)
        {
            _bottleLocation = string.IsNullOrEmpty(location) ? "NONE" : location.ToUpperInvariant();
            _bottleFill = Mathf.Clamp01(fill01);
            _bottleColor = fluidColor;
            _bottleLabeled = labeled;
            ApplyBottleState();
        }

        public void SetHatchState(bool occupied, bool doorOpen, Color fluidColor)
        {
            _hatchOccupied = occupied;
            _hatchDoorOpen = doorOpen;
            _hatchColor = fluidColor;
        }

        public void SetActiveRoute(string routeName)
        {
            _activeRoute = string.IsNullOrEmpty(routeName) ? "NONE" : routeName.ToUpperInvariant();
        }

        public void UpdateScaleLcd(float weightG, float targetG, string statusTag)
        {
            string readout = $"SCALE: {weightG:F2}g\nTGT {targetG:F1}g | {statusTag}";
            if (scaleLcdTmp != null) scaleLcdTmp.text = readout;
            if (scaleLcdText != null) scaleLcdText.text = readout;
        }

        public void UpdateHepaBanner(string title, string detail)
        {
            string h = title ?? "WORKSTATION READY";
            string d = detail ?? "";
            if (hepaStatusHeaderTmp != null) hepaStatusHeaderTmp.text = h;
            if (hepaStatusDetailTmp != null) hepaStatusDetailTmp.text = d;
            if (hepaStatusHeader != null) hepaStatusHeader.text = h;
            if (hepaStatusDetail != null) hepaStatusDetail.text = d;
        }

        private void ApplyBottleState()
        {
            bool inGripper = _bottleLocation == "GRIPPER";
            bool inNest = _bottleLocation == "NEST";

            if (robotArm != null)
            {
                robotArm.SetHoldingVial(inGripper);
            }
            if (carriedLiquidColumn != null)
            {
                bool showLiq = inGripper && _bottleFill > 0.015f;
                carriedLiquidColumn.gameObject.SetActive(showLiq);
                Vector3 sc = carriedLiquidColumn.localScale;
                sc.y = Mathf.Max(0.001f, _bottleFill * 0.019f);
                carriedLiquidColumn.localScale = sc;
                Vector3 lp = carriedLiquidColumn.localPosition;
                lp.y = -0.023f + sc.y;
                carriedLiquidColumn.localPosition = lp;
            }
            if (carriedLiquidRenderer != null)
            {
                ApplyColor(carriedLiquidRenderer, _bottleColor, _bottleColor * 0.35f);
            }
            if (carriedBarcodeLabel != null)
            {
                carriedBarcodeLabel.SetActive(inGripper && _bottleLabeled);
            }

            if (nestBottleRoot != null)
            {
                nestBottleRoot.SetActive(inNest);
            }
            if (nestBottleLiquid != null)
            {
                bool showNestLiq = inNest && _bottleFill > 0.015f;
                nestBottleLiquid.gameObject.SetActive(showNestLiq);
                Vector3 sc = nestBottleLiquid.localScale;
                sc.y = Mathf.Max(0.001f, _bottleFill * 0.019f);
                nestBottleLiquid.localScale = sc;
                Vector3 lp = nestBottleLiquid.localPosition;
                lp.y = -0.023f + sc.y;
                nestBottleLiquid.localPosition = lp;
            }
            if (nestBottleLiquidRenderer != null)
            {
                ApplyColor(nestBottleLiquidRenderer, _bottleColor, _bottleColor * 0.35f);
            }
            if (nestBottleLabel != null)
            {
                nestBottleLabel.SetActive(inNest && _bottleLabeled);
            }

            if (pickupShelfBottle != null)
            {
                bool showShelf = (_bottleLocation == "NONE" || _bottleLocation == "HATCH") && _emptyBottleCount > 0;
                pickupShelfBottle.SetActive(showShelf);
            }
        }

        public void UpdateSlot(int slotId, bool occupied, bool ledOn, string medicineName)
        {
            UpdatePreparedSlot(slotId, occupied, medicineName, medicineName, 15f, new Color(0.08f, 0.72f, 0.65f, 0.85f));
        }

        public void UpdatePreparedSlot(int slotId, bool occupied, string barcode, string formula, float weightG, Color color)
        {
            if (traySlots == null) return;
            for (int i = 0; i < traySlots.Length; i++)
            {
                var slot = traySlots[i];
                if (slot != null && slot.slotId == slotId)
                {
                    slot.occupied = occupied;
                    slot.ledOn = occupied;
                    slot.barcode = barcode ?? "";
                    slot.medicineName = formula ?? "";
                    slot.weightGrams = weightG;
                    slot.liquidColor = color;
                    ApplySlotVisual(slot);
                    return;
                }
            }
        }

        public void RefreshAllSlotVisuals()
        {
            if (traySlots == null) return;
            for (int i = 0; i < traySlots.Length; i++)
            {
                if (traySlots[i] != null) ApplySlotVisual(traySlots[i]);
            }
        }

        private void ApplySlotVisual(TraySlotVisual slot)
        {
            if (slot.vialObject != null) slot.vialObject.SetActive(slot.occupied);
            if (slot.labelObject != null) slot.labelObject.SetActive(slot.occupied);
            if (slot.liquidRenderer != null && slot.occupied)
            {
                ApplyColor(slot.liquidRenderer, slot.liquidColor, slot.liquidColor * 0.35f);
            }
            if (slot.ledRenderer != null)
            {
                Color baseCol = slot.ledOn ? slotLedReadyColor : slotLedOffColor;
                Color emisCol = slot.ledOn ? slotLedReadyColor * 2.2f : Color.black;
                ApplyColor(slot.ledRenderer, baseCol, emisCol);
            }
            if (slot.padRenderer != null)
            {
                Color padCol = slot.occupied ? slotPadOccupiedColor : slotPadEmptyColor;
                ApplyColor(slot.padRenderer, padCol, Color.black);
            }
        }

        private void ApplyColor(Renderer rend, Color baseColor, Color emissionColor)
        {
            if (rend == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            rend.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, baseColor);
            _mpb.SetColor(ColorId, baseColor);
            _mpb.SetColor(EmissionColorId, emissionColor);
            rend.SetPropertyBlock(_mpb);
        }
    }
}

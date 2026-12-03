using System;
using UnityEngine;

namespace TheDilution
{
    /// <summary>
    /// Manages the physical subsystems of The Dilution enclosure:
    /// - 6-Slot Smart Medicine Pickup Tray (LEDs + Vial occupancy)
    /// - Front Emergency Stop mushroom button animation
    /// - Upper-left Linear Actuator & Roof Interlock state
    /// - 3-Pump Mixing / Weighing Station liquid indicators
    /// </summary>
    public class TheDilutionMachineController : MonoBehaviour
    {
        [Serializable]
        public class TraySlotVisual
        {
            public int slotId;
            public Renderer ledRenderer;
            public GameObject vialObject;
            public Renderer padRenderer;
            [HideInInspector] public bool occupied;
            [HideInInspector] public bool ledOn;
            [HideInInspector] public string medicineName;
        }

        [Header("Core Subsystems")]
        public MyCobot280PiController robotArm;
        public TowerLightController towerLight;

        [Header("6-Slot Smart Medicine Pickup Tray (Slots 1..6)")]
        public TraySlotVisual[] traySlots = new TraySlotVisual[6];

        [Header("Front Emergency Stop Button")]
        public Transform eStopCapTransform;
        public float eStopReleasedLocalY = 0.032f;
        public float eStopPressedLocalY = 0.020f;

        [Header("Upper-Left Linear Actuator (Roof Interlock)")]
        public Transform linearActuatorRod;
        public Vector3 actuatorClosedLocalPos = new Vector3(0f, 0f, 0.06f);
        public Vector3 actuatorOpenLocalPos = new Vector3(0f, 0f, 0.14f);
        public Renderer interlockStatusLed;

        [Header("3-Pump Mixing Station Liquid Surfaces")]
        public Transform[] mixingCupLiquids = new Transform[3];

        [Header("Colors")]
        public Color slotLedOffColor = new Color(0.16f, 0.20f, 0.25f, 1f);
        public Color slotLedReadyColor = new Color(0.06f, 0.92f, 0.56f, 1f);
        public Color slotPadEmptyColor = new Color(0.14f, 0.24f, 0.42f, 1f);
        public Color slotPadOccupiedColor = new Color(0.07f, 0.48f, 0.36f, 1f);

        private bool _emergencyStopActive;
        private bool _roofInterlockOpen;
        private bool _isDispensing;
        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public bool IsEmergencyStopActive => _emergencyStopActive;
        public bool IsRoofInterlockOpen => _roofInterlockOpen;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            RefreshAllSlotVisuals();
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // Smooth E-Stop cap depression
            if (eStopCapTransform != null)
            {
                Vector3 pos = eStopCapTransform.localPosition;
                float targetY = _emergencyStopActive ? eStopPressedLocalY : eStopReleasedLocalY;
                pos.y = Mathf.Lerp(pos.y, targetY, 1f - Mathf.Exp(-14f * dt));
                eStopCapTransform.localPosition = pos;
            }

            // Smooth upper-left linear actuator rod motion for roof interlock
            if (linearActuatorRod != null)
            {
                Vector3 targetPos = _roofInterlockOpen ? actuatorOpenLocalPos : actuatorClosedLocalPos;
                linearActuatorRod.localPosition = Vector3.Lerp(
                    linearActuatorRod.localPosition,
                    targetPos,
                    1f - Mathf.Exp(-6f * dt)
                );
            }

            // Subtle liquid level ripple animation during PREPARING / dosing
            if (mixingCupLiquids != null && _isDispensing)
            {
                for (int i = 0; i < mixingCupLiquids.Length; i++)
                {
                    if (mixingCupLiquids[i] == null) continue;
                    Vector3 s = mixingCupLiquids[i].localScale;
                    float wave = 0.72f + 0.14f * Mathf.Sin(Time.time * 2.2f + i * 1.4f);
                    s.y = Mathf.Lerp(s.y, wave, 1f - Mathf.Exp(-4f * dt));
                    mixingCupLiquids[i].localScale = s;
                }
            }
        }

        public void SetEmergencyStop(bool active)
        {
            _emergencyStopActive = active;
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
            string st = string.IsNullOrEmpty(status) ? "IDLE" : status.ToUpperInvariant();
            _isDispensing = (st == "PREPARING");

            if (robotArm != null)
            {
                // Show vial inside adaptive gripper when gripping during PICKING/PLACING
                bool holding = (st == "PLACING") || (st == "PICKING" && gripperValue <= 65f);
                robotArm.SetHoldingVial(holding);
            }
        }

        public void UpdateSlot(int slotId, bool occupied, bool ledOn, string medicineName)
        {
            if (traySlots == null) return;
            for (int i = 0; i < traySlots.Length; i++)
            {
                var slot = traySlots[i];
                if (slot != null && slot.slotId == slotId)
                {
                    slot.occupied = occupied;
                    slot.ledOn = ledOn;
                    slot.medicineName = medicineName;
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
                if (traySlots[i] != null)
                {
                    ApplySlotVisual(traySlots[i]);
                }
            }
        }

        private void ApplySlotVisual(TraySlotVisual slot)
        {
            if (slot.vialObject != null)
            {
                slot.vialObject.SetActive(slot.occupied);
            }

            if (slot.ledRenderer != null)
            {
                Color baseCol = slot.ledOn ? slotLedReadyColor : slotLedOffColor;
                Color emisCol = slot.ledOn ? slotLedReadyColor * 2.5f : Color.black;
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

using System;
using System.Collections;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;

namespace TheDilution
{
    /// <summary>
    /// Bidirectional bridge between Unity 6.6 WebGL Digital Twin and the
    /// FastAPI/JS web dashboard (including full 4-Station Compounding State Machine sync).
    /// GameObject name MUST be "DigitalTwinBridge".
    /// </summary>
    public class DigitalTwinWebBridge : MonoBehaviour
    {
        [Header("Scene Controllers")]
        public MyCobot280PiController robotArm;
        public TowerLightController towerLight;
        public TheDilutionMachineController machine;
        public OrbitCameraController orbitCamera;
        public AutonomousDilutionController localSequencer;

        [Header("Editor Live Polling (Optional Preview)")]
        public bool pollLocalDashboardInEditor = true;
        public string localStatusUrl = "http://localhost:8000/api/status";
        public float editorPollIntervalSec = 0.20f;

        private float _lastTcpEmitTime;
        private Vector3 _lastTcpSent = new Vector3(9999f, 9999f, 9999f);

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void TheDilution_NotifyReady();

        [DllImport("__Internal")]
        private static extern void TheDilution_NotifyEvent(string eventType, string payload);
#endif

#pragma warning disable 0649
        [Serializable]
        private class TraySlotDto
        {
            public int id;
            public string status;
            public string medicine;
            public bool led;
        }

        [Serializable]
        private class PreparedSlotDto
        {
            public int id;
            public bool occupied;
            public string barcode;
            public string formula;
            public string patient_id;
            public float weight_g;
            public string color;
        }

        [Serializable]
        private class HatchDto
        {
            public bool occupied;
            public bool door_open;
            public string barcode;
            public string formula;
            public string patient_id;
            public float weight_g;
            public string color;
        }

        [Serializable]
        private class CompoundingDto
        {
            public string state;
            public string station;
            public string step_title;
            public string step_detail;
            public bool running;
            public bool paused;
            public int batch_counter;
            public bool staff_ready_for_pickup;
            public int empty_bottles_count = 24;
            public string active_route;
            public string bottle_location;
            public float bottle_fill;
            public string bottle_color;
            public bool bottle_labeled;
            public string bottle_barcode;
            public bool nest_clamped;
            public float carousel_angle_deg;
            public bool dispensing_stream;
            public string active_reagent_name;
            public float scale_weight_g;
            public float scale_target_g;
            public bool scale_verified;
            public bool orbital_mixing;
            public float mix_progress;
            public bool labeling_active;
            public float label_progress;
            public PreparedSlotDto[] prepared_slots;
            public HatchDto compartment_hatch;
        }

        [Serializable]
        private class DeliveryDto
        {
            public string status;
            public string current_step_text;
            public bool running;
        }

        [Serializable]
        private class DashboardStateDto
        {
            public bool connected;
            public bool simulation_mode;
            public float[] angles;
            public float gripper_value = 100f;
            public string roof_interlock = "CLOSED";
            public string tower_light = "auto";
            public bool estop_active;
            public TraySlotDto[] tray;
            public DeliveryDto delivery;
            public CompoundingDto compounding;
        }

        [Serializable]
        private class AnglesPayloadDto
        {
            public float[] angles;
        }
#pragma warning restore 0649

        private void Awake()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = false;
#endif
        }

        private void Start()
        {
            if (orbitCamera != null)
            {
                orbitCamera.OnInteractiveObjectClicked += Handle3DClick;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                TheDilution_NotifyReady();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[DigitalTwinWebBridge] JS ready notification skipped: " + ex.Message);
            }
#else
            if (pollLocalDashboardInEditor)
            {
                StartCoroutine(PollLocalDashboardRoutine());
            }
#endif
        }

        private void Update()
        {
            if (robotArm != null && Time.time - _lastTcpEmitTime >= 0.10f)
            {
                Vector3 tcp = robotArm.GetTcpPositionMm();
                if ((tcp - _lastTcpSent).sqrMagnitude > 0.25f)
                {
                    _lastTcpSent = tcp;
                    _lastTcpEmitTime = Time.time;
                    string payload = string.Format(
                        CultureInfo.InvariantCulture,
                        "{0:F1},{1:F1},{2:F1}",
                        tcp.x, tcp.y, tcp.z
                    );
                    DispatchJsEvent("tcp", payload);
                }
            }
        }

        private void OnDestroy()
        {
            if (orbitCamera != null)
            {
                orbitCamera.OnInteractiveObjectClicked -= Handle3DClick;
            }
        }

        private static Color ParseHex(string hex, Color fallback)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out Color parsed))
            {
                parsed.a = 0.86f;
                return parsed;
            }
            return fallback;
        }

        public void ApplyDashboardState(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return;

            try
            {
                var dto = JsonUtility.FromJson<DashboardStateDto>(json);
                if (dto == null)
                    return;

                if (localSequencer != null)
                {
                    localSequencer.externalDashboardOverride = true;
                }

                if (robotArm != null)
                {
                    if (dto.angles != null && dto.angles.Length >= 6)
                    {
                        robotArm.SetTargetAngles(dto.angles);
                    }
                    robotArm.SetGripperValue(dto.gripper_value);
                }

                bool roofOpen = string.Equals(dto.roof_interlock, "OPEN", StringComparison.OrdinalIgnoreCase);
                string deliveryStatus = dto.delivery != null ? dto.delivery.status : "IDLE";
                bool isRunning = (dto.delivery != null && dto.delivery.running) || (dto.compounding != null && dto.compounding.running);
                bool estop = dto.estop_active || string.Equals(deliveryStatus, "ERROR", StringComparison.OrdinalIgnoreCase);

                if (machine != null)
                {
                    machine.SetRoofInterlock(roofOpen);
                    machine.SetEmergencyStop(estop);

                    var c = dto.compounding;
                    if (c != null)
                    {
                        Color fluidCol = ParseHex(c.bottle_color, new Color(0.22f, 0.74f, 0.97f, 0.86f));
                        float labelExt = c.labeling_active ? Mathf.Sin(Mathf.Clamp01(c.label_progress) * Mathf.PI) : 0f;

                        machine.SetEmptyBottleCount(c.empty_bottles_count);
                        machine.SetActiveRoute(c.active_route);
                        machine.SetMicrodosingState(
                            c.carousel_angle_deg,
                            c.nest_clamped,
                            c.dispensing_stream,
                            fluidCol,
                            c.orbital_mixing,
                            c.labeling_active,
                            labelExt
                        );
                        machine.SetBottleState(c.bottle_location, c.bottle_fill, fluidCol, c.bottle_labeled);

                        string lcdTag = "TARE READY";
                        if (c.orbital_mixing) lcdTag = $"MIX {Mathf.RoundToInt(c.mix_progress * 100f)}%";
                        else if (c.labeling_active) lcdTag = "LABELING";
                        else if (c.dispensing_stream) lcdTag = "DOSING";
                        else if (c.scale_verified) lcdTag = "VERIFIED OK";
                        else if (c.nest_clamped) lcdTag = "CLAMPED";
                        machine.UpdateScaleLcd(c.scale_weight_g, c.scale_target_g > 0 ? c.scale_target_g : 15f, lcdTag);
                        machine.UpdateHepaBanner(c.step_title, c.step_detail);

                        if (c.prepared_slots != null)
                        {
                            for (int i = 0; i < c.prepared_slots.Length; i++)
                            {
                                var ps = c.prepared_slots[i];
                                if (ps == null) continue;
                                Color scol = ParseHex(ps.color, new Color(0.08f, 0.72f, 0.65f, 0.86f));
                                machine.UpdatePreparedSlot(ps.id, ps.occupied, ps.barcode, ps.formula, ps.weight_g, scol);
                            }
                        }

                        if (c.compartment_hatch != null)
                        {
                            Color hcol = ParseHex(c.compartment_hatch.color, new Color(0.08f, 0.72f, 0.65f, 0.86f));
                            machine.SetHatchState(c.compartment_hatch.occupied, c.compartment_hatch.door_open, hcol);
                        }
                    }
                    else if (dto.tray != null)
                    {
                        for (int i = 0; i < dto.tray.Length; i++)
                        {
                            var s = dto.tray[i];
                            if (s == null) continue;
                            bool occ = string.Equals(s.status, "READY", StringComparison.OrdinalIgnoreCase);
                            machine.UpdateSlot(s.id, occ, s.led, s.medicine);
                        }
                    }
                }

                if (towerLight != null)
                {
                    if (!string.IsNullOrEmpty(dto.tower_light))
                    {
                        towerLight.SetModeFromString(dto.tower_light);
                    }
                    towerLight.UpdateAutomaticState(
                        estop,
                        roofOpen,
                        isRunning,
                        deliveryStatus,
                        dto.connected || dto.simulation_mode
                    );
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[DigitalTwinWebBridge] Failed to parse dashboard state: " + ex.Message);
            }
        }

        public void SetJointAngles(string payload)
        {
            if (robotArm == null || string.IsNullOrWhiteSpace(payload))
                return;

            string trimmed = payload.Trim();
            if (trimmed.StartsWith("{"))
            {
                try
                {
                    var dto = JsonUtility.FromJson<AnglesPayloadDto>(trimmed);
                    if (dto != null && dto.angles != null && dto.angles.Length >= 6)
                        robotArm.SetTargetAngles(dto.angles);
                    return;
                }
                catch { }
            }

            trimmed = trimmed.Trim('[', ']');
            string[] parts = trimmed.Split(',');
            if (parts.Length >= 6)
            {
                float[] parsed = new float[6];
                for (int i = 0; i < 6; i++)
                {
                    float.TryParse(parts[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out parsed[i]);
                }
                robotArm.SetTargetAngles(parsed);
            }
        }

        public void SetGripper(string valueStr)
        {
            if (robotArm == null) return;
            if (float.TryParse(valueStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
            {
                robotArm.SetGripperValue(val);
            }
        }

        public void SetTowerLight(string modeStr)
        {
            if (towerLight != null) towerLight.SetModeFromString(modeStr);
        }

        public void SetRoofInterlock(string stateStr)
        {
            if (machine != null) machine.SetRoofInterlock(string.Equals(stateStr, "OPEN", StringComparison.OrdinalIgnoreCase));
        }

        public void SetEmergencyStop(string activeStr)
        {
            bool active = string.Equals(activeStr, "true", StringComparison.OrdinalIgnoreCase) || activeStr == "1";
            if (machine != null) machine.SetEmergencyStop(active);
            if (towerLight != null && active) towerLight.SetModeFromString("red_blink");
        }

        public void SetCameraPreset(string presetName)
        {
            if (orbitCamera != null) orbitCamera.SetPreset(presetName);
        }

        public void SetTheme(string themeName)
        {
            if (orbitCamera != null) orbitCamera.ApplyTheme(themeName);
        }

        private void Handle3DClick(string actionId)
        {
            if (string.IsNullOrEmpty(actionId))
                return;

            if (actionId == "estop")
            {
                if (machine != null) machine.SetEmergencyStop(true);
                if (towerLight != null) towerLight.SetModeFromString("red_blink");
                DispatchJsEvent("estop", "1");
            }
            else if (actionId.StartsWith("retrieve_slot:"))
            {
                string slotId = actionId.Substring("retrieve_slot:".Length);
                DispatchJsEvent("retrieve_slot", slotId);
            }
            else if (actionId.StartsWith("slot:"))
            {
                string slotId = actionId.Substring("slot:".Length);
                DispatchJsEvent("retrieve_slot", slotId);
            }
            else if (actionId == "collect_hatch")
            {
                DispatchJsEvent("collect_hatch", "1");
            }
            else if (actionId == "tower_cycle")
            {
                CycleTowerLightLocally();
                DispatchJsEvent("tower_light", towerLight != null ? towerLight.CurrentMode.ToString().ToLowerInvariant() : "auto");
            }
        }

        private void CycleTowerLightLocally()
        {
            if (towerLight == null) return;
            switch (towerLight.CurrentMode)
            {
                case TowerLightController.SignalMode.GreenSolid: towerLight.SetModeFromString("amber"); break;
                case TowerLightController.SignalMode.AmberSolid:
                case TowerLightController.SignalMode.AmberBlink: towerLight.SetModeFromString("red_blink"); break;
                case TowerLightController.SignalMode.RedSolid:
                case TowerLightController.SignalMode.RedBlink: towerLight.SetModeFromString("auto"); break;
                default: towerLight.SetModeFromString("green"); break;
            }
        }

        private void DispatchJsEvent(string eventType, string payload)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                TheDilution_NotifyEvent(eventType, payload ?? string.Empty);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[DigitalTwinWebBridge] JS event dispatch failed: " + ex.Message);
            }
#else
            if (eventType != "tcp")
                Debug.Log($"[DigitalTwinWebBridge] 3D Event -> {eventType}: {payload}");
#endif
        }

        private IEnumerator PollLocalDashboardRoutine()
        {
            var wait = new WaitForSeconds(editorPollIntervalSec);
            while (true)
            {
                using (UnityWebRequest req = UnityWebRequest.Get(localStatusUrl))
                {
                    req.timeout = 1;
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        ApplyDashboardState(req.downloadHandler.text);
                    }
                }
                yield return wait;
            }
        }
    }
}

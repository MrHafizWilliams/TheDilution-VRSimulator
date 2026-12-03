using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;

namespace TheDilution
{
    /// <summary>
    /// Bidirectional bridge between Unity 6.6 WebGL Digital Twin and the
    /// "Dashboard to Control" FastAPI/JS web dashboard.
    ///
    /// - In WebGL: receives real-time JSON state via unityInstance.SendMessage('DigitalTwinBridge', ...),
    ///   and sends 3D click events back to window.onUnityDigitalTwinEvent via TheDilutionBridge.jslib.
    /// - In Unity Editor Play Mode: optionally polls http://localhost:8000/api/status live so you
    ///   can preview the Digital Twin directly against the running dashboard before building WebGL!
    /// </summary>
    public class DigitalTwinWebBridge : MonoBehaviour
    {
        [Header("Scene Controllers")]
        public MyCobot280PiController robotArm;
        public TowerLightController towerLight;
        public TheDilutionMachineController machine;
        public OrbitCameraController orbitCamera;

        [Header("Editor Live Polling (Optional Preview)")]
        public bool pollLocalDashboardInEditor = true;
        public string localStatusUrl = "http://localhost:8000/api/status";
        public float editorPollIntervalSec = 0.25f;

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
            // CRITICAL: Allow Dashboard keyboard shortcuts (W/A/S/D, Space, Esc) & input fields to work!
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

        private void OnDestroy()
        {
            if (orbitCamera != null)
            {
                orbitCamera.OnInteractiveObjectClicked -= Handle3DClick;
            }
        }

        // =====================================================================
        // Methods called from Dashboard JavaScript via unityInstance.SendMessage
        // GameObject Name: "DigitalTwinBridge"
        // =====================================================================

        /// <summary>
        /// Receives full JSON snapshot from Dashboard /api/status.
        /// </summary>
        public void ApplyDashboardState(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return;

            try
            {
                var dto = JsonUtility.FromJson<DashboardStateDto>(json);
                if (dto == null)
                    return;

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
                bool isRunning = dto.delivery != null && dto.delivery.running;
                bool estop = dto.estop_active || string.Equals(deliveryStatus, "ERROR", StringComparison.OrdinalIgnoreCase);

                if (machine != null)
                {
                    machine.SetRoofInterlock(roofOpen);
                    machine.SetEmergencyStop(estop);
                    machine.SetDeliveryPhase(deliveryStatus, dto.gripper_value);

                    if (dto.tray != null)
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

        /// <summary>
        /// Fast joint-angle update from Dashboard sliders/keyboard jogs.
        /// Accepts either JSON '{"angles":[...]}' or CSV '0,0,0,0,0,-129'.
        /// </summary>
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
                    {
                        robotArm.SetTargetAngles(dto.angles);
                        return;
                    }
                }
                catch { }
            }

            string clean = trimmed.Trim('[', ']');
            string[] parts = clean.Split(',');
            if (parts.Length >= 6)
            {
                float[] parsed = new float[6];
                for (int i = 0; i < 6; i++)
                {
                    float.TryParse(parts[i].Trim(), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out parsed[i]);
                }
                robotArm.SetTargetAngles(parsed);
            }
        }

        public void SetGripper(string valueStr)
        {
            if (robotArm == null) return;
            if (float.TryParse(valueStr, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float val))
            {
                robotArm.SetGripperValue(val);
            }
        }

        public void SetTowerLight(string modeStr)
        {
            if (towerLight != null)
            {
                towerLight.SetModeFromString(modeStr);
            }
        }

        public void SetRoofInterlock(string stateStr)
        {
            if (machine != null)
            {
                bool open = string.Equals(stateStr, "OPEN", StringComparison.OrdinalIgnoreCase);
                machine.SetRoofInterlock(open);
            }
        }

        public void SetEmergencyStop(string activeStr)
        {
            bool active = string.Equals(activeStr, "true", StringComparison.OrdinalIgnoreCase) || activeStr == "1";
            if (machine != null) machine.SetEmergencyStop(active);
            if (towerLight != null && active) towerLight.SetModeFromString("red_blink");
        }

        public void SetCameraPreset(string presetName)
        {
            if (orbitCamera != null)
            {
                orbitCamera.SetPreset(presetName);
            }
        }

        public void SetTheme(string themeName)
        {
            if (orbitCamera != null)
            {
                orbitCamera.ApplyTheme(themeName);
            }
        }

        // =====================================================================
        // Unity 3D Click -> Dashboard JS Callback
        // =====================================================================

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
            else if (actionId.StartsWith("slot:"))
            {
                string slotId = actionId.Substring("slot:".Length);
                DispatchJsEvent("collect_slot", slotId);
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
                case TowerLightController.SignalMode.GreenSolid:
                    towerLight.SetModeFromString("amber");
                    break;
                case TowerLightController.SignalMode.AmberSolid:
                case TowerLightController.SignalMode.AmberBlink:
                    towerLight.SetModeFromString("red_blink");
                    break;
                case TowerLightController.SignalMode.RedSolid:
                case TowerLightController.SignalMode.RedBlink:
                    towerLight.SetModeFromString("auto");
                    break;
                default:
                    towerLight.SetModeFromString("green");
                    break;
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

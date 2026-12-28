using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
#endif

namespace TheDilution.VR
{
    /// <summary>
    /// Lightweight, zero-bloat Meta Quest / OpenXR VR player rig controller for Unity 6.6.
    /// Works identically over PC Meta Horizon Link (OpenXR) and Standalone Meta Quest APK:
    /// - 6-DOF Head & Left/Right Controller tracking via Unity InputSystem TrackedPoseDriver
    /// - Left Thumbstick: Smooth walking around the cleanroom & leaning into The Dilution chamber
    /// - Right Thumbstick L/R: 30° comfort snap-turn | U/D: Eye-height elevation (for seated/standing comfort)
    /// - A / X Button (or keyboard V): Toggle 1:1 Real Lab Scale <-> 2.4x Walkthrough Inspection Scale
    /// - B / Y Button (or keyboard R): Reset standing spot right in front of The Dilution machine
    /// - Right / Left Trigger: Laser-pointer click on E-Stop, Tower Light, and 6-Slot Tray
    /// </summary>
    public class MetaQuestVRRigController : MonoBehaviour
    {
        [Header("Rig References")]
        public Transform cameraOffset;
        public Camera vrCamera;
        public Transform leftHandAnchor;
        public Transform rightHandAnchor;
        public LineRenderer rightLaser;
        public LineRenderer leftLaser;
        public VRFirstPersonBodyController fullBodyAvatar;

        [Header("Scene Integrations")]
        public VRScaleSwitcher scaleSwitcher;
        public TheDilutionMachineController machineController;
        public TowerLightController towerLightController;
        public AutonomousDilutionController dilutionController;
        public VRJobAuthManager authManager;
        public VRClinicalAssistantController clinicalAssistant;
        public VRRemoteControlController remoteControl;

        [Header("Locomotion & Comfort")]
        public float walkSpeed = 1.65f;
        public float snapTurnAngle = 30f;
        public float heightAdjustSpeed = 0.75f;
        public float minHeightOffset = -0.55f;
        public float maxHeightOffset = 0.75f;
        public float desktopStandingEyeHeight = 1.55f;

        [Header("Cleanroom Walk Bounds (meters)")]
        public Vector2 boundsX = new Vector2(-6.1f, 6.1f);
        public Vector2 boundsZ = new Vector2(-6.1f, 3.1f);

        [Header("Default Spawn Pose")]
        public Vector3 defaultRigPosition = new Vector3(0f, 0f, -2.38f);
        public float defaultRigYawDeg = 0f;

        [Header("Laser Interaction")]
        public float laserMaxDistance = 5.0f;
        public Color laserIdleColor = new Color(0.22f, 0.74f, 0.97f, 0.85f);
        public Color laserHoverColor = new Color(0.06f, 0.92f, 0.56f, 1.0f);

        private float _heightOffset;
        private bool _snapTurnReady = true;
        private bool _prevScaleBtn;
        private bool _prevResetBtn;
        private bool _prevGripBtn;
        private bool _prevRightTrigger;
        private bool _prevLeftTrigger;
        private bool _xrDisplayActive;

        private readonly List<UnityEngine.XR.InputDevice> _leftDevices = new List<UnityEngine.XR.InputDevice>();
        private readonly List<UnityEngine.XR.InputDevice> _rightDevices = new List<UnityEngine.XR.InputDevice>();
        private readonly List<XRDisplaySubsystem> _displays = new List<XRDisplaySubsystem>();

        private void Awake()
        {
            ConfigureTrackingOrigin();
            ResetPosition();
        }

        private void Update()
        {
            UpdateXrDisplayState();
            RefreshControllerDevices();

            HandleVRMovementAndButtons();
            HandleDesktopFallbackControls();
            UpdateHandLasers();
        }

        private void ConfigureTrackingOrigin()
        {
            var subsystems = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(subsystems);
            for (int i = 0; i < subsystems.Count; i++)
            {
                subsystems[i].TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
            }
        }

        private void UpdateXrDisplayState()
        {
            _displays.Clear();
            SubsystemManager.GetSubsystems(_displays);
            bool running = false;
            for (int i = 0; i < _displays.Count; i++)
            {
                if (_displays[i].running)
                {
                    running = true;
                    break;
                }
            }
            _xrDisplayActive = running;

            if (cameraOffset != null)
            {
                // When testing in Unity Editor without a headset plugged in, elevate CameraOffset to standing eye height (1.55m)
                float baseY = _xrDisplayActive ? 0f : desktopStandingEyeHeight;
                float crouchDrop = fullBodyAvatar != null ? fullBodyAvatar.CurrentCrouchOffset : 0f;
                Vector3 lp = cameraOffset.localPosition;
                lp.y = Mathf.Max(0.45f, baseY + _heightOffset + crouchDrop);
                cameraOffset.localPosition = lp;
            }
            if (fullBodyAvatar != null)
            {
                fullBodyAvatar.isXrActive = _xrDisplayActive;
            }
        }

        private void RefreshControllerDevices()
        {
            InputDevices.GetDevicesAtXRNode(XRNode.LeftHand, _leftDevices);
            InputDevices.GetDevicesAtXRNode(XRNode.RightHand, _rightDevices);
        }

        private void HandleVRMovementAndButtons()
        {
            Vector2 leftStick = ReadAxis2D(_leftDevices, UnityEngine.XR.CommonUsages.primary2DAxis);
            Vector2 rightStick = ReadAxis2D(_rightDevices, UnityEngine.XR.CommonUsages.primary2DAxis);

            // 1. Left Stick -> Smooth Walk along headset horizontal plane
            if (leftStick.sqrMagnitude > 0.02f && vrCamera != null)
            {
                Vector3 fwd = vrCamera.transform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.001f) fwd = transform.forward;
                fwd.Normalize();

                Vector3 right = vrCamera.transform.right;
                right.y = 0f;
                right.Normalize();

                Vector3 move = (fwd * leftStick.y + right * leftStick.x) * (walkSpeed * Time.deltaTime);
                MoveClamped(move);
            }

            // 2. Right Stick X -> 30° Comfort Snap Turn
            if (Mathf.Abs(rightStick.x) > 0.65f)
            {
                if (_snapTurnReady)
                {
                    float dir = Mathf.Sign(rightStick.x);
                    RotateAroundHead(dir * snapTurnAngle);
                    _snapTurnReady = false;
                }
            }
            else if (Mathf.Abs(rightStick.x) < 0.25f)
            {
                _snapTurnReady = true;
            }

            // 3. Right Stick Y -> Gentle Eye-Height Adjust (great for seated Quest Link inspection!)
            if (Mathf.Abs(rightStick.y) > 0.35f)
            {
                _heightOffset = Mathf.Clamp(_heightOffset + rightStick.y * heightAdjustSpeed * Time.deltaTime, minHeightOffset, maxHeightOffset);
            }

            // 4. Primary Button (A on Right / X on Left) -> Toggle 1:1 Lab Scale <-> 2.4x Walkthrough Scale
            bool scaleBtn = ReadBool(_rightDevices, UnityEngine.XR.CommonUsages.primaryButton) ||
                            ReadBool(_leftDevices, UnityEngine.XR.CommonUsages.primaryButton);
            if (scaleBtn && !_prevScaleBtn)
            {
                ToggleScale();
            }
            _prevScaleBtn = scaleBtn;

            // 5. Secondary Button (B on Right / Y on Left) -> Reset Standing View
            bool resetBtn = ReadBool(_rightDevices, UnityEngine.XR.CommonUsages.secondaryButton) ||
                            ReadBool(_leftDevices, UnityEngine.XR.CommonUsages.secondaryButton);
            if (resetBtn && !_prevResetBtn)
            {
                ResetPosition();
            }
            _prevResetBtn = resetBtn;

            // 6. Grip Button -> Wireless Remote START / PAUSE toggle (requires Job ID login)
            bool gripBtn = ReadBool(_rightDevices, UnityEngine.XR.CommonUsages.gripButton) ||
                           ReadBool(_leftDevices, UnityEngine.XR.CommonUsages.gripButton);
            if (gripBtn && !_prevGripBtn)
            {
                TriggerRemoteStartPauseShortcut();
            }
            _prevGripBtn = gripBtn;

            // 7. Feed Full-Body VR Avatar finger curl & controllable Left/Right Leg triggers (L3 / R3 / Crouch)!
            if (fullBodyAvatar != null && _xrDisplayActive)
            {
                fullBodyAvatar.leftTrigger01  = ReadFloat(_leftDevices,  UnityEngine.XR.CommonUsages.trigger);
                fullBodyAvatar.rightTrigger01 = ReadFloat(_rightDevices, UnityEngine.XR.CommonUsages.trigger);
                fullBodyAvatar.leftGrip01     = ReadFloat(_leftDevices,  UnityEngine.XR.CommonUsages.grip);
                fullBodyAvatar.rightGrip01    = ReadFloat(_rightDevices, UnityEngine.XR.CommonUsages.grip);
                fullBodyAvatar.manualLeftLegRaise  = ReadBool(_leftDevices,  UnityEngine.XR.CommonUsages.primary2DAxisClick);
                fullBodyAvatar.manualRightLegRaise = ReadBool(_rightDevices, UnityEngine.XR.CommonUsages.primary2DAxisClick);
                fullBodyAvatar.isCrouching = _heightOffset < -0.18f;
            }
        }

        private void TriggerRemoteStartPauseShortcut()
        {
            if (authManager != null && !authManager.IsAuthenticated)
            {
                authManager.NotifyAuthRequired();
                return;
            }
            if (dilutionController == null) return;
            if (dilutionController.IsRunning)
            {
                remoteControl?.PulsePause();
                dilutionController.RemotePause();
            }
            else
            {
                remoteControl?.PulseStart();
                dilutionController.RemoteStartOrResume();
            }
        }

        private void HandleDesktopFallbackControls()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.vKey.wasPressedThisFrame)
            {
                ToggleScale();
            }
            if (kb.rKey.wasPressedThisFrame)
            {
                ResetPosition();
            }
            if (kb.spaceKey.wasPressedThisFrame)
            {
                TriggerRemoteStartPauseShortcut();
            }

            // Allow WASD walking, Q/E height & Mouse Click 3D interaction on PC without headset
            if (!_xrDisplayActive && vrCamera != null)
            {
                Vector3 fwd = vrCamera.transform.forward;
                fwd.y = 0f;
                fwd.Normalize();
                Vector3 right = vrCamera.transform.right;
                right.y = 0f;
                right.Normalize();

                Vector3 move = Vector3.zero;
                if (kb.wKey.isPressed) move += fwd;
                if (kb.sKey.isPressed) move -= fwd;
                if (kb.dKey.isPressed) move += right;
                if (kb.aKey.isPressed) move -= right;
                if (move.sqrMagnitude > 0.01f)
                {
                    MoveClamped(move.normalized * (walkSpeed * Time.deltaTime));
                }

                // Full-Body First-Person PC Limb Controls:
                //   Q / E = Raise & Reach Left / Right Arms | F = Toggle Hand Fist/Point
                //   Z / X = Step & Lift Left / Right Legs   | C = Toggle Knee-Bend Crouch
                //   T / G = Adjust Eye Height Up / Down
                if (fullBodyAvatar != null)
                {
                    fullBodyAvatar.manualLeftArmRaise  = kb.qKey.isPressed;
                    fullBodyAvatar.manualRightArmRaise = kb.eKey.isPressed;
                    fullBodyAvatar.manualLeftLegRaise  = kb.zKey.isPressed;
                    fullBodyAvatar.manualRightLegRaise = kb.xKey.isPressed;
                    if (kb.cKey.wasPressedThisFrame) fullBodyAvatar.isCrouching = !fullBodyAvatar.isCrouching;
                    if (kb.fKey.wasPressedThisFrame) fullBodyAvatar.desktopFistPose = !fullBodyAvatar.desktopFistPose;
                }

                if (kb.tKey.isPressed || kb.pageUpKey.isPressed)
                    _heightOffset = Mathf.Clamp(_heightOffset + heightAdjustSpeed * Time.deltaTime, minHeightOffset, maxHeightOffset);
                if (kb.gKey.isPressed || kb.pageDownKey.isPressed)
                    _heightOffset = Mathf.Clamp(_heightOffset - heightAdjustSpeed * Time.deltaTime, minHeightOffset, maxHeightOffset);

                if (kb.leftArrowKey.isPressed)
                    transform.Rotate(0f, -65f * Time.deltaTime, 0f, Space.World);
                if (kb.rightArrowKey.isPressed)
                    transform.Rotate(0f, 65f * Time.deltaTime, 0f, Space.World);
                if (kb.upArrowKey.isPressed || kb.downArrowKey.isPressed)
                {
                    float pitchDelta = (kb.downArrowKey.isPressed ? 1f : -1f) * 58f * Time.deltaTime;
                    Vector3 e = vrCamera.transform.localEulerAngles;
                    float pitch = e.x > 180f ? e.x - 360f : e.x;
                    pitch = Mathf.Clamp(pitch + pitchDelta, -82f, 82f);
                    vrCamera.transform.localEulerAngles = new Vector3(pitch, e.y, 0f);
                }

                // Mouse right-drag look-around (look down to -85° to see full torso & controllable legs!) & left-click reach!
                var mouse = Mouse.current;
                if (mouse != null)
                {
                    if (mouse.rightButton.isPressed)
                    {
                        Vector2 delta = mouse.delta.ReadValue();
                        transform.Rotate(0f, delta.x * 0.22f, 0f, Space.World);
                        Vector3 e = vrCamera.transform.localEulerAngles;
                        float pitch = e.x > 180f ? e.x - 360f : e.x;
                        pitch = Mathf.Clamp(pitch - delta.y * 0.22f, -85f, 80f);
                        vrCamera.transform.localEulerAngles = new Vector3(pitch, e.y, 0f);
                    }
                    if (mouse.leftButton.wasPressedThisFrame)
                    {
                        Ray ray = vrCamera.ScreenPointToRay(mouse.position.ReadValue());
                        if (Physics.Raycast(ray, out RaycastHit hit, 10f))
                        {
                            fullBodyAvatar?.TriggerDesktopRightHandReach(hit.point);
                            var interactable = hit.collider.GetComponentInParent<DigitalTwinInteractable>();
                            if (interactable != null && !string.IsNullOrEmpty(interactable.actionId))
                            {
                                HandleVRInteraction(interactable.actionId);
                            }
                        }
                    }
                }
            }
#endif
        }

        private void UpdateHandLasers()
        {
            bool rTrig = ReadBool(_rightDevices, UnityEngine.XR.CommonUsages.triggerButton);
            bool lTrig = ReadBool(_leftDevices, UnityEngine.XR.CommonUsages.triggerButton);

            UpdateSingleLaser(rightHandAnchor, rightLaser, rTrig && !_prevRightTrigger);
            UpdateSingleLaser(leftHandAnchor, leftLaser, lTrig && !_prevLeftTrigger);

            _prevRightTrigger = rTrig;
            _prevLeftTrigger = lTrig;
        }

        private void UpdateSingleLaser(Transform hand, LineRenderer lr, bool triggerJustPressed)
        {
            if (hand == null || lr == null)
                return;

            bool showLaser = _xrDisplayActive;
            lr.enabled = showLaser;
            if (!showLaser)
                return;

            Vector3 origin = hand.position;
            Vector3 dir = hand.forward;
            Vector3 endPos = origin + dir * laserMaxDistance;
            DigitalTwinInteractable hitTarget = null;

            if (Physics.Raycast(origin, dir, out RaycastHit hit, laserMaxDistance))
            {
                endPos = hit.point;
                hitTarget = hit.collider.GetComponentInParent<DigitalTwinInteractable>();
            }

            lr.SetPosition(0, origin);
            lr.SetPosition(1, endPos);
            Color col = hitTarget != null ? laserHoverColor : laserIdleColor;
            lr.startColor = col;
            lr.endColor = new Color(col.r, col.g, col.b, 0.25f);

            if (triggerJustPressed && hitTarget != null)
            {
                HandleVRInteraction(hitTarget.actionId);
            }
        }

        private void HandleVRInteraction(string actionId)
        {
            if (string.IsNullOrEmpty(actionId))
                return;

            // 1. Job ID Login / Register Terminal buttons are always clickable
            if (authManager != null && authManager.HandleTerminalAction(actionId))
            {
                machineController?.PlayMachineCue("click");
                return;
            }

            // 2. AI Clinical Assistant Holo-Console buttons are always clickable
            if (clinicalAssistant != null && clinicalAssistant.HandleAssistantAction(actionId))
            {
                return;
            }

            // 3. Require valid Job ID Login before operating The Dilution machine or remote!
            if (authManager != null && !authManager.IsAuthenticated)
            {
                authManager.NotifyAuthRequired();
                return;
            }

            if (actionId == "remote_start")
            {
                remoteControl?.PulseStart();
                dilutionController?.RemoteStartOrResume();
            }
            else if (actionId == "remote_pause")
            {
                remoteControl?.PulsePause();
                dilutionController?.RemotePause();
            }
            else if (actionId == "remote_reset")
            {
                remoteControl?.PulseReset();
                dilutionController?.RemoteResetToStandby();
            }
            else if (actionId == "estop")
            {
                remoteControl?.PulseEstop();
                if (machineController != null)
                {
                    bool next = !machineController.IsEmergencyStopActive;
                    machineController.SetEmergencyStop(next);
                    if (towerLightController != null)
                    {
                        towerLightController.SetModeFromString(next ? "red_blink" : "green");
                    }
                }
            }
            else if (actionId == "tower_cycle")
            {
                if (towerLightController != null)
                {
                    switch (towerLightController.CurrentMode)
                    {
                        case TowerLightController.SignalMode.GreenSolid:
                            towerLightController.SetModeFromString("amber_blink");
                            break;
                        case TowerLightController.SignalMode.AmberSolid:
                        case TowerLightController.SignalMode.AmberBlink:
                            towerLightController.SetModeFromString("red_blink");
                            break;
                        default:
                            towerLightController.SetModeFromString("green");
                            break;
                    }
                }
            }
            else if (actionId.StartsWith("retrieve_slot:") && dilutionController != null)
            {
                if (int.TryParse(actionId.Substring("retrieve_slot:".Length), out int slotId) && slotId >= 1 && slotId <= 4)
                {
                    dilutionController.RequestOnDemandPickup(slotId);
                }
            }
            else if (actionId == "collect_hatch" && dilutionController != null)
            {
                dilutionController.CollectFromHatch();
            }
            else if (actionId == "toggle_staff_ready" && dilutionController != null)
            {
                dilutionController.ToggleStaffReady();
            }
            else if (actionId.StartsWith("slot:") && dilutionController != null)
            {
                if (int.TryParse(actionId.Substring("slot:".Length), out int slotId) && slotId >= 1 && slotId <= 4)
                {
                    dilutionController.RequestOnDemandPickup(slotId);
                }
            }
            else if (actionId == "vr_scale_toggle")
            {
                ToggleScale();
            }
        }

        public void ToggleScale()
        {
            if (scaleSwitcher == null) return;
            scaleSwitcher.ToggleScaleMode();

            // Adjust player distance gracefully when switching between 1:1 grand hospital island and 1.55x walk-in scale
            if (scaleSwitcher.IsWalkthroughMode)
            {
                transform.position = new Vector3(0f, 0f, -3.25f);
            }
            else
            {
                transform.position = defaultRigPosition;
            }
            transform.rotation = Quaternion.Euler(0f, defaultRigYawDeg, 0f);
            _heightOffset = 0f;
        }

        public void ResetPosition()
        {
            bool large = scaleSwitcher != null && scaleSwitcher.IsWalkthroughMode;
            transform.position = large ? new Vector3(0f, 0f, -3.25f) : defaultRigPosition;
            transform.rotation = Quaternion.Euler(0f, defaultRigYawDeg, 0f);
            _heightOffset = 0f;
            if (fullBodyAvatar != null)
            {
                fullBodyAvatar.isCrouching = false;
                fullBodyAvatar.SnapFeetToStandingPose();
            }
            if (vrCamera != null && !_xrDisplayActive)
            {
                vrCamera.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            }
        }

        private void MoveClamped(Vector3 worldDelta)
        {
            Vector3 p = transform.position + worldDelta;
            p.x = Mathf.Clamp(p.x, boundsX.x, boundsX.y);
            p.z = Mathf.Clamp(p.z, boundsZ.x, boundsZ.y);
            p.y = 0f;
            transform.position = p;
        }

        private void RotateAroundHead(float angleDeg)
        {
            Vector3 pivot = vrCamera != null ? vrCamera.transform.position : transform.position;
            transform.RotateAround(pivot, Vector3.up, angleDeg);
        }

        private static Vector2 ReadAxis2D(List<UnityEngine.XR.InputDevice> devices, InputFeatureUsage<Vector2> usage)
        {
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i].TryGetFeatureValue(usage, out Vector2 val) && val.sqrMagnitude > 0.001f)
                    return val;
            }
            return Vector2.zero;
        }

        private static bool ReadBool(List<UnityEngine.XR.InputDevice> devices, InputFeatureUsage<bool> usage)
        {
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i].TryGetFeatureValue(usage, out bool val) && val)
                    return true;
            }
            return false;
        }

        private static float ReadFloat(List<UnityEngine.XR.InputDevice> devices, InputFeatureUsage<float> usage)
        {
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i].TryGetFeatureValue(usage, out float val) && val > 0.001f)
                    return val;
            }
            return 0f;
        }
    }
}

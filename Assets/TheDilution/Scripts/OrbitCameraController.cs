using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TheDilution
{
    /// <summary>
    /// Smooth cleanroom Digital Twin orbit/pan/zoom camera with presets for all 4 stations:
    /// ("iso", "top", "empty_tray", "microdosing", "prepared", "hatch", "robot", "front", "side", "reset").
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class OrbitCameraController : MonoBehaviour
    {
        [Header("Target & Bounds")]
        public Vector3 targetOffset = new Vector3(0f, 0.72f, 0.0f);
        public float distance = 4.65f;
        public float minDistance = 1.45f;
        public float maxDistance = 8.60f;
        public float yawDeg = -34f;
        public float pitchDeg = 27f;
        public float minPitchDeg = -2f;
        public float maxPitchDeg = 82f;

        [Header("Sensitivity & Damping")]
        public float orbitSensitivity = 0.28f;
        public float panSensitivity = 0.0014f;
        public float zoomSensitivity = 0.32f;
        public float smoothSpeed = 10f;

        [Header("Theme Backdrop")]
        public Color darkBackgroundColor = new Color(0.08f, 0.13f, 0.19f, 1f);
        public Color lightBackgroundColor = new Color(0.88f, 0.93f, 0.96f, 1f);
        public Renderer studioFloorRenderer;
        public Color darkFloorColor = new Color(0.86f, 0.90f, 0.93f, 1f);
        public Color lightFloorColor = new Color(0.98f, 0.99f, 1.0f, 1f);

        public event Action<string> OnInteractiveObjectClicked;

        private Camera _cam;
        private Vector3 _targetGoal;
        private Vector3 _currentTarget;
        private float _yawGoal;
        private float _pitchGoal;
        private float _distGoal;

        private bool _isDragging;
        private bool _isPanning;
        private float _dragAccumulatedPx;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _targetGoal = targetOffset;
            _currentTarget = targetOffset;
            _yawGoal = yawDeg;
            _pitchGoal = pitchDeg;
            _distGoal = distance;
            ApplyCameraTransformImmediate();
        }

        private void LateUpdate()
        {
            HandlePointerInput();

            float t = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
            yawDeg = Mathf.LerpAngle(yawDeg, _yawGoal, t);
            pitchDeg = Mathf.Lerp(pitchDeg, _pitchGoal, t);
            distance = Mathf.Lerp(distance, _distGoal, t);
            _currentTarget = Vector3.Lerp(_currentTarget, _targetGoal, t);

            ApplyCameraTransformImmediate();
        }

        public void SetPreset(string presetName)
        {
            if (string.IsNullOrWhiteSpace(presetName))
                presetName = "iso";

            // Grand 2.24m x 2.04m x 1.18m hospital workstation with MachineDisplayScale = 1.15f
            switch (presetName.Trim().ToLowerInvariant())
            {
                case "iso":
                case "reset":
                    _targetGoal = new Vector3(0f, 0.72f, 0.0f);
                    _yawGoal = -34f;
                    _pitchGoal = 27f;
                    _distGoal = 4.65f;
                    break;
                case "top":
                    _targetGoal = new Vector3(0f, 0.50f, 0.0f);
                    _yawGoal = 0f;
                    _pitchGoal = 80f;
                    _distGoal = 4.45f;
                    break;
                case "empty_tray":
                    _targetGoal = new Vector3(-0.74f, 0.44f, 0.68f);
                    _yawGoal = -36f;
                    _pitchGoal = 28f;
                    _distGoal = 2.40f;
                    break;
                case "microdosing":
                    _targetGoal = new Vector3(-0.62f, 0.44f, -0.42f);
                    _yawGoal = -28f;
                    _pitchGoal = 25f;
                    _distGoal = 2.35f;
                    break;
                case "prepared":
                case "tray":
                    _targetGoal = new Vector3(0.46f, 0.48f, 0.44f);
                    _yawGoal = -46f;
                    _pitchGoal = 22f;
                    _distGoal = 2.25f;
                    break;
                case "hatch":
                    _targetGoal = new Vector3(0.56f, 0.36f, -0.50f);
                    _yawGoal = 26f;
                    _pitchGoal = 23f;
                    _distGoal = 2.20f;
                    break;
                case "front":
                    _targetGoal = new Vector3(0f, 0.70f, 0.0f);
                    _yawGoal = 0f;
                    _pitchGoal = 16f;
                    _distGoal = 4.60f;
                    break;
                case "side":
                    _targetGoal = new Vector3(0f, 0.70f, 0.0f);
                    _yawGoal = 54f;
                    _pitchGoal = 22f;
                    _distGoal = 4.65f;
                    break;
                case "robot":
                    _targetGoal = new Vector3(0f, 0.76f, 0.0f);
                    _yawGoal = -22f;
                    _pitchGoal = 20f;
                    _distGoal = 2.45f;
                    break;
            }
        }

        public void ApplyTheme(string theme)
        {
            bool isLight = string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase);
            if (_cam != null)
            {
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = isLight ? lightBackgroundColor : darkBackgroundColor;
            }

            if (studioFloorRenderer != null)
            {
                var mpb = new MaterialPropertyBlock();
                studioFloorRenderer.GetPropertyBlock(mpb);
                Color col = isLight ? lightFloorColor : darkFloorColor;
                mpb.SetColor("_BaseColor", col);
                mpb.SetColor("_Color", col);
                studioFloorRenderer.SetPropertyBlock(mpb);
            }
        }

        private static bool IsInsideViewport(Vector2 pos)
        {
            return pos.x >= 0f && pos.x <= Screen.width && pos.y >= 0f && pos.y <= Screen.height;
        }

        private void ApplyCameraTransformImmediate()
        {
            Quaternion rot = Quaternion.Euler(pitchDeg, yawDeg, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -distance);
            transform.position = _currentTarget + offset;
            transform.LookAt(_currentTarget, Vector3.up);
        }

        private void HandlePointerInput()
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 pos = mouse.position.ReadValue();
                Vector2 delta = mouse.delta.ReadValue();
                float scrollY = mouse.scroll.ReadValue().y;
                bool inside = IsInsideViewport(pos);

                if (mouse.leftButton.wasPressedThisFrame && inside)
                {
                    _isDragging = true;
                    _dragAccumulatedPx = 0f;
                }
                if (mouse.leftButton.isPressed && _isDragging)
                {
                    _dragAccumulatedPx += delta.magnitude;
                    _yawGoal += delta.x * orbitSensitivity;
                    _pitchGoal = Mathf.Clamp(_pitchGoal - delta.y * orbitSensitivity, minPitchDeg, maxPitchDeg);
                }
                if (mouse.leftButton.wasReleasedThisFrame && _isDragging)
                {
                    _isDragging = false;
                    if (_dragAccumulatedPx < 8f && inside) TryRaycastClick(pos);
                }

                if ((mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame) && inside)
                    _isPanning = true;
                if (!(mouse.rightButton.isPressed || mouse.middleButton.isPressed))
                    _isPanning = false;
                if (_isPanning)
                {
                    _targetGoal -= (transform.right * delta.x + transform.up * delta.y) * panSensitivity * _distGoal;
                }

                if (inside && Mathf.Abs(scrollY) > 0.01f)
                {
                    _distGoal = Mathf.Clamp(_distGoal - Mathf.Sign(scrollY) * zoomSensitivity, minDistance, maxDistance);
                }
            }
#else
            Vector2 pos = Input.mousePosition;
            bool inside = IsInsideViewport(pos);
            if (Input.GetMouseButtonDown(0) && inside) { _isDragging = true; _dragAccumulatedPx = 0f; }
            if (Input.GetMouseButton(0) && _isDragging)
            {
                float dx = Input.GetAxis("Mouse X") * 15f;
                float dy = Input.GetAxis("Mouse Y") * 15f;
                _dragAccumulatedPx += Mathf.Abs(dx) + Mathf.Abs(dy);
                _yawGoal += dx * orbitSensitivity;
                _pitchGoal = Mathf.Clamp(_pitchGoal - dy * orbitSensitivity, minPitchDeg, maxPitchDeg);
            }
            if (Input.GetMouseButtonUp(0) && _isDragging)
            {
                _isDragging = false;
                if (_dragAccumulatedPx < 8f && inside) TryRaycastClick(pos);
            }
            if (inside)
            {
                float scroll = Input.mouseScrollDelta.y;
                if (Mathf.Abs(scroll) > 0.01f)
                    _distGoal = Mathf.Clamp(_distGoal - Mathf.Sign(scroll) * zoomSensitivity, minDistance, maxDistance);
            }
#endif
        }

        private void TryRaycastClick(Vector2 screenPos)
        {
            if (_cam == null) return;
            Ray ray = _cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 14f))
            {
                var interactable = hit.collider.GetComponentInParent<DigitalTwinInteractable>();
                if (interactable != null && !string.IsNullOrEmpty(interactable.actionId))
                {
                    OnInteractiveObjectClicked?.Invoke(interactable.actionId);
                }
            }
        }
    }
}

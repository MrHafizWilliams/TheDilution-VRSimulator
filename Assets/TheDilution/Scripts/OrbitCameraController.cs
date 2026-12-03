using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TheDilution
{
    /// <summary>
    /// Smooth cleanroom Digital Twin orbit/pan/zoom camera with preset views
    /// ("iso", "top", "front", "side", "robot", "tray"), Dark/Light theme backdrop,
    /// and 3D click interaction for Emergency Stop & Tray Slots.
    /// Uses Unity 6 New Input System (with legacy fallback).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class OrbitCameraController : MonoBehaviour
    {
        [Header("Target & Bounds")]
        public Vector3 targetOffset = new Vector3(0f, 0.96f, 0.14f);
        public float distance = 3.65f;
        public float minDistance = 1.20f;
        public float maxDistance = 6.00f;
        public float yawDeg = -28f;
        public float pitchDeg = 19f;
        public float minPitchDeg = -2f;
        public float maxPitchDeg = 78f;

        [Header("Sensitivity & Damping")]
        public float orbitSensitivity = 0.28f;
        public float panSensitivity = 0.0014f;
        public float zoomSensitivity = 0.28f;
        public float smoothSpeed = 10f;

        [Header("Theme Backdrop")]
        public Color darkBackgroundColor = new Color(0.07f, 0.12f, 0.18f, 1f);
        public Color lightBackgroundColor = new Color(0.86f, 0.92f, 0.95f, 1f);
        public Renderer studioFloorRenderer;
        public Color darkFloorColor = new Color(0.56f, 0.64f, 0.72f, 1f);
        public Color lightFloorColor = new Color(0.78f, 0.85f, 0.89f, 1f);

        public event Action<string> OnInteractiveObjectClicked;

        private Camera _cam;
        private Vector3 _targetGoal;
        private Vector3 _currentTarget;
        private float _yawGoal;
        private float _pitchGoal;
        private float _distGoal;

        private bool _isDragging;
        private Vector2 _dragStartPos;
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

            switch (presetName.Trim().ToLowerInvariant())
            {
                case "iso":
                case "reset":
                    _targetGoal = new Vector3(0f, 0.96f, 0.14f);
                    _yawGoal = -28f;
                    _pitchGoal = 19f;
                    _distGoal = 3.65f;
                    break;
                case "top":
                    _targetGoal = new Vector3(0f, 0.72f, 0.16f);
                    _yawGoal = 0f;
                    _pitchGoal = 76f;
                    _distGoal = 3.35f;
                    break;
                case "front":
                    _targetGoal = new Vector3(0f, 0.94f, 0.14f);
                    _yawGoal = 0f;
                    _pitchGoal = 10f;
                    _distGoal = 3.55f;
                    break;
                case "side":
                    _targetGoal = new Vector3(0f, 0.94f, 0.14f);
                    _yawGoal = 52f;
                    _pitchGoal = 16f;
                    _distGoal = 3.60f;
                    break;
                case "robot":
                    _targetGoal = new Vector3(-0.18f, 0.80f, 0.32f);
                    _yawGoal = -22f;
                    _pitchGoal = 16f;
                    _distGoal = 1.95f;
                    break;
                case "tray":
                    _targetGoal = new Vector3(-0.32f, 0.58f, -0.49f);
                    _yawGoal = 14f;
                    _pitchGoal = 36f;
                    _distGoal = 1.65f;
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

                if (mouse.leftButton.wasPressedThisFrame)
                {
                    _isDragging = true;
                    _dragStartPos = pos;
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
                    if (_dragAccumulatedPx < 8f)
                    {
                        TryRaycastClick(pos);
                    }
                }

                if (mouse.rightButton.isPressed || mouse.middleButton.isPressed)
                {
                    Vector3 right = transform.right;
                    Vector3 up = transform.up;
                    _targetGoal -= (right * delta.x + up * delta.y) * panSensitivity * _distGoal;
                }

                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    float scrollSign = Mathf.Sign(scrollY);
                    _distGoal = Mathf.Clamp(_distGoal - scrollSign * zoomSensitivity, minDistance, maxDistance);
                }
            }
#else
            if (Input.GetMouseButtonDown(0))
            {
                _isDragging = true;
                _dragStartPos = Input.mousePosition;
                _dragAccumulatedPx = 0f;
            }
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
                if (_dragAccumulatedPx < 8f)
                {
                    TryRaycastClick(Input.mousePosition);
                }
            }
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _distGoal = Mathf.Clamp(_distGoal - Mathf.Sign(scroll) * zoomSensitivity, minDistance, maxDistance);
            }
#endif
        }

        private void TryRaycastClick(Vector2 screenPos)
        {
            if (_cam == null) return;
            Ray ray = _cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 10f))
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

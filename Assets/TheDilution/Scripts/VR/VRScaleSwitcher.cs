using UnityEngine;

namespace TheDilution.VR
{
    /// <summary>
    /// Smoothly toggles The Dilution machine between:
    /// - 1:1 Real-World Lab Scale (sitting on top of the 0.88m stainless cleanroom workbench)
    /// - 2.4x Oversized Walkthrough Scale (lowered to floor level so you can inspect every link up close)
    /// Triggered via VR controller A/X button or keyboard 'V'.
    /// </summary>
    public class VRScaleSwitcher : MonoBehaviour
    {
        [Header("Targets")]
        public Transform machineRoot;
        public GameObject workbenchObject;
        public Light chamberInteriorLight;
        public Light towerHaloLight;

        [Header("1:1 Grand Hospital Isolator Scale")]
        public float labScale = 1.0f;
        public Vector3 labMachinePosition = new Vector3(0f, 0.66f, 0f);

        [Header("1.55x Walk-In Inspection Scale")]
        public float walkthroughScale = 1.55f;
        public Vector3 walkthroughMachinePosition = new Vector3(0f, 0.0f, 0.35f);

        [Header("Transition")]
        public float transitionSpeed = 6.5f;

        [SerializeField] private bool isWalkthroughMode;
        private float _baseChamberRange = 3.80f;
        private float _baseTowerRange = 1.65f;

        public bool IsWalkthroughMode => isWalkthroughMode;
        public float CurrentTargetScale => isWalkthroughMode ? walkthroughScale : labScale;

        private void Awake()
        {
            ApplyImmediate(isWalkthroughMode);
        }

        private void Update()
        {
            if (machineRoot == null)
                return;

            float targetScale = isWalkthroughMode ? walkthroughScale : labScale;
            Vector3 targetPos = isWalkthroughMode ? walkthroughMachinePosition : labMachinePosition;
            float t = 1f - Mathf.Exp(-transitionSpeed * Time.deltaTime);

            float currentScale = Mathf.Lerp(machineRoot.localScale.x, targetScale, t);
            machineRoot.localScale = Vector3.one * currentScale;
            machineRoot.position = Vector3.Lerp(machineRoot.position, targetPos, t);

            UpdateLightRanges(currentScale);
        }

        public void ToggleScaleMode()
        {
            SetWalkthroughMode(!isWalkthroughMode);
        }

        public void SetWalkthroughMode(bool walkthrough)
        {
            isWalkthroughMode = walkthrough;
            if (workbenchObject != null)
            {
                workbenchObject.SetActive(!walkthrough);
            }
            Debug.Log($"[TheDilution VR] Scale switched to: {(walkthrough ? "2.4x Walkthrough Scale" : "1:1 Real Lab Scale")}");
        }

        public void ApplyImmediate(bool walkthrough)
        {
            isWalkthroughMode = walkthrough;
            float s = walkthrough ? walkthroughScale : labScale;
            Vector3 p = walkthrough ? walkthroughMachinePosition : labMachinePosition;

            if (machineRoot != null)
            {
                machineRoot.localScale = Vector3.one * s;
                machineRoot.position = p;
            }
            if (workbenchObject != null)
            {
                workbenchObject.SetActive(!walkthrough);
            }
            UpdateLightRanges(s);
        }

        private void UpdateLightRanges(float scale)
        {
            if (chamberInteriorLight != null && machineRoot != null)
            {
                chamberInteriorLight.range = _baseChamberRange * scale;
                chamberInteriorLight.transform.position = machineRoot.TransformPoint(new Vector3(0f, 1.08f, 0.0f));
            }
            if (towerHaloLight != null)
            {
                towerHaloLight.range = _baseTowerRange * scale;
            }
        }
    }
}

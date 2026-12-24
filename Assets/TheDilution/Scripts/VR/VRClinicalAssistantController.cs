using UnityEngine;

namespace TheDilution.VR
{
    /// <summary>
    /// Controls the 3D Clinical Doctor Assistant in the VR Cleanroom (supports the imported
    /// BackRock Studios Lowpoly_Doctor humanoid prefab with Animator idle playback, plus
    /// procedural fallback) and updates the floating 3D guidance holo-board.
    /// </summary>
    public class VRClinicalAssistantController : MonoBehaviour
    {
        [Header("Imported Humanoid Character (BackRock Studios Lowpoly_Doctor)")]
        public Animator characterAnimator;
        public string assistantDisplayName = "DR. ASSISTANT";

        [Header("Optional Procedural Fallback Transforms")]
        public Transform upperBody;
        public Transform headTransform;
        public Transform rightArmTransform;

        [Header("Floating Guidance Board")]
        public TextMesh headerText;
        public TextMesh bodyText;

        [Header("Scene Links")]
        public VRJobAuthManager authManager;
        public AutonomousDilutionController dilutionController;
        public TheDilutionMachineController machineController;

        private Vector3 _upperBaseLocalPos;
        private int _tipIndex;
        private float _tipDisplayUntil;

        private static readonly string[,] ClinicalTips =
        {
            { "TIP 1/4 • MANUAL REMOTE", "Point & click green START on the\n3D Wireless Remote to run 1 batch." },
            { "TIP 2/4 • SCALE TOGGLE", "Press A / X on Quest (or V on PC)\nto switch 1:1 bench ↔ 2.4x scale." },
            { "TIP 3/4 • SAFETY E-STOP", "Click the red E-Stop button anytime\nto immediately halt robot motion." },
            { "TIP 4/4 • CLEANROOM LAB", "Explore the Biosafety Hood, Pharma\nFridge, Microscope & EHR station." }
        };

        private void Awake()
        {
            if (upperBody != null)
            {
                _upperBaseLocalPos = upperBody.localPosition;
            }
            if (characterAnimator != null)
            {
                characterAnimator.applyRootMotion = false;
                characterAnimator.SetFloat("Speed", 0f);
            }
        }

        private void Update()
        {
            float now = Time.time;
            bool running = dilutionController != null && dilutionController.IsRunning;

            // Keep imported Lowpoly_Doctor smoothly looping its Idle animation in place
            if (characterAnimator != null)
            {
                characterAnimator.SetFloat("Speed", 0f);
                characterAnimator.speed = running ? 1.15f : 0.92f;
            }

            // Procedural fallback animations (only used if primitive mannequin is active)
            if (upperBody != null)
            {
                Vector3 p = _upperBaseLocalPos;
                p.y += Mathf.Sin(now * 1.9f) * 0.006f;
                upperBody.localPosition = p;
            }

            // Subtle natural head attention toward operator or compounding machine
            if (headTransform != null)
            {
                float yaw = Mathf.Sin(now * 0.65f) * 8f + (running ? -14f : 4f);
                float pitch = Mathf.Sin(now * 1.1f) * 2.5f;
                headTransform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            }

            // Expressive right arm gesture toward remote / machine
            if (rightArmTransform != null)
            {
                float targetX = running
                    ? -44f + Mathf.Sin(now * 2.4f) * 5f
                    : -20f + Mathf.Sin(now * 1.2f) * 3f;
                Quaternion targetQ = Quaternion.Euler(targetX, 0f, -10f);
                rightArmTransform.localRotation = Quaternion.Slerp(rightArmTransform.localRotation, targetQ, 1f - Mathf.Exp(-6f * Time.deltaTime));
            }

            UpdateGuidanceBoard();
        }

        public void CycleTip()
        {
            _tipIndex = (_tipIndex % ClinicalTips.GetLength(0)) + 1;
            _tipDisplayUntil = Time.time + 8.0f;
            UpdateGuidanceBoard();
        }

        private void UpdateGuidanceBoard()
        {
            if (headerText == null || bodyText == null) return;

            if (Time.time < _tipDisplayUntil && _tipIndex > 0)
            {
                int idx = (_tipIndex - 1) % ClinicalTips.GetLength(0);
                headerText.text = ClinicalTips[idx, 0];
                bodyText.text = ClinicalTips[idx, 1];
                return;
            }

            string titlePrefix = string.IsNullOrWhiteSpace(assistantDisplayName) ? "DR. ASSISTANT" : assistantDisplayName;

            if (authManager != null && !authManager.IsAuthenticated)
            {
                headerText.text = $"{titlePrefix} • CLINICAL GUIDE";
                bodyText.text = "Welcome to The Dilution ISO-5 Lab!\nSign in with your Job ID first.";
                return;
            }

            if (machineController != null && machineController.IsEmergencyStopActive)
            {
                headerText.text = $"{titlePrefix} • SAFETY ALERT";
                bodyText.text = "Emergency Stop is active!\nClear E-Stop or click Remote HOME.";
                return;
            }

            if (dilutionController != null)
            {
                switch (dilutionController.CurrentState)
                {
                    case AutonomousDilutionController.RunState.Running:
                        headerText.text = $"{titlePrefix} • MONITORING";
                        bodyText.text = $"{dilutionController.CurrentStageTitle}\n{dilutionController.CurrentStageDetail}";
                        return;
                    case AutonomousDilutionController.RunState.Paused:
                        headerText.text = $"{titlePrefix} • CYCLE PAUSED";
                        bodyText.text = "Compounding held safely.\nClick Remote START to resume.";
                        return;
                    case AutonomousDilutionController.RunState.Completed:
                        headerText.text = $"{titlePrefix} • BATCH READY";
                        bodyText.text = $"Batch #{dilutionController.BatchCount} delivered to tray!\nPress Remote START for next batch.";
                        return;
                }
            }

            string opId = authManager != null ? authManager.CurrentJobId : "STAFF";
            headerText.text = $"{titlePrefix} • WELCOME {opId}";
            bodyText.text = "Machine is parked in STANDBY.\nClick green START on the 3D Remote.";
        }
    }
}

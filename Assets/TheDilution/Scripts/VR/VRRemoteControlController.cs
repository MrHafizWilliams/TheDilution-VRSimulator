using TMPro;
using UnityEngine;

namespace TheDilution.VR
{
    /// <summary>
    /// Controls the physical 3D Wireless Machine Remote Control for The Dilution.
    /// Keeps the machine strictly operator-triggered (Start / Pause / Home / E-Stop)
    /// and repositions cleanly onto a floor pedestal during 2.4x walkthrough inspection mode.
    /// </summary>
    public class VRRemoteControlController : MonoBehaviour
    {
        [Header("Scene Links")]
        public AutonomousDilutionController dilutionController;
        public TheDilutionMachineController machineController;
        public VRJobAuthManager authManager;
        public VRScaleSwitcher scaleSwitcher;

        [Header("3D Visual Parts")]
        public GameObject pedestalObject;
        public Transform startButtonMesh;
        public Transform pauseButtonMesh;
        public Transform resetButtonMesh;
        public Transform estopButtonMesh;
        public TextMesh oledText;
        public TMP_Text oledTmp;

        [Header("Docking Positions")]
        public Vector3 benchPosition = new Vector3(1.62f, 0.90f, -1.24f);
        public Vector3 walkthroughPosition = new Vector3(2.25f, 0.90f, -1.68f);

        private float _startRestY;
        private float _pauseRestY;
        private float _resetRestY;
        private float _estopRestY;

        private float _startPulse;
        private float _pausePulse;
        private float _resetPulse;
        private float _estopPulse;

        private void Awake()
        {
            if (startButtonMesh != null) _startRestY = startButtonMesh.localPosition.y;
            if (pauseButtonMesh != null) _pauseRestY = pauseButtonMesh.localPosition.y;
            if (resetButtonMesh != null) _resetRestY = resetButtonMesh.localPosition.y;
            if (estopButtonMesh != null) _estopRestY = estopButtonMesh.localPosition.y;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool walkthrough = scaleSwitcher != null && scaleSwitcher.IsWalkthroughMode;
            if (pedestalObject != null && pedestalObject.activeSelf != walkthrough)
            {
                pedestalObject.SetActive(walkthrough);
            }

            Vector3 targetPos = walkthrough ? walkthroughPosition : benchPosition;
            transform.position = Vector3.Lerp(transform.position, targetPos, 1f - Mathf.Exp(-7f * dt));

            AnimateButton(startButtonMesh, _startRestY, ref _startPulse, dt);
            AnimateButton(pauseButtonMesh, _pauseRestY, ref _pausePulse, dt);
            AnimateButton(resetButtonMesh, _resetRestY, ref _resetPulse, dt);
            AnimateButton(estopButtonMesh, _estopRestY, ref _estopPulse, dt);

            UpdateOledReadout();
        }

        public void PulseStart() => _startPulse = 0.24f;
        public void PulsePause() => _pausePulse = 0.24f;
        public void PulseReset() => _resetPulse = 0.24f;
        public void PulseEstop() => _estopPulse = 0.24f;

        private static void AnimateButton(Transform btn, float restY, ref float timer, float dt)
        {
            if (btn == null) return;
            if (timer > 0f) timer = Mathf.Max(0f, timer - dt);
            Vector3 p = btn.localPosition;
            float goalY = timer > 0f ? restY - 0.009f : restY;
            p.y = Mathf.Lerp(p.y, goalY, 1f - Mathf.Exp(-22f * dt));
            btn.localPosition = p;
        }

        private void UpdateOledReadout()
        {
            if (oledText == null && oledTmp == null) return;
            bool authed = authManager == null || authManager.IsAuthenticated;
            string op = authed && authManager != null ? authManager.CurrentJobId : "LOCKED";
            int batch = dilutionController != null ? dilutionController.BatchCount : 1;

            string stateLabel = "STANDBY";
            Color col = new Color(0.12f, 0.88f, 0.78f);

            if (!authed)
            {
                stateLabel = "LOGIN REQ";
                col = new Color(0.58f, 0.78f, 0.98f);
            }
            else if (machineController != null && machineController.IsEmergencyStopActive)
            {
                stateLabel = "E-STOP HALT";
                col = new Color(0.98f, 0.30f, 0.30f);
            }
            else if (dilutionController != null)
            {
                switch (dilutionController.CurrentState)
                {
                    case AutonomousDilutionController.RunState.Running:
                        stateLabel = "RUNNING...";
                        col = new Color(0.98f, 0.72f, 0.14f);
                        break;
                    case AutonomousDilutionController.RunState.Paused:
                        stateLabel = "PAUSED";
                        col = new Color(0.98f, 0.72f, 0.14f);
                        break;
                    case AutonomousDilutionController.RunState.Completed:
                        stateLabel = "BATCH DONE";
                        col = new Color(0.12f, 0.92f, 0.56f);
                        break;
                }
            }

            string readyTxt = (dilutionController != null && dilutionController.staffReadyForPickup) ? "READY->HATCH" : "STORE 1-4";
            string readout = $"THE DILUTION • {stateLabel}\nOP: {op} | B#{batch}\nPICKUP: {readyTxt}";
            if (oledTmp != null)
            {
                oledTmp.text = readout;
                oledTmp.color = col;
            }
            if (oledText != null)
            {
                oledText.text = readout;
                oledText.color = col;
            }
        }
    }
}

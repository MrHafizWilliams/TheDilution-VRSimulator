using UnityEngine;

namespace TheDilution
{
    /// <summary>
    /// Controls the upright industrial Red / Amber / Green signal Tower Light mounted on
    /// the upper-right exterior of The Dilution machine.
    /// Supports Automatic state mirroring (Ready/Running/Hazard) and manual dashboard overrides.
    /// </summary>
    public class TowerLightController : MonoBehaviour
    {
        public enum SignalMode
        {
            Auto,
            Off,
            GreenSolid,
            AmberSolid,
            AmberBlink,
            RedSolid,
            RedBlink,
            AllOn
        }

        [Header("Tower Light Segment Renderers")]
        public Renderer redSegmentRenderer;
        public Renderer amberSegmentRenderer;
        public Renderer greenSegmentRenderer;

        [Header("Optional Local Halo Light")]
        public Light statusHaloLight;

        [Header("Colors & Emission")]
        public Color redOffColor = new Color(0.32f, 0.05f, 0.05f, 1f);
        public Color redOnColor = new Color(1.0f, 0.14f, 0.12f, 1f);
        public Color amberOffColor = new Color(0.36f, 0.22f, 0.03f, 1f);
        public Color amberOnColor = new Color(1.0f, 0.66f, 0.05f, 1f);
        public Color greenOffColor = new Color(0.05f, 0.28f, 0.10f, 1f);
        public Color greenOnColor = new Color(0.10f, 0.95f, 0.35f, 1f);

        [Range(0.5f, 6f)] public float emissionIntensity = 2.6f;
        [Range(0.5f, 6f)] public float blinkFrequencyHz = 2.2f;

        [Header("Current State")]
        [SerializeField] private SignalMode currentMode = SignalMode.GreenSolid;
        [SerializeField] private bool manualOverride;

        private MaterialPropertyBlock _mpbRed;
        private MaterialPropertyBlock _mpbAmber;
        private MaterialPropertyBlock _mpbGreen;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public SignalMode CurrentMode => currentMode;
        public bool IsManualOverride => manualOverride;

        private void Awake()
        {
            _mpbRed = new MaterialPropertyBlock();
            _mpbAmber = new MaterialPropertyBlock();
            _mpbGreen = new MaterialPropertyBlock();

            EnableEmissionKeyword(redSegmentRenderer);
            EnableEmissionKeyword(amberSegmentRenderer);
            EnableEmissionKeyword(greenSegmentRenderer);
        }

        private void Update()
        {
            bool blinkPulse = Mathf.Sin(Time.time * Mathf.PI * 2f * blinkFrequencyHz) >= 0f;

            bool rOn = false;
            bool aOn = false;
            bool gOn = false;

            switch (currentMode)
            {
                case SignalMode.GreenSolid:
                    gOn = true;
                    break;
                case SignalMode.AmberSolid:
                    aOn = true;
                    break;
                case SignalMode.AmberBlink:
                    aOn = blinkPulse;
                    break;
                case SignalMode.RedSolid:
                    rOn = true;
                    break;
                case SignalMode.RedBlink:
                    rOn = blinkPulse;
                    break;
                case SignalMode.AllOn:
                    rOn = aOn = gOn = true;
                    break;
                case SignalMode.Off:
                default:
                    break;
            }

            ApplySegment(redSegmentRenderer, _mpbRed, rOn, redOffColor, redOnColor);
            ApplySegment(amberSegmentRenderer, _mpbAmber, aOn, amberOffColor, amberOnColor);
            ApplySegment(greenSegmentRenderer, _mpbGreen, gOn, greenOffColor, greenOnColor);

            if (statusHaloLight != null)
            {
                if (rOn)
                {
                    statusHaloLight.enabled = true;
                    statusHaloLight.color = redOnColor;
                    statusHaloLight.intensity = 1.6f;
                }
                else if (aOn)
                {
                    statusHaloLight.enabled = true;
                    statusHaloLight.color = amberOnColor;
                    statusHaloLight.intensity = 1.4f;
                }
                else if (gOn)
                {
                    statusHaloLight.enabled = true;
                    statusHaloLight.color = greenOnColor;
                    statusHaloLight.intensity = 1.2f;
                }
                else
                {
                    statusHaloLight.enabled = false;
                }
            }
        }

        /// <summary>
        /// Sets tower light mode from a dashboard string ("auto", "green", "amber", "amber_blink", "red", "red_blink", "off", "all").
        /// </summary>
        public void SetModeFromString(string modeStr)
        {
            if (string.IsNullOrWhiteSpace(modeStr))
                return;

            string key = modeStr.Trim().ToLowerInvariant();
            switch (key)
            {
                case "auto":
                    manualOverride = false;
                    break;
                case "off":
                    manualOverride = true;
                    currentMode = SignalMode.Off;
                    break;
                case "green":
                case "ready":
                case "idle":
                    manualOverride = true;
                    currentMode = SignalMode.GreenSolid;
                    break;
                case "amber":
                case "yellow":
                case "busy":
                    manualOverride = true;
                    currentMode = SignalMode.AmberSolid;
                    break;
                case "amber_blink":
                case "yellow_blink":
                case "running":
                    manualOverride = true;
                    currentMode = SignalMode.AmberBlink;
                    break;
                case "red":
                case "error":
                    manualOverride = true;
                    currentMode = SignalMode.RedSolid;
                    break;
                case "red_blink":
                case "estop":
                case "hazard":
                    manualOverride = true;
                    currentMode = SignalMode.RedBlink;
                    break;
                case "all":
                    manualOverride = true;
                    currentMode = SignalMode.AllOn;
                    break;
            }
        }

        /// <summary>
        /// Automatically computes the industrial Tower Light signal from machine state
        /// whenever manualOverride is disabled.
        /// </summary>
        public void UpdateAutomaticState(bool emergencyStop, bool roofInterlockOpen, bool isRunning, string deliveryStatus, bool isConnected)
        {
            if (manualOverride)
                return;

            string st = string.IsNullOrEmpty(deliveryStatus) ? "IDLE" : deliveryStatus.ToUpperInvariant();

            if (emergencyStop || roofInterlockOpen || st == "ERROR")
            {
                currentMode = SignalMode.RedBlink;
            }
            else if (isRunning || st == "PREPARING" || st == "PICKING" || st == "PLACING" || st == "SWEEPING")
            {
                currentMode = SignalMode.AmberBlink;
            }
            else if (!isConnected)
            {
                currentMode = SignalMode.AmberSolid;
            }
            else
            {
                currentMode = SignalMode.GreenSolid;
            }
        }

        private void ApplySegment(Renderer rend, MaterialPropertyBlock mpb, bool isOn, Color offCol, Color onCol)
        {
            if (rend == null)
                return;

            rend.GetPropertyBlock(mpb);
            Color baseCol = isOn ? onCol : offCol;
            Color emisCol = isOn ? onCol * emissionIntensity : Color.black;
            mpb.SetColor(BaseColorId, baseCol);
            mpb.SetColor(ColorId, baseCol);
            mpb.SetColor(EmissionColorId, emisCol);
            rend.SetPropertyBlock(mpb);
        }

        private static void EnableEmissionKeyword(Renderer rend)
        {
            if (rend != null && rend.sharedMaterial != null)
            {
                rend.sharedMaterial.EnableKeyword("_EMISSION");
            }
        }
    }
}

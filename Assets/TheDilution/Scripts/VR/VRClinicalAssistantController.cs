using System;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System.Diagnostics;
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using TMPro;
using UnityEngine;

namespace TheDilution.VR
{
    /// <summary>
    /// Flagship AI Clinical Pharmacist / Doctor Assistant for TheDilution VR Simulator:
    /// - Drives imported Humanoid character (CityPeople Doctor_Male_B) with MoCap Central talking
    ///   & natural idle Animator states + OnAnimatorIK head/eye tracking toward user or active station
    /// - Drives eye-level interactive glassmorphic VR Holo-Console with animated voice equalizer,
    ///   4-station live pipeline indicators, 5-stop Guided Tour (with station highlight rings),
    ///   context-aware Live Step Explainer, Clinical Q&A, USP <797> Compliance, & Voice/SFX cues
    /// </summary>
    public class VRClinicalAssistantController : MonoBehaviour
    {
        public enum AssistantMode
        {
            LiveMonitor,
            GuidedTour,
            ClinicalQA,
            SafetyProtocol,
            StepExplanation
        }

        [Header("Humanoid Character & IK")]
        public Animator characterAnimator;
        public VRDoctorIKRelay ikRelay;
        public string assistantDisplayName = "DR. AINA • AI PHARMACIST";
        public Transform playerHeadTarget;

        [Header("Optional Procedural Fallback Transforms")]
        public Transform upperBody;
        public Transform headTransform;
        public Transform rightArmTransform;

        [Header("Eye-Level Interactive Holo-Console")]
        public Transform holoConsoleRoot;
        public TextMesh headerText;
        public TextMesh statusBadgeText;
        public TextMesh bodyText;
        public TextMesh footerHintText;
        public TextMesh voiceToggleLabel;
        public TMP_Text headerTmp;
        public TMP_Text statusBadgeTmp;
        public TMP_Text bodyTmp;
        public TMP_Text footerHintTmp;
        public TMP_Text voiceToggleTmp;
        public Renderer[] stationPillRenderers = new Renderer[4];
        public Transform[] equalizerBars = new Transform[7];
        public Renderer floorPresenceRing;

        [Header("Spatial Audio & Voice Feedback")]
        public AudioSource voiceAudioSource;
        public AudioClip sfxSpeakChime;
        public AudioClip sfxClick;
        public AudioClip sfxAlert;
        public AudioClip sfxPanelWhoosh;
        public bool voiceAudioEnabled = true;
        [Tooltip("Optional non-blocking Windows SAPI speech synthesis when previewing on Windows PC / Quest Link.")]
        public bool enableDesktopSpeechSynthesis = true;

        [Header("Scene Links")]
        public VRJobAuthManager authManager;
        public AutonomousDilutionController dilutionController;
        public TheDilutionMachineController machineController;

        private static readonly int AnimIsTalkingHash = Animator.StringToHash("IsTalking");
        private static readonly int AnimIsInspectingHash = Animator.StringToHash("IsInspecting");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private AssistantMode _mode = AssistantMode.LiveMonitor;
        private int _tourStep = -1; // 0=Center, 1=EmptyTray, 2=Microdosing, 3=Prepared, 4=Compartment
        private int _qaIndex = -1;
        private float _modeRevertTime = -1f;
        private float _speakingUntil = 0f;
        private string _lastAutoAnnouncedStage = "";
        private bool _lastAuthState;
        private bool _lastEstopState;

        private Vector3 _consoleBaseLocalPos;
        private Quaternion _baseRootRotation;
        private Vector3 _upperBaseLocalPos;
        private MaterialPropertyBlock _mpb;

        private static readonly (int stationIdx, string badge, string title, string detail, string spoken)[] TourStops =
        {
            (0, "TOUR 1/5 • CENTER", "CENTRAL 6-AXIS ROBOTIC ARM",
             "myCobot 280 Pi + 6-Linkage Gripper mounted at\nexact center with balanced radial reach to all\n4 cardinal compounding stations.",
             "Welcome to The Dilution tour. At the center is our 6-axis robotic arm with balanced reach to all four cardinal stations."),

            (1, "TOUR 2/5 • TOP CENTER", "01 EMPTY TRAY AREA (TOP CENTER)",
             "Dual stainless wire racks hold 24 sterile empty\ndosing bottles. The staging pedestal feeds each\nbottle directly to the robot gripper.",
             "At the top center is Station One, the Empty Tray Area, holding twenty-four sterile dosing bottles ready for pickup."),

            (2, "TOUR 3/5 • LEFT CENTER", "02 MICRODOSING & MIXING (LEFT)",
             "8-Canister Rotary Carousel dispenses M1-M4 & D1-D4\nover a 0.01g Load Cell Scale, Orbital Mixer, and\nInline Barcode Labeler with zero manual touch.",
             "On the left center is Station Two, the Microdosing and Mixing Station, featuring an eight-canister carousel, precision scale, orbital mixer, and inline barcode labeler."),

            (3, "TOUR 4/5 • RIGHT CENTER", "03 PREPARED BOTTLE AREA (RIGHT)",
             "2x2 Labeled Storage Grid (Slots 1-4) holds ready\nmedicine when staff are busy. Click any lit slot\nfor automatic On-Demand Pickup transfer.",
             "On the right center is Station Three, the four-slot Prepared Bottle Area, which stores labeled medicine until staff request on-demand pickup."),

            (4, "TOUR 5/5 • BOTTOM CENTER", "04 COMPARTMENT HATCH (BOTTOM)",
             "Flush front Transparent Pickup Hatch lets nurses\nand doctors retrieve compounded doses safely.\nTap the hatch or keypad to swing open the door.",
             "Finally, at the bottom center is Station Four, the Transparent Pickup Hatch, allowing medical staff to safely collect finished medication."),
        };

        private static readonly (string q, string a, string spoken)[] ClinicalQAs =
        {
            ("Q1: HOW ACCURATE IS MICRODOSING?",
             "Each reagent canister dispenses over a real-time\nLoad Cell Scale tared to 0.00g. Target 15.00g is\ngravimetrically verified before mixing starts.",
             "Microdosing is gravimetrically verified on a precision load cell scale tared to zero before each batch."),

            ("Q2: WHY USE AN ORBITAL MIXER?",
             "Integrated orbital shaking homogenizes viscous\nantibiotics and saline evenly inside the clamped\nvial without foam or cross-contamination.",
             "The integrated orbital mixer blends solutions evenly inside the sealed bottle without foaming or contamination."),

            ("Q3: STORAGE VS DIRECT PICKUP?",
             "Toggle STAFF READY on the 3D Remote: ON routes\nbottles straight to Station 04 Hatch; OFF stores\nthem in Station 03 Slots 1-4 until requested.",
             "When Staff Ready is enabled, finished bottles go straight to the bottom pickup hatch. Otherwise they are stored in slots one through four."),

            ("Q4: HOW DOES ON-DEMAND PICKUP WORK?",
             "Point your VR laser at any amber-lit slot (1-4)\nin Station 03 and pull Trigger. The robot picks\nthe matching bottle and delivers it to the Hatch.",
             "Point at any occupied slot in the Prepared Bottle Area and pull trigger to deliver that bottle to the front pickup hatch."),

            ("Q5: HOW IS ISO-5 STERILITY MAINTAINED?",
             "Overhead HEPA laminar hood maintains 0.45 m/s\ndownflow & +18 Pa positive pressure. Sealed glass\nisolator prevents airborne particulate entry.",
             "An overhead HEPA laminar flow hood maintains positive pressure inside the sealed glass isolator to meet ISO Class Five standards."),

            ("Q6: WHAT IF AN EMERGENCY OCCURS?",
             "Click the red E-Stop mushroom on the front-left\nrail or Wireless Remote STOP. All joints, valves,\nand mixer halt instantly with Red Tower Light.",
             "Pressing Emergency Stop immediately halts all robot motion, microdosing valves, and mixing while activating the red tower alarm."),
        };

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _baseRootRotation = transform.rotation;
            if (upperBody != null) _upperBaseLocalPos = upperBody.localPosition;
            if (holoConsoleRoot != null) _consoleBaseLocalPos = holoConsoleRoot.localPosition;

            if (characterAnimator != null)
            {
                characterAnimator.applyRootMotion = false;
                if (ikRelay == null)
                {
                    ikRelay = characterAnimator.GetComponent<VRDoctorIKRelay>();
                }
            }
            UpdateVoiceButtonLabel();
        }

        private void Start()
        {
            if (playerHeadTarget == null && Camera.main != null)
            {
                playerHeadTarget = Camera.main.transform;
            }
            _lastAuthState = authManager != null && authManager.IsAuthenticated;
            _lastEstopState = machineController != null && machineController.IsEmergencyStopActive;
            _speakingUntil = Time.time + 4.5f;
            RefreshHoloConsole();
        }

        private void Update()
        {
            if (playerHeadTarget == null && Camera.main != null)
            {
                playerHeadTarget = Camera.main.transform;
            }

            DetectStateChanges();

            // Auto-return timed Q&A / protocol panels back to Live Monitor so operator always sees live telemetry
            if (_mode != AssistantMode.LiveMonitor && _mode != AssistantMode.GuidedTour && _modeRevertTime > 0f && Time.time >= _modeRevertTime)
            {
                _mode = AssistantMode.LiveMonitor;
                _modeRevertTime = -1f;
                machineController?.SetGuidedTourHighlight(-1);
            }

            UpdateCharacterPoseAndIK();
            UpdateHoloConsoleMotionAndVisuals();
            RefreshHoloConsole();
        }

        private void DetectStateChanges()
        {
            bool authed = authManager != null && authManager.IsAuthenticated;
            if (authed && !_lastAuthState)
            {
                _speakingUntil = Time.time + 4.5f;
                PlayAssistantSfx(sfxSpeakChime, 0.55f);
                SpeakOptional($"Welcome {authManager.CurrentJobId}. Workstation unlocked and ready for compounding.");
            }
            _lastAuthState = authed;

            bool estop = machineController != null && machineController.IsEmergencyStopActive;
            if (estop && !_lastEstopState)
            {
                _mode = AssistantMode.LiveMonitor;
                _tourStep = -1;
                machineController?.SetGuidedTourHighlight(-1);
                _speakingUntil = Time.time + 5.0f;
                PlayAssistantSfx(sfxAlert, 0.72f);
                SpeakOptional("Safety alert. Emergency stop activated. All robotic motion halted.");
            }
            _lastEstopState = estop;

            if (dilutionController != null && dilutionController.IsRunning)
            {
                string st = dilutionController.CurrentStageTitle ?? "";
                if (!string.Equals(st, _lastAutoAnnouncedStage, StringComparison.Ordinal))
                {
                    _lastAutoAnnouncedStage = st;
                    _speakingUntil = Time.time + 3.2f;
                }
            }
        }

        private void UpdateCharacterPoseAndIK()
        {
            float now = Time.time;
            float dt = Time.deltaTime;
            bool running = dilutionController != null && dilutionController.IsRunning;
            bool speaking = now < _speakingUntil || _mode == AssistantMode.GuidedTour;

            // Determine where the AI Doctor should look & gesture!
            int focusStation = GetCurrentFocusStation();
            Vector3 userPos = playerHeadTarget != null
                ? playerHeadTarget.position
                : (transform.position + transform.forward * 2.4f + Vector3.up * 1.55f);

            bool lookAtMachine = (_mode == AssistantMode.GuidedTour && _tourStep >= 0) || (running && _mode == AssistantMode.LiveMonitor);
            Vector3 lookTarget = lookAtMachine && machineController != null
                ? machineController.GetStationWorldPosition(focusStation)
                : userPos;

            // Gentle root body turn (clamped ±24° from base orientation) toward who/what the doctor is addressing
            Vector3 toTarget = lookTarget - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.04f)
            {
                Quaternion desired = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
                float deltaYaw = Mathf.DeltaAngle(_baseRootRotation.eulerAngles.y, desired.eulerAngles.y);
                float clampedYaw = _baseRootRotation.eulerAngles.y + Mathf.Clamp(deltaYaw, -24f, 24f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, clampedYaw, 0f), 1f - Mathf.Exp(-3.5f * dt));
            }

            // Drive Humanoid Animator states (Idle / Inspecting / MoCap Talking)
            if (characterAnimator != null)
            {
                SetAnimatorBoolSafe(characterAnimator, AnimIsTalkingHash, speaking);
                SetAnimatorBoolSafe(characterAnimator, AnimIsInspectingHash, running && !speaking);
                characterAnimator.speed = speaking ? 1.0f : (running ? 1.05f : 0.92f);
            }

            // Drive OnAnimatorIK look-at & subtle pointing gesture
            if (ikRelay != null)
            {
                ikRelay.targetLookPosition = lookTarget;
                ikRelay.targetLookWeight = 0.88f;
                ikRelay.targetRightHandPoint = lookAtMachine ? lookTarget : Vector3.zero;
                ikRelay.targetGestureWeight = (_mode == AssistantMode.GuidedTour && _tourStep >= 0) ? 0.85f : (running ? 0.30f : 0f);
            }

            // Procedural fallback animations (only if fallback mannequin is used)
            if (upperBody != null)
            {
                Vector3 p = _upperBaseLocalPos;
                p.y += Mathf.Sin(now * 1.9f) * 0.006f;
                upperBody.localPosition = p;
            }
            if (headTransform != null)
            {
                float yaw = Mathf.Sin(now * 0.65f) * 8f + (running ? -14f : 4f);
                headTransform.localRotation = Quaternion.Euler(Mathf.Sin(now * 1.1f) * 2.5f, yaw, 0f);
            }
            if (rightArmTransform != null)
            {
                float targetX = speaking ? -42f + Mathf.Sin(now * 3.0f) * 7f : -18f + Mathf.Sin(now * 1.2f) * 3f;
                rightArmTransform.localRotation = Quaternion.Slerp(rightArmTransform.localRotation, Quaternion.Euler(targetX, 0f, -10f), 1f - Mathf.Exp(-6f * dt));
            }
        }

        private void UpdateHoloConsoleMotionAndVisuals()
        {
            float now = Time.time;
            float dt = Time.deltaTime;
            bool speaking = now < _speakingUntil || _mode == AssistantMode.GuidedTour;

            // Gentle ergonomic hover + soft facing angle toward the VR player
            if (holoConsoleRoot != null)
            {
                Vector3 lp = _consoleBaseLocalPos;
                lp.y += Mathf.Sin(now * 1.6f) * 0.010f;
                holoConsoleRoot.localPosition = lp;

                if (playerHeadTarget != null)
                {
                    Vector3 toPlayer = holoConsoleRoot.position - playerHeadTarget.position;
                    toPlayer.y = 0f;
                    if (toPlayer.sqrMagnitude > 0.16f)
                    {
                        Quaternion facePlayer = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                        holoConsoleRoot.rotation = Quaternion.Slerp(holoConsoleRoot.rotation, facePlayer, 1f - Mathf.Exp(-3.0f * dt));
                    }
                }
            }

            // Animate 7-bar AI Voice Equalizer Waveform
            if (equalizerBars != null)
            {
                for (int i = 0; i < equalizerBars.Length; i++)
                {
                    var bar = equalizerBars[i];
                    if (bar == null) continue;
                    float wave = speaking
                        ? 0.25f + 0.75f * Mathf.Abs(Mathf.Sin(now * (6.5f + i * 1.15f) + i * 0.9f))
                        : 0.16f + 0.14f * Mathf.Sin(now * 2.2f + i * 0.7f);
                    Vector3 s = bar.localScale;
                    s.y = Mathf.Lerp(s.y, 0.008f + wave * 0.036f, 1f - Mathf.Exp(-16f * dt));
                    bar.localScale = s;
                }
            }

            // Update 4-Station Pipeline Pill Indicators on Holo-Console
            int activeStation = GetCurrentFocusStation();
            if (stationPillRenderers != null)
            {
                for (int i = 0; i < stationPillRenderers.Length; i++)
                {
                    var r = stationPillRenderers[i];
                    if (r == null) continue;
                    bool lit = (activeStation == i + 1);
                    Color baseC = lit ? new Color(0.08f, 0.84f, 0.76f) : new Color(0.11f, 0.18f, 0.28f);
                    Color emisC = lit ? baseC * (1.1f + 0.35f * Mathf.Sin(now * 5f)) : Color.black;
                    ApplyColor(r, baseC, emisC);
                }
            }

            // Subtle breathing pulse on Doctor's floor presence ring
            if (floorPresenceRing != null)
            {
                float p = speaking ? (1.1f + 0.45f * Mathf.Sin(now * 5.2f)) : (0.55f + 0.15f * Mathf.Sin(now * 2.0f));
                Color ringC = (machineController != null && machineController.IsEmergencyStopActive)
                    ? new Color(0.92f, 0.18f, 0.18f)
                    : new Color(0.08f, 0.78f, 0.86f);
                ApplyColor(floorPresenceRing, ringC, ringC * p);
            }
        }

        private int GetCurrentFocusStation()
        {
            if (_mode == AssistantMode.GuidedTour && _tourStep >= 0 && _tourStep < TourStops.Length)
                return TourStops[_tourStep].stationIdx;
            if (dilutionController != null)
                return dilutionController.CurrentActiveStation;
            return 0;
        }

        // =====================================================================
        // Interactive VR Laser-Click Command Router
        // =====================================================================
        public bool HandleAssistantAction(string actionId)
        {
            if (string.IsNullOrEmpty(actionId)) return false;

            if (actionId == "assistant_guide" || actionId == "assistant:tour")
            {
                AdvanceGuidedTour();
                return true;
            }
            if (actionId == "assistant:explain")
            {
                ExplainCurrentStep();
                return true;
            }
            if (actionId == "assistant:qa")
            {
                CycleClinicalQA();
                return true;
            }
            if (actionId == "assistant:usp")
            {
                ShowSafetyProtocol();
                return true;
            }
            if (actionId == "assistant:voice")
            {
                ToggleVoiceAudio();
                return true;
            }
            if (actionId == "assistant:start_pause")
            {
                TriggerAssistedBatchControl();
                return true;
            }
            return false;
        }

        public void CycleTip()
        {
            AdvanceGuidedTour();
        }

        public void AdvanceGuidedTour()
        {
            _mode = AssistantMode.GuidedTour;
            _tourStep++;
            if (_tourStep >= TourStops.Length)
            {
                _tourStep = -1;
                _mode = AssistantMode.LiveMonitor;
                machineController?.SetGuidedTourHighlight(-1);
                _speakingUntil = Time.time + 3.5f;
                PlayAssistantSfx(sfxPanelWhoosh ?? sfxClick, 0.55f);
                SpeakOptional("Guided tour complete. Returning to live clinical monitoring.");
            }
            else
            {
                var stop = TourStops[_tourStep];
                machineController?.SetGuidedTourHighlight(stop.stationIdx);
                _speakingUntil = Time.time + 7.5f;
                PlayAssistantSfx(sfxSpeakChime ?? sfxClick, 0.62f);
                SpeakOptional(stop.spoken);
            }
            RefreshHoloConsole();
        }

        public void ExplainCurrentStep()
        {
            _tourStep = -1;
            machineController?.SetGuidedTourHighlight(-1);
            _mode = AssistantMode.StepExplanation;
            _modeRevertTime = Time.time + 11.0f;
            _speakingUntil = Time.time + 6.0f;
            PlayAssistantSfx(sfxSpeakChime ?? sfxClick, 0.58f);
            SpeakOptional(BuildLiveExplanationSpoken());
            RefreshHoloConsole();
        }

        public void CycleClinicalQA()
        {
            _tourStep = -1;
            machineController?.SetGuidedTourHighlight(-1);
            _mode = AssistantMode.ClinicalQA;
            _qaIndex = (_qaIndex + 1) % ClinicalQAs.Length;
            _modeRevertTime = Time.time + 14.0f;
            _speakingUntil = Time.time + 6.5f;
            PlayAssistantSfx(sfxClick, 0.55f);
            SpeakOptional(ClinicalQAs[_qaIndex].spoken);
            RefreshHoloConsole();
        }

        public void ShowSafetyProtocol()
        {
            _tourStep = -1;
            machineController?.SetGuidedTourHighlight(-1);
            _mode = AssistantMode.SafetyProtocol;
            _modeRevertTime = Time.time + 14.0f;
            _speakingUntil = Time.time + 5.5f;
            PlayAssistantSfx(sfxClick, 0.55f);
            SpeakOptional("USP 797 sterile protocol verified. ISO Class Five HEPA laminar flow active at positive eighteen pascals.");
            RefreshHoloConsole();
        }

        public void ToggleVoiceAudio()
        {
            voiceAudioEnabled = !voiceAudioEnabled;
            UpdateVoiceButtonLabel();
            if (voiceAudioEnabled)
            {
                PlayAssistantSfx(sfxSpeakChime ?? sfxClick, 0.55f);
                SpeakOptional("Clinical voice assistant enabled.");
            }
        }

        public void TriggerAssistedBatchControl()
        {
            PlayAssistantSfx(sfxClick, 0.55f);
            if (authManager != null && !authManager.IsAuthenticated)
            {
                authManager.NotifyAuthRequired();
                _speakingUntil = Time.time + 4.0f;
                SpeakOptional("Please sign in with your Job ID first before starting compounding.");
                RefreshHoloConsole();
                return;
            }
            if (dilutionController == null) return;

            _tourStep = -1;
            machineController?.SetGuidedTourHighlight(-1);
            _mode = AssistantMode.LiveMonitor;

            if (dilutionController.IsRunning)
            {
                dilutionController.RemotePause();
                _speakingUntil = Time.time + 3.5f;
                SpeakOptional("Compounding cycle paused safely.");
            }
            else
            {
                dilutionController.RemoteStartOrResume();
                _speakingUntil = Time.time + 4.5f;
                SpeakOptional("Starting sterile dilution compounding cycle. Monitoring all four cardinal stations.");
            }
            RefreshHoloConsole();
        }

        private void UpdateVoiceButtonLabel()
        {
            string lbl = voiceAudioEnabled ? "VOICE: ON" : "VOICE: MUTE";
            if (voiceToggleTmp != null) voiceToggleTmp.text = lbl;
            if (voiceToggleLabel != null) voiceToggleLabel.text = lbl;
        }

        private void SetConsoleTexts(string header, string badge, string body, string footer)
        {
            if (headerTmp != null) headerTmp.text = header;
            if (headerText != null) headerText.text = header;
            if (statusBadgeTmp != null) statusBadgeTmp.text = badge;
            if (statusBadgeText != null) statusBadgeText.text = badge;
            if (bodyTmp != null) bodyTmp.text = body;
            if (bodyText != null) bodyText.text = body;
            if (footerHintTmp != null) footerHintTmp.text = footer;
            if (footerHintText != null) footerHintText.text = footer;
        }

        private string BuildLiveExplanationSpoken()
        {
            if (authManager != null && !authManager.IsAuthenticated)
                return "Cleanroom access is locked. Tap Demo Login or enter your Job ID on the left access terminal.";
            if (machineController != null && machineController.IsEmergencyStopActive)
                return "Emergency Stop is engaged. Inspect the chamber and release E-Stop or press Home to recover.";
            if (dilutionController != null && dilutionController.IsRunning)
                return $"Currently executing {dilutionController.CurrentStageTitle}. {dilutionController.CurrentStageDetail}.";
            if (dilutionController != null && dilutionController.CurrentState == AutonomousDilutionController.RunState.Completed)
                return "The batch is complete. Collect from the bottom pickup hatch or retrieve a stored bottle from slots one through four.";
            return "The Dilution workstation is in standby with twenty-four sterile bottles ready. Tap Start Cycle to begin.";
        }

        private void RefreshHoloConsole()
        {
            if (headerTmp == null && headerText == null && bodyTmp == null && bodyText == null) return;

            string prefix = string.IsNullOrWhiteSpace(assistantDisplayName) ? "DR. ALEX • AI PHARMACIST" : assistantDisplayName;

            if (_mode == AssistantMode.GuidedTour && _tourStep >= 0 && _tourStep < TourStops.Length)
            {
                var s = TourStops[_tourStep];
                SetConsoleTexts(prefix, s.badge, $"{s.title}\n\n{s.detail}", "Tap [GUIDED TOUR] again for next station");
                return;
            }

            if (_mode == AssistantMode.ClinicalQA && _qaIndex >= 0 && _qaIndex < ClinicalQAs.Length)
            {
                var qa = ClinicalQAs[_qaIndex];
                SetConsoleTexts(prefix, $"AI CLINICAL Q&A ({_qaIndex + 1}/{ClinicalQAs.Length})", $"{qa.q}\n\n{qa.a}", "Tap [ASK AI Q&A] for next topic");
                return;
            }

            if (_mode == AssistantMode.SafetyProtocol)
            {
                SetConsoleTexts(
                    prefix,
                    "USP <797> COMPLIANCE • PASS",
                    "ISO CLASS 5 ASEPTIC CHECKLIST:\n" +
                    "• Laminar HEPA Downflow: 0.45 m/s (OK)\n" +
                    "• Positive Room Pressure: +18.2 Pa (OK)\n" +
                    "• Closed-Loop Scale Verification: ±0.01g\n" +
                    "• Job ID RBAC Audit Trail: ACTIVE",
                    "All sterile environmental interlocks nominal");
                return;
            }

            if (_mode == AssistantMode.StepExplanation)
            {
                string stage = dilutionController != null ? dilutionController.CurrentStageTitle : "STANDBY";
                string detail = dilutionController != null ? dilutionController.CurrentStageDetail : "Workstation ready";
                string routeNote = (dilutionController != null && dilutionController.staffReadyForPickup)
                    ? "Routing: Direct -> 04 Pickup Hatch"
                    : "Routing: Store -> 03 Prepared Slots (1-4)";
                SetConsoleTexts(prefix, "AI LIVE EXPLANATION", $"CURRENT STAGE: {stage}\n{detail}\n\n{routeNote}", "Auto-returning to Live Monitor shortly");
                return;
            }

            // Default: Live Monitor Mode
            if (authManager != null && !authManager.IsAuthenticated)
            {
                SetConsoleTexts(
                    prefix,
                    "CLINICAL GUIDE • LOGIN REQ",
                    "Welcome to The Dilution ISO-5 Suite!\nSign in with your Job ID (or tap DEMO LOGIN) to unlock robotic compounding.\n\nTry [GUIDED TOUR] anytime!",
                    "Top: 01 Tray | Left: 02 Dose | Right: 03 Store | Front: 04 Hatch");
                return;
            }

            if (machineController != null && machineController.IsEmergencyStopActive)
            {
                SetConsoleTexts(
                    prefix,
                    "SAFETY ALERT • E-STOP ACTIVE",
                    "EMERGENCY STOP ENGAGED!\nAll robot joints, rotary valves & orbital mixer are halted safely.\nClear E-Stop or tap Remote HOME.",
                    "Safety interlock requires manual clear");
                return;
            }

            if (dilutionController != null)
            {
                switch (dilutionController.CurrentState)
                {
                    case AutonomousDilutionController.RunState.Running:
                        SetConsoleTexts(
                            prefix,
                            $"MONITORING • BATCH #{dilutionController.BatchCount}",
                            $"{dilutionController.CurrentStageTitle}\n{dilutionController.CurrentStageDetail}\n\nFill Progress: {Mathf.RoundToInt(dilutionController.CurrentFillPct * 100f)}%",
                            "Tap [EXPLAIN STEP] or [GUIDED TOUR] anytime");
                        return;
                    case AutonomousDilutionController.RunState.Paused:
                        SetConsoleTexts(
                            prefix,
                            "CYCLE PAUSED",
                            "Compounding cycle is held safely.\nTap [START / PAUSE] or Remote START to resume autonomous dilution.",
                            "Position locked • zero drift");
                        return;
                    case AutonomousDilutionController.RunState.Completed:
                        SetConsoleTexts(
                            prefix,
                            $"BATCH #{dilutionController.BatchCount} READY",
                            "Compounding complete & barcode verified!\nCollect from Bottom-Center 04 Hatch, or click a lit Right-Center 03 Slot for On-Demand Pickup.",
                            "Tap [START / PAUSE] to compound next batch");
                        return;
                }
            }

            string opId = authManager != null ? authManager.CurrentJobId : "STAFF";
            SetConsoleTexts(
                prefix,
                $"ONLINE • OPERATOR {opId}",
                "All 4 Cardinal Stations online & calibrated.\nTap [GUIDED TOUR] for a station walkthrough, or tap [START / PAUSE] to run a batch.",
                "Top: 01 Tray | Left: 02 Dose | Right: 03 Store | Front: 04 Hatch");
        }

        private void PlayAssistantSfx(AudioClip clip, float volume)
        {
            if (!voiceAudioEnabled || voiceAudioSource == null || clip == null) return;
            voiceAudioSource.PlayOneShot(clip, volume);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void TheDilution_SpeakText(string text);
#endif

        private void SpeakOptional(string text)
        {
            if (!voiceAudioEnabled || !enableDesktopSpeechSynthesis || string.IsNullOrWhiteSpace(text))
                return;

#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                TheDilution_SpeakText(text);
            }
            catch { }
#elif UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            try
            {
                string sanitized = System.Text.RegularExpressions.Regex.Replace(text, @"[^A-Za-z0-9 .,!?-]", " ");
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -WindowStyle Hidden -Command \"Add-Type -AssemblyName System.Speech; $s=New-Object System.Speech.Synthesis.SpeechSynthesizer; $s.Rate=1; $s.Volume=85; $s.Speak('{sanitized}')\"",
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                Process.Start(psi);
            }
            catch
            {
                // Non-fatal fallback: spatial audio chimes already played
            }
#endif
        }

        private static void SetAnimatorBoolSafe(Animator anim, int paramHash, bool value)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            var ps = anim.parameters;
            for (int i = 0; i < ps.Length; i++)
            {
                if (ps[i].nameHash == paramHash && ps[i].type == AnimatorControllerParameterType.Bool)
                {
                    anim.SetBool(paramHash, value);
                    return;
                }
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

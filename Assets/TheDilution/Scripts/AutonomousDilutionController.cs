using System;
using UnityEngine;

namespace TheDilution
{
    /// <summary>
    /// Autonomous 6-stage compounding dilution sequencer for The Dilution machine in Unity 6.6:
    /// 1. Pick empty clear medicine vial from left blue pickup shelf
    /// 2. Pour Reagent A (Nozzle 1 / LC1) -> 30%
    /// 3. Pour Diluent B (Nozzle 2 / LC2) -> 60%
    /// 4. Pour Buffer C  (Nozzle 3 / LC3) -> 85%
    /// 5. Lift to center chamber and rock J6 wrist back-and-forth to mix/homogenize
    /// 6. Deliver finished vial onto front pickup table, light up 6-Slot Tray LED & Green Tower Light, and repeat
    /// </summary>
    public class AutonomousDilutionController : MonoBehaviour
    {
        [Header("Subsystem Links")]
        public MyCobot280PiController robotArm;
        public TheDilutionMachineController machine;
        public TowerLightController towerLight;

        [Header("Animated Vials & Liquid Pour Streams")]
        public GameObject shelfVial;
        public GameObject deliveredVial;
        public Transform carriedLiquidColumn;
        public Renderer carriedLiquidRenderer;
        public GameObject[] pourStreams = new GameObject[3];

        [Header("Playback")]
        public bool autoRunOnStart = true;
        public float speedMultiplier = 1.0f;

        private struct Step
        {
            public float dur;
            public float[] pose;
            public float grip;
            public bool hold;
            public int pourIdx;
            public float fillFrom;
            public float fillTo;
            public Color color;
            public bool mix;
            public bool newBatch;
            public bool delivered;
            public bool deliveredVisible;
        }

        private static readonly float[] P_HOME            = {   0.0f,    0.0f,   0.0f,   0.0f,   0.0f, -129.0f };
        private static readonly float[] P_PICKUP_APPROACH = {  43.9f,  -94.8f,  97.1f, 140.0f, -23.4f,  -37.7f };
        private static readonly float[] P_PICKUP_GRIP     = {  11.2f, -111.1f,  68.2f, 140.0f, -10.1f,    7.6f };
        private static readonly float[] P_PICKUP_LIFT     = {  20.8f,  -81.5f,  57.5f, 116.8f, -11.0f,   -1.2f };
        private static readonly float[] P_TRANSIT_MID     = {  75.4f,  -66.4f, 109.6f,  52.7f,  62.5f,    9.5f };
        private static readonly float[] P_NOZZLE_1_LIFT   = { 101.4f,  -90.3f,  66.8f,  95.2f,  47.7f,  -14.2f };
        private static readonly float[] P_NOZZLE_1_FILL   = {  95.8f, -112.1f,  71.7f, 115.4f,  54.0f,   -4.2f };
        private static readonly float[] P_NOZZLE_2_LIFT   = { 113.5f,  -91.1f,  68.9f, 111.9f,  76.6f,   -0.7f };
        private static readonly float[] P_NOZZLE_2_FILL   = { 100.2f, -111.0f,  67.8f, 130.0f,  97.4f,    8.1f };
        private static readonly float[] P_NOZZLE_3_LIFT   = { 135.6f,  -81.7f,  37.2f, 132.3f,  79.3f,   -4.5f };
        private static readonly float[] P_NOZZLE_3_FILL   = { 125.6f,  -99.5f,  34.2f, 140.0f,  99.5f,  -14.2f };
        private static readonly float[] P_MIX_HOLD        = {  52.4f,  -67.4f,  94.0f,  76.9f,  76.9f,   17.7f };
        private static readonly float[] P_DELIVER_LIFT    = {  21.0f,  -86.9f,  55.0f, 107.9f,  49.8f,  -11.5f };
        private static readonly float[] P_DELIVER_PLACE   = {  19.0f, -108.5f,  59.6f, 128.3f,  49.0f,   -1.4f };

        private static readonly Color ColA = new Color(0.22f, 0.74f, 0.97f, 0.85f);
        private static readonly Color ColB = new Color(0.13f, 0.83f, 0.93f, 0.85f);
        private static readonly Color ColC = new Color(0.06f, 0.73f, 0.51f, 0.85f);
        private static readonly Color ColMix = new Color(0.02f, 0.71f, 0.83f, 0.88f);

        private Step[] _timeline;
        private int _stepIdx;
        private float _stepTime;
        private int _nextTraySlot = 1;
        private bool _deliveredThisBatch;
        private readonly float[] _workAngles = new float[6];
        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _timeline = new[]
            {
                new Step { dur = 1.5f, pose = P_HOME,            grip = 100f, hold = false, pourIdx = -1, fillFrom = 0.00f, fillTo = 0.00f, color = ColA,   newBatch = true },
                new Step { dur = 1.8f, pose = P_PICKUP_APPROACH, grip = 100f, hold = false, pourIdx = -1, fillFrom = 0.00f, fillTo = 0.00f, color = ColA },
                new Step { dur = 1.3f, pose = P_PICKUP_GRIP,     grip = 100f, hold = false, pourIdx = -1, fillFrom = 0.00f, fillTo = 0.00f, color = ColA },
                new Step { dur = 0.9f, pose = P_PICKUP_GRIP,     grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.00f, fillTo = 0.00f, color = ColA },
                new Step { dur = 1.3f, pose = P_PICKUP_LIFT,     grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.00f, fillTo = 0.00f, color = ColA },
                new Step { dur = 1.4f, pose = P_TRANSIT_MID,     grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.00f, fillTo = 0.00f, color = ColA },
                new Step { dur = 1.3f, pose = P_NOZZLE_1_LIFT,   grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.00f, fillTo = 0.00f, color = ColA },
                new Step { dur = 1.1f, pose = P_NOZZLE_1_FILL,   grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.00f, fillTo = 0.00f, color = ColA },
                new Step { dur = 2.6f, pose = P_NOZZLE_1_FILL,   grip =  48f, hold = true,  pourIdx =  0, fillFrom = 0.00f, fillTo = 0.30f, color = ColA },
                new Step { dur = 1.1f, pose = P_NOZZLE_1_LIFT,   grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.30f, fillTo = 0.30f, color = ColA },
                new Step { dur = 1.2f, pose = P_NOZZLE_2_LIFT,   grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.30f, fillTo = 0.30f, color = ColA },
                new Step { dur = 1.0f, pose = P_NOZZLE_2_FILL,   grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.30f, fillTo = 0.30f, color = ColA },
                new Step { dur = 2.6f, pose = P_NOZZLE_2_FILL,   grip =  48f, hold = true,  pourIdx =  1, fillFrom = 0.30f, fillTo = 0.60f, color = ColB },
                new Step { dur = 1.1f, pose = P_NOZZLE_2_LIFT,   grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.60f, fillTo = 0.60f, color = ColB },
                new Step { dur = 1.2f, pose = P_NOZZLE_3_LIFT,   grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.60f, fillTo = 0.60f, color = ColB },
                new Step { dur = 1.0f, pose = P_NOZZLE_3_FILL,   grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.60f, fillTo = 0.60f, color = ColB },
                new Step { dur = 2.6f, pose = P_NOZZLE_3_FILL,   grip =  48f, hold = true,  pourIdx =  2, fillFrom = 0.60f, fillTo = 0.85f, color = ColC },
                new Step { dur = 1.4f, pose = P_MIX_HOLD,        grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.85f, fillTo = 0.85f, color = ColC },
                new Step { dur = 4.4f, pose = P_MIX_HOLD,        grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.85f, fillTo = 0.85f, color = ColMix, mix = true },
                new Step { dur = 1.5f, pose = P_DELIVER_LIFT,    grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.85f, fillTo = 0.85f, color = ColMix },
                new Step { dur = 1.3f, pose = P_DELIVER_PLACE,   grip =  48f, hold = true,  pourIdx = -1, fillFrom = 0.85f, fillTo = 0.85f, color = ColMix },
                new Step { dur = 1.0f, pose = P_DELIVER_PLACE,   grip = 100f, hold = false, pourIdx = -1, fillFrom = 0.85f, fillTo = 0.85f, color = ColMix, delivered = true },
                new Step { dur = 1.4f, pose = P_DELIVER_LIFT,    grip = 100f, hold = false, pourIdx = -1, fillFrom = 0.85f, fillTo = 0.85f, color = ColMix, deliveredVisible = true },
                new Step { dur = 2.2f, pose = P_HOME,            grip = 100f, hold = false, pourIdx = -1, fillFrom = 0.85f, fillTo = 0.85f, color = ColMix, deliveredVisible = true },
            };
        }

        private void Update()
        {
            HideAllStreams();

            if (!autoRunOnStart || robotArm == null)
                return;

            if (machine != null && (machine.IsEmergencyStopActive || machine.IsRoofInterlockOpen))
                return;

            Step st = _timeline[_stepIdx];
            _stepTime += Time.deltaTime * Mathf.Max(0.1f, speedMultiplier);
            float p = Mathf.Clamp01(_stepTime / st.dur);

            if (st.newBatch && _deliveredThisBatch)
            {
                _deliveredThisBatch = false;
                if (deliveredVial != null) deliveredVial.SetActive(false);
            }

            if (st.delivered && !_deliveredThisBatch)
            {
                _deliveredThisBatch = true;
                if (deliveredVial != null) deliveredVial.SetActive(true);
                if (machine != null)
                {
                    machine.UpdateSlot(_nextTraySlot, true, true, $"Compounded Batch #{_nextTraySlot}");
                    _nextTraySlot = (_nextTraySlot % 6) + 1;
                    if (_nextTraySlot == 1)
                    {
                        for (int s = 2; s <= 6; s++) machine.UpdateSlot(s, false, false, null);
                    }
                }
            }

            Array.Copy(st.pose, _workAngles, 6);
            if (st.mix)
            {
                _workAngles[5] = st.pose[5] + Mathf.Sin(p * Mathf.PI * 8f) * 44f;
                _workAngles[4] = st.pose[4] + Mathf.Cos(p * Mathf.PI * 4f) * 10f;
            }
            robotArm.SetTargetAngles(_workAngles);
            robotArm.SetGripperValue(st.grip);
            robotArm.SetHoldingVial(st.hold);

            float fill = Mathf.Lerp(st.fillFrom, st.fillTo, p);
            if (carriedLiquidColumn != null)
            {
                carriedLiquidColumn.gameObject.SetActive(st.hold && fill > 0.015f);
                Vector3 sc = carriedLiquidColumn.localScale;
                sc.y = Mathf.Max(0.001f, fill * 0.025f);
                carriedLiquidColumn.localScale = sc;
                Vector3 lp = carriedLiquidColumn.localPosition;
                lp.y = -0.025f + sc.y;
                carriedLiquidColumn.localPosition = lp;
            }
            if (carriedLiquidRenderer != null)
            {
                carriedLiquidRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, st.color);
                _mpb.SetColor(ColorId, st.color);
                carriedLiquidRenderer.SetPropertyBlock(_mpb);
            }

            bool endVisible = st.delivered || st.deliveredVisible;
            if (shelfVial != null) shelfVial.SetActive(!st.hold && !endVisible);
            if (deliveredVial != null) deliveredVial.SetActive(endVisible);

            if (st.pourIdx >= 0 && pourStreams != null && st.pourIdx < pourStreams.Length && pourStreams[st.pourIdx] != null)
            {
                pourStreams[st.pourIdx].SetActive(true);
            }

            if (towerLight != null)
            {
                bool activeMotion = !(st.newBatch || st.deliveredVisible);
                towerLight.UpdateAutomaticState(false, false, activeMotion, activeMotion ? "PLACING" : "READY", true);
            }

            if (_stepTime >= st.dur)
            {
                _stepTime = 0f;
                _stepIdx = (_stepIdx + 1) % _timeline.Length;
            }
        }

        private void HideAllStreams()
        {
            if (pourStreams == null) return;
            for (int i = 0; i < pourStreams.Length; i++)
            {
                if (pourStreams[i] != null) pourStreams[i].SetActive(false);
            }
        }
    }
}

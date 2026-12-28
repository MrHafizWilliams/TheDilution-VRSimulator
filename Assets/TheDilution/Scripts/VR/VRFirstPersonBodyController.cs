using System;
using UnityEngine;

namespace TheDilution.VR
{
    /// <summary>
    /// True First-Person Full-Body VR Pharmacist Avatar Controller (Meta Quest 6-DOF + PC Play Mode).
    /// Renders & animates:
    ///   - Lab-coat Torso & Pelvis (no head mesh blocking eye camera!)
    ///   - Both Left & Right Articulated Arms + Surgical-Gloved Hands with Individual Finger Curl
    ///     driven by exact Analytic Law-of-Cosines 2-Bone IK
    ///   - Both Left & Right Articulated Legs (Thigh, Knee, Shin, Ankle, Cleanroom Shoe)
    ///     driven by Analytic 2-Bone Leg IK with alternating stride locomotion, pivot footstep catch-up,
    ///     real knee-bend crouching, and direct manual Left/Right Leg step/lift controls!
    /// </summary>
    public class VRFirstPersonBodyController : MonoBehaviour
    {
        [Serializable]
        public class LimbRig
        {
            public Transform rootJoint;   // Shoulder or Hip
            public Transform midJoint;    // Elbow or Knee
            public Transform endJoint;    // Wrist or Ankle
            public float upperLength = 0.28f;
            public float lowerLength = 0.26f;
        }

        [Serializable]
        public class HandFingerRig
        {
            public Transform handRoot;
            public Transform thumbPivot;
            public Transform indexPivot;
            public Transform middlePivot;
            public Transform ringPinkyPivot;
        }

        [Header("Rig & Anchor Links")]
        public Transform headCamera;
        public Transform leftHandAnchor;
        public Transform rightHandAnchor;

        [Header("Full-Body Skeleton")]
        public Transform bodyRoot;
        public Transform pelvisTransform;
        public Transform torsoTransform;
        public LimbRig leftArm = new LimbRig { upperLength = 0.295f, lowerLength = 0.285f };
        public LimbRig rightArm = new LimbRig { upperLength = 0.295f, lowerLength = 0.285f };
        public HandFingerRig leftFingers = new HandFingerRig();
        public HandFingerRig rightFingers = new HandFingerRig();
        public LimbRig leftLeg = new LimbRig { upperLength = 0.43f, lowerLength = 0.42f };
        public LimbRig rightLeg = new LimbRig { upperLength = 0.43f, lowerLength = 0.42f };

        [Header("Anatomical Proportions (meters)")]
        public float eyeToShoulderY = 0.24f;
        public float shoulderToPelvisY = 0.46f;
        public float shoulderHalfWidth = 0.205f;
        public float hipHalfWidth = 0.118f;
        public float footSoleHeight = 0.055f;
        public float maxCrouchDrop = 0.44f;

        [Header("Footstep & Stride Tuning")]
        public float strideTriggerDist = 0.36f;
        public float stepDuration = 0.28f;
        public float stepLiftHeight = 0.11f;
        public AudioSource footstepAudioSource;
        public AudioClip footstepClickClip;

        // Live state fed by MetaQuestVRRigController every frame
        [HideInInspector] public bool isXrActive;
        [HideInInspector] public float leftTrigger01;
        [HideInInspector] public float rightTrigger01;
        [HideInInspector] public float leftGrip01;
        [HideInInspector] public float rightGrip01;
        [HideInInspector] public bool manualLeftArmRaise;
        [HideInInspector] public bool manualRightArmRaise;
        [HideInInspector] public bool manualLeftLegRaise;
        [HideInInspector] public bool manualRightLegRaise;
        [HideInInspector] public bool isCrouching;
        [HideInInspector] public bool desktopFistPose;

        private float _bodyYawDeg;
        private float _crouchBlend;
        private float _leftArmRaiseBlend;
        private float _rightArmRaiseBlend;
        private float _leftLegRaiseBlend;
        private float _rightLegRaiseBlend;
        private float _walkCyclePhase;
        private float _smoothedSpeed;
        private Vector3 _prevHeadXZ;

        // Right-hand click reach burst (PC mode)
        private Vector3 _desktopReachWorldPos;
        private float _desktopReachUntil = -1f;

        // Procedural Left/Right Footstep state
        private Vector3 _leftFootWorld;
        private Vector3 _rightFootWorld;
        private Vector3 _leftStepFrom, _leftStepTo;
        private Vector3 _rightStepFrom, _rightStepTo;
        private float _leftStepT = 1f;
        private float _rightStepT = 1f;
        private bool _lastSteppedLeft;
        private bool _feetInitialized;

        public float CurrentCrouchOffset => -_crouchBlend * maxCrouchDrop;

        public void TriggerDesktopRightHandReach(Vector3 worldPoint)
        {
            _desktopReachWorldPos = worldPoint;
            _desktopReachUntil = Time.time + 0.55f;
        }

        public void SnapFeetToStandingPose()
        {
            if (headCamera == null) return;
            Vector3 h = headCamera.position;
            _bodyYawDeg = headCamera.eulerAngles.y;
            Quaternion yawRot = Quaternion.Euler(0f, _bodyYawDeg, 0f);
            Vector3 centerFloor = new Vector3(h.x, footSoleHeight, h.z) - yawRot * new Vector3(0f, 0f, 0.04f);
            _leftFootWorld = centerFloor + yawRot * new Vector3(-hipHalfWidth - 0.02f, 0f, 0.02f);
            _rightFootWorld = centerFloor + yawRot * new Vector3(hipHalfWidth + 0.02f, 0f, 0.02f);
            _leftStepFrom = _leftStepTo = _leftFootWorld;
            _rightStepFrom = _rightStepTo = _rightFootWorld;
            _leftStepT = 1f;
            _rightStepT = 1f;
            _prevHeadXZ = new Vector3(h.x, 0f, h.z);
            _feetInitialized = true;
        }

        private void Start()
        {
            SnapFeetToStandingPose();
        }

        private void LateUpdate()
        {
            if (headCamera == null || pelvisTransform == null || torsoTransform == null)
                return;

            if (!_feetInitialized) SnapFeetToStandingPose();

            float dt = Mathf.Max(0.0001f, Time.deltaTime);
            float now = Time.time;

            // Smooth manual limb & crouch blends
            float blendRate = 1f - Mathf.Exp(-10f * dt);
            _crouchBlend = Mathf.Lerp(_crouchBlend, isCrouching ? 1f : 0f, blendRate);
            _leftArmRaiseBlend = Mathf.Lerp(_leftArmRaiseBlend, manualLeftArmRaise ? 1f : 0f, blendRate);
            _rightArmRaiseBlend = Mathf.Lerp(_rightArmRaiseBlend, manualRightArmRaise ? 1f : 0f, blendRate);
            _leftLegRaiseBlend = Mathf.Lerp(_leftLegRaiseBlend, manualLeftLegRaise ? 1f : 0f, blendRate);
            _rightLegRaiseBlend = Mathf.Lerp(_rightLegRaiseBlend, manualRightLegRaise ? 1f : 0f, blendRate);

            // Track horizontal head velocity for natural arm swing & stride anticipation
            Vector3 headPos = headCamera.position;
            Vector3 headXZ = new Vector3(headPos.x, 0f, headPos.z);
            Vector3 rawVel = (headXZ - _prevHeadXZ) / dt;
            float speed = Mathf.Min(rawVel.magnitude, 4.0f);
            _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, speed, 1f - Mathf.Exp(-8f * dt));
            _prevHeadXZ = headXZ;
            if (_smoothedSpeed > 0.08f)
            {
                _walkCyclePhase += dt * (4.2f + _smoothedSpeed * 2.4f);
            }

            // 1. Body Yaw follows gaze smoothly with a comfortable neck deadzone (±26°)
            float headYaw = headCamera.eulerAngles.y;
            float yawDiff = Mathf.DeltaAngle(_bodyYawDeg, headYaw);
            float followSpeed = (_smoothedSpeed > 0.12f || Mathf.Abs(yawDiff) > 26f) ? 8.5f : 2.2f;
            _bodyYawDeg = Mathf.MoveTowardsAngle(_bodyYawDeg, headYaw, Mathf.Abs(yawDiff) * Mathf.Clamp01(followSpeed * dt) + (Mathf.Abs(yawDiff) > 32f ? 90f * dt : 0f));
            Quaternion bodyRot = Quaternion.Euler(0f, _bodyYawDeg, 0f);
            Vector3 bodyFwd = bodyRot * Vector3.forward;
            Vector3 bodyRight = bodyRot * Vector3.right;

            // 2. Position Torso & Pelvis cleanly beneath & behind eye camera (zero near-plane clipping at any pitch!)
            float floorY = transform.position.y;
            float shoulderY = Mathf.Clamp(headPos.y - eyeToShoulderY, floorY + 0.62f, floorY + 1.62f);
            float pelvisY = Mathf.Clamp(shoulderY - shoulderToPelvisY, floorY + 0.34f, floorY + 1.05f);
            float walkBob = Mathf.Abs(Mathf.Sin(_walkCyclePhase)) * 0.016f * Mathf.Clamp01(_smoothedSpeed);

            Vector3 backOffset = -bodyFwd * 0.145f;
            Vector3 pelvisPos = new Vector3(headPos.x, pelvisY + walkBob, headPos.z) + backOffset;
            Vector3 torsoPos = new Vector3(headPos.x, (pelvisY + shoulderY) * 0.5f - 0.015f + walkBob, headPos.z) + backOffset;

            pelvisTransform.position = pelvisPos;
            pelvisTransform.rotation = bodyRot;

            // Subtle forward crouch lean on torso for realistic posture
            float crouchLean = _crouchBlend * 14f;
            torsoTransform.position = torsoPos;
            torsoTransform.rotation = bodyRot * Quaternion.Euler(crouchLean, 0f, 0f);

            // Position Shoulder & Hip Root Joints anatomically
            if (leftArm.rootJoint != null)
                leftArm.rootJoint.position = new Vector3(headPos.x, shoulderY, headPos.z) + backOffset - bodyRight * shoulderHalfWidth;
            if (rightArm.rootJoint != null)
                rightArm.rootJoint.position = new Vector3(headPos.x, shoulderY, headPos.z) + backOffset + bodyRight * shoulderHalfWidth;
            if (leftLeg.rootJoint != null)
                leftLeg.rootJoint.position = pelvisPos - bodyRight * hipHalfWidth - Vector3.up * 0.04f;
            if (rightLeg.rootJoint != null)
                rightLeg.rootJoint.position = pelvisPos + bodyRight * hipHalfWidth - Vector3.up * 0.04f;

            // 3. Solve Both Left & Right Arms (6-DOF VR Controllers OR First-Person PC Controllable Arms!)
            UpdateArmsAndHands(bodyRot, bodyFwd, bodyRight, now, dt);

            // 4. Solve Both Left & Right Legs (Procedural Stride IK + Pivot Catch-up + Manual Z/X or L3/R3 Leg Control!)
            UpdateLegsAndFeet(pelvisPos, bodyRot, bodyFwd, bodyRight, rawVel, floorY, dt);
        }

        private void UpdateArmsAndHands(Quaternion bodyRot, Vector3 bodyFwd, Vector3 bodyRight, float now, float dt)
        {
            Vector3 leftHandPos, rightHandPos;
            Quaternion leftHandRot, rightHandRot;

            if (isXrActive && leftHandAnchor != null && rightHandAnchor != null)
            {
                // True 1:1 6-DOF Meta Quest Controller Hand Tracking!
                leftHandPos = leftHandAnchor.position;
                leftHandRot = leftHandAnchor.rotation;
                rightHandPos = rightHandAnchor.position;
                rightHandRot = rightHandAnchor.rotation;
            }
            else
            {
                // True AAA First-Person View Arms & Hands:
                // Both forearms & nitrile-gloved hands frame lower-left & lower-right naturally on Frame 1,
                // follow gaze yaw smoothly, and clamp downward pitch so looking down reveals torso & legs unobstructed!
                Transform camT = headCamera;
                Vector3 camEuler = camT.eulerAngles;
                float rawPitch = camEuler.x > 180f ? camEuler.x - 360f : camEuler.x;
                float clampedArmPitch = Mathf.Clamp(rawPitch, -24f, 24f);
                Quaternion armFrameRot = Quaternion.Euler(clampedArmPitch, camEuler.y, 0f);
                Vector3 camPos = camT.position;

                float breathe = Mathf.Sin(now * 2.0f) * 0.007f;
                float walkBobY = Mathf.Abs(Mathf.Sin(_walkCyclePhase)) * 0.014f * Mathf.Clamp01(_smoothedSpeed);
                float swing = Mathf.Sin(_walkCyclePhase) * 0.060f * Mathf.Clamp01(_smoothedSpeed);

                // Ergonomic FPS clinical hands clearly visible inside 68° FOV lower-left & lower-right viewport
                Vector3 leftLocal  = new Vector3(-0.225f, -0.175f + breathe - walkBobY, 0.425f - swing);
                Vector3 rightLocal = new Vector3( 0.225f, -0.175f - breathe - walkBobY, 0.425f + swing);

                // When looking far down to inspect legs/feet, subtly part arms outward so chest & legs are 100% clear
                float lookDownClear = Mathf.InverseLerp(32f, 65f, rawPitch);
                if (lookDownClear > 0.001f)
                {
                    leftLocal.x  -= 0.08f * lookDownClear;
                    rightLocal.x += 0.08f * lookDownClear;
                    leftLocal.y  -= 0.05f * lookDownClear;
                    rightLocal.y -= 0.05f * lookDownClear;
                }

                // Manual Q / E Arm Raise & Wave/Inspect Controls!
                if (_leftArmRaiseBlend > 0.005f)
                {
                    float wave = Mathf.Sin(now * 5.5f) * 0.032f * _leftArmRaiseBlend;
                    Vector3 raisedL = new Vector3(-0.14f + wave, -0.04f, 0.48f);
                    leftLocal = Vector3.Lerp(leftLocal, raisedL, _leftArmRaiseBlend);
                }
                if (_rightArmRaiseBlend > 0.005f)
                {
                    float wave = Mathf.Sin(now * 5.5f) * 0.032f * _rightArmRaiseBlend;
                    Vector3 raisedR = new Vector3(0.14f + wave, -0.04f, 0.48f);
                    rightLocal = Vector3.Lerp(rightLocal, raisedR, _rightArmRaiseBlend);
                }

                leftHandPos  = camPos + armFrameRot * leftLocal;
                rightHandPos = camPos + armFrameRot * rightLocal;

                // Natural inward ergonomic palm angles (left wrist tilted slightly so ISO-5 dosimeter watch faces user!)
                leftHandRot = armFrameRot * Quaternion.Euler(
                    Mathf.Lerp(10f, -14f, _leftArmRaiseBlend),
                    Mathf.Lerp(24f, 12f, _leftArmRaiseBlend),
                    Mathf.Lerp(-26f, -38f, _leftArmRaiseBlend));
                rightHandRot = armFrameRot * Quaternion.Euler(
                    Mathf.Lerp(10f, -14f, _rightArmRaiseBlend),
                    Mathf.Lerp(-24f, -12f, _rightArmRaiseBlend),
                    Mathf.Lerp(22f, 14f, _rightArmRaiseBlend));

                // Smooth right-hand point/reach animation toward clicked 3D button/slot!
                if (now < _desktopReachUntil && rightArm.rootJoint != null)
                {
                    float reachT = Mathf.Clamp01((_desktopReachUntil - now) / 0.55f);
                    float env = Mathf.Sin(reachT * Mathf.PI);
                    Vector3 toClick = _desktopReachWorldPos - rightArm.rootJoint.position;
                    float maxReach = (rightArm.upperLength + rightArm.lowerLength) * 0.92f;
                    Vector3 clampedTarget = rightArm.rootJoint.position + toClick.normalized * Mathf.Min(toClick.magnitude, maxReach);
                    rightHandPos = Vector3.Lerp(rightHandPos, clampedTarget, env * 0.85f);
                    if (toClick.sqrMagnitude > 0.001f)
                    {
                        rightHandRot = Quaternion.Slerp(rightHandRot, Quaternion.LookRotation(toClick.normalized, Vector3.up), env * 0.85f);
                    }
                }
            }

            // Natural outward-and-downward elbow pole hints so arms bend anatomically like a human!
            Vector3 leftPole = leftArm.rootJoint != null
                ? leftArm.rootJoint.position - bodyRight * 0.36f - Vector3.up * 0.32f - bodyFwd * 0.16f
                : Vector3.zero;
            Vector3 rightPole = rightArm.rootJoint != null
                ? rightArm.rootJoint.position + bodyRight * 0.36f - Vector3.up * 0.32f - bodyFwd * 0.16f
                : Vector3.zero;

            SolveTwoBoneIK(leftArm, leftHandPos, leftPole, leftHandRot);
            SolveTwoBoneIK(rightArm, rightHandPos, rightPole, rightHandRot);

            // Finger articulation (Trigger curls/points index, Grip or PC 'F' closes fist!)
            float lCurl = isXrActive ? leftGrip01 : (desktopFistPose ? 1f : 0.16f + _leftArmRaiseBlend * 0.10f);
            float rCurl = isXrActive ? rightGrip01 : (desktopFistPose ? 1f : 0.16f + _rightArmRaiseBlend * 0.10f);
            float lIdx  = isXrActive ? leftTrigger01 : (desktopFistPose ? 0.95f : 0.08f);
            float rIdx  = isXrActive ? rightTrigger01 : ((now < _desktopReachUntil) ? 0.0f : (desktopFistPose ? 0.95f : 0.08f));

            ApplyFingerCurl(leftFingers, lIdx, lCurl, isLeft: true);
            ApplyFingerCurl(rightFingers, rIdx, rCurl, isLeft: false);
        }

        private void UpdateLegsAndFeet(Vector3 pelvisPos, Quaternion bodyRot, Vector3 bodyFwd, Vector3 bodyRight, Vector3 rawVel, float floorY, float dt)
        {
            float baseSoleY = floorY + footSoleHeight;
            Vector3 leadOffset = Vector3.ClampMagnitude(rawVel * 0.18f, 0.22f);
            leadOffset.y = 0f;

            Vector3 idealLeft = new Vector3(pelvisPos.x, baseSoleY, pelvisPos.z) - bodyRight * (hipHalfWidth + 0.02f) + bodyFwd * 0.02f + leadOffset;
            Vector3 idealRight = new Vector3(pelvisPos.x, baseSoleY, pelvisPos.z) + bodyRight * (hipHalfWidth + 0.02f) + bodyFwd * 0.02f + leadOffset;

            // Advance active procedural footsteps
            if (_leftStepT < 1f)
            {
                _leftStepT = Mathf.Min(1f, _leftStepT + dt / Mathf.Max(0.10f, stepDuration));
                float arc = Mathf.Sin(_leftStepT * Mathf.PI) * stepLiftHeight;
                _leftFootWorld = Vector3.Lerp(_leftStepFrom, _leftStepTo, SmoothStep01(_leftStepT)) + Vector3.up * arc;
                if (_leftStepT >= 1f) PlayFootstepCue();
            }
            if (_rightStepT < 1f)
            {
                _rightStepT = Mathf.Min(1f, _rightStepT + dt / Mathf.Max(0.10f, stepDuration));
                float arc = Mathf.Sin(_rightStepT * Mathf.PI) * stepLiftHeight;
                _rightFootWorld = Vector3.Lerp(_rightStepFrom, _rightStepTo, SmoothStep01(_rightStepT)) + Vector3.up * arc;
                if (_rightStepT >= 1f) PlayFootstepCue();
            }

            // Trigger next alternating footstep when body moves or turns away from planted feet!
            bool neitherStepping = (_leftStepT >= 1f && _rightStepT >= 1f);
            float distL = Vector3.Distance(new Vector3(_leftFootWorld.x, 0f, _leftFootWorld.z), new Vector3(idealLeft.x, 0f, idealLeft.z));
            float distR = Vector3.Distance(new Vector3(_rightFootWorld.x, 0f, _rightFootWorld.z), new Vector3(idealRight.x, 0f, idealRight.z));

            // Emergency snap if user teleported / pressed Reset (R)
            if (distL > 1.45f && distR > 1.45f)
            {
                SnapFeetToStandingPose();
                return;
            }

            if (neitherStepping && (distL > strideTriggerDist || distR > strideTriggerDist))
            {
                bool stepLeft = (distL > distR + 0.04f) || (Mathf.Abs(distL - distR) <= 0.04f && !_lastSteppedLeft);
                if (stepLeft)
                {
                    _leftStepFrom = _leftFootWorld;
                    _leftStepTo = idealLeft;
                    _leftStepT = 0f;
                    _lastSteppedLeft = true;
                }
                else
                {
                    _rightStepFrom = _rightFootWorld;
                    _rightStepTo = idealRight;
                    _rightStepT = 0f;
                    _lastSteppedLeft = false;
                }
            }

            // Apply Direct Manual Left/Right Leg Lift & Step Control (PC Z/X or VR L3/R3)!
            Vector3 finalLeftFoot = _leftFootWorld;
            Vector3 finalRightFoot = _rightFootWorld;
            float leftFootPitch = (_leftStepT < 1f) ? Mathf.Sin(_leftStepT * Mathf.PI) * 18f : 0f;
            float rightFootPitch = (_rightStepT < 1f) ? Mathf.Sin(_rightStepT * Mathf.PI) * 18f : 0f;

            if (_leftLegRaiseBlend > 0.005f)
            {
                Vector3 liftedL = new Vector3(pelvisPos.x, baseSoleY + 0.28f, pelvisPos.z) - bodyRight * (hipHalfWidth + 0.02f) + bodyFwd * 0.36f;
                finalLeftFoot = Vector3.Lerp(finalLeftFoot, liftedL, _leftLegRaiseBlend);
                leftFootPitch = Mathf.Lerp(leftFootPitch, 22f, _leftLegRaiseBlend);
            }
            if (_rightLegRaiseBlend > 0.005f)
            {
                Vector3 liftedR = new Vector3(pelvisPos.x, baseSoleY + 0.28f, pelvisPos.z) + bodyRight * (hipHalfWidth + 0.02f) + bodyFwd * 0.36f;
                finalRightFoot = Vector3.Lerp(finalRightFoot, liftedR, _rightLegRaiseBlend);
                rightFootPitch = Mathf.Lerp(rightFootPitch, 22f, _rightLegRaiseBlend);
            }

            // Forward-pointing knee pole hints so knees ALWAYS bend forward naturally!
            Vector3 leftKneePole = (leftLeg.rootJoint != null ? leftLeg.rootJoint.position : pelvisPos) + bodyFwd * 0.55f - bodyRight * 0.06f - Vector3.up * 0.28f;
            Vector3 rightKneePole = (rightLeg.rootJoint != null ? rightLeg.rootJoint.position : pelvisPos) + bodyFwd * 0.55f + bodyRight * 0.06f - Vector3.up * 0.28f;

            Quaternion leftFootRot = bodyRot * Quaternion.Euler(leftFootPitch, -4f, 0f);
            Quaternion rightFootRot = bodyRot * Quaternion.Euler(rightFootPitch, 4f, 0f);

            SolveTwoBoneIK(leftLeg, finalLeftFoot, leftKneePole, leftFootRot);
            SolveTwoBoneIK(rightLeg, finalRightFoot, rightKneePole, rightFootRot);
        }

        /// <summary>
        /// Exact Analytic Law-of-Cosines 2-Bone IK Solver.
        /// Assumes each bone visual extends along its local +Z axis from rootJoint -> midJoint -> endJoint.
        /// </summary>
        private static void SolveTwoBoneIK(LimbRig limb, Vector3 targetPos, Vector3 poleHintWorld, Quaternion endTargetRot)
        {
            if (limb == null || limb.rootJoint == null || limb.midJoint == null || limb.endJoint == null)
                return;

            Vector3 aPos = limb.rootJoint.position;
            float len1 = Mathf.Max(0.05f, limb.upperLength);
            float len2 = Mathf.Max(0.05f, limb.lowerLength);

            Vector3 toTarget = targetPos - aPos;
            float dist = toTarget.magnitude;
            if (dist < 0.001f)
            {
                toTarget = Vector3.down * 0.01f;
                dist = 0.01f;
            }

            float minDist = Mathf.Abs(len1 - len2) + 0.01f;
            float maxDist = (len1 + len2) - 0.006f;
            float clampedDist = Mathf.Clamp(dist, minDist, maxDist);

            Vector3 dir = toTarget / dist;
            Vector3 poleVec = poleHintWorld - aPos;
            Vector3 bendPlaneNormal = Vector3.Cross(dir, poleVec);
            if (bendPlaneNormal.sqrMagnitude < 1e-6f)
            {
                bendPlaneNormal = Vector3.Cross(dir, Vector3.right);
                if (bendPlaneNormal.sqrMagnitude < 1e-6f)
                    bendPlaneNormal = Vector3.Cross(dir, Vector3.forward);
            }
            bendPlaneNormal.Normalize();
            Vector3 bendDir = Vector3.Cross(bendPlaneNormal, dir).normalized;

            // Law of cosines for shoulder/hip angle alpha
            float cosAlpha = Mathf.Clamp((len1 * len1 + clampedDist * clampedDist - len2 * len2) / (2f * len1 * clampedDist), -1f, 1f);
            float sinAlpha = Mathf.Sqrt(Mathf.Max(0f, 1f - cosAlpha * cosAlpha));

            Vector3 midPos = aPos + (dir * cosAlpha + bendDir * sinAlpha) * len1;
            Vector3 endPos = aPos + dir * clampedDist;

            Vector3 upperDir = (midPos - aPos).normalized;
            Vector3 lowerDir = (endPos - midPos).normalized;

            limb.rootJoint.rotation = Quaternion.LookRotation(upperDir, bendDir);
            limb.midJoint.position = midPos;
            limb.midJoint.rotation = Quaternion.LookRotation(lowerDir, bendDir);
            limb.endJoint.position = endPos;
            limb.endJoint.rotation = endTargetRot;
        }

        private static void ApplyFingerCurl(HandFingerRig f, float indexCurl01, float gripCurl01, bool isLeft)
        {
            if (f == null) return;
            float idxDeg = Mathf.Lerp(8f, 68f, Mathf.Clamp01(indexCurl01));
            float grpDeg = Mathf.Lerp(10f, 76f, Mathf.Clamp01(gripCurl01));
            float thmDeg = Mathf.Lerp(12f, 48f, Mathf.Clamp01(gripCurl01));
            float sign = isLeft ? 1f : -1f;

            if (f.indexPivot != null) f.indexPivot.localRotation = Quaternion.Euler(idxDeg, 0f, 0f);
            if (f.middlePivot != null) f.middlePivot.localRotation = Quaternion.Euler(grpDeg, 0f, 0f);
            if (f.ringPinkyPivot != null) f.ringPinkyPivot.localRotation = Quaternion.Euler(grpDeg * 1.05f, 0f, 0f);
            if (f.thumbPivot != null) f.thumbPivot.localRotation = Quaternion.Euler(thmDeg * 0.5f, sign * (28f + thmDeg * 0.55f), sign * -18f);
        }

        private void PlayFootstepCue()
        {
            if (footstepAudioSource != null && footstepClickClip != null)
            {
                footstepAudioSource.pitch = UnityEngine.Random.Range(0.76f, 0.92f);
                footstepAudioSource.PlayOneShot(footstepClickClip, 0.16f);
            }
        }

        private static float SmoothStep01(float t) => t * t * (3f - 2f * t);
    }
}

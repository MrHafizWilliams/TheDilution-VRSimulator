using System;
using UnityEngine;

namespace TheDilution
{
    /// <summary>
    /// Exact URDF-driven 6-DOF kinematic controller for the Elephant Robotics myCobot 280 Pi
    /// plus its 6-linkage parallel Adaptive Electric Gripper.
    /// Compatible with Unity 6.6 URP & WebGL (zero PhysX jitter).
    /// </summary>
    public class MyCobot280PiController : MonoBehaviour
    {
        [Serializable]
        public class RevoluteJointBinding
        {
            public string jointName;
            public Transform pivot;
            public Vector3 rosAxis = Vector3.forward; // Default URDF axis (0, 0, 1)
            public Quaternion zeroLocalRotation = Quaternion.identity;
            public float minAngleDeg = -165f;
            public float maxAngleDeg = 165f;
            public float directionSign = 1f;
        }

        [Serializable]
        public class MimicJointBinding
        {
            public string jointName;
            public Transform pivot;
            public Vector3 rosAxis = Vector3.forward;
            public Quaternion zeroLocalRotation = Quaternion.identity;
            public float multiplier = 1f;
            public float offsetRad = 0f;
        }

        [Header("6-DOF Manipulator Joints (J1 .. J6)")]
        public RevoluteJointBinding[] joints = new RevoluteJointBinding[6];

        [Header("Adaptive Parallel Gripper Linkages")]
        public MimicJointBinding[] gripperJoints = new MimicJointBinding[6];
        public Transform toolCenterPoint;
        public GameObject carriedVialObject;

        [Header("Motion Smoothing")]
        [Tooltip("Angular smoothing speed (deg/s style exponential responsiveness).")]
        public float jointSmoothSpeed = 12f;
        public float gripperSmoothSpeed = 10f;

        [Header("Live State (Read-Only Telemetry)")]
        [SerializeField] private float[] targetAngles = { 0f, 0f, 0f, 0f, 0f, -129f };
        [SerializeField] private float[] currentAngles = { 0f, 0f, 0f, 0f, 0f, -129f };
        [SerializeField] private float targetGripperValue = 100f;  // 100 = Open, 50 = Grip, 0 = Closed
        [SerializeField] private float currentGripperValue = 100f;
        [SerializeField] private bool holdingVial;

        // Hardware limits matching server.py ROBOT_JOINT_LIMITS
        private static readonly float[] MinLimits = { -165f, -135f, -150f, -145f, -165f, -175f };
        private static readonly float[] MaxLimits = { 165f, 135f, 150f, 145f, 165f, 175f };

        // Adaptive gripper URDF limits: lower = -0.74 rad (closed), upper = +0.15 rad (open)
        private const float GripperClosedRad = -0.70f;
        private const float GripperOpenRad = 0.14f;

        public float[] CurrentAngles => currentAngles;
        public float CurrentGripperValue => currentGripperValue;

        private void Awake()
        {
            CaptureZeroRotationsIfUnset();
            ApplyImmediatePose();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float jT = 1f - Mathf.Exp(-jointSmoothSpeed * dt);
            float gT = 1f - Mathf.Exp(-gripperSmoothSpeed * dt);

            for (int i = 0; i < 6; i++)
            {
                currentAngles[i] = Mathf.Lerp(currentAngles[i], targetAngles[i], jT);
                ApplyJoint(i, currentAngles[i]);
            }

            currentGripperValue = Mathf.Lerp(currentGripperValue, targetGripperValue, gT);
            ApplyGripper(currentGripperValue);

            if (carriedVialObject != null)
            {
                carriedVialObject.SetActive(holdingVial);
            }
        }

        private static bool IsUninitialized(Quaternion q)
        {
            return (q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w) < 0.001f;
        }

        public void CaptureZeroRotationsIfUnset()
        {
            if (joints != null)
            {
                for (int i = 0; i < joints.Length; i++)
                {
                    var j = joints[i];
                    if (j != null && j.pivot != null && IsUninitialized(j.zeroLocalRotation))
                    {
                        j.zeroLocalRotation = j.pivot.localRotation;
                    }
                }
            }

            if (gripperJoints != null)
            {
                for (int i = 0; i < gripperJoints.Length; i++)
                {
                    var g = gripperJoints[i];
                    if (g != null && g.pivot != null && IsUninitialized(g.zeroLocalRotation))
                    {
                        g.zeroLocalRotation = g.pivot.localRotation;
                    }
                }
            }
        }

        /// <summary>
        /// Sets target joint angles in degrees [J1..J6], clamped to myCobot 280 Pi hardware limits.
        /// </summary>
        public void SetTargetAngles(float[] anglesDeg, bool immediate = false)
        {
            if (anglesDeg == null || anglesDeg.Length < 6)
                return;

            for (int i = 0; i < 6; i++)
            {
                float min = (joints != null && i < joints.Length && joints[i] != null) ? joints[i].minAngleDeg : MinLimits[i];
                float max = (joints != null && i < joints.Length && joints[i] != null) ? joints[i].maxAngleDeg : MaxLimits[i];
                targetAngles[i] = Mathf.Clamp(anglesDeg[i], min, max);
                if (immediate)
                {
                    currentAngles[i] = targetAngles[i];
                }
            }

            if (immediate)
            {
                ApplyImmediatePose();
            }
        }

        /// <summary>
        /// Sets adaptive gripper value (100 = Open, 50 = Gripping container, 0 = Fully closed).
        /// </summary>
        public void SetGripperValue(float value, bool immediate = false)
        {
            targetGripperValue = Mathf.Clamp(value, 0f, 100f);
            if (immediate)
            {
                currentGripperValue = targetGripperValue;
                ApplyGripper(currentGripperValue);
            }
        }

        public void SetHoldingVial(bool isHolding)
        {
            holdingVial = isHolding;
            if (carriedVialObject != null)
            {
                carriedVialObject.SetActive(isHolding);
            }
        }

        /// <summary>
        /// Returns the end-effector TCP world position relative to the robot base in millimeters.
        /// </summary>
        public Vector3 GetTcpPositionMm()
        {
            if (toolCenterPoint == null)
                return Vector3.zero;

            Vector3 localPos = transform.InverseTransformPoint(toolCenterPoint.position);
            // Convert Unity (RUF) back to ROS (FLU) millimeters: X_ros = Z_u, Y_ros = -X_u, Z_ros = Y_u
            return new Vector3(localPos.z, -localPos.x, localPos.y) * 1000f;
        }

        private void ApplyImmediatePose()
        {
            for (int i = 0; i < 6; i++)
            {
                ApplyJoint(i, currentAngles[i]);
            }
            ApplyGripper(currentGripperValue);
        }

        private void ApplyJoint(int index, float angleDeg)
        {
            if (joints == null || index < 0 || index >= joints.Length)
                return;

            var j = joints[index];
            if (j == null || j.pivot == null)
                return;

            float signedDeg = angleDeg * (Mathf.Approximately(j.directionSign, 0f) ? 1f : j.directionSign);
            Quaternion delta = UrdfMath.JointAngleRosToUnity(signedDeg, j.rosAxis);
            j.pivot.localRotation = j.zeroLocalRotation * delta;
        }

        private void ApplyGripper(float value0To100)
        {
            if (gripperJoints == null || gripperJoints.Length == 0)
                return;

            float norm = Mathf.Clamp01(value0To100 / 100f);
            float masterRad = Mathf.Lerp(GripperClosedRad, GripperOpenRad, norm);

            for (int i = 0; i < gripperJoints.Length; i++)
            {
                var g = gripperJoints[i];
                if (g == null || g.pivot == null)
                    continue;

                float angleDeg = (masterRad * g.multiplier + g.offsetRad) * Mathf.Rad2Deg;
                Quaternion delta = UrdfMath.JointAngleRosToUnity(angleDeg, g.rosAxis);
                g.pivot.localRotation = g.zeroLocalRotation * delta;
            }
        }
    }
}

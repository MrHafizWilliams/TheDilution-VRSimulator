using UnityEngine;

namespace TheDilution
{
    /// <summary>
    /// Exact right-handed ROS (FLU: +X Forward, +Y Left, +Z Up) to
    /// left-handed Unity (RUF: +X Right, +Y Up, +Z Forward) conversion helpers.
    /// </summary>
    public static class UrdfMath
    {
        /// <summary>
        /// Converts a ROS position vector (x, y, z) in meters to Unity coordinates (-y, z, x).
        /// </summary>
        public static Vector3 PosRosToUnity(float x, float y, float z)
        {
            return new Vector3(-y, z, x);
        }

        public static Vector3 PosRosToUnity(Vector3 ros)
        {
            return new Vector3(-ros.y, ros.z, ros.x);
        }

        /// <summary>
        /// Converts a ROS axis direction vector to Unity coordinates (-y, z, x).
        /// </summary>
        public static Vector3 AxisRosToUnity(Vector3 rosAxis)
        {
            return new Vector3(-rosAxis.y, rosAxis.z, rosAxis.x);
        }

        /// <summary>
        /// Converts URDF roll-pitch-yaw (radians, extrinsic XYZ / intrinsic ZYX) to a Unity Quaternion.
        /// Preserves exact right-handed to left-handed group homomorphism.
        /// </summary>
        public static Quaternion RpyRosToUnity(float rollRad, float pitchRad, float yawRad)
        {
            float hr = rollRad * 0.5f;
            float hp = pitchRad * 0.5f;
            float hy = yawRad * 0.5f;

            float sr = Mathf.Sin(hr), cr = Mathf.Cos(hr);
            float sp = Mathf.Sin(hp), cp = Mathf.Cos(hp);
            float sy = Mathf.Sin(hy), cy = Mathf.Cos(hy);

            // Hamilton product q = qz(yaw) * qy(pitch) * qx(roll) in ROS right-handed space
            float qx = sr * cp * cy - cr * sp * sy;
            float qy = cr * sp * cy + sr * cp * sy;
            float qz = cr * cp * sy - sr * sp * cy;
            float qw = cr * cp * cy + sr * sp * sy;

            // Similarity transform Ros2Unity (det = -1 flips rotation sense around mapped axis)
            return new Quaternion(qy, -qz, -qx, qw).normalized;
        }

        /// <summary>
        /// Converts a positive right-handed ROS rotation (degrees) around a ROS joint axis
        /// into a Unity local rotation Quaternion.
        /// </summary>
        public static Quaternion JointAngleRosToUnity(float angleDeg, Vector3 rosAxis)
        {
            Vector3 unityAxis = AxisRosToUnity(rosAxis).normalized;
            return Quaternion.AngleAxis(-angleDeg, unityAxis);
        }
    }
}

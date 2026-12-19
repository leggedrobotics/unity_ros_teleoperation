using UnityEngine;

namespace RSL.Telemetry.BodyTracking
{
    /// <summary>A body tracker that fills joint poses in Unity tracking space, in the order of BodyJoints.</summary>
    public interface IBodyPoseSource
    {
        /// <summary>False when there is no fresh, fully valid skeleton; the caller then publishes nothing.</summary>
        bool TryGetJoints(Vector3[] positions, Quaternion[] rotations);
    }

    /// <summary>The 24 joints on the body topic, in order; indices are Meta's FullBody joint ids.</summary>
    public static class BodyJoints
    {
        public static readonly string[] Names =
        {
            "root", "hips", "spine_lower", "spine_middle", "spine_upper", "chest", "neck", "head",
            "left_shoulder", "left_arm_upper", "left_arm_lower", "left_wrist_twist",
            "right_shoulder", "right_arm_upper", "right_arm_lower", "right_wrist_twist",
            "left_upper_leg", "left_lower_leg", "left_foot_ankle", "left_foot_ball",
            "right_upper_leg", "right_lower_leg", "right_foot_ankle", "right_foot_ball",
        };

        public static readonly int[] OvrFullBodyIds =
        {
            0, 1, 2, 3, 4, 5, 6, 7,
            8, 10, 11, 12,
            13, 15, 16, 17,
            70, 71, 73, 76,
            77, 78, 80, 83,
        };

        public const int Count = 24;
    }
}

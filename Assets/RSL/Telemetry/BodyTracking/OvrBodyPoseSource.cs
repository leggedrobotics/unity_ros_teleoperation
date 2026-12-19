using UnityEngine;

namespace RSL.Telemetry.BodyTracking
{
    /// <summary>
    /// Reads Meta's body tracking (OVRBody, the XR_FB_body_tracking path) and picks the 24 joints
    /// of BodyJoints. Needs body tracking enabled in the project's OVRManager/OVRProjectConfig and
    /// the runtime permission, which QuestTrackingPermissions already requests.
    /// </summary>
    public class OvrBodyPoseSource : IBodyPoseSource
    {
        readonly OVRBody _body;
        const int FullBodyJointCount = 84;

        public OvrBodyPoseSource()
        {
            // Inactive while configured, because OVRBody starts tracking in OnEnable.
            var go = new GameObject("TrackingOvrBody");
            go.SetActive(false);
            _body = go.AddComponent<OVRBody>();
            _body.ProvidedSkeletonType = OVRPlugin.BodyJointSet.FullBody;
            Object.DontDestroyOnLoad(go);
            go.SetActive(true);
        }

        public bool TryGetJoints(Vector3[] positions, Quaternion[] rotations)
        {
            if (_body == null || !_body.enabled) return false;
            OVRPlugin.BodyState? state = _body.BodyState;
            if (!state.HasValue) return false;
            var s = state.Value;
            if (s.JointSet != OVRPlugin.BodyJointSet.FullBody || s.Confidence <= 0f) return false;
            if (s.CalibrationStatus != OVRPlugin.BodyTrackingCalibrationState.Valid) return false;
            var joints = s.JointLocations;
            if (joints == null || joints.Length < FullBodyJointCount) return false;

            // One bad joint makes the whole skeleton unusable: a partial body would look valid downstream.
            for (int i = 0; i < BodyJoints.Count; i++)
            {
                var j = joints[BodyJoints.OvrFullBodyIds[i]];
                if (!j.PositionValid || !j.OrientationValid) return false;
                positions[i] = TrackingFrames.OvrToUnity(j.Pose.Position);
                rotations[i] = TrackingFrames.OvrToUnity(j.Pose.Orientation);
            }
            return true;
        }
    }
}

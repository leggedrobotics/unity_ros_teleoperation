using UnityEngine;
using RosMessageTypes.BuiltinInterfaces;
using Unity.Robotics.ROSTCPConnector.ROSGeometry;

namespace RSL.Telemetry.BodyTracking
{
    /// <summary>
    /// Frame and time conversions for the pose stream. Poses leave Unity's
    /// tracking space (x right, y up, z forward, left-handed) as ROS FLU
    /// (x forward, y left, z up): x_ros = z_unity, y_ros = -x_unity, z_ros = y_unity,
    /// done by ROSGeometry's To&lt;FLU&gt; like the other headset publishers.
    /// </summary>
    public static class TrackingFrames
    {
        const long UnixEpochTicks = 621355968000000000L;

        /// <summary>OpenXR/OVR (x right, y up, z back, right-handed) to Unity: flip z.</summary>
        public static Vector3 OvrToUnity(OVRPlugin.Vector3f p) => new Vector3(p.x, p.y, -p.z);

        /// <summary>Quaternion counterpart of the z flip: negate x and y.</summary>
        public static Quaternion OvrToUnity(OVRPlugin.Quatf q) => new Quaternion(-q.x, -q.y, q.z, q.w);

        /// <summary>
        /// Wall clock plus the heartbeat offset, so the stamp is on the server's clock.
        /// The offset is server minus client, so adding it moves our UtcNow onto the server.
        /// </summary>
        public static TimeMsg ServerStamp(double clockOffsetS)
        {
            long ns = (System.DateTime.UtcNow.Ticks - UnixEpochTicks) * 100L + (long)(clockOffsetS * 1e9);
            long sec = ns / 1000000000L;
            return new TimeMsg { sec = (int)sec, nanosec = (uint)(ns - sec * 1000000000L) };
        }

        /// <summary>Unity's zeroed quaternion means "not tracked"; identity would read as a real pose.</summary>
        public static bool IsTracked(Quaternion q) => q.x != 0f || q.y != 0f || q.z != 0f || q.w != 0f;
    }
}

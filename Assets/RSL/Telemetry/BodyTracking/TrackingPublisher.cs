using UnityEngine;
using UnityEngine.InputSystem;
using RosMessageTypes.Geometry;
using RosMessageTypes.Std;
using Unity.Robotics.ROSTCPConnector.ROSGeometry;
using UvgRos;
using RSL.Telemetry.Headset;

namespace RSL.Telemetry.BodyTracking
{
    /// <summary>
    /// Publishes the wearer's head, both hands and a 24-joint body:
    /// {prefix}/{head,hand_left,hand_right} as PoseStamped and {prefix}/body as PoseArray.
    /// Stamps are UtcNow plus the heartbeat clock offset, so they are on the server's clock; with no
    /// healthy heartbeat nothing is sent, because an uncorrected headset clock that runs ahead makes
    /// a stale pose look fresh to a receiver's staleness check. Poses come from HeadsetPublisher's input
    /// actions (no scene wiring), in ROS FLU, frame_id = HeadsetPublisher.unityFrame.
    /// Routes are LazyPublish: they open only once the server has a subscriber.
    /// Opt-in: add this component to a GameObject in the scene; nothing starts on its own.
    /// </summary>
    public class TrackingPublisher : MonoBehaviour
    {
        [Tooltip("Topics are prefix + /head, /hand_left, /hand_right, /body")] public string topicPrefix = "/headset/pose";
        [Tooltip("0 = every frame (display rate)")] public float maxHz = 0f;
        public bool publishBody = true;

        HeadsetPublisher _src;
        UvgRosConnection _ros;
        UvgRosPublisher<PoseStampedMsg> _head, _left, _right;
        UvgRosPublisher<PoseArrayMsg> _body;
        IBodyPoseSource _bodySource;
        readonly Vector3[] _bodyPos = new Vector3[BodyJoints.Count];
        readonly Quaternion[] _bodyRot = new Quaternion[BodyJoints.Count];
        float _nextSend;
        float _nextWarn;

        void Start()
        {
            _ros = UvgRosConnection.GetOrCreateInstance();
            _head = _ros.LazyPublish<PoseStampedMsg>(topicPrefix + "/head");
            _left = _ros.LazyPublish<PoseStampedMsg>(topicPrefix + "/hand_left");
            _right = _ros.LazyPublish<PoseStampedMsg>(topicPrefix + "/hand_right");
            if (publishBody)
            {
                _body = _ros.LazyPublish<PoseArrayMsg>(topicPrefix + "/body");
                _bodySource = new OvrBodyPoseSource();
            }
        }

        void Update()
        {
            if (_src == null)
            {
                _src = FindAnyObjectByType<HeadsetPublisher>();
                if (_src == null) return;
            }
            if (maxHz > 0f)
            {
                if (Time.unscaledTime < _nextSend) return;
                _nextSend = Time.unscaledTime + 1f / maxHz;
            }
            // Deadman: no heartbeat echo yet or the link went quiet means no usable offset.
            if (_ros == null || !_ros.HeartbeatHealthy || _ros.HeartbeatEchoesReceived == 0)
            {
                if (Time.unscaledTime >= _nextWarn)
                {
                    _nextWarn = Time.unscaledTime + 10f;
                    Debug.LogWarning("[BodyTracking] no healthy heartbeat, not publishing poses");
                }
                return;
            }

            var header = new HeaderMsg { frame_id = _src.unityFrame, stamp = TrackingFrames.ServerStamp(_ros.HeartbeatClockOffsetMs / 1000.0) };

            SendPose(_head, header, _src.headsetPose, _src.headsetRotation);
            SendPose(_left, header, _src.handPoseLeft, _src.handRotationLeft);
            SendPose(_right, header, _src.handPoseRight, _src.handRotationRight);

            if (_body != null && _bodySource.TryGetJoints(_bodyPos, _bodyRot))
            {
                // Fresh arrays per message: the publish worker encodes them on its own thread after Send returns.
                var poses = new PoseMsg[BodyJoints.Count];
                for (int i = 0; i < poses.Length; i++)
                    poses[i] = new PoseMsg { position = _bodyPos[i].To<FLU>(), orientation = _bodyRot[i].To<FLU>() };
                _body.Send(new PoseArrayMsg { header = header, poses = poses });
            }
        }

        static void SendPose(UvgRosPublisher<PoseStampedMsg> pub, HeaderMsg header, InputActionReference pos, InputActionReference rot)
        {
            if (pos == null || rot == null) return;
            Quaternion q = rot.action.ReadValue<Quaternion>();
            if (!TrackingFrames.IsTracked(q)) return;   // untracked device: send nothing rather than identity
            pub.Send(new PoseStampedMsg
            {
                header = header,
                pose = new PoseMsg { position = pos.action.ReadValue<Vector3>().To<FLU>(), orientation = q.To<FLU>() },
            });
        }
    }
}

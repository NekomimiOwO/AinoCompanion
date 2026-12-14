using Photon.Pun;
using UnityEngine;

namespace ElsaPetMod
{
    public partial class PetCompanionController
    {
        public const float NetworkMovingInterval = 0.05f;
        public const float NetworkStoppedInterval = 1.5f;
        private readonly SnapshotClock snapshotClock = new();

        internal int NextNetworkStamp(bool atRest = false) =>
            snapshotClock.Next((long)(Time.timeAsDouble * 1000), atRest);

        private bool IsNetworkClientOnly
        {
            get
            {
                return PhotonNetwork.InRoom &&
                       !PhotonNetwork.OfflineMode &&
                       !PhotonNetwork.IsMasterClient;
            }
        }

        public bool IsGrabbedByAnyPlayer()
        {
            if (myGrabObject == null)
                myGrabObject = GetComponent<PhysGrabObject>();

            return myGrabObject != null &&
                   myGrabObject.playerGrabbing != null &&
                   myGrabObject.playerGrabbing.Count > 0;
        }
    }

    // The live client and the network shadow use the same playback path.
    internal sealed class NetworkInterpolation
    {
        private readonly SnapshotTimeline timeline = new();
        private float lastPacketArrivalTime;
        private float averagePacketDelay = 0.05f;
        private static double Delay => (PetSettings.SnapshotBufferMs?.Value ?? 100f) * 0.001;
        private const float RemoteSnapDistance = 12f;

        internal void Reset()
        {
            timeline.Reset();
            averagePacketDelay = 0.05f;
        }

        internal bool Receive(Transform target, PetSnapshot frame)
        {
            bool first = timeline.Count == 0;
            if (!timeline.Push(frame, Delay, out bool overflow))
            {
                PetPhotonNetwork.Anomaly("Dropped duplicate or out-of-order movement update.");
                return false;
            }
            if (overflow) PetPhotonNetwork.Anomaly("Movement buffer full. Discarded oldest sample.");
            if (first)
            {
                target.SetPositionAndRotation(frame.Position, frame.Rotation);
            }
            else
            {
                float gap = Time.time - lastPacketArrivalTime;
                if (gap > 0 && gap < 1f) averagePacketDelay = Mathf.Lerp(averagePacketDelay, gap, 0.05f);
            }
            lastPacketArrivalTime = Time.time;
            return true;
        }

        internal void Render(Transform target)
        {
            if (timeline.Count == 0) return;
            PetSnapshot latest = timeline.Latest;
            if ((target.position - latest.Position).sqrMagnitude > RemoteSnapDistance * RemoteSnapDistance)
            {
                target.SetPositionAndRotation(latest.Position, latest.Rotation);
                timeline.Reset();
                timeline.Push(latest, Delay, out _);
                return;
            }

            float t = timeline.Advance(Time.deltaTime, Delay, out var a, out var b);
            if (PetSettings.EnableSnapshotInterpolation?.Value == true)
            {
                target.SetPositionAndRotation(Vector3.Lerp(a.Position, b.Position, t),
                    Quaternion.Slerp(a.Rotation, b.Rotation, t));
                return;
            }

            float posSpeed = 12f;
            float rotSpeed = 15f;

            if (PetSettings.EnableAdaptiveInterpolation != null && PetSettings.EnableAdaptiveInterpolation.Value)
            {
                float degradation = Mathf.InverseLerp(0.08f, 0.25f, averagePacketDelay);
                posSpeed = Mathf.Lerp(12f, 6f, degradation);
                rotSpeed = Mathf.Lerp(15f, 8f, degradation);
            }

            float posFactor = 1f - Mathf.Exp(-posSpeed * Time.deltaTime);
            target.position = Vector3.Lerp(target.position, latest.Position, posFactor);

            bool useAntiFlick = PetSettings.EnableAntiFlickRotation != null && PetSettings.EnableAntiFlickRotation.Value;
            if (useAntiFlick && Quaternion.Angle(target.rotation, latest.Rotation) > 100f)
                target.rotation = Quaternion.RotateTowards(target.rotation, latest.Rotation, 800f * Time.deltaTime);
            else
                target.rotation = Quaternion.Slerp(target.rotation, latest.Rotation, 1f - Mathf.Exp(-rotSpeed * Time.deltaTime));
        }
    }
}

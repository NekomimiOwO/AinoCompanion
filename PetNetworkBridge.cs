using System.Collections;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace ElsaPetMod
{
    public sealed class PetNetworkBridge : MonoBehaviourPunCallbacks, IOnEventCallback
    {
        private const float RemoteMovingTimeout = 0.08f;
        private const float PositionThresholdSqr = 0.000025f;

        private readonly NetworkInterpolation playback = new();
        private readonly SnapshotCadence cadence = new();

        private PetCompanionController controller;
        private Rigidbody rb;

        private int? lastCarryStamp;

        private Vector3 lastPos;
        private float remoteMoveTimer;

        public bool IsRemoteMoving { get; private set; }

        private void Awake()
        {
            controller = GetComponent<PetCompanionController>();
            rb = GetComponent<Rigidbody>();

            lastPos = transform.position;
        }

        public void OnEvent(EventData photonEvent)
        {
            if (controller == null || photonView == null || photonView.ViewID <= 0) return;
            if (PetPhotonNetwork.TryReadSnapshot(photonEvent, photonView.ViewID, out var frame))
            {
                ApplyState(frame);
                return;
            }
            if (!PetPhotonNetwork.TryRead(photonEvent, out PetMessage message, out object[] data) ||
                data.Length == 0 || data[0] is not int petViewId || petViewId != photonView.ViewID)
            {
                return;
            }
            bool isHost = PhotonNetwork.IsMasterClient;
            bool fromHost = photonEvent.Sender == PhotonNetwork.MasterClient?.ActorNumber;
            switch (message)
            {
                case PetMessage.GiveItem when isHost && data is [_, int itemId] && itemId > 0 && itemId != petViewId:
                    if (PhotonView.Find(itemId) is PhotonView itemView &&
                        itemView.TryGetComponent(out PhysGrabObject item))
                        controller.TryGiveItem(item);
                    break;
                case PetMessage.CarryPlayer when isHost && data is [_, int playerId] && playerId > 0:
                    if (PhotonView.Find(playerId) is PhotonView playerView &&
                        playerView.TryGetComponent(out PlayerAvatar targetPlayer))
                        controller.TryCarryPlayer(targetPlayer);
                    break;
                case PetMessage.SyncCarry when fromHost && !isHost &&
                    data is [_, int stamp, int targetId, bool isPlayer, bool inheritScale] &&
                    targetId >= 0 && targetId != petViewId && !(isPlayer && inheritScale) &&
                    (targetId > 0 || (!isPlayer && !inheritScale)):
                    ApplyCarry(stamp, targetId, isPlayer, inheritScale);
                    break;
                case PetMessage.Petting when data is [_]:
                    controller.PetFromNetwork();
                    break;
                case PetMessage.SwitchOwner when isHost && data is [_] && controller.owner != null &&
                    controller.owner.photonView != null &&
                    controller.owner.photonView.ControllerActorNr == photonEvent.Sender:
                    controller.ManualSwitchOwner();
                    break;
                case PetMessage.Explode when fromHost && !isHost && data is [_, float delay] &&
                    delay >= -1f && delay <= 30f:
                    controller.StartExplodeCountdown(delay, true);
                    break;
                case PetMessage.Preferences when isHost &&
                    data is [_, int playerId, float followDistance, float stoppingDistance]:
                    ApplyClientPreferences(photonEvent.Sender, playerId, followDistance, stoppingDistance);
                    break;
            }
        }

        public override void OnMasterClientSwitched(Player newMasterClient)
        {
            playback.Reset();
            cadence.Reset();
            lastCarryStamp = null;
        }

        private void ApplyClientPreferences(int sender, int playerId, float followDistance, float stoppingDistance)
        {
            PhotonView playerView = PhotonView.Find(playerId);
            if (playerView == null || playerView.OwnerActorNr != sender ||
                !playerView.TryGetComponent(out PlayerAvatar _) ||
                !(followDistance >= 0.5f && followDistance <= 10f && stoppingDistance >= 0.1f && stoppingDistance <= 10f))
            {
                return;
            }
            controller.clientFollowDistances[playerId] = followDistance;
            controller.clientStoppingDistances[playerId] = stoppingDistance;
        }

        private void Start()
        {
            if (IsRemotePet())
            {
                StartCoroutine(SendPreferencesRoutine());
            }
        }

        private IEnumerator SendPreferencesRoutine()
        {
            while (IsRemotePet())
            {
                PhotonView localView = SemiFunc.PlayerAvatarLocal()?.photonView;
                if (localView != null && localView.ViewID > 0)
                {
                    PetPhotonNetwork.SendToHost(PetMessage.Preferences, photonView.ViewID, localView.ViewID,
                        PetSettings.FollowDistance?.Value ?? 2f, PetSettings.FollowStoppingDistance?.Value ?? 2f);
                    yield break;
                }
                yield return new WaitForSeconds(0.5f);
            }
        }

        private void ApplyCarry(int stamp, int targetId, bool isPlayer, bool inheritScale)
        {
            // A late snapshot cannot undo a reliable drop. A late pickup cannot undo a newer snapshot.
            if (lastCarryStamp.HasValue && !PetSnapshot.IsNewer(stamp, lastCarryStamp.Value)) return;
            lastCarryStamp = stamp;
            controller.NetworkSyncCarry(targetId, isPlayer, inheritScale);
        }

        private void ApplyState(PetSnapshot frame)
        {
            if (!playback.Receive(transform, frame)) return;
            if (frame.OwnerId == 0)
            {
                controller.owner = null;
            }
            else if (controller.owner == null || controller.owner.photonView == null ||
                     controller.owner.photonView.ViewID != frame.OwnerId)
            {
                PhotonView view = PhotonView.Find(frame.OwnerId);
                if (view != null && view.TryGetComponent(out PlayerAvatar owner))
                    controller.owner = owner;
                else
                    PetPhotonNetwork.Anomaly("Owner PhotonView unavailable. Will retry on the next snapshot.");
            }

            if (!controller.IsRecovering) controller.state = frame.State;
            ApplyCarry(frame.Stamp, frame.TargetId, frame.IsPlayer, frame.InheritScale);
        }

        private bool IsRemotePet()
        {
            return PetPhotonNetwork.InOnlineRoom && !PhotonNetwork.IsMasterClient;
        }
        private void Update()
        {
            if (IsRemotePet())
            {
                if (controller != null && controller.agent != null && controller.agent.enabled)
                {
                    controller.agent.enabled = false;
                }

                if (rb != null && !rb.isKinematic)
                {
                    rb.velocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    rb.isKinematic = true;
                    rb.useGravity = false;
                }

                // A INTERPOLAÇÃO NUNCA PARA:
                // Mesmo quando a sua mão pegar a pet, é o Host quem simula ela subindo para a mão.
                // O cliente interpola os snapshots do host, inclusive durante o grab.
                if (controller != null)
                {
                    playback.Render(transform);
                }
            }

            float movementSqr = (transform.position - lastPos).sqrMagnitude;
            lastPos = transform.position;

            if (movementSqr > PositionThresholdSqr)
                remoteMoveTimer = RemoteMovingTimeout;
            else
                remoteMoveTimer -= Time.deltaTime;

            IsRemoteMoving = remoteMoveTimer > 0f;

            if (!PetPhotonNetwork.InOnlineRoom || !PhotonNetwork.IsMasterClient ||
                PhotonNetwork.CurrentRoom.PlayerCount < 2)
            {
                return;
            }

            double now = Time.timeAsDouble;
            if (controller != null && photonView != null && photonView.ViewID > 0 && cadence.Ready(now))
                SendStateSnapshot(now);
        }

        private void SendStateSnapshot(double now)
        {
            var frame = new PetSnapshot
            {
                PetId = photonView.ViewID,
                OwnerId = controller.owner != null && controller.owner.photonView != null
                    ? controller.owner.photonView.ViewID : 0,
                State = controller.state,
                Position = transform.position,
                Rotation = transform.rotation
            };
            controller.FillCarry(ref frame);
            if (!cadence.ShouldSend(now, frame)) return;

            frame.AtRest = cadence.IsAtRest(now, frame);
            frame.Stamp = controller.NextNetworkStamp(frame.AtRest);
            byte[] bytes = frame.Encode();
            if (bytes == null)
            {
                PetPhotonNetwork.Anomaly("Skipped invalid outgoing movement snapshot.");
                return;
            }
            if (PetPhotonNetwork.SendSnapshot(bytes))
            {
                cadence.Sent(now, frame);
                PetNetworkProfiler.RecordSend(bytes.Length);
            }
        }
    }
}

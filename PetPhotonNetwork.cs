using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;

namespace ElsaPetMod
{
    internal enum PetMessage : byte
    {
        GiveItem = 2,
        Petting,
        CarryPlayer,
        SyncCarry,
        SwitchOwner,
        Spawn,
        RequestSync,
        Explode,
        Preferences
    }

    internal static class PetPhotonNetwork
    {
        private const byte EventCode = 173;
        // PUN event codes are shared with other mods. This also identifies our protocol version.
        private const long Protocol = 0x41694368616E0002L;
        private static readonly RaiseEventOptions Others = new RaiseEventOptions { Receivers = ReceiverGroup.Others };
        private static readonly RaiseEventOptions Host = new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient };

        internal static bool InOnlineRoom =>
            PhotonNetwork.InRoom && PhotonNetwork.IsConnectedAndReady && !PhotonNetwork.OfflineMode;

        internal static bool SendToOthers(PetMessage message, params object[] data) =>
            Send(message, data, Others, SendOptions.SendReliable);

        internal static bool SendToHost(PetMessage message, params object[] data) =>
            Send(message, data, Host, SendOptions.SendReliable);

        internal static bool SendToActor(int actorNumber, PetMessage message, params object[] data) =>
            Send(message, data, new RaiseEventOptions { TargetActors = new[] { actorNumber } }, SendOptions.SendReliable);

        internal static bool SendSnapshot(byte[] data) =>
            InOnlineRoom && PhotonNetwork.RaiseEvent(EventCode, data, Others, SendOptions.SendUnreliable);

        internal static bool TryReadSnapshot(EventData evt, int petId, out PetSnapshot snapshot)
        {
            snapshot = default;
            if (evt.Code != EventCode || evt.CustomData is not byte[] bytes ||
                !PetSnapshot.HasSignature(bytes) || !InOnlineRoom || PhotonNetwork.IsMasterClient ||
                evt.Sender <= 0 || evt.Sender != PhotonNetwork.MasterClient?.ActorNumber)
                return false;

            if (!PetSnapshot.TryDecode(bytes, petId, out snapshot))
            {
                Anomaly("Discarded malformed snapshot, invalid transform or mismatched pet ID.");
                return false;
            }
            PetNetworkProfiler.RecordReceive(bytes.Length);
            return true;
        }

        private static double nextLogTime;

        internal static void Anomaly(string message)
        {
            if (PetSettings.EnableDebugLogs?.Value != true || UnityEngine.Time.unscaledTimeAsDouble < nextLogTime)
                return;
            nextLogTime = UnityEngine.Time.unscaledTimeAsDouble + 2;
            Plugin.LogDebug(Plugin.LogCategory.AiNet, message);
        }

        private static bool Send(PetMessage message, object[] data, RaiseEventOptions target, SendOptions options) =>
            InOnlineRoom && PhotonNetwork.RaiseEvent(EventCode, new object[] { Protocol, (byte)message, data }, target, options);

        internal static bool TryRead(EventData photonEvent, out PetMessage message, out object[] data)
        {
            message = default;
            data = null;
            if (photonEvent.Code != EventCode ||
                photonEvent.CustomData is not object[] envelope ||
                envelope is not [Protocol, byte kind, object[] payload] ||
                !InOnlineRoom || photonEvent.Sender <= 0 ||
                PhotonNetwork.CurrentRoom.GetPlayer(photonEvent.Sender) == null)
            {
                return false;
            }

            message = (PetMessage)kind;
            data = payload;
            return true;
        }
    }
}

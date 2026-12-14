using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ElsaPetMod
{
    public class NetworkShadowDebugger : MonoBehaviour
    {
        [Header("Configurações do Fantasma")]
        public Transform realAiChan;
        public Transform ghostAiChan;
        public Vector3 ghostOffset = new Vector3(1.5f, 0f, 0f);

        [Header("Simulação de Internet Ruim")]
        public float simulatedPingMs = 150f;
        public float simulatedJitterMs = 20f; // Nova variável
        [Range(0f, 100f)]
        public float packetLossPercent = 5f;
        public float networkTickRate = 20f;

        private struct NetworkPacket
        {
            public Vector3 position;
            public Quaternion rotation;
            public int stamp;
            public double arrival;
        }

        private Queue<NetworkPacket> packetsInTransit = new Queue<NetworkPacket>();
        private double nextSendTime;

        private readonly NetworkInterpolation playback = new();

        void Start()
        {
            if (ghostAiChan != null)
            {
                foreach (Collider col in ghostAiChan.GetComponentsInChildren<Collider>(true))
                    col.enabled = false;
                foreach (Rigidbody rb in ghostAiChan.GetComponentsInChildren<Rigidbody>(true))
                {
                    rb.isKinematic = true;
                    rb.detectCollisions = false;
                }
            }
        }

        void Update()
        {
            if (realAiChan == null || ghostAiChan == null) return;

            // LÊ EM TEMPO REAL AS CONFIGURAÇÕES (Resolve o bug do BepInEx não atualizar)
            if (PetSettings.ShadowPacketLoss != null) packetLossPercent = PetSettings.ShadowPacketLoss.Value;
            if (PetSettings.ShadowSimulatedPing != null) simulatedPingMs = PetSettings.ShadowSimulatedPing.Value;
            if (PetSettings.ShadowSimulatedJitter != null) simulatedJitterMs = PetSettings.ShadowSimulatedJitter.Value;

            double now = Time.timeAsDouble;
            if (now >= nextSendTime)
            {
                nextSendTime = now + 1.0 / networkTickRate;
                if (Random.Range(0f, 100f) >= packetLossPercent)
                {
                    packetsInTransit.Enqueue(new NetworkPacket
                    {
                        position = realAiChan.position,
                        rotation = realAiChan.rotation,
                        stamp = unchecked((int)(long)(now * 1000)),
                        arrival = now + (simulatedPingMs + Random.Range(0f, simulatedJitterMs)) / 1000.0
                    });
                }
            }

            while (packetsInTransit.Count > 0 && packetsInTransit.Peek().arrival <= now)
            {
                var packet = packetsInTransit.Dequeue();
                playback.Receive(ghostAiChan, new PetSnapshot
                {
                    Position = packet.position + ghostOffset, Rotation = packet.rotation, Stamp = packet.stamp
                });
            }
            playback.Render(ghostAiChan);
        }
    }
}

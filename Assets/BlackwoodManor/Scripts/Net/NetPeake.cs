using Blackwood.AI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Blackwood.Net
{
    /// <summary>Server điều khiển Bà Peake. Máy khách chỉ phát hình ảnh và tư thế theo trạng thái nhận được.</summary>
    public class NetPeake : NetworkBehaviour
    {
        private readonly NetworkVariable<HousekeeperState> state = new NetworkVariable<HousekeeperState>();
        private readonly NetworkVariable<bool> blinded = new NetworkVariable<bool>();
        private readonly NetworkVariable<bool> beingLit = new NetworkVariable<bool>();
        private readonly NetworkVariable<bool> immune = new NetworkVariable<bool>();
        private readonly NetworkVariable<byte> exposure = new NetworkVariable<byte>();
        private readonly NetworkVariable<ulong> target = new NetworkVariable<ulong>(ulong.MaxValue);
        private readonly NetworkVariable<ulong> lamp = new NetworkVariable<ulong>(ulong.MaxValue);
        private HousekeeperAI ai;
        private NavMeshAgent agent;
        private bool aiWasEnabled;
        private bool agentWasEnabled;

        public HousekeeperState State => state.Value;
        public bool Blinded => blinded.Value;
        public bool BeingLit => beingLit.Value;
        public bool Immune => immune.Value;
        public float Exposure => exposure.Value / 255f;
        public NetPlayerProxy Target => FindProxy(target.Value);
        public NetPlayerProxy Lamp => FindProxy(lamp.Value);

        public override void OnNetworkSpawn()
        {
            ai = GetComponent<HousekeeperAI>();
            agent = GetComponent<NavMeshAgent>();
            if (IsServer)
            {
                // Xương đầu quyết định tầm nhìn/đèn pin của Bà Peake; không được cull khi không máy nào đang nhìn thấy bà.
                var anim = GetComponentInChildren<Animator>(true);
                if (anim != null) anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                return;
            }
            aiWasEnabled = ai.enabled;
            agentWasEnabled = agent.enabled;
            ai.enabled = false;
            agent.enabled = false;
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer || ai == null || agent == null) return;
            agent.enabled = agentWasEnabled;
            ai.enabled = aiWasEnabled;
        }

        private void LateUpdate()
        {
            if (!IsSpawned || !IsServer) return;
            state.Value = ai.State;
            blinded.Value = ai.BlindedStun;
            beingLit.Value = ai.BeingLit;
            immune.Value = ai.LightImmune;
            exposure.Value = (byte)Mathf.RoundToInt(ai.LightExposure01 * 255f);
            target.Value = ai.SeesPlayer && ai.CoopTarget != null ? ai.CoopTarget.OwnerClientId : ulong.MaxValue;
            lamp.Value = ai.BeingLit && ai.CoopLamp != null ? ai.CoopLamp.OwnerClientId : ulong.MaxValue;
        }

        private static NetPlayerProxy FindProxy(ulong owner)
        {
            foreach (var proxy in NetPlayerProxy.ActiveProxies)
                if (proxy.OwnerClientId == owner) return proxy;
            return null;
        }
    }
}

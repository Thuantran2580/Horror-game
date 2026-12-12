using Blackwood.AI;
using Blackwood.Core;
using Blackwood.Items;
using Unity.Netcode;
using UnityEngine;

namespace Blackwood.Net
{
    public partial class NetPlayerProxy
    {
        private readonly NetworkVariable<bool> hiding = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<float> eyeHeight = new NetworkVariable<float>(
            1.6f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private float batteryDrainPending;
        private float lastNoiseTime = float.NegativeInfinity;
        private float lastNoiseRadius;
        private readonly NetworkVariable<float> flashlightCharge = new NetworkVariable<float>(
            1f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public float FlashlightCharge => flashlightCharge.Value;
        public float RecentNoise => Mathf.Max(0f, 1f - (Time.time - lastNoiseTime) / 4f) * lastNoiseRadius;

        public bool IsHidingFromPeake => hiding.Value;
        public Vector3 EyePosition => transform.position + Vector3.up * Mathf.Clamp(eyeHeight.Value, 0.2f, 2.1f);
        public Vector3 BeamPosition => flashlightMount != null ? flashlightMount.position : EyePosition;
        public Vector3 BeamDirection => transform.rotation * (Quaternion.Euler(cameraPitch.Value, 0f, 0f) * Vector3.forward);

        private void StartPeakeSignals()
        {
            if (IsOwner) GameEvents.NoiseEmitted += ForwardNoise;
        }

        private void StopPeakeSignals() => GameEvents.NoiseEmitted -= ForwardNoise;

        private void SyncPeakeSignals()
        {
            hiding.Value = HidingSpot.Current != null;
            float charge = BatteryPool.Instance != null ? BatteryPool.Instance.Fraction(CellType.D) : 1f;
            if (Mathf.Abs(charge - flashlightCharge.Value) >= 0.02f || (charge <= 0f && flashlightCharge.Value > 0f))
                flashlightCharge.Value = charge;
            if (localPlayer.playerCamera == null || hiding.Value) return;
            float height = Mathf.Clamp(localPlayer.playerCamera.position.y - localPlayer.transform.position.y, 0.2f, 2.1f);
            if (Mathf.Abs(height - eyeHeight.Value) > 0.08f) eyeHeight.Value = height;
        }

        private void ForwardNoise(Vector3 position, float radius, NoiseType type)
        {
            if (!IsSpawned || IsDown || !GameFlow.IsPlaying || reportingRemoteNoise) return;
            if (!IsServer) ReportNoiseRpc(position, radius, type);
            else if ((transform.position - position).sqrMagnitude <= 36f) RecordNoise(radius);
        }

        private static bool reportingRemoteNoise;

        private void RecordNoise(float radius)
        {
            lastNoiseRadius = radius;
            lastNoiseTime = Time.time;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner, Delivery = RpcDelivery.Unreliable)]
        private void ReportNoiseRpc(Vector3 position, float radius, NoiseType type)
        {
            if (!CoopRules.CanActOnServer(IsServer, IsSpawned, GameFlow.IsPlaying) ||
                IsDown || !(radius > 0f && radius <= 60f)) return;
            // Chừa khoảng sai số vị trí mạng và những vật gây tiếng động trong tầm tay.
            if (!((transform.position - position).sqrMagnitude <= 36f)) return;
            RecordNoise(radius);
            reportingRemoteNoise = true;
            try { GameEvents.RaiseNoise(position, radius, type); }
            finally { reportingRemoteNoise = false; }
        }

        internal void SuggestLightRepel()
        {
            if (IsServer && IsSpawned && IsFlashlightLit) SuggestLightRepelRpc();
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void SuggestLightRepelRpc()
        {
            if (GameFlow.IsPlaying && !IsDown)
                HousekeeperAI.ShowLightRepelHint();
        }

        internal void DrainBeamBattery(float amount)
        {
            batteryDrainPending += amount;
            if (batteryDrainPending < 0.05f) return;
            DrainBeamBatteryRpc(batteryDrainPending);
            batteryDrainPending = 0f;
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void DrainBeamBatteryRpc(float amount) => BatteryPool.Instance?.Drain(CellType.D, amount);
    }
}

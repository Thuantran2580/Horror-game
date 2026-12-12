using Blackwood.Core;
using Blackwood.Story;
using Unity.Netcode;
using UnityEngine;

namespace Blackwood.Net
{
    public static class NetStorySync
    {
        public static NetPlayerProxy LocalPlayer =>
            NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening &&
            NetworkManager.Singleton.IsClient
                ? NetworkManager.Singleton.LocalClient?.PlayerObject?.GetComponent<NetPlayerProxy>()
                : null;

        public static void Flush()
        {
            var session = CoopSessionManager.Instance;
            if (session != null) session.SendStoryIfNeeded(force: true);
        }

        // Gọi từ hiệu ứng thật trên từng máy sau khi đốm sáng đã bắt đầu bay.
        public static void ObserveRelease(string childKey)
        {
            if (childKey == "ollie") LocalPlayer?.RecordLocalRelease();
        }
    }

    public partial class NetPlayerProxy
    {
        private const double RespawnRetryDelay = 2.0;
        private const float RespawnArrivalDistanceSquared = 0.5f * 0.5f;
        private readonly NetworkVariable<bool> down = new NetworkVariable<bool>();
        public bool IsDown => down.Value;
        internal bool OwnerSawRelease { get; private set; }
        private bool boundStory;
        private bool deathNoticeActive;
        private bool deathEventsRaised;
        private double? deathEffectStartedAt;
        private float deathEffectDuration;
        private bool deathEffectShowsImage;
        private DeathScreenManager deathPresentation;
        private bool respawnPending;
        private bool respawnAcknowledged;
        private bool respawnArrivalConfirmed;
        private uint respawnSequence;
        private uint appliedRespawn;
        private uint completedRespawn;
        private float respawnConfirmedPitch;
        private double nextRespawnRetry;
        internal bool PlaysEvelyn { get; set; }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        internal void EnterMatchRpc(bool playsEvelyn) => CoopSessionManager.Instance?.EnterCoopMatch(playsEvelyn);

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        internal void ReceiveStoryRpc(string json)
        {
            if (IsServer || !IsOwner) return;
            var story = M0SliceController.Instance;
            if (story == null || !story.ApplyNetworkSnapshot(json)) return;
            if (!boundStory)
            {
                boundStory = true;
                Debug.Log($"NET STORY SYNC OK (client={OwnerClientId}, day={story.Loop.currentDay}, period={story.Loop.period})");
            }
        }

        internal void RecordLocalRelease()
        {
            if (IsOwner && IsSpawned) ConfirmReleaseRpc();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ConfirmReleaseRpc()
        {
            if (CoopRules.CanActOnServer(IsServer, IsSpawned, GameFlow.IsPlaying))
                OwnerSawRelease = true;
        }

        public bool TryCatch()
        {
            var story = M0SliceController.Instance;
            if (!IsServer || !IsSpawned || IsDown || story == null || !story.Active ||
                story.IsCampaignEnded || !GameFlow.IsPlaying) return false;
            down.Value = true;
            story.ApplyCoopCatchPenalty();
            NetStorySync.Flush();
            if (!story.IsCampaignEnded) ShowDeathRpc();
            return true;
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void ShowDeathRpc()
        {
            if (!IsOwner || !IsSpawned || deathNoticeActive || !CanShowCoopDeath) return;

            var pause = FindFirstObjectByType<Blackwood.UI.PauseMenu>();
            if (pause != null && pause.IsOpen) pause.Resume();
            ModalUI.CloseAll();
            deathNoticeActive = true;
            ModalUI.Open(this);
            UpdateDeathPresentation();
        }

        private static bool CanShowCoopDeath => CoopSessionManager.Instance?.IsInCoopGame == true &&
            M0SliceController.Instance?.IsCampaignEnded != true;

        private void UpdateDeathPresentation()
        {
            if (!deathNoticeActive) return;
            if (!CanShowCoopDeath)
            {
                ClearDeathNotice();
                return;
            }
            if (!GameFlow.IsPlaying) return;
            ModalUI.Open(this);

            var deathScreen = DeathScreenManager.Instance;
            if (deathPresentation != null && deathPresentation == deathScreen &&
                deathPresentation.MaintainCoopDeathPresentation()) return;

            if (deathPresentation != null && deathPresentation != deathScreen)
                deathPresentation.HideAllImmediate();
            deathPresentation = null;
            // Manager hiện tại cần thấy trạng thái lỗi trước khi dọn giao diện cũ.
            if (deathScreen == null || !deathScreen.EnsureCoopDeathUI()) return;

            bool firstPresentation = !deathEventsRaised;
            deathEventsRaised = true;
            deathPresentation = deathScreen;
            if (firstPresentation) GameEvents.RaisePlayerCaught();
            if (!deathNoticeActive || deathScreen == null || !deathScreen.CanPresentCoopDeath) return;

            // Giữ mốc hiệu ứng trên proxy để cả manager thay thế cũng tiếp tục cùng một lượt bắt.
            bool playEffect = !deathEffectStartedAt.HasValue;
            if (playEffect)
            {
                deathEffectStartedAt = Time.timeAsDouble;
                deathEffectDuration = deathScreen.CoopJumpscareDuration;
                deathEffectShowsImage = deathScreen.CoopJumpscareImageEnabled;
            }
            deathScreen.BeginCoopDeath(deathEffectStartedAt.Value, deathEffectDuration, deathEffectShowsImage, playEffect);
        }

        internal void ClearDeathNotice()
        {
            deathNoticeActive = false;
            deathEventsRaised = false;
            deathEffectStartedAt = null;
            if (deathPresentation != null) deathPresentation.HideAllImmediate();
            deathPresentation = null;
            ModalUI.Close(this);
        }

        internal void RequestRespawn()
        {
            if (IsOwner && IsSpawned && GameFlow.IsPlaying && CanShowCoopDeath &&
                deathNoticeActive && deathPresentation != null && deathPresentation.CanUseCoopDeathControls)
                RequestRespawnRpc();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void RequestRespawnRpc()
        {
            var story = M0SliceController.Instance;
            if (!CoopRules.CanActOnServer(IsServer, IsSpawned, GameFlow.IsPlaying) ||
                !IsDown || respawnPending || story == null || story.IsCampaignEnded ||
                !story.TryGetHaleRespawnPose(out var basePos, out _, out _)) return;
            respawnPending = true;
            respawnAcknowledged = false;
            respawnArrivalConfirmed = false;
            respawnSequence++;
            CoopRules.ComputeCoopSpawnPose(basePos, PlaysEvelyn, out var pos, out var rot, out var pitch);
            SendRespawn(pos, rot, pitch);
        }

        private void SendRespawn(Vector3 pos, Quaternion rot, float pitch)
        {
            nextRespawnRetry = Time.unscaledTimeAsDouble + RespawnRetryDelay;
            RespawnAtBedRpc(respawnSequence, pos, rot, pitch);
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void RespawnAtBedRpc(uint sequence, Vector3 pos, Quaternion rot, float pitch)
        {
            if (!GameFlow.IsPlaying || !CanShowCoopDeath || !IsOwner || !IsSpawned ||
                !deathNoticeActive || sequence == completedRespawn) return;
            var deathScreen = DeathScreenManager.Instance;
            CacheLocalPlayer();
            if (deathScreen == null || localPlayer == null) return;
            if (appliedRespawn != sequence ||
                (localPlayer.transform.position - pos).sqrMagnitude > RespawnArrivalDistanceSquared)
                deathScreen.PlaceForRespawn(pos, rot, pitch);

            if ((localPlayer.transform.position - pos).sqrMagnitude > RespawnArrivalDistanceSquared) return;

            // Gửi lại cả vị trí nếu server chưa thấy proxy đến giường.
            SyncFromLocalPlayer(force: true);
            appliedRespawn = sequence;
            AcknowledgeRespawnRpc(sequence);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void AcknowledgeRespawnRpc(uint sequence)
        {
            if (CoopRules.CanActOnServer(IsServer, IsSpawned, GameFlow.IsPlaying) &&
                respawnPending && sequence == respawnSequence)
                respawnAcknowledged = true;
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void ConfirmRespawnRpc(uint sequence, float pitch)
        {
            if (!IsOwner || !IsSpawned || !CanShowCoopDeath || sequence != appliedRespawn) return;
            if (sequence != completedRespawn)
            {
                var deathScreen = DeathScreenManager.Instance;
                if (!GameFlow.IsPlaying || deathScreen == null || !deathScreen.isActiveAndEnabled ||
                    !deathScreen.TryCompleteCoopRespawn(pitch)) return;
                completedRespawn = sequence;
                ClearDeathNotice();
            }
            AcknowledgeRespawnCompletionRpc(sequence);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void AcknowledgeRespawnCompletionRpc(uint sequence)
        {
            if (!CoopRules.CanActOnServer(IsServer, IsSpawned, GameFlow.IsPlaying) || !respawnPending ||
                !respawnArrivalConfirmed || sequence != respawnSequence) return;
            respawnPending = false;
            down.Value = false;
        }

        internal void CheckRespawnArrival()
        {
            if (!respawnPending || !CanShowCoopDeath ||
                !CoopRules.CanActOnServer(IsServer, IsSpawned, GameFlow.IsPlaying)) return;
            if (respawnArrivalConfirmed)
            {
                if (Time.unscaledTimeAsDouble >= nextRespawnRetry)
                    SendRespawnConfirmation();
                return;
            }

            var story = M0SliceController.Instance;
            if (story == null || story.IsCampaignEnded ||
                !story.TryGetHaleRespawnPose(out var basePos, out _, out _)) return;
            CoopRules.ComputeCoopSpawnPose(basePos, PlaysEvelyn, out var pos, out var rot, out var pitch);
            // ACK và vị trí mạng có thể đến server ở các tick khác nhau.
            if (respawnAcknowledged && (transform.position - pos).sqrMagnitude <= RespawnArrivalDistanceSquared)
            {
                respawnArrivalConfirmed = true;
                respawnConfirmedPitch = pitch;
                SendRespawnConfirmation();
                return;
            }

            // Gửi lại vị trí cho người chơi vẫn đang chờ xác nhận hồi sinh.
            if (Time.unscaledTimeAsDouble >= nextRespawnRetry)
                SendRespawn(pos, rot, pitch);
        }

        private void SendRespawnConfirmation()
        {
            nextRespawnRetry = Time.unscaledTimeAsDouble + RespawnRetryDelay;
            ConfirmRespawnRpc(respawnSequence, respawnConfirmedPitch);
        }
    }
}

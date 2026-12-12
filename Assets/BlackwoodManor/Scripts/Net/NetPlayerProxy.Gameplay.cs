using System.Collections;
using Blackwood.AI;
using Blackwood.Core;
using Blackwood.Interaction;
using Blackwood.Story;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackwood.Net
{
    public partial class NetPlayerProxy
    {
        // Tầm E trong BW_Main là 2,2 m, chừa 0,35 m cho độ trễ của NetworkTransform.
        private const float InteractionRange = 2.55f;

        public static NetPlayerProxy InteractionActor { get; private set; }
        private static NetPlayerProxy RemoteActor => InteractionActor != null && !InteractionActor.IsOwner
            ? InteractionActor : null;

        private M0SleepBedInteractable votedBed;
        private Collider votedBedCollider;
        private int voteDay;
        private bool voteNight;
        private Coroutine voteRoutine;

        /// <summary>Trả true khi phiên mạng sở hữu thao tác E, kể cả khi proxy chưa spawn.</summary>
        public static bool TryRequestInteraction(IInteractable target)
        {
            if (CoopSessionManager.Instance?.IsListening != true) return false;
            var proxy = NetStorySync.LocalPlayer;
            if (GameFlow.IsPlaying && proxy != null && proxy.IsSpawned && !proxy.IsDown)
                proxy.InteractRpc(SceneInteractionId.For(target));
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void InteractRpc(string id)
        {
            var ctrl = M0SliceController.Instance;
            if (!CoopRules.CanActOnServer(IsServer, IsSpawned, GameFlow.IsPlaying) || IsDown || IsHidingFromPeake || ctrl == null ||
                !ctrl.Active || ctrl.Loop == null || ctrl.IsCampaignEnded) return;
            var target = SceneInteractionId.Resolve(id, SceneManager.GetActiveScene());
            if (!(target is MonoBehaviour component) || !component.isActiveAndEnabled) return;
            var collider = InReach(component);
            if (collider == null) return;

            // Việc trốn điều khiển camera/rig riêng, chỉ máy sở hữu mới được đặt PlayerState.
            if (target is HidingSpot spot && !IsOwner)
            {
                if (spot.HidingPoint != null) OpenLocalInteractionRpc(id);
                return;
            }

            if (!target.CanInteract()) return;
            if (target is M0CalendarInteractable && !IsOwner)
            {
                OpenLocalInteractionRpc(id);
                return;
            }
            if (target is M0SleepBedInteractable bed && !AcceptSleepVote(bed, collider)) return;

            var previous = InteractionActor;
            InteractionActor = this;
            try
            {
                target.Interact();
                ctrl.MarkNetworkChange();
                NetStorySync.Flush();
            }
            finally
            {
                InteractionActor = previous;
            }
        }

        private Collider InReach(MonoBehaviour target)
        {
            var eye = EyePosition;
            foreach (var collider in target.GetComponentsInChildren<Collider>())
            {
                if (!collider.enabled || collider.GetComponentInParent<IInteractable>() != (IInteractable)target) continue;
                Vector3 nearest = collider is MeshCollider mesh && !mesh.convex
                    ? collider.bounds.ClosestPoint(eye) : collider.ClosestPoint(eye);
                Vector3 delta = nearest - eye;
                float distance = delta.magnitude;
                if (distance > InteractionRange) continue;
                bool blocked = false;
                if (distance > 0.08f)
                {
                    foreach (var hit in Physics.RaycastAll(eye, delta / distance, distance - 0.08f, ~0,
                                 QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider.transform.IsChildOf(target.transform) ||
                            hit.collider.GetComponentInParent<NetPlayerProxy>() != null ||
                            hit.collider.GetComponentInParent<PlayerController>() != null) continue;
                        blocked = true;
                        break;
                    }
                }
                if (!blocked) return collider;
            }
            return null;
        }

        private bool AcceptSleepVote(M0SleepBedInteractable bed, Collider collider)
        {
            var loop = M0SliceController.Instance.Loop;
            votedBed = bed;
            votedBedCollider = collider;
            voteDay = loop.currentDay;
            voteNight = loop.IsNight;
            if (voteRoutine == null) voteRoutine = StartCoroutine(WatchSleepVote());
            int votes = 0;
            foreach (var peer in ActiveProxies)
                if (peer != null && peer.IsSpawned && peer.votedBed == bed && peer.HasValidVote()) votes++;
            if (!CoopRules.HasSleepConsensus(votes))
            {
                WaitingForSleepRpc();
                return false;
            }
            foreach (var peer in ActiveProxies) if (peer != null) peer.votedBed = null;
            return true;
        }

        private IEnumerator WatchSleepVote()
        {
            while (HasValidVote()) yield return null;
            votedBed = null;
            voteRoutine = null;
        }

        private bool HasValidVote()
        {
            var loop = M0SliceController.Instance?.Loop;
            if (loop == null || votedBed == null || votedBedCollider == null) return false;
            return CoopRules.IsSleepVoteValid(CoopRules.CanActOnServer(IsServer, IsSpawned, GameFlow.IsPlaying) &&
                !IsDown && !IsHidingFromPeake, voteDay == loop.currentDay, voteNight == loop.IsNight,
                votedBedCollider.bounds.SqrDistance(EyePosition) <= InteractionRange * InteractionRange);
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void WaitingForSleepRpc() => BlackwoodHUD.Toast(T.Get("net.sleep.waiting"));

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void OpenLocalInteractionRpc(string id)
        {
            var target = SceneInteractionId.Resolve(id, SceneManager.GetActiveScene());
            if ((target is HidingSpot || target is M0CalendarInteractable) && target.CanInteract()) target.Interact();
        }

        public static bool ForwardToast(string text)
        {
            if (RemoteActor == null) return false;
            RemoteActor.ToastRpc(text);
            return true;
        }

        public static bool ForwardSubtitle(string text, float duration)
        {
            if (RemoteActor == null) return false;
            RemoteActor.SubtitleRpc(text, duration);
            return true;
        }

        public static bool ForwardNote(string title, string body)
        {
            if (RemoteActor == null) return false;
            RemoteActor.NoteRpc(title, body);
            return true;
        }

        public static bool ForwardDocument(string documentId)
        {
            if (RemoteActor == null) return false;
            RemoteActor.DocumentRpc(documentId);
            return true;
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void ToastRpc(string text) => BlackwoodHUD.Toast(text);

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void SubtitleRpc(string text, float duration) => BlackwoodHUD.Subtitle(text, duration);

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void NoteRpc(string title, string body) => M0SliceController.Instance?.ShowNotePopup(title, body);

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void DocumentRpc(string id)
        {
            var document = GameManager.Instance?.Database?.Find(id);
            if (document != null) DocumentReaderUI.Instance?.Open(document);
        }

        public static void PublishDoor(DoorInteractable door, float sign)
        {
            var nm = Unity.Netcode.NetworkManager.Singleton;
            if (nm == null || !nm.IsServer || !nm.IsListening || ActiveProxies.Count == 0) return;
            foreach (var proxy in ActiveProxies)
            {
                if (proxy == null || !proxy.IsSpawned) continue;
                proxy.DoorStateRpc(SceneInteractionId.For(door), door.IsOpen, door.IsLocked, sign);
                break;
            }
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void DoorStateRpc(string id, bool open, bool locked, float sign)
        {
            if (SceneInteractionId.Resolve(id, SceneManager.GetActiveScene()) is DoorInteractable door)
                door.ApplyNetworkState(open, locked, sign);
        }
    }
}

using System.Collections;
using Blackwood.Core;
using UnityEngine;
using UnityEngine.AI;
namespace Blackwood.Interaction
{
    /// <summary>
    /// Cửa bản lề (port ý tưởng từ FpsHorrorKit.DoorSystem). Có thể khóa bằng chìa (keyId) hoặc khóa cứng.
    /// Đặt component lên pivot bản lề; collider cửa nằm trong con.
    /// </summary>
    public class DoorInteractable : MonoBehaviour, IInteractable, ISaveParticipant
    {
        [Tooltip("Id duy nhất trong scene (lưu trạng thái mở khóa)")]
        [SerializeField] private string doorId = "Door_";
        [SerializeField] private bool locked = false;
        [Tooltip("Id chìa mở được cửa này. Để trống = khóa cứng (chỉ mở bằng script/cheat)")]
        [SerializeField] private string keyId = "";
        [Tooltip("Key trong TextTable cho thông báo khi cửa khóa")]
        [SerializeField] private string lockedTextKey = "prompt.locked";
        [Tooltip("Key trong TextTable cho tên chìa khóa (hiện khi mở khóa)")]
        [SerializeField] private string keyNameTextKey = "";
        [SerializeField] private float openAngle = 100f;
        [SerializeField] private float openDuration = 0.6f;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;
        [SerializeField] private AudioClip lockedClip;
        [Tooltip("Bật khi mở cửa lần đầu (tùy chọn)")]
        [SerializeField] private StoryFlag flagOnFirstOpen = StoryFlag.None;
        [Tooltip("Cánh còn lại của cửa đôi: mở/đóng/khóa cùng lúc")]
        [SerializeField] private DoorInteractable linkedDoor;
        [Tooltip("Cửa khóa ranh giới vĩnh viễn: không bị mở khóa khi nạp save cũ")]
        [SerializeField] private bool keepLockedOnLoad = false;

        private bool isOpen;
        private float leafSide = 1f;
        private bool propagating;
        private Quaternion closedRot;
        private bool hingeReady;
        private Coroutine anim;
        private AudioSource audioSource;
        private NavMeshObstacle navObstacle;

        public string DoorId => doorId;
        public bool IsLocked => locked;
        public bool IsOpen => isOpen;

        public bool KeepLockedOnLoad => keepLockedOnLoad;
        public void SetKeepLockedOnLoad(bool value) => keepLockedOnLoad = value;
        public void Configure(string id, bool isLocked, string key, string lockedKey, string keyNameKey)
        {
            doorId = id; locked = isLocked; keyId = key; lockedTextKey = lockedKey; keyNameTextKey = keyNameKey;
            SyncObstacle();
        }

        public void SetLinked(DoorInteractable other) => linkedDoor = other;
        public void SetClips(AudioClip open, AudioClip close, AudioClip lockedSnd) { openClip = open; closeClip = close; lockedClip = lockedSnd; }

        private void Awake()
        {
            closedRot = transform.localRotation;
            // Cánh nằm phía +x hay -x của bản lề (cánh gốc Villa1_Door_A trải về -x)
            leafSide = GetLeafSide();
            if (!Net.ServerBootstrap.IsRequested) SetupAudio();
            SetupObstacle();
            hingeReady = true;
            if (isOpen) transform.localRotation = TargetRotation;
        }

        private float GetLeafSide()
        {
            var renderer = GetComponentInChildren<Renderer>(true);
            return renderer != null && transform.InverseTransformPoint(renderer.bounds.center).x < 0f ? -1f : 1f;
        }

        private void SetupAudio()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 1f;
                audioSource.playOnAwake = false;
                audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
                audioSource.minDistance = 1.5f;
                audioSource.maxDistance = 20f;
            }
        }

        private void Start() => SyncObstacle();

        public string Prompt
        {
            get
            {
                if (locked)
                {
                    if (!string.IsNullOrEmpty(keyId) && KeyRing.Instance != null && KeyRing.Instance.Has(keyId))
                        return T.Format("prompt.unlock_with", T.Get(keyNameTextKey));
                    return T.Get(lockedTextKey);
                }
                return T.Get(isOpen ? "prompt.close_door" : "prompt.open_door");
            }
        }

        public bool CanInteract() => true;

        public void Interact()
        {
            if (locked)
            {
                if (!string.IsNullOrEmpty(keyId) && KeyRing.Instance != null && KeyRing.Instance.Has(keyId))
                {
                    locked = false;
                    Toggle();
                }
                else PlayDoorSound(lockedClip);
                return;
            }
            Toggle();
        }

        public void Unlock()
        {
            locked = false;
            SyncObstacle();
            Net.NetPlayerProxy.PublishDoor(this, openSign);
            if (linkedDoor != null && !propagating) { propagating = true; linkedDoor.Unlock(); propagating = false; }
        }

        public void ForceOpen()
        {
            locked = false;
            SyncObstacle();
            if (!isOpen) Toggle();
        }

        /// <summary>AI mở cửa chưa khóa để đi qua thay vì xuyên cánh cửa.</summary>
        public bool OpenByAI(Vector3 openerPos)
        {
            if (locked || isOpen) return false;
            Toggle(openerPos);
            return true;
        }

        /// <summary>Đóng sầm và khóa cứng (ví dụ cửa chính sau khi Vy bước vào).</summary>
        public void CloseAndLock(string newLockedTextKey = null)
        {
            locked = true;
            keyId = "";
            if (isOpen) Toggle();
            SyncObstacle();
            if (!string.IsNullOrEmpty(newLockedTextKey)) lockedTextKey = newLockedTextKey;
            Net.NetPlayerProxy.PublishDoor(this, openSign);
            if (linkedDoor != null && !propagating)
            {
                propagating = true;
                try { linkedDoor.CloseAndLock(newLockedTextKey); }
                finally { propagating = false; }
            }
        }

        private void Toggle(Vector3? actorPos = null)
        {
            isOpen = !isOpen;
            SyncObstacle();
            if (isOpen && flagOnFirstOpen != StoryFlag.None) GameManager.Instance?.SetFlag(flagOnFirstOpen);
            if (isOpen) openSign = SwingAwaySign(actorPos);
            if (linkedDoor != null && !propagating)
            {
                propagating = true;
                try
                {
                    if (linkedDoor.isOpen != isOpen)
                    {
                        linkedDoor.locked = locked;
                        linkedDoor.Toggle(actorPos);
                    }
                    else if (linkedDoor.locked != locked)
                    {
                        linkedDoor.locked = locked;
                        linkedDoor.SyncObstacle();
                        Net.NetPlayerProxy.PublishDoor(linkedDoor, linkedDoor.openSign);
                    }
                }
                finally { propagating = false; }
            }
            AnimateLeaf();
            Net.NetPlayerProxy.PublishDoor(this, openSign);
            PlayDoorSound(isOpen ? openClip : closeClip);
        }

        private float openSign = 1f;

        internal void ApplyNetworkState(bool open, bool isLocked, float sign)
        {
            locked = isLocked;
            bool changed = open != isOpen;
            isOpen = open;
            openSign = sign;
            SyncObstacle();
            if (!changed) return;
            AnimateLeaf();
            PlayDoorSound(isOpen ? openClip : closeClip);
        }

        private void PlayDoorSound(AudioClip clip)
        {
            if (!Net.ServerBootstrap.IsRequested && audioSource != null && audioSource.isActiveAndEnabled && clip != null)
                audioSource.PlayOneShot(clip);
        }

        private void AnimateLeaf()
        {
            // Giữ góc đóng gốc để Awake đọc khi cánh được kích hoạt lần đầu.
            if (!hingeReady) return;
            var target = TargetRotation;
            if (!gameObject.activeInHierarchy)
            {
                transform.localRotation = target;
                anim = null;
                return;
            }
            if (anim != null) StopCoroutine(anim);
            anim = StartCoroutine(Rotate(target));
        }

        private Quaternion TargetRotation =>
            isOpen ? closedRot * Quaternion.Euler(0f, openAngle * openSign, 0f) : closedRot;

        /// <summary>
        /// Cánh cửa nằm theo trục +x của bản lề; xoay +góc đẩy cánh về phía -z cục bộ.
        /// Chọn chiều để cánh mở RA XA người mở (không chắn đường).
        /// </summary>
        private float SwingAwaySign(Vector3? actorPos = null)
        {
            Vector3 pos;
            if (actorPos.HasValue) pos = actorPos.Value;
            else if (Net.NetPlayerProxy.InteractionActor != null)
                pos = Net.NetPlayerProxy.InteractionActor.transform.position;
            else
            {
                var pc = FindFirstObjectByType<PlayerController>();
                if (pc == null) return 1f;
                pos = pc.transform.position;
            }
            var parentRot = transform.parent != null ? transform.parent.rotation : Quaternion.identity;
            var closedForward = hingeReady ? parentRot * closedRot * Vector3.forward : transform.forward;
            float side = Vector3.Dot(pos - transform.position, closedForward);
            return (side >= 0f ? 1f : -1f) * (hingeReady ? leafSide : GetLeafSide());
        }

        private IEnumerator Rotate(Quaternion target)
        {
            var start = transform.localRotation;
            float t = 0f;
            while (t < openDuration)
            {
                t += Time.deltaTime;
                transform.localRotation = Quaternion.Slerp(start, target, Mathf.SmoothStep(0f, 1f, t / openDuration));
                yield return null;
            }
            transform.localRotation = target;
            anim = null;
        }

        public void Capture(SaveData data)
        {
            if (keepLockedOnLoad) return;
            if (!locked && !data.unlockedDoors.Contains(doorId)) data.unlockedDoors.Add(doorId);
        }

        public void Restore(SaveData data)
        {
            // Cửa khóa ranh giới / khóa cứng không chìa phải luôn giữ khóa kể cả khi nạp save cũ trước MAP
            if (keepLockedOnLoad || (locked && string.IsNullOrEmpty(keyId)))
            {
                locked = true;
                SyncObstacle();
                return;
            }
            if (data != null && data.unlockedDoors != null && data.unlockedDoors.Contains(doorId))
                locked = false;
            SyncObstacle();
        }

        private void SetupObstacle()
        {
            navObstacle = GetComponent<NavMeshObstacle>();
            if (navObstacle == null) navObstacle = gameObject.AddComponent<NavMeshObstacle>();
            navObstacle.shape = NavMeshObstacleShape.Box;
            navObstacle.carving = true;
            navObstacle.carveOnlyStationary = true;
            navObstacle.carvingMoveThreshold = 0.1f;

            var b = new Bounds(Vector3.zero, Vector3.zero);
            bool has = false;
            foreach (var col in GetComponentsInChildren<Collider>(true)) AddWorldBounds(ref b, ref has, col.bounds);
            if (!has) foreach (var r in GetComponentsInChildren<Renderer>(true)) AddWorldBounds(ref b, ref has, r.bounds);

            if (has)
            {
                navObstacle.center = b.center;
                navObstacle.size = new Vector3(Mathf.Max(0.25f, b.size.x), Mathf.Max(1.6f, b.size.y), Mathf.Max(0.4f, b.size.z));
            }
            else
            {
                navObstacle.center = new Vector3(0.5f * leafSide, 1.05f, 0f);
                navObstacle.size = new Vector3(1.1f, 2.1f, 0.4f);
            }
            SyncObstacle();
        }

        private void AddWorldBounds(ref Bounds localBounds, ref bool has, Bounds worldBounds)
        {
            Vector3 c = worldBounds.center, e = worldBounds.extents;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 lp = transform.InverseTransformPoint(c + new Vector3(e.x * sx, e.y * sy, e.z * sz));
                        if (!has) { localBounds = new Bounds(lp, Vector3.zero); has = true; }
                        else localBounds.Encapsulate(lp);
                    }
        }

        private void SyncObstacle()
        {
            if (navObstacle != null) navObstacle.enabled = locked && !isOpen;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = locked ? Color.red : Color.green;
            Gizmos.DrawWireSphere(transform.position, 0.15f);
        }
    }
}

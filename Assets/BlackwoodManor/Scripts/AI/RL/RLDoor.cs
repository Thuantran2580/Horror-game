using UnityEngine;

namespace Blackwood.AI.RL
{
    /// <summary>
    /// Cửa rút gọn trong BW_RLArena: không âm thanh/renderer, giữ collider vật lý để che tầm nhìn khi đóng;
    /// khi Bà Peake hoặc RunnerBot tới gần cửa chưa khóa thì tự mở (tắt collider chắn tạm thời).
    /// </summary>
    public class RLDoor : MonoBehaviour
    {
        [SerializeField] private bool locked;
        [SerializeField] private float autoCloseDelay = 6f;

        public bool IsLocked => locked;
        public bool IsOpen { get; private set; }

        private Collider[] cols;
        private float closeAt;

        public void Configure(bool isLocked)
        {
            locked = isLocked;
        }

        private void Awake()
        {
            cols = GetComponentsInChildren<Collider>(true);
        }

        public void ResetDoor()
        {
            SetOpen(false);
        }

        public bool TryOpen()
        {
            if (locked) return false;
            closeAt = Time.time + autoCloseDelay;
            if (!IsOpen) SetOpen(true);
            return true;
        }

        private void Update()
        {
            if (IsOpen && Time.time >= closeAt)
                SetOpen(false);
        }

        private void SetOpen(bool open)
        {
            IsOpen = open;
            if (cols == null) return;
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) cols[i].enabled = !open;
            }
        }
    }
}

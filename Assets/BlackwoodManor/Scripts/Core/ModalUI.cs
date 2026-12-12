using System;
using System.Collections.Generic;
using UnityEngine;

namespace Blackwood.Core
{
    /// <summary>
    /// Quản lý các UI chặn điều khiển (Sổ tay, đọc tài liệu, keypad, đối thoại).
    /// Khi có ít nhất 1 UI mở: tắt PlayerController, mở chuột. Đóng hết thì khôi phục (trừ khi ở Menu/Cutscene/đang trốn).
    /// </summary>
    public static class ModalUI
    {
        private static readonly HashSet<object> open = new HashSet<object>();

        public static bool IsAnyOpen => open.Count > 0;

        /// <summary>Frame cuối cùng một UI được đóng — để phím E đóng UI không đồng thời kích hoạt tương tác.</summary>
        public static int LastClosedFrame { get; private set; } = -1;

        /// <summary>Phát khi cần đóng toàn bộ UI modal đang mở (vd. khi bị bắt / hồi sinh).</summary>
        public static event Action CloseAllRequested;

        public static void Open(object owner)
        {
            if (owner == null || !open.Add(owner)) return;
            if (open.Count == 1) SetPlayerControl(false);
        }

        public static void Close(object owner)
        {
            if (owner == null || !open.Remove(owner)) return;
            LastClosedFrame = Time.frameCount;
            if (open.Count == 0) SetPlayerControl(true);
        }

        public static void CloseAll()
        {
            open.Clear();
            CloseAllRequested?.Invoke();
            open.Clear();
            SetPlayerControl(true);
        }

        public static bool IsOpen(object owner) => owner != null && open.Contains(owner);

        public static void Reset() => open.Clear();

        private static void SetPlayerControl(bool enabled)
        {
            var pc = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if (!enabled)
            {
                if (pc != null) pc.SetControlEnabled(false);
                else { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
                return;
            }
            if (!GameFlow.IsPlaying || PlayerState.IsHiding)
            {
                if (pc != null && pc.enabled) pc.SetControlEnabled(false);
                bool hideCursor = GameFlow.IsPlaying && PlayerState.IsHiding;
                Cursor.lockState = hideCursor ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !hideCursor;
                return;
            }
            if (pc != null) pc.SetControlEnabled(true);
            else { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }
    }
}

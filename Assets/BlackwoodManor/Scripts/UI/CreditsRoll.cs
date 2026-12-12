using System.Collections;
using Blackwood.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Blackwood.UI
{
    /// <summary>
    /// Cuộn danh sách người làm dùng chung cho Menu chính (Thông tin › Credits) và màn kết thúc bản B.
    /// Nhấn phím bất kỳ hoặc chuột trái sau khoảng trễ ngắn để bỏ qua.
    /// </summary>
    public static class CreditsRoll
    {
        public static bool IsRolling { get; private set; }
        public static float CurrentScrollY { get; private set; }
        private static bool skipRequested;

        /// <summary>Yêu cầu bỏ qua credits từ test tự động (không thay đổi GameFlow).</summary>
        public static void RequestSkip()
        {
            if (IsRolling) skipRequested = true;
        }

        public static IEnumerator Run(Transform parent, string bodyText, int siblingIndex = -1, float scrollSpeed = 85f, float minSkipDelay = 0.5f)
        {
            IsRolling = true;
            CurrentScrollY = 0f;
            skipRequested = false;

            Canvas ownCanvas = null;
            Transform host = parent;
            if (host == null)
            {
                ownCanvas = UIFactory.Canvas("BW_CreditsCanvas", 125);
                host = ownCanvas.transform;
            }

            Color bgCol = parent == null ? Color.black : new Color(0f, 0f, 0f, 0.96f);
            var root = UIFactory.Panel("Credits", host, bgCol, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            if (siblingIndex >= 0) root.transform.SetSiblingIndex(siblingIndex);

            var t = UIKit.Label(root.transform, bodyText ?? "", 30f, UIKit.Ink, TextAlignmentOptions.Top, true);
            t.rectTransform.anchorMin = new Vector2(0.18f, 0f);
            t.rectTransform.anchorMax = new Vector2(0.82f, 0f);
            t.rectTransform.pivot = new Vector2(0.5f, 1f);
            t.lineSpacing = 18f;
            t.ForceMeshUpdate();
            float textH = Mathf.Max(1400f, t.preferredHeight + 160f);
            t.rectTransform.sizeDelta = new Vector2(0f, textH);

            string skipText = T.Table != null && T.Table.Has("end.continue") ? T.Get("end.continue") : Loc.Pick("Nhấn phím bất kỳ", "Press any key");
            var skipHint = UIKit.Label(root.transform, skipText, 18f, UIKit.Dim, TextAlignmentOptions.BottomRight);
            skipHint.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            skipHint.rectTransform.anchorMax = new Vector2(1f, 0f);
            skipHint.rectTransform.offsetMin = new Vector2(0f, 28f);
            skipHint.rectTransform.offsetMax = new Vector2(-42f, 64f);

            float y = 120f;
            float w = 0f;
            t.rectTransform.anchoredPosition = new Vector2(0f, y);
            CurrentScrollY = y;
            yield return null;

            float endY = textH + 1100f;
            while (y < endY)
            {
                y += Time.unscaledDeltaTime * scrollSpeed;
                w += Time.unscaledDeltaTime;
                CurrentScrollY = y;
                if (t != null) t.rectTransform.anchoredPosition = new Vector2(0f, y);
                if (w > minSkipDelay && (skipRequested || AnyKey())) break;
                yield return null;
            }

            skipRequested = false;
            IsRolling = false;
            CurrentScrollY = 0f;

            if (ownCanvas != null) Object.Destroy(ownCanvas.gameObject);
            else if (root != null) Object.Destroy(root.gameObject);
        }

        private static bool AnyKey() =>
            Mobile.MobileControls.Tapped || (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
    }
}

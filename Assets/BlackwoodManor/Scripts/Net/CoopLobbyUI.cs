using System;
using System.Collections;
using Blackwood.Core;
using Blackwood.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Blackwood.Net
{
    /// <summary>
    /// Giao diện Sảnh Co-op (mở từ nút "Chơi cùng bạn" trên menu chính) và bảng Toast thông báo lý do ngắt kết nối.
    /// Tuân thủ hoàn toàn phong cách UIKit (font Be Vietnam Pro / Noto Serif, không dùng glyph cấm).
    /// </summary>
    public class CoopLobbyUI : MonoBehaviour
    {
        private TMP_InputField ipInput;
        private TextMeshProUGUI statusText;
        private Button hostBtn;
        private Button joinBtn;
        private Button cancelBtn;
        private Action onClosed;

        public TMP_InputField IpInput => ipInput;
        public TextMeshProUGUI StatusText => statusText;

        public static CoopLobbyUI Open(Transform parent, Action onClosed)
        {
            var dim = UIFactory.Panel("BW_CoopLobby", parent, UIKit.Backdrop, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.transform.SetSiblingIndex(1);
            var ui = dim.gameObject.AddComponent<CoopLobbyUI>();
            ui.onClosed = onClosed;
            ui.Build(dim.transform);
            return ui;
        }

        private void Build(Transform root)
        {
            var card = UIKit.Card(root, "LobbyCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-390f, -265f), new Vector2(390f, 265f),
                UIKit.Panel, UIKit.Border, UIKit.Blood);

            // Tiêu đề
            var title = UIKit.Label(card, T.Get("net.lobby_title"), 44f, UIKit.Ink, TextAlignmentOptions.TopLeft, true, true);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = new Vector2(44f, -92f);
            title.rectTransform.offsetMax = new Vector2(-44f, -34f);
            title.characterSpacing = 6f;

            var roles = UIKit.Label(card, T.Get("net.lobby_roles"), 20f, UIKit.Gold, TextAlignmentOptions.TopLeft, false, false);
            roles.rectTransform.anchorMin = new Vector2(0f, 1f);
            roles.rectTransform.anchorMax = new Vector2(1f, 1f);
            roles.rectTransform.offsetMin = new Vector2(44f, -130f);
            roles.rectTransform.offsetMax = new Vector2(-44f, -94f);

            UIKit.Divider(card, "TopRule", UIKit.BorderBlood,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(44f, -142f), new Vector2(-44f, -140f));

            // Nhãn & ô nhập IP
            var ipLabel = UIKit.Label(card, T.Get("net.ip_label"), 22f, UIKit.Ink, TextAlignmentOptions.MidlineLeft, false, true);
            ipLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            ipLabel.rectTransform.anchorMax = new Vector2(0.40f, 1f);
            ipLabel.rectTransform.offsetMin = new Vector2(44f, -214f);
            ipLabel.rectTransform.offsetMax = new Vector2(0f, -162f);

            var inputBox = UIKit.Card(card, "IpBox",
                new Vector2(0.41f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -214f), new Vector2(-44f, -162f),
                new Color(0.025f, 0.022f, 0.025f, 0.96f), UIKit.Border);
            var inputBg = inputBox.GetComponent<Image>();
            inputBg.raycastTarget = true;

            ipInput = BuildIpInputField(inputBox, CoopRules.DefaultAddress);

            // Hàng nút Tạo phòng / Vào phòng
            var btnRow = UIFactory.Rect("ActionRow", card,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(44f, -304f), new Vector2(-44f, -242f));
            var hl = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 24f;
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = false;
            hl.childControlHeight = false;
            hl.childForceExpandWidth = false;
            hl.childForceExpandHeight = false;

            hostBtn = UIKit.ActionButton(btnRow, T.Get("net.host_btn"), OnClickHost, primary: true, width: 320f, height: 56f, goName: "Btn_CoopHost");
            joinBtn = UIKit.ActionButton(btnRow, T.Get("net.join_btn"), OnClickJoin, primary: false, width: 320f, height: 56f, goName: "Btn_CoopJoin");

            // Khung trạng thái kết nối
            var statusCard = UIKit.Card(card, "StatusCard",
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(44f, 118f), new Vector2(-44f, 194f),
                UIKit.PanelSoft, UIKit.Border);
            statusText = UIKit.Label(statusCard, T.Get("net.status_idle"), 21f, UIKit.Ink, TextAlignmentOptions.Center, false, false);
            statusText.rectTransform.offsetMin = new Vector2(20f, 8f);
            statusText.rectTransform.offsetMax = new Vector2(-20f, -8f);

            // Nút Huỷ
            var bottomRow = UIFactory.Rect("CancelRow", card,
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(44f, 34f), new Vector2(-44f, 94f));
            var bhl = bottomRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            bhl.childAlignment = TextAnchor.MiddleCenter;
            bhl.childControlWidth = false;
            bhl.childControlHeight = false;
            cancelBtn = UIKit.ActionButton(bottomRow, T.Get("net.cancel_btn"), OnClickCancel, primary: false, width: 220f, height: 52f, goName: "Btn_CoopCancel");

            HookSession(true);
        }

        private TMP_InputField BuildIpInputField(RectTransform parent, string initialText)
        {
            var textArea = UIFactory.Rect("TextArea", parent, Vector2.zero, Vector2.one, new Vector2(14f, 6f), new Vector2(-14f, -6f));
            textArea.gameObject.AddComponent<RectMask2D>();

            var placeholder = UIKit.Label(textArea, CoopRules.DefaultAddress + ":" + CoopRules.DefaultPort,
                22f, UIKit.Dim, TextAlignmentOptions.MidlineLeft);
            placeholder.fontStyle = FontStyles.Italic;

            var text = UIKit.Label(textArea, initialText, 23f, UIKit.Ink, TextAlignmentOptions.MidlineLeft, false, true);

            var field = parent.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = textArea;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.fontAsset = text.font;
            field.pointSize = 23f;
            field.characterLimit = 32;
            field.contentType = TMP_InputField.ContentType.Standard;
            field.lineType = TMP_InputField.LineType.SingleLine;
            if (Mobile.MobileControls.Enabled)
            {
                field.keyboardType = TouchScreenKeyboardType.NumbersAndPunctuation;
                field.shouldHideSoftKeyboard = false;
            }
            field.caretColor = UIKit.Gold;
            field.selectionColor = new Color(UIKit.Blood.r, UIKit.Blood.g, UIKit.Blood.b, 0.45f);
            field.text = initialText;
            return field;
        }

        private void OnDestroy()
        {
            HookSession(false);
        }

        private void HookSession(bool bind)
        {
            var mgr = CoopSessionManager.Instance;
            if (mgr == null) return;
            if (bind)
            {
                mgr.StatusChanged += OnStatusChanged;
                mgr.MatchEntered += OnMatchEntered;
                mgr.LobbyError += OnLobbyError;
            }
            else
            {
                mgr.StatusChanged -= OnStatusChanged;
                mgr.MatchEntered -= OnMatchEntered;
                mgr.LobbyError -= OnLobbyError;
            }
        }

        private void OnClickHost()
        {
            var mgr = CoopSessionManager.Instance;
            if (mgr == null)
            {
                OnStatusChanged(T.Get("net.error_no_manager"));
                return;
            }
            SetButtonsBusy(true);
            if (!mgr.StartHost())
                SetButtonsBusy(false);
        }

        private void OnClickJoin()
        {
            var mgr = CoopSessionManager.Instance;
            if (mgr == null)
            {
                OnStatusChanged(T.Get("net.error_no_manager"));
                return;
            }
            SetButtonsBusy(true);
            string ip = ipInput != null ? ipInput.text : CoopRules.DefaultAddress;
            if (!mgr.StartClient(ip))
                SetButtonsBusy(false);
        }

        private void OnClickCancel()
        {
            var mgr = CoopSessionManager.Instance;
            if (mgr != null && mgr.IsListening && !mgr.IsInCoopGame)
                mgr.CancelOrLeave(returnToMenuIfInGame: false);
            var cb = onClosed;
            Destroy(gameObject);
            cb?.Invoke();
        }

        private void SetButtonsBusy(bool busy)
        {
            if (hostBtn != null) hostBtn.interactable = !busy;
            if (joinBtn != null) joinBtn.interactable = !busy;
            if (ipInput != null) ipInput.interactable = !busy;
        }

        private void OnStatusChanged(string msg)
        {
            if (statusText != null) statusText.text = msg;
        }

        private void OnLobbyError(string err)
        {
            SetButtonsBusy(false);
            if (statusText != null) statusText.text = err;
        }

        private void OnMatchEntered(bool isHost)
        {
            Destroy(gameObject);
        }

        /// <summary>Hiển thị bảng toast trên menu chính sau khi rời phòng hoặc mất kết nối.</summary>
        public static void ShowMenuToast(Transform parent, string message, float duration = 6f)
        {
            if (parent == null || string.IsNullOrEmpty(message)) return;
            var card = UIKit.Card(parent, "BW_NetMenuToast",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-360f, -118f), new Vector2(360f, -44f),
                UIKit.Panel, UIKit.BorderBlood, UIKit.Blood);
            card.transform.SetAsLastSibling();

            var cg = card.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 1f;
            cg.blocksRaycasts = false;

            var lbl = UIKit.Label(card, message, 23f, UIKit.Ink, TextAlignmentOptions.Center, false, true);
            lbl.rectTransform.offsetMin = new Vector2(26f, 8f);
            lbl.rectTransform.offsetMax = new Vector2(-20f, -8f);

            var host = card.gameObject.AddComponent<MenuToastFader>();
            host.Run(cg, duration);
        }

        private class MenuToastFader : MonoBehaviour
        {
            public void Run(CanvasGroup cg, float duration) => StartCoroutine(FadeRoutine(cg, duration));

            private IEnumerator FadeRoutine(CanvasGroup cg, float duration)
            {
                yield return new WaitForSecondsRealtime(Mathf.Max(1f, duration - 0.8f));
                float t = 0f;
                while (t < 0.8f && cg != null)
                {
                    t += Time.unscaledDeltaTime;
                    cg.alpha = Mathf.Clamp01(1f - t / 0.8f);
                    yield return null;
                }
                Destroy(gameObject);
            }
        }
    }
}

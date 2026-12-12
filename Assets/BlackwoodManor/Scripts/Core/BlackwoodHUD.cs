using System.Collections;
using System.Collections.Generic;
using Blackwood.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Blackwood.Core
{
    /// <summary>
    /// HUD tối giản: prompt tương tác (giữa-dưới), thông báo ngắn (trên), phụ đề (dưới).
    /// Tự dựng Canvas lúc chạy. Các UI khác (Sổ tay, đọc tài liệu) gắn vào <see cref="Root"/>.
    /// </summary>
    public class BlackwoodHUD : MonoBehaviour
    {
        public static BlackwoodHUD Instance { get; private set; }
        public static bool SubtitlesEnabled = true;
        /// <summary>Hệ số cỡ chữ phụ đề (Cài đặt › Hỗ trợ).</summary>
        public static float SubtitleScale = 1f;

        private static readonly HashSet<object> overlayHiders = new HashSet<object>();

        [SerializeField] private UIStyle style;
        [Tooltip("Thời gian hiện thông báo ngắn (giây)")]
        [SerializeField] private float toastDuration = 2.6f;

        private Canvas canvas;
        private CanvasGroup hudGroup;
        private Canvas hotbarCanvas;

        private Image promptBg;
        private TextMeshProUGUI promptText;
        private RectTransform toastRect;
        private Image toastBg;
        private TextMeshProUGUI toastText;
        private TextMeshProUGUI subtitleText;
        private CanvasGroup toastGroup;
        private Coroutine toastRoutine;
        private Coroutine subtitleRoutine;
        private Image subBg;

        public UIStyle Style => style;
        public Transform Root => canvas != null ? canvas.transform : transform;
        public static bool IsHudHiddenByOverlay => overlayHiders.Count > 0;

        public void SetStyle(UIStyle s) => style = s;

        private void Awake()
        {
            if (Net.ServerBootstrap.IsRequested)
            {
                enabled = false;
                return;
            }
            Instance = this;
            overlayHiders.Clear();
            Build();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                overlayHiders.Clear();
                ApplyOverlayHideState();
                Instance = null;
            }
        }

        private void Start()
        {
            // Đảm bảo các nhãn trên DeathScreenManager luôn dùng font tiếng Việt (BeVietnamPro-SemiBold SDF)
            if (style == null) return;
            var targetFont = style.sansBoldFont != null ? style.sansBoldFont : style.sansFont;
            if (targetFont == null) return;
            var dsm = FindFirstObjectByType<DeathScreenManager>();
            if (dsm == null) return;
            foreach (var t in dsm.GetComponentsInChildren<TMP_Text>(true))
                if (t.font == null || t.font.name.Contains("Liberation")) t.font = targetFont;
        }

        /// <summary>Ẩn tạm HUD và thanh đồ phía sau khi mở Lịch, Tạm dừng hoặc Màn chết (đếm theo chủ sở hữu).</summary>
        public static void PushOverlayHide(object owner)
        {
            if (owner == null) return;
            overlayHiders.Add(owner);
            if (Instance != null) Instance.ApplyOverlayHideState();
        }

        /// <summary>Bỏ ẩn HUD cho chủ sở hữu tương ứng; chỉ hiện lại khi không còn overlay nào mở.</summary>
        public static void PopOverlayHide(object owner)
        {
            if (owner == null) return;
            overlayHiders.Remove(owner);
            if (Instance != null) Instance.ApplyOverlayHideState();
        }

        private void ApplyOverlayHideState()
        {
            bool hidden = overlayHiders.Count > 0;
            if (hudGroup != null)
            {
                hudGroup.alpha = hidden ? 0f : 1f;
                hudGroup.blocksRaycasts = !hidden;
            }
            if (hotbarCanvas == null)
            {
                var old = GameObject.Find("Canvas");
                if (old != null) hotbarCanvas = old.GetComponent<Canvas>();
            }
            if (hotbarCanvas != null)
                hotbarCanvas.enabled = !hidden;
        }

        private void Build()
        {
            canvas = UIFactory.Canvas("BW_HUDCanvas", 40);
            canvas.transform.SetParent(transform, false);
            hudGroup = canvas.gameObject.AddComponent<CanvasGroup>();
            hudGroup.alpha = 1f;

            // Prompt tương tác (giữa-dưới, cao hơn vùng Hotbar/ItemNameText) dùng nền bo góc mờ UIKit
            var promptRect = UIFactory.Rect("Prompt", canvas.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-500, 265), new Vector2(500, 325));
            var promptCard = UIKit.Card(promptRect, "Bg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-120, -24), new Vector2(120, 24), UIKit.Panel, UIKit.Border);
            promptBg = promptCard.GetComponent<Image>();
            promptCard.gameObject.SetActive(false);
            promptText = UIFactory.Text("Text", promptRect, style, false, 24, UIKit.Ink, TextAlignmentOptions.Center);
            if (style != null && style.sansBoldFont != null) promptText.font = style.sansBoldFont;
            promptText.outlineWidth = 0.14f; promptText.outlineColor = new Color(0, 0, 0, 0.85f);
            promptText.text = "";

            // Phụ đề (giữa-dưới, trên Prompt) dùng nền bo góc mờ UIKit
            var subRect = UIFactory.Rect("Subtitle", canvas.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-760, 340), new Vector2(760, 465));
            var subCard = UIKit.Card(subRect, "Bg", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-10, -6), new Vector2(10, 6), UIKit.Panel, UIKit.Border);
            subBg = subCard.GetComponent<Image>();
            subBg.gameObject.SetActive(false);
            subtitleText = UIFactory.Text("Text", subRect, style, false, 30, UIKit.Ink, TextAlignmentOptions.Bottom);
            subtitleText.outlineWidth = 0.16f; subtitleText.outlineColor = new Color(0, 0, 0, 0.9f);
            subtitleText.text = "";

            // Toast (giữa-trên, nằm giữa Mục tiêu bên trái và HUD M0 bên phải — không đè nhau)
            toastRect = UIFactory.Rect("Toast", canvas.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-360, -104), new Vector2(360, -34));
            toastGroup = toastRect.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            var toastCard = UIKit.Card(toastRect, "Bg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220, -28), new Vector2(220, 28), UIKit.Panel, UIKit.Border, UIKit.Blood);
            toastBg = toastCard.GetComponent<Image>();
            toastText = UIFactory.Text("Text", toastRect, style, false, 21, UIKit.Ink, TextAlignmentOptions.Center);
            if (style != null && style.sansBoldFont != null) toastText.font = style.sansBoldFont;
            toastText.margin = new Vector4(24f, 6f, 20f, 6f);
            toastText.outlineWidth = 0.12f; toastText.outlineColor = new Color(0, 0, 0, 0.8f);
        }

        private RawImage vignette;

        /// <summary>Viền tối quanh màn hình (0 = tắt). Dùng khi trốn trong tủ / gầm giường.</summary>
        public void SetVignette(float strength)
        {
            if (vignette == null)
            {
                var rt = UIFactory.Stretch("Vignette", canvas.transform);
                rt.SetAsFirstSibling();
                vignette = rt.gameObject.AddComponent<RawImage>();
                vignette.raycastTarget = false;
                const int S = 256;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                        // Khe nhìn hẹp ngang (giống nhìn qua khe tủ)
                        float d = Mathf.Sqrt(dx * dx * 0.55f + dy * dy * 1.9f);
                        tex.SetPixel(x, y, new Color(0, 0, 0, Mathf.SmoothStep(0.15f, 1.0f, d)));
                    }
                tex.Apply();
                vignette.texture = tex;
            }
            vignette.color = new Color(1, 1, 1, Mathf.Clamp01(strength));
            vignette.gameObject.SetActive(strength > 0.001f);
        }

        public void SetPrompt(string text)
        {
            string val = text ?? "";
            if (Mobile.MobileControls.Enabled)
            {
                if (val.StartsWith("[E] ", System.StringComparison.Ordinal)) val = val.Substring(4);
                if (val.Contains("[Space]")) val = val.Replace("[Space]", T.Get("mobile.breath"));
            }
            if (promptText != null && promptText.text != val)
            {
                promptText.text = val;
                if (promptBg != null)
                {
                    bool has = !string.IsNullOrEmpty(val);
                    promptBg.gameObject.SetActive(has);
                    if (has)
                    {
                        promptText.ForceMeshUpdate();
                        var sz = promptText.GetRenderedValues(false);
                        promptBg.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(sz.x + 56f, 180f, 920f), Mathf.Max(46f, sz.y + 20f));
                    }
                }
            }
        }

        public void ShowToast(string text)
        {
            if (toastText == null || string.IsNullOrEmpty(text)) return;
            toastText.text = text;
            if (toastBg != null)
            {
                toastText.ForceMeshUpdate();
                var sz = toastText.GetRenderedValues(false);
                float w = Mathf.Clamp(sz.x + 68f, 260f, 760f);
                float h = Mathf.Max(52f, sz.y + 24f);
                toastBg.rectTransform.sizeDelta = new Vector2(w, h);
            }
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine());
        }

        public string FilterSubtitleGlyphs(string text)
        {
            var font = subtitleText != null ? subtitleText.font : null;
            if (font == null) return text;
            var result = new System.Text.StringBuilder(text.Length);
            foreach (char c in text)
                if (font.HasCharacter(c, true, false) || (font.sourceFontFile != null && font.sourceFontFile.HasCharacter(c)))
                    result.Append(c);
            return result.ToString();
        }

        public void ShowSubtitle(string text, float duration)
        {
            if (subtitleText == null) return;
            if (subtitleRoutine != null) StopCoroutine(subtitleRoutine);
            subtitleRoutine = StartCoroutine(SubtitleRoutine(text, duration));
        }

        public void ClearSubtitle()
        {
            if (subtitleRoutine != null) StopCoroutine(subtitleRoutine);
            if (subtitleText != null) subtitleText.text = "";
            if (subBg != null) subBg.gameObject.SetActive(false); // không để lại ô nền trống
        }

        /// <summary>Xóa phụ đề chỉ khi nó đúng là dòng này (không cắt ngang thoại cốt truyện đang chạy).</summary>
        public static void ClearSubtitleIf(string text)
        {
            if (Instance != null && !string.IsNullOrEmpty(text) && Instance.subtitleText != null && Instance.subtitleText.text == text) Instance.ClearSubtitle();
        }

        private IEnumerator ToastRoutine()
        {
            float t = 0f;
            while (t < 0.2f) { t += Time.unscaledDeltaTime; toastGroup.alpha = t / 0.2f; yield return null; }
            toastGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(toastDuration);
            t = 0f;
            while (t < 0.5f) { t += Time.unscaledDeltaTime; toastGroup.alpha = 1f - t / 0.5f; yield return null; }
            toastGroup.alpha = 0f;
        }

        private IEnumerator SubtitleRoutine(string text, float duration)
        {
            if (!SubtitlesEnabled) yield break;
            subtitleText.fontSize = 30f * SubtitleScale;
            subtitleText.text = text;
            subtitleText.ForceMeshUpdate();
            var size = subtitleText.GetRenderedValues(false);
            if (subBg != null)
            {
                subBg.gameObject.SetActive(true);
                subBg.rectTransform.sizeDelta = new Vector2(size.x + 56f, size.y + 24f);
                subBg.rectTransform.anchoredPosition = new Vector2(0, size.y / 2f);
            }
            yield return new WaitForSeconds(duration);
            subtitleText.text = "";
            if (subBg != null) subBg.gameObject.SetActive(false);
        }

        // Truy cập tĩnh an toàn
        public static void Prompt(string text) { if (Instance != null) Instance.SetPrompt(text); }
        public static void Toast(string text)
        {
            if (!Net.NetPlayerProxy.ForwardToast(text)) Instance?.ShowToast(text);
        }

        public static void Subtitle(string text, float duration)
        {
            if (!Net.NetPlayerProxy.ForwardSubtitle(text, duration)) Instance?.ShowSubtitle(text, duration);
        }
    }
}

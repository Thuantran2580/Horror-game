using System;
using Blackwood.Core;
using Blackwood.Horror;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Blackwood.UI
{
    /// <summary>
    /// Bộ phong cách UI thống nhất cho Blackwood Manor: bảng màu, cỡ chữ, khoảng cách,
    /// panel bo góc mờ có viền, giấy vẽ sáp màu, biểu tượng Image (không dùng glyph hộp/chấm),
    /// nút chữ có vạch đỏ khi hover, slider mảnh, bộ chọn ‹ giá trị ›.
    /// </summary>
    public static class UIKit
    {
        private static Canvas top;
        /// <summary>Canvas trên cùng (Cài đặt, hộp xác nhận, lịch, tạm dừng) — luôn bật, không phụ thuộc HUD hay menu.</summary>
        public static Transform TopLayer
        {
            get
            {
                if (top == null) top = UIFactory.Canvas("BW_TopCanvas", 95);
                return top.transform;
            }
        }

        // --- Bảng màu thống nhất (gothic tối + giấy sáp) ---
        public static readonly Color Ink = new Color(0.91f, 0.88f, 0.82f, 1f);
        public static readonly Color Dim = new Color(0.64f, 0.60f, 0.54f, 1f);
        public static readonly Color Blood = new Color(0.74f, 0.11f, 0.10f, 1f);
        public static readonly Color BloodBright = new Color(0.92f, 0.24f, 0.20f, 1f);
        public static readonly Color Gold = new Color(0.84f, 0.68f, 0.36f, 1f);
        public static readonly Color Panel = new Color(0.045f, 0.04f, 0.045f, 0.86f);
        public static readonly Color PanelSoft = new Color(0.08f, 0.07f, 0.075f, 0.78f);
        public static readonly Color Border = new Color(0.56f, 0.50f, 0.43f, 0.36f);
        public static readonly Color BorderBlood = new Color(0.74f, 0.11f, 0.10f, 0.68f);
        public static readonly Color Backdrop = new Color(0.015f, 0.012f, 0.014f, 0.86f);

        // Màu tờ giấy vẽ sáp màu (Cuốn lịch & tài liệu giấy)
        public static readonly Color Paper = new Color(0.91f, 0.86f, 0.75f, 1f);
        public static readonly Color PaperCard = new Color(0.95f, 0.91f, 0.83f, 1f);
        public static readonly Color PaperCardPast = new Color(0.86f, 0.79f, 0.70f, 1f);
        public static readonly Color PaperBorder = new Color(0.36f, 0.28f, 0.21f, 0.52f);
        public static readonly Color PaperInk = new Color(0.15f, 0.11f, 0.09f, 1f);
        public static readonly Color PaperMuted = new Color(0.38f, 0.30f, 0.24f, 1f);
        public static readonly Color CrayonRed = new Color(0.72f, 0.10f, 0.09f, 0.94f);
        public static readonly Color CrayonWarningBg = new Color(0.72f, 0.10f, 0.09f, 0.11f);

        // --- Cỡ chữ & khoảng cách chuẩn (1080p, chữ HUD luôn >= 18 px) ---
        public const float FontTitle = 68f;
        public const float FontHeading = 32f;
        public const float FontSubheading = 24f;
        public const float FontBody = 21f;
        public const float FontHud = 19f;
        public const float FontMin = 18f;
        public const float SpaceSm = 8f;
        public const float SpaceMd = 16f;
        public const float SpaceLg = 24f;

        public static AudioClip Hover, Click, Back;

        public static UIStyle Style
        {
            get
            {
                if (BlackwoodHUD.Instance != null && BlackwoodHUD.Instance.Style != null)
                    return BlackwoodHUD.Instance.Style;
                if (GameManager.Instance != null && GameManager.Instance.Style != null)
                    return GameManager.Instance.Style;
                return null;
            }
        }

        /// <summary>Màu điểm nhấn theo từng em nhỏ trong kịch bản.</summary>
        public static Color ChildAccent(string childKey)
        {
            if (string.IsNullOrEmpty(childKey)) return Gold;
            switch (childKey.ToLowerInvariant())
            {
                case "ollie": return new Color(0.34f, 0.75f, 0.95f, 1f);
                case "annie": return new Color(0.42f, 0.78f, 0.46f, 1f);
                case "rosie": return new Color(0.94f, 0.55f, 0.24f, 1f);
                case "toby": return new Color(0.88f, 0.72f, 0.30f, 1f);
                case "henry": return new Color(0.82f, 0.85f, 0.90f, 1f);
                default: return Gold;
            }
        }

        // --- Sprite dựng bằng code (khử răng cưa, 9-slice, không phụ thuộc glyph font) ---
        private static Sprite roundedRectSprite;
        private static Sprite roundedBorderSprite;
        private static Sprite circleSprite;
        private static Sprite circleRingSprite;
        private static Sprite counterIconSprite;
        private static Sprite paperGrainSprite;
        private static Sprite crayonXSprite;
        private static Sprite dividerSprite;

        public static Sprite RoundedRectSprite => roundedRectSprite != null ? roundedRectSprite : (roundedRectSprite = BuildRoundedRectSprite(64, 10f, 0f));
        public static Sprite RoundedBorderSprite => roundedBorderSprite != null ? roundedBorderSprite : (roundedBorderSprite = BuildRoundedRectSprite(64, 10f, 2f));
        public static Sprite CircleSprite => circleSprite != null ? circleSprite : (circleSprite = BuildCircleSprite(48, 0f));
        public static Sprite CircleRingSprite => circleRingSprite != null ? circleRingSprite : (circleRingSprite = BuildCircleSprite(48, 5.5f));
        public static Sprite CounterIconSprite => counterIconSprite != null ? counterIconSprite : (counterIconSprite = BuildCounterPouchSprite(64));
        public static Sprite PaperGrainSprite => paperGrainSprite != null ? paperGrainSprite : (paperGrainSprite = BuildPaperGrainSprite(256));
        public static Sprite CrayonXSprite => crayonXSprite != null ? crayonXSprite : (crayonXSprite = BuildCrayonXSprite(128));
        public static Sprite DividerSprite => dividerSprite != null ? dividerSprite : (dividerSprite = BuildDividerSprite(128, 4));

        public static TextMeshProUGUI Label(Transform parent, string text, float size, Color c, TextAlignmentOptions a, bool serif = false, bool bold = false)
        {
            var t = UIFactory.Text("Label", parent, Style, serif, size, c, a);
            if (bold && Style != null) t.font = serif ? (Style.serifBoldFont ?? Style.serifFont) : (Style.sansBoldFont ?? Style.sansFont);
            t.text = text;
            return t;
        }

        /// <summary>Panel bo góc mờ dùng chung cho HUD, Mục tiêu, Toast, Tạm dừng, Ghi chú.</summary>
        public static RectTransform Card(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offMin, Vector2 offMax, Color? fill = null, Color? border = null, Color? leftAccent = null)
        {
            var rt = UIFactory.Rect(name, parent, anchorMin, anchorMax, offMin, offMax);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = RoundedRectSprite;
            bg.type = Image.Type.Sliced;
            bg.color = fill ?? Panel;
            bg.raycastTarget = false;

            var bdrRt = UIFactory.Stretch("Border", rt);
            var bdr = bdrRt.gameObject.AddComponent<Image>();
            bdr.sprite = RoundedBorderSprite;
            bdr.type = Image.Type.Sliced;
            bdr.color = border ?? Border;
            bdr.raycastTarget = false;

            if (leftAccent.HasValue)
            {
                var accRt = UIFactory.Rect("Accent", rt, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(4f, 10f), new Vector2(8f, -10f));
                var acc = accRt.gameObject.AddComponent<Image>();
                acc.sprite = RoundedRectSprite;
                acc.type = Image.Type.Sliced;
                acc.color = leftAccent.Value;
                acc.raycastTarget = false;
            }
            return rt;
        }

        /// <summary>Tờ giấy vẽ sáp màu có bóng mềm, vân giấy và viền mực cũ.</summary>
        public static RectTransform PaperSheet(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offMin, Vector2 offMax)
        {
            var shadow = UIFactory.Rect(name + "_Shadow", parent, anchorMin, anchorMax, offMin + new Vector2(10f, -14f), offMax + new Vector2(14f, -8f));
            var shImg = shadow.gameObject.AddComponent<Image>();
            shImg.sprite = RoundedRectSprite;
            shImg.type = Image.Type.Sliced;
            shImg.color = new Color(0f, 0f, 0f, 0.55f);
            shImg.raycastTarget = false;

            var rt = UIFactory.Rect(name, parent, anchorMin, anchorMax, offMin, offMax);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = PaperGrainSprite;
            bg.type = Image.Type.Simple;
            bg.color = Paper;
            bg.raycastTarget = true;

            var bdrRt = UIFactory.Stretch("Border", rt);
            var bdr = bdrRt.gameObject.AddComponent<Image>();
            bdr.sprite = RoundedBorderSprite;
            bdr.type = Image.Type.Sliced;
            bdr.color = PaperBorder;
            bdr.raycastTarget = false;
            return rt;
        }

        /// <summary>Đường kẻ ngang mảnh phai dần hai đầu.</summary>
        public static Image Divider(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offMin, Vector2 offMax)
        {
            var rt = UIFactory.Rect(name, parent, anchorMin, anchorMax, offMin, offMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = DividerSprite;
            img.type = Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Thanh tiến trình bo góc bằng Image (không dùng ký tự khối).</summary>
        public static RectTransform ProgressBar(Transform parent, string name, Color trackColor, Color fillColor, out Image fillImg)
        {
            var rt = UIFactory.Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var track = rt.gameObject.AddComponent<Image>();
            track.sprite = RoundedRectSprite;
            track.type = Image.Type.Sliced;
            track.color = trackColor;
            track.raycastTarget = false;

            var fillRt = UIFactory.Rect("Fill", rt, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            fillImg = fillRt.gameObject.AddComponent<Image>();
            fillImg.sprite = RoundedRectSprite;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;
            return rt;
        }

        public static RectTransform Row(Transform parent, float height)
        {
            var go = new GameObject("Row", typeof(RectTransform), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;
            return (RectTransform)go.transform;
        }

        public static RectTransform Column(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offMin, Vector2 offMax, float spacing)
        {
            var rt = UIFactory.Rect(name, parent, anchorMin, anchorMax, offMin, offMax);
            var vl = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = spacing; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false; vl.childAlignment = TextAnchor.UpperLeft;
            return rt;
        }

        /// <summary>Nút menu chính: chữ lớn, hover → đỏ + trượt phải + vạch.</summary>
        public static Button MenuButton(Transform parent, string text, Action onClick, float size = 40f, float height = 64f)
        {
            var row = Row(parent, height);
            var img = row.gameObject.AddComponent<Image>(); img.color = new Color(0, 0, 0, 0);
            var btn = row.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
            var bar = UIFactory.Panel("Bar", row, Blood, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, -2), new Vector2(0, 2));
            var lbl = Label(row, text, size, Ink, TextAlignmentOptions.MidlineLeft, true);
            lbl.margin = new Vector4(0, 0, 0, 0);
            var fx = row.gameObject.AddComponent<BWButtonFX>(); fx.Init(lbl, bar.rectTransform, btn);
            btn.onClick.AddListener(() => { AmbientScares.Play2D(Click, 0.6f); onClick?.Invoke(); });
            return btn;
        }

        /// <summary>Nút hành động bo góc kiểu UIKit (dùng cho Lịch, Màn chết, Xác nhận, Cài đặt).</summary>
        public static Button ActionButton(Transform parent, string text, Action onClick, bool primary = false, float width = 240f, float height = 54f, string goName = null)
        {
            var go = new GameObject(string.IsNullOrEmpty(goName) ? "Btn_" + text : goName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = Vector2.zero;
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = width; le.preferredHeight = height;

            var bg = go.GetComponent<Image>();
            bg.sprite = RoundedRectSprite;
            bg.type = Image.Type.Sliced;
            Color normalBg = primary ? new Color(0.46f, 0.07f, 0.07f, 0.94f) : new Color(0.08f, 0.07f, 0.075f, 0.92f);
            Color hoverBg = primary ? new Color(0.66f, 0.11f, 0.10f, 1f) : new Color(0.18f, 0.07f, 0.07f, 0.96f);
            bg.color = normalBg;

            var bdrRt = UIFactory.Stretch("Border", go.transform);
            var bdr = bdrRt.gameObject.AddComponent<Image>();
            bdr.sprite = RoundedBorderSprite;
            bdr.type = Image.Type.Sliced;
            Color normalBdr = primary ? new Color(0.88f, 0.28f, 0.24f, 0.78f) : Border;
            Color hoverBdr = BloodBright;
            bdr.color = normalBdr;
            bdr.raycastTarget = false;

            var btn = go.GetComponent<Button>(); btn.transition = Selectable.Transition.None;
            var lbl = Label(go.transform, text, 23f, Ink, TextAlignmentOptions.Center, false, true);
            lbl.characterSpacing = 2f;
            var fx = go.AddComponent<BWButtonFX>();
            fx.InitStyled(lbl, btn, bg, normalBg, hoverBg, bdr, normalBdr, hoverBdr, Ink, Color.white);
            btn.onClick.AddListener(() => { AmbientScares.Play2D(Click, 0.6f); onClick?.Invoke(); });
            return btn;
        }

        /// <summary>Nút nhỏ (Áp dụng / Mặc định / Quay lại / Đóng) — dùng chung phong cách bo góc UIKit.</summary>
        public static Button SmallButton(Transform parent, string text, Action onClick, float width = 220f)
        {
            return ActionButton(parent, text, onClick, primary: false, width: width, height: 52f);
        }

        /// <summary>Hàng thanh trượt: nhãn · thanh · giá trị.</summary>
        public static Slider SliderRow(Transform parent, string label, float min, float max, float value, Func<float, string> fmt, Action<float> onChange)
        {
            var row = Row(parent, 54);
            var l = Label(row, label, 26, Ink, TextAlignmentOptions.MidlineLeft);
            l.rectTransform.anchorMax = new Vector2(0.45f, 1);
            var area = UIFactory.Rect("Slider", row, new Vector2(0.48f, 0.5f), new Vector2(0.86f, 0.5f), new Vector2(0, -12), new Vector2(0, 12));
            var bg = UIFactory.Panel("Bg", area, new Color(1, 1, 1, 0.12f), new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -2), new Vector2(0, 2));
            var fillArea = UIFactory.Rect("FillArea", area, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fill = UIFactory.Panel("Fill", fillArea, Blood, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, -2), new Vector2(0, 2));
            var handleArea = UIFactory.Rect("HandleArea", area, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handle = UIFactory.Panel("Handle", handleArea, Ink, new Vector2(0, 0), new Vector2(0, 1), new Vector2(-5, 0), new Vector2(5, 0));
            var s = area.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform; s.handleRect = handle.rectTransform; s.targetGraphic = handle;
            s.minValue = min; s.maxValue = max; s.value = value; s.direction = Slider.Direction.LeftToRight;
            var v = Label(row, fmt(value), 24, Dim, TextAlignmentOptions.MidlineRight);
            v.rectTransform.anchorMin = new Vector2(0.88f, 0);
            s.onValueChanged.AddListener(x => { v.text = fmt(x); onChange?.Invoke(x); });
            return s;
        }

        /// <summary>Hàng bộ chọn: nhãn · ‹ giá trị ›.</summary>
        public static Action<int> SelectorRow(Transform parent, string label, string[] options, int index, Action<int> onChange)
        {
            var row = Row(parent, 54);
            var l = Label(row, label, 26, Ink, TextAlignmentOptions.MidlineLeft);
            l.rectTransform.anchorMax = new Vector2(0.45f, 1);
            int cur = Mathf.Clamp(index, 0, Mathf.Max(0, options.Length - 1));
            var valRect = UIFactory.Rect("Value", row, new Vector2(0.48f, 0), new Vector2(1f, 1), Vector2.zero, Vector2.zero);
            var val = Label(valRect, options.Length > 0 ? options[cur] : "", 26, Ink, TextAlignmentOptions.Center);
            void Set(int i) { cur = (i % options.Length + options.Length) % options.Length; val.text = options[cur]; onChange?.Invoke(cur); }
            Arrow(valRect, "‹", new Vector2(0, 0), new Vector2(0.14f, 1), () => { AmbientScares.Play2D(Click, 0.5f); Set(cur - 1); });
            Arrow(valRect, "›", new Vector2(0.86f, 0), new Vector2(1f, 1), () => { AmbientScares.Play2D(Click, 0.5f); Set(cur + 1); });
            return i => { cur = Mathf.Clamp(i, 0, options.Length - 1); val.text = options[cur]; };
        }

        static void Arrow(Transform parent, string glyph, Vector2 aMin, Vector2 aMax, Action onClick)
        {
            var rt = UIFactory.Rect("Arrow", parent, aMin, aMax, Vector2.zero, Vector2.zero);
            rt.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            var b = rt.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            var t = Label(rt, glyph, 40, Dim, TextAlignmentOptions.Center);
            var fx = rt.gameObject.AddComponent<BWButtonFX>(); fx.Init(t, null, b, false);
            b.onClick.AddListener(() => onClick());
        }

        public static TextMeshProUGUI Header(Transform parent, string text)
        {
            var row = Row(parent, 48);
            var t = Label(row, text.ToUpperInvariant(), 20, Blood, TextAlignmentOptions.BottomLeft, false, true);
            t.characterSpacing = 8f;
            Divider(row, "Line", new Color(Blood.r, Blood.g, Blood.b, 0.5f), new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 2));
            return t;
        }

        // ------------------------------------------------------------------ Procedural Sprites
        private static Sprite BuildRoundedRectSprite(int size, float radius, float strokeWidth)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float bx = half - radius;
            float by = half - radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) - bx;
                    float dy = Mathf.Abs(y - half) - by;
                    float outDist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
                    float inDist = Mathf.Min(Mathf.Max(dx, dy), 0f);
                    float sdf = outDist + inDist - radius; // <= 0 inside

                    float alpha;
                    if (strokeWidth <= 0f)
                        alpha = Mathf.Clamp01(0.5f - sdf);
                    else
                    {
                        float outer = Mathf.Clamp01(0.5f - sdf);
                        float inner = Mathf.Clamp01(0.5f - (sdf + strokeWidth));
                        alpha = Mathf.Clamp01(outer - inner);
                    }
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            float b = radius + 4f;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        private static Sprite BuildCircleSprite(int size, float ringThickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            float rOut = size * 0.45f;
            float rIn = Mathf.Max(0f, rOut - ringThickness);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = Mathf.Clamp01(rOut - d + 0.5f);
                    if (ringThickness > 0f)
                        a *= Mathf.Clamp01(d - rIn + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Biểu tượng túi vật gọi hồn (hình túi thắt cổ) vẽ bằng SDF khử răng cưa.</summary>
        private static Sprite BuildCounterPouchSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size; // 0 bottom .. 1 top
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size - 0.5f;
                    // Thân túi tròn phía dưới (tâm y=0.38, bán kính rộng 0.34, cao 0.28)
                    float bx = nx / 0.34f;
                    float by = (ny - 0.38f) / 0.29f;
                    float body = 1f - Mathf.Sqrt(bx * bx + by * by);

                    // Miệng túi xòe nhẹ phía trên cổ thắt (y = 0.72..0.90)
                    float topHalfW = Mathf.Lerp(0.11f, 0.23f, Mathf.InverseLerp(0.68f, 0.90f, ny));
                    float mouth = (ny >= 0.66f && ny <= 0.90f) ? (topHalfW - Mathf.Abs(nx)) * 6f : -1f;

                    // Dây thắt cổ túi (y = 0.63..0.70)
                    float tie = (ny >= 0.62f && ny <= 0.70f) ? (0.16f - Mathf.Abs(nx)) * 7f : -1f;

                    float shape = Mathf.Max(body * 5f, Mathf.Max(mouth, tie));
                    float alpha = Mathf.Clamp01(shape * 2.4f);

                    // Rãnh khía dây buộc làm nổi hình túi
                    if (ny > 0.645f && ny < 0.675f && Mathf.Abs(nx) < 0.15f)
                        alpha *= 0.35f;

                    px[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Vân giấy vẽ cũ ấm cho Cuốn Lịch bút sáp.</summary>
        private static Sprite BuildPaperGrainSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float n1 = Mathf.PerlinNoise(u * 14f + 3.1f, v * 14f + 1.7f);
                    float n2 = Mathf.PerlinNoise(u * 42f + 11.4f, v * 42f + 7.3f);
                    float fiber = Mathf.PerlinNoise(u * 6f, v * 48f) * 0.5f + Mathf.PerlinNoise(u * 48f, v * 6f) * 0.5f;
                    float edge = Mathf.Max(Mathf.Abs(u - 0.5f), Mathf.Abs(v - 0.5f)) * 2f;
                    float vig = 1f - Mathf.SmoothStep(0.72f, 1.0f, edge) * 0.14f;
                    float shade = Mathf.Clamp01((0.91f + (n1 - 0.5f) * 0.08f + (n2 - 0.5f) * 0.05f + (fiber - 0.5f) * 0.04f) * vig);
                    byte r = (byte)(shade * 255f);
                    byte g = (byte)(shade * 250f);
                    byte b = (byte)(shade * 238f);
                    px[y * size + x] = new Color32(r, g, b, 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Dấu X nét bút sáp đỏ vẽ bằng tay (hai nét chéo hơi gợn có hạt sáp).</summary>
        private static Sprite BuildCrayonXSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    // Giới hạn lề 0.14..0.86 để hai nét chéo tự nhiên
                    float a1 = CrayonStrokeAlpha(u, v, 0.16f, 0.84f, 0.84f, 0.16f, 0.068f, 1.3f);
                    float a2 = CrayonStrokeAlpha(u, v, 0.18f, 0.18f, 0.82f, 0.82f, 0.064f, 5.7f);
                    float alpha = Mathf.Clamp01(Mathf.Max(a1, a2));
                    // Hạt sáp tạo độ xốp tự nhiên
                    float grain = Mathf.PerlinNoise(u * 46f + 2.1f, v * 46f + 8.3f);
                    alpha = Mathf.Clamp01(alpha * Mathf.Lerp(0.74f, 1.15f, grain));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float CrayonStrokeAlpha(float u, float v, float x0, float y0, float x1, float y1, float halfWidth, float seed)
        {
            float dx = x1 - x0, dy = y1 - y0;
            float len2 = dx * dx + dy * dy;
            float t = Mathf.Clamp01(((u - x0) * dx + (v - y0) * dy) / len2);
            // Độ rung tay nhẹ dọc theo nét vẽ
            float wobble = (Mathf.PerlinNoise(t * 5.5f + seed, seed) - 0.5f) * 0.028f;
            float len = Mathf.Sqrt(len2);
            float nx = -dy / len, ny = dx / len;
            float px = x0 + dx * t + nx * wobble;
            float py = y0 + dy * t + ny * wobble;
            float d = Mathf.Sqrt((u - px) * (u - px) + (v - py) * (v - py));
            // Đầu nét hơi thon
            float taper = Mathf.Lerp(0.68f, 1.0f, Mathf.Sin(t * Mathf.PI));
            float w = halfWidth * taper;
            return Mathf.Clamp01((w - d) / 0.022f);
        }

        private static Sprite BuildDividerSprite(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)(width - 1);
                    float edge = Mathf.Sin(u * Mathf.PI);
                    float a = Mathf.Clamp01(Mathf.Pow(edge, 0.55f));
                    px[y * width + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }
    }

    /// <summary>Hiệu ứng hover nút: đổi màu chữ, trượt, vạch đỏ, hoặc sáng nền/viền cho ActionButton, kèm âm thanh.</summary>
    public class BWButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private TextMeshProUGUI label; private RectTransform bar; private Button btn; private bool slide = true;
        private Image bgImage, borderImage;
        private Color bgNormal, bgHover, borderNormal, borderHover, textNormal, textHover;
        private bool styledCard;
        private float h, target;
        private Vector2 baseOff;

        public void Init(TextMeshProUGUI l, RectTransform b, Button button, bool slideText = true)
        {
            label = l; bar = b; btn = button; slide = slideText; styledCard = false;
            textNormal = UIKit.Ink; textHover = new Color(0.95f, 0.25f, 0.2f);
            baseOff = label.rectTransform.offsetMin;
        }

        public void InitStyled(TextMeshProUGUI l, Button button, Image bg, Color bgN, Color bgH, Image bdr, Color bdrN, Color bdrH, Color txtN, Color txtH)
        {
            label = l; bar = null; btn = button; slide = false; styledCard = true;
            bgImage = bg; bgNormal = bgN; bgHover = bgH;
            borderImage = bdr; borderNormal = bdrN; borderHover = bdrH;
            textNormal = txtN; textHover = txtH;
            baseOff = label.rectTransform.offsetMin;
        }

        public void OnPointerEnter(PointerEventData e) { if (btn != null && !btn.interactable) return; target = 1; AmbientScares.Play2D(UIKit.Hover, 0.35f); }
        public void OnPointerExit(PointerEventData e) => target = 0;
        private void OnDisable() { h = target = 0; Apply(); }

        private void Update()
        {
            h = Mathf.MoveTowards(h, target, Time.unscaledDeltaTime * 7f);
            Apply();
        }

        private void Apply()
        {
            if (label == null) return;
            bool on = btn == null || btn.interactable;
            label.color = on ? Color.Lerp(textNormal, textHover, h) : new Color(0.35f, 0.33f, 0.31f);
            if (styledCard)
            {
                if (bgImage != null) bgImage.color = on ? Color.Lerp(bgNormal, bgHover, h) : new Color(0.08f, 0.08f, 0.08f, 0.55f);
                if (borderImage != null) borderImage.color = on ? Color.Lerp(borderNormal, borderHover, h) : new Color(0.3f, 0.28f, 0.26f, 0.3f);
            }
            else
            {
                if (slide) label.rectTransform.offsetMin = baseOff + new Vector2(28f * h, 0);
                if (bar != null) bar.sizeDelta = new Vector2(22f * h, bar.sizeDelta.y);
            }
        }
    }
}

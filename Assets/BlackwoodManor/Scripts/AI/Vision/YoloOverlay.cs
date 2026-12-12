using System.Collections.Generic;
using Blackwood.Core;
using Blackwood.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Blackwood.AI
{
    internal sealed class YoloOverlay
    {
        private static readonly string[] Labels =
            { "vision.peake", "vision.wisp", "vision.pickup", "vision.hiding_spot", "vision.door" };
        private static readonly Color[] Colors =
            { UIKit.BloodBright, new(0.28f, 0.82f, 1f), UIKit.Gold, new(0.39f, 0.9f, 0.62f), new(0.74f, 0.6f, 1f) };
        private static Sprite eyeSprite;

        private readonly Canvas canvas;
        private readonly List<Box> boxes = new();
        private readonly Image eye;

        public YoloOverlay(Transform owner)
        {
            var layer = new GameObject("BW_YoloOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            layer.transform.SetParent(owner, false);
            canvas = layer.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32;
            var scaler = layer.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            eye = UIFactory.Rect("PeakeEye", canvas.transform, Vector2.zero, Vector2.zero,
                new Vector2(-18, -10), new Vector2(18, 10)).gameObject.AddComponent<Image>();
            if (eyeSprite == null) eyeSprite = EyeSprite();
            eye.sprite = eyeSprite;
            eye.color = UIKit.BloodBright;
            eye.raycastTarget = false;
        }

        public void Show(bool visible)
        {
            if (canvas != null && canvas.gameObject.activeSelf != visible) canvas.gameObject.SetActive(visible);
        }

        public void Draw(IReadOnlyList<YoloPostprocess.Detection> detections, float distantHeight)
        {
            float pulse = 0.35f + 0.65f * Mathf.PingPong(Time.unscaledTime * 2f, 1f);
            int distant = -1;
            for (int i = 0; i < detections.Count; i++)
            {
                var detection = detections[i];
                if (i == boxes.Count) boxes.Add(new Box(canvas.transform));
                var color = Colors[detection.ClassId];
                if (detection.ClassId == 0)
                {
                    color.a = pulse;
                    if (distant < 0 && detection.Bottom - detection.Top < distantHeight) distant = i;
                }
                boxes[i].Draw(detection, color);
            }

            for (int i = detections.Count; i < boxes.Count; i++) boxes[i].Root.gameObject.SetActive(false);

            var peake = HousekeeperAI.Instance;
            bool warn = distant >= 0 && peake != null && peake.State != HousekeeperState.Hunt &&
                peake.State != HousekeeperState.Kill &&
                !peake.CanSeePlayerNow();
            eye.gameObject.SetActive(warn);
            if (!warn) return;

            var target = detections[distant];
            bool right = target.Left + target.Right >= 1f;
            var anchor = new Vector2(right ? 1f : 0f, Mathf.Clamp(1f - (target.Top + target.Bottom) / 2f, 0.12f, 0.88f));
            eye.rectTransform.anchorMin = eye.rectTransform.anchorMax = anchor;
            eye.rectTransform.anchoredPosition = new Vector2(right ? -35f : 35f, 0);
            eye.color = new Color(Colors[0].r, Colors[0].g, Colors[0].b, pulse);
        }

        private static Sprite EyeSprite()
        {
            const int width = 72, height = 40;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "BW_YoloEye" };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float nx = (2f * x + 1f) / width - 1f;
                float ny = Mathf.Abs((2f * y + 1f) / height - 1f);
                float outline = Mathf.Max(0f, 0.73f * (1f - nx * nx));
                float ring = Mathf.Abs(Mathf.Sqrt(nx * nx + ny * ny * 0.35f) - 0.23f);
                byte alpha = (byte)(255f * Mathf.Clamp01(Mathf.Max(
                    1f - Mathf.Abs(ny - outline) * 10f, 1f - ring * 21f)));
                pixels[y * width + x] = new Color32(255, 255, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
        }

        private sealed class Box
        {
            private const float Stroke = 2f;
            private readonly Image[] edges;
            private readonly RectTransform labelRoot;
            private readonly TMP_Text label;
            private int previousClass = -1, previousPercent = -1;
            private Language previousLanguage;

            public RectTransform Root { get; }

            public Box(Transform parent)
            {
                Root = UIFactory.Stretch("Detection", parent);
                edges = new[]
                {
                    Edge("Top", Root, Vector2.up, Vector2.one, new Vector2(0, -Stroke), Vector2.zero),
                    Edge("Bottom", Root, Vector2.zero, Vector2.right, Vector2.zero, new Vector2(0, Stroke)),
                    Edge("Left", Root, Vector2.zero, Vector2.up, Vector2.zero, new Vector2(Stroke, 0)),
                    Edge("Right", Root, Vector2.right, Vector2.one, new Vector2(-Stroke, 0), Vector2.zero)
                };
                labelRoot = UIFactory.Rect("Label", Root, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                var background = labelRoot.gameObject.AddComponent<Image>();
                background.color = UIKit.Panel;
                background.raycastTarget = false;
                label = UIKit.Label(labelRoot, "", UIKit.FontMin, UIKit.Ink, TextAlignmentOptions.MidlineLeft, bold: true);
                label.raycastTarget = false;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.rectTransform.offsetMin = new Vector2(5, 0);
                label.rectTransform.offsetMax = new Vector2(-5, 0);
            }

            public void Draw(YoloPostprocess.Detection detection, Color color)
            {
                Root.gameObject.SetActive(true);
                Root.anchorMin = new Vector2(detection.Left, 1f - detection.Bottom);
                Root.anchorMax = new Vector2(detection.Right, 1f - detection.Top);
                int percent = Mathf.RoundToInt(100f * detection.Score);
                if (previousClass != detection.ClassId || previousPercent != percent || previousLanguage != Loc.Current)
                {
                    label.text = T.Format("vision.label", T.Get(Labels[detection.ClassId]), percent);
                    previousClass = detection.ClassId;
                    previousPercent = percent;
                    previousLanguage = Loc.Current;
                }

                float width = label.preferredWidth + 10f;
                float y = detection.Top < 0.04f ? -24f : 0f;
                var parent = (RectTransform)Root.parent;
                float left = Mathf.Min(0f, (1f - detection.Left) * parent.rect.width - width);
                labelRoot.offsetMin = new Vector2(left, y);
                labelRoot.offsetMax = new Vector2(left + width, y + 24f);
                foreach (var edge in edges) edge.color = color;
            }

            private static Image Edge(string name, Transform parent, Vector2 min, Vector2 max,
                Vector2 offsetMin, Vector2 offsetMax)
            {
                var edge = UIFactory.Rect(name, parent, min, max, offsetMin, offsetMax).gameObject.AddComponent<Image>();
                edge.raycastTarget = false;
                return edge;
            }
        }
    }
}

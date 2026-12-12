using System;
using System.Collections.Generic;

namespace Blackwood.AI
{
    public static class YoloPostprocess
    {
        public const int ClassCount = 5;

        // Tọa độ chuẩn hóa trên ảnh camera, gốc trên trái.
        public readonly struct Detection
        {
            public readonly int ClassId;
            public readonly float Score, Left, Top, Right, Bottom;

            public Detection(int classId, float score, float left, float top, float right, float bottom)
            {
                ClassId = classId;
                Score = score;
                Left = left;
                Top = top;
                Right = right;
                Bottom = bottom;
            }
        }

        public readonly struct Letterbox
        {
            public readonly int Side, Width, Height, Left, Top;

            public Letterbox(int side, int imageWidth, int imageHeight)
            {
                Side = side;
                double scale = (double)side / Math.Max(imageWidth, imageHeight);
                Width = Math.Max(1, (int)Math.Round(imageWidth * scale));
                Height = Math.Max(1, (int)Math.Round(imageHeight * scale));
                Left = (side - Width) / 2;
                Top = (side - Height) / 2;
            }
        }

        public static void Decode(float[] output, int count, Letterbox letterbox,
            float confidence, float nmsIou, List<Detection> candidates, List<Detection> detections)
        {
            candidates.Clear();
            detections.Clear();
            for (int i = 0; i < count; i++)
            {
                int classId = 0;
                float score = output[4 * count + i];
                for (int c = 1; c < ClassCount; c++)
                {
                    float value = output[(4 + c) * count + i];
                    if (value <= score) continue;
                    classId = c;
                    score = value;
                }

                if (!float.IsFinite(score) || score < confidence) continue;
                float x = output[i] - letterbox.Left;
                float y = output[count + i] - letterbox.Top;
                float halfWidth = output[2 * count + i] * 0.5f;
                float halfHeight = output[3 * count + i] * 0.5f;
                float left = Math.Clamp((x - halfWidth) / letterbox.Width, 0f, 1f);
                float right = Math.Clamp((x + halfWidth) / letterbox.Width, 0f, 1f);
                float top = Math.Clamp((y - halfHeight) / letterbox.Height, 0f, 1f);
                float bottom = Math.Clamp((y + halfHeight) / letterbox.Height, 0f, 1f);
                if (right > left && bottom > top)
                    candidates.Add(new Detection(classId, score, left, top, right, bottom));
            }

            candidates.Sort(CompareConfidence);
            foreach (Detection candidate in candidates)
            {
                bool suppressed = false;
                foreach (Detection accepted in detections)
                {
                    if (accepted.ClassId != candidate.ClassId || IoU(candidate, accepted) <= nmsIou) continue;
                    suppressed = true;
                    break;
                }
                if (!suppressed) detections.Add(candidate);
            }
        }

        private static int CompareConfidence(Detection a, Detection b) => b.Score.CompareTo(a.Score);

        private static float IoU(Detection a, Detection b)
        {
            float width = Math.Max(0f, Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left));
            float height = Math.Max(0f, Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top));
            float intersection = width * height;
            float areaA = (a.Right - a.Left) * (a.Bottom - a.Top);
            float areaB = (b.Right - b.Left) * (b.Bottom - b.Top);
            return intersection / (areaA + areaB - intersection);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Blackwood.AI
{
    /// <summary>
    /// Logic thuần (không phụ thuộc MonoBehaviour) cho tuần tra ngoài sân và vùng cấm Nhà Hale của Bà Peake.
    /// Được dùng chung bởi HousekeeperAI và test EditMode.
    /// </summary>
    public static class HousekeeperCourtyardRules
    {
        public static bool IsCourtyardWaypointName(string name)
        {
            return !string.IsNullOrEmpty(name)
                && name.StartsWith("WP_Courtyard", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Kiểm tra vị trí thực tế có nằm ngoài đoạn sân (ngoài mặt tiền dinh thự z &lt; 7.2 m và phía bắc Nhà Hale z &gt; -58.5 m, tầng trệt/sân).
        /// </summary>
        public static bool IsInCourtyard(Vector3 pos)
        {
            return pos.y < 14.5f && pos.z < 7.2f && pos.z > -58.5f;
        }

        /// <summary>
        /// Kiểm tra vị trí có nằm trong vùng cấm Nhà Hale (thân Nhà Hale hoặc trong bán kính đệm quanh cửa chính Nhà Hale).
        /// </summary>
        public static bool IsInHaleForbiddenZone(
            Vector3 pos,
            Vector3 haleSafeCenter,
            Vector3 haleSafeSize,
            Vector3 haleDoorPos,
            float doorBufferRadius,
            float extraMargin = 0f)
        {
            float minY = haleSafeCenter.y - haleSafeSize.y * 0.5f - 1.0f - extraMargin;
            float maxY = haleSafeCenter.y + haleSafeSize.y * 0.5f + 1.0f + extraMargin;
            if (pos.y < minY || pos.y > maxY) return false;

            var expanded = new Bounds(
                haleSafeCenter,
                new Vector3(haleSafeSize.x + extraMargin * 2f, haleSafeSize.y + extraMargin * 2f + 2f, haleSafeSize.z + extraMargin * 2f));
            if (expanded.Contains(pos)) return true;

            float dx = pos.x - haleDoorPos.x;
            float dz = pos.z - haleDoorPos.z;
            float r = Mathf.Max(0f, doorBufferRadius) + extraMargin;
            return dx * dx + dz * dz <= r * r;
        }
    }

    /// <summary>
    /// Bộ lập lịch tuần tra thuần C#: luân phiên giữa lộ trình trong nhà và lượt đi tuần ngoài sân ban đêm
    /// để thời gian ở ngoài sân giữ quanh tỉ lệ mục tiêu (mặc định 25%) và có lượt ra sân sớm đầu đêm.
    /// </summary>
    public class CourtyardPatrolScheduler
    {
        private readonly List<int> indoorIndices = new List<int>();
        private readonly List<int> courtyardIndices = new List<int>();
        private int indoorCursor;
        private int courtyardCursor;
        private int courtyardSweepRemaining;
        private bool inCourtyardSweep;
        private bool initialCourtyardDone;
        private float indoorTime;
        private float courtyardTime;

        public bool InCourtyardSweep => inCourtyardSweep;
        public float IndoorTime => indoorTime;
        public float CourtyardTime => courtyardTime;
        public int CourtyardCount => courtyardIndices.Count;
        public int IndoorCount => indoorIndices.Count;

        public float CourtyardTimeRatio
        {
            get
            {
                float total = indoorTime + courtyardTime;
                return total > 0.001f ? courtyardTime / total : 0f;
            }
        }

        public void Configure(IReadOnlyList<string> waypointNames)
        {
            indoorIndices.Clear();
            courtyardIndices.Clear();
            if (waypointNames != null)
            {
                for (int i = 0; i < waypointNames.Count; i++)
                {
                    if (HousekeeperCourtyardRules.IsCourtyardWaypointName(waypointNames[i]))
                        courtyardIndices.Add(i);
                    else
                        indoorIndices.Add(i);
                }
            }
            Reset();
        }

        public void Reset()
        {
            indoorCursor = 0;
            courtyardCursor = 0;
            courtyardSweepRemaining = 0;
            inCourtyardSweep = false;
            initialCourtyardDone = false;
            indoorTime = 0f;
            courtyardTime = 0f;
        }

        public void RecordTime(bool isCourtyard, float dt)
        {
            if (dt <= 0f) return;
            if (isCourtyard) courtyardTime += dt;
            else indoorTime += dt;
        }

        public int PickInitialIndex(bool enableCourtyard)
        {
            if (indoorIndices.Count > 0)
            {
                indoorCursor = 0;
                return indoorIndices[0];
            }
            if (enableCourtyard && courtyardIndices.Count > 0)
            {
                inCourtyardSweep = true;
                courtyardCursor = 0;
                return courtyardIndices[0];
            }
            return 0;
        }

        public int NextIndex(int currentWaypointIndex, bool enableCourtyard, float targetCourtyardRatio)
        {
            if (indoorIndices.Count == 0 && courtyardIndices.Count == 0) return 0;
            if (!enableCourtyard || courtyardIndices.Count == 0)
            {
                inCourtyardSweep = false;
                if (indoorIndices.Count == 0) return 0;
                int pos = indoorIndices.IndexOf(currentWaypointIndex);
                indoorCursor = pos >= 0 ? (pos + 1) % indoorIndices.Count : (indoorCursor + 1) % indoorIndices.Count;
                return indoorIndices[indoorCursor];
            }
            if (indoorIndices.Count == 0)
            {
                inCourtyardSweep = true;
                courtyardCursor = (courtyardCursor + 1) % courtyardIndices.Count;
                return courtyardIndices[courtyardCursor];
            }

            if (inCourtyardSweep)
            {
                courtyardSweepRemaining--;
                if (courtyardSweepRemaining > 0)
                {
                    courtyardCursor = (courtyardCursor + 1) % courtyardIndices.Count;
                    return courtyardIndices[courtyardCursor];
                }

                // Kết thúc lượt sân → quay lại Foyer (indoorIndices[0]) rồi tiếp tục vòng trong nhà
                courtyardCursor = (courtyardCursor + 1) % courtyardIndices.Count;
                inCourtyardSweep = false;
                indoorCursor = 0;
                return indoorIndices[0];
            }

            // Đang tuần trong nhà: kiểm tra tại cửa trước (indoorIndices[0]) xem đã đến lúc ra sân chưa.
            // Kích hoạt khi tỉ lệ thời gian ngoài sân thực tế xuống dưới (target - 0.03) để trung bình giữ trong 20–30%.
            bool atExitAnchor = currentWaypointIndex == indoorIndices[0];
            float clampedRatio = Mathf.Clamp(targetCourtyardRatio, 0f, 0.8f);
            bool needFirstSweep = !initialCourtyardDone && atExitAnchor && clampedRatio > 0.01f;
            float triggerThreshold = Mathf.Max(0.01f, clampedRatio - 0.03f);
            bool ratioBelowTarget = atExitAnchor && initialCourtyardDone && clampedRatio > 0.01f
                && CourtyardTimeRatio < triggerThreshold;

            if (needFirstSweep || ratioBelowTarget)
            {
                initialCourtyardDone = true;
                inCourtyardSweep = true;
                // Mỗi lượt ra sân ghé 1 điểm tuần xoay vòng (Porch → NorthGate → Well → SouthGate) rồi về sảnh
                // để tránh một chuyến quá dài làm tỉ lệ vọt > 30%.
                courtyardSweepRemaining = 1;
                return courtyardIndices[courtyardCursor % courtyardIndices.Count];
            }

            int idxInIndoor = indoorIndices.IndexOf(currentWaypointIndex);
            indoorCursor = idxInIndoor >= 0 ? (idxInIndoor + 1) % indoorIndices.Count : (indoorCursor + 1) % indoorIndices.Count;
            return indoorIndices[indoorCursor];
        }
    }
}

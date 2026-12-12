using System;
using UnityEngine;

namespace Blackwood.AI.RL
{
    public struct PeakeObservationInput
    {
        public Vector3 arenaMin;
        public Vector3 arenaMax;
        public Vector3 peakePos;
        public Vector3 peakeForward;
        public bool seesBot;
        public Vector3 botPos;
        public bool hasLastSeen;
        public Vector3 lastSeenPos;
        public float timeSinceLastSeen;
        public float lastSeenDecaySeconds;
        public bool hasRecentNoise;
        public Vector3 lastNoisePos;
        public float lastNoiseRadius;
        public float maxNoiseRadius;
        public float timeSinceNoise;
        public float noiseDecaySeconds;
        public float lightExposure01;
        public bool lightImmune;
        public bool isStunned;
        public float[] waypointRecency;
    }

    /// <summary>
    /// Mã hoá quan sát về [-1, 1] và tính action mask rời rạc cho PeakeAgent (thuần C#, test được bằng EditMode).
    /// Bố cục vector (tổng 23 + MaxWaypoints = 55 phần tử với MaxWaypoints = 32):
    ///   [0..2]   vị trí Bà Peake chuẩn hoá [-1, 1]
    ///   [3..4]   hướng nhìn XZ Bà Peake [-1, 1]
    ///   [5]      đang thấy bot (-1 / +1)
    ///   [6..8]   vị trí tương đối bot (nếu thấy, chuẩn hoá [-1, 1]; không thấy = 0)
    ///   [9]      có vị trí thấy lần cuối (-1 / +1)
    ///   [10..12] vị trí thấy lần cuối chuẩn hoá [-1, 1]
    ///   [13]     thời gian từ lần thấy cuối chuẩn hoá [-1, 1]
    ///   [14]     có tiếng động gần đây (-1 / +1)
    ///   [15..17] vị trí tiếng động chuẩn hoá [-1, 1]
    ///   [18]     bán kính tiếng động chuẩn hoá [-1, 1]
    ///   [19]     thời gian từ tiếng động chuẩn hoá [-1, 1]
    ///   [20]     mức bị rọi đèn chuẩn hoá [-1, 1]
    ///   [21]     đang nhờn đèn (-1 / +1)
    ///   [22]     đang choáng (-1 / +1)
    ///   [23..54] độ mới đã ghé của từng điểm mốc (0..1, nằm trong [-1, 1])
    ///
    /// Bố cục hành động rời rạc (tổng MaxWaypoints + 3 = 35):
    ///   0 .. MaxWaypoints-1   : đi tới điểm mốc i
    ///   MaxWaypoints     (32) : đi tới vị trí thấy bot lần cuối
    ///   MaxWaypoints + 1 (33) : đi tới vị trí tiếng động gần nhất
    ///   MaxWaypoints + 2 (34) : đuổi thẳng bot (chỉ hợp lệ khi đang thấy bot)
    /// </summary>
    public static class PeakeObservationEncoder
    {
        public const int MaxWaypoints = 32;
        public const int BaseObservationSize = 23;
        public const int TotalObservationSize = BaseObservationSize + MaxWaypoints; // 55

        public const int ActionGoLastSeen = MaxWaypoints;     // 32
        public const int ActionGoNoise = MaxWaypoints + 1;    // 33
        public const int ActionChaseBot = MaxWaypoints + 2;   // 34
        public const int TotalDiscreteActions = MaxWaypoints + 3; // 35

        public static void Encode(in PeakeObservationInput input, float[] dst)
        {
            if (dst == null || dst.Length < TotalObservationSize)
                throw new ArgumentException($"dst length must be >= {TotalObservationSize}");

            int idx = 0;

            Vector3 pNorm = NormalizePos(input.peakePos, input.arenaMin, input.arenaMax);
            dst[idx++] = pNorm.x;
            dst[idx++] = pNorm.y;
            dst[idx++] = pNorm.z;

            Vector2 fwd = new Vector2(input.peakeForward.x, input.peakeForward.z);
            if (fwd.sqrMagnitude > 1e-6f) fwd.Normalize();
            dst[idx++] = ClampM11(fwd.x);
            dst[idx++] = ClampM11(fwd.y);

            dst[idx++] = input.seesBot ? 1f : -1f;
            if (input.seesBot)
            {
                Vector3 rel = NormalizeDelta(input.botPos - input.peakePos, input.arenaMin, input.arenaMax);
                dst[idx++] = rel.x;
                dst[idx++] = rel.y;
                dst[idx++] = rel.z;
            }
            else
            {
                dst[idx++] = 0f;
                dst[idx++] = 0f;
                dst[idx++] = 0f;
            }

            dst[idx++] = input.hasLastSeen ? 1f : -1f;
            if (input.hasLastSeen)
            {
                Vector3 lsNorm = NormalizePos(input.lastSeenPos, input.arenaMin, input.arenaMax);
                dst[idx++] = lsNorm.x;
                dst[idx++] = lsNorm.y;
                dst[idx++] = lsNorm.z;
                dst[idx++] = Normalize01ToM11(input.timeSinceLastSeen / Math.Max(0.1f, input.lastSeenDecaySeconds));
            }
            else
            {
                dst[idx++] = 0f;
                dst[idx++] = 0f;
                dst[idx++] = 0f;
                dst[idx++] = 1f;
            }

            dst[idx++] = input.hasRecentNoise ? 1f : -1f;
            if (input.hasRecentNoise)
            {
                Vector3 nNorm = NormalizePos(input.lastNoisePos, input.arenaMin, input.arenaMax);
                dst[idx++] = nNorm.x;
                dst[idx++] = nNorm.y;
                dst[idx++] = nNorm.z;
                dst[idx++] = Normalize01ToM11(input.lastNoiseRadius / Math.Max(0.1f, input.maxNoiseRadius));
                dst[idx++] = Normalize01ToM11(input.timeSinceNoise / Math.Max(0.1f, input.noiseDecaySeconds));
            }
            else
            {
                dst[idx++] = 0f;
                dst[idx++] = 0f;
                dst[idx++] = 0f;
                dst[idx++] = -1f;
                dst[idx++] = 1f;
            }

            dst[idx++] = Normalize01ToM11(input.lightExposure01);
            dst[idx++] = input.lightImmune ? 1f : -1f;
            dst[idx++] = input.isStunned ? 1f : -1f;

            int recLen = input.waypointRecency != null ? input.waypointRecency.Length : 0;
            for (int i = 0; i < MaxWaypoints; i++)
            {
                float r = i < recLen ? input.waypointRecency[i] : 0f;
                dst[idx++] = Mathf.Clamp01(r);
            }
        }

        /// <summary>
        /// Tính mặt nạ hành động hợp lệ (true = được phép, false = bị khoá).
        /// - Điểm mốc >= waypointCount bị khoá.
        /// - Nếu groundFloorOnly = true (curriculum giai đoạn 1), điểm mốc tầng 2 (floor > 0) bị khoá.
        /// - ActionGoLastSeen chỉ mở khi hasLastSeen.
        /// - ActionGoNoise chỉ mở khi hasRecentNoise.
        /// - ActionChaseBot chỉ mở khi seesBot.
        /// Luôn đảm bảo có ít nhất 1 hành động hợp lệ.
        /// </summary>
        public static void ComputeActionMask(
            int waypointCount,
            int[] waypointFloors,
            bool groundFloorOnly,
            bool hasLastSeen,
            bool hasRecentNoise,
            bool seesBot,
            bool[] allowedOut)
        {
            if (allowedOut == null || allowedOut.Length < TotalDiscreteActions)
                throw new ArgumentException($"allowedOut length must be >= {TotalDiscreteActions}");

            int clampedCount = Math.Min(Math.Max(0, waypointCount), MaxWaypoints);
            int validCount = 0;
            for (int i = 0; i < MaxWaypoints; i++)
            {
                bool ok = i < clampedCount;
                if (ok && groundFloorOnly && waypointFloors != null && i < waypointFloors.Length && waypointFloors[i] > 0)
                    ok = false;
                allowedOut[i] = ok;
                if (ok) validCount++;
            }

            allowedOut[ActionGoLastSeen] = hasLastSeen;
            allowedOut[ActionGoNoise] = hasRecentNoise;
            allowedOut[ActionChaseBot] = seesBot;
            if (hasLastSeen) validCount++;
            if (hasRecentNoise) validCount++;
            if (seesBot) validCount++;

            if (validCount == 0)
                allowedOut[0] = true;
        }

        public static Vector3 NormalizePos(Vector3 pos, Vector3 min, Vector3 max)
        {
            return new Vector3(
                NormalizeAxis(pos.x, min.x, max.x),
                NormalizeAxis(pos.y, min.y, max.y),
                NormalizeAxis(pos.z, min.z, max.z));
        }

        public static Vector3 NormalizeDelta(Vector3 delta, Vector3 min, Vector3 max)
        {
            float sx = Math.Max(0.5f, (max.x - min.x) * 0.5f);
            float sy = Math.Max(0.5f, (max.y - min.y) * 0.5f);
            float sz = Math.Max(0.5f, (max.z - min.z) * 0.5f);
            return new Vector3(
                ClampM11(delta.x / sx),
                ClampM11(delta.y / sy),
                ClampM11(delta.z / sz));
        }

        private static float NormalizeAxis(float v, float min, float max)
        {
            float span = Math.Max(1e-3f, max - min);
            return ClampM11(((v - min) / span) * 2f - 1f);
        }

        private static float Normalize01ToM11(float v01) => ClampM11(Mathf.Clamp01(v01) * 2f - 1f);
        private static float ClampM11(float v) => v < -1f ? -1f : (v > 1f ? 1f : v);
    }
}

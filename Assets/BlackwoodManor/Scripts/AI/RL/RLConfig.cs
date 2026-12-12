using System;
using UnityEngine;

namespace Blackwood.AI.RL
{
    [Serializable]
    public struct RLWaypointEntry
    {
        public string name;
        public Vector3 position;
        [Tooltip("0 = tầng trệt, 1 = tầng 2")]
        public int floor;
        public bool nearHidingSpot;
    }

    [Serializable]
    public struct RLHidingSpotEntry
    {
        public string name;
        public Vector3 position;
        public Vector3 outPosition;
        [Tooltip("0 = tầng trệt, 1 = tầng 2")]
        public int floor;
    }

    /// <summary>
    /// Cấu hình trung tâm cho môi trường huấn luyện học tăng cường Bà Peake (ML-Agents, PPO).
    /// Lưu tại Assets/BlackwoodManor/Data/Configs/BW_RLConfig.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Blackwood/Config/RL Training Config", fileName = "BW_RLConfig")]
    public class RLConfig : ScriptableObject
    {
        [Header("Tham chiếu cấu hình Bà Peake gốc")]
        public HousekeeperConfig housekeeperConfig;

        [Header("Điểm mốc & Chỗ trốn (sinh từ BW_Main)")]
        public RLWaypointEntry[] waypoints = Array.Empty<RLWaypointEntry>();
        public RLHidingSpotEntry[] hidingSpots = Array.Empty<RLHidingSpotEntry>();

        [Header("Vùng an toàn Nhà Hale & Giới hạn chuẩn hoá Arena")]
        public Vector3 haleSafeCenter = new Vector3(92.0f, 11.5f, -64.0f);
        public Vector3 haleSafeSize = new Vector3(24.0f, 8.0f, 20.0f);
        public Vector3 haleEntryPoint = new Vector3(94.6f, 10.6f, -62.4f);
        public Vector3 arenaBoundsMin = new Vector3(55.0f, 8.0f, -78.0f);
        public Vector3 arenaBoundsMax = new Vector3(118.0f, 24.0f, 34.0f);

        [Header("Nhịp quyết định & Giới hạn tập")]
        [Tooltip("Khoảng thời gian giữa hai quyết định (s game)")]
        public float decisionInterval = 0.5f;
        [Tooltip("Thời gian tối đa mỗi tập (s game)")]
        public float maxEpisodeSeconds = 180f;
        [Tooltip("Bot ở trong Nhà Hale quá thời gian này sẽ kết thúc tập (s game)")]
        public float haleSafeTimeoutSeconds = 20f;
        [Tooltip("Bán kính bắt được bot (m) — khớp HousekeeperConfig.killRange")]
        public float killRange = 1.5f;

        [Header("Hệ số phần thưởng PPO")]
        [Tooltip("Thưởng khi bắt được bot trong killRange")]
        public float catchReward = 1.0f;
        [Tooltip("Phạt nhỏ mỗi bước quyết định để khuyến khích bắt nhanh")]
        public float stepPenalty = -0.0005f;
        [Tooltip("Phạt khi bị bot rọi đèn pin làm chói choáng")]
        public float blindedPenalty = -0.2f;
        [Tooltip("Thưởng lần đầu tới vị trí một tiếng động mới")]
        public float newNoiseVisitedReward = 0.02f;

        [Header("Trí nhớ cục bộ & Chuẩn hoá quan sát")]
        [Tooltip("Bán kính tính là đã ghé qua điểm mốc (m)")]
        public float visitRadius = 2.2f;
        [Tooltip("Thời gian độ mới điểm mốc giảm từ 1 về 0 (s)")]
        public float visitDecaySeconds = 45f;
        [Tooltip("Thời gian chuẩn hoá kể từ lần thấy bot gần nhất (s)")]
        public float lastSeenDecaySeconds = 30f;
        [Tooltip("Thời gian chuẩn hoá kể từ tiếng động gần nhất (s)")]
        public float noiseDecaySeconds = 15f;
        [Tooltip("Bán kính tính là đã tới kiểm tra vị trí tiếng động (m)")]
        public float noiseVisitRadius = 2.6f;
        [Tooltip("Bán kính tiếng động tối đa để chuẩn hoá (m)")]
        public float maxNoiseRadius = 15f;

        [Header("Tham số Bot người chơi (RunnerBot)")]
        public float botWalkSpeed = 3.5f;
        public float botRunSpeed = 6.5f;
        public Vector2 botBoldnessRange = new Vector2(0.2f, 0.9f);
        public Vector2 botHearingRange = new Vector2(9f, 18f);
        public float botNoiseInterval = 0.5f;
        public float botWalkNoiseRadius = 2.5f;
        public float botRunNoiseRadius = 8.5f;
        [Tooltip("Tiếng mở cửa / va đồ khi khám phá (m)")]
        public float botInteractNoiseRadius = 11.0f;
        public float botHideDuration = 6.5f;
        public float botHideCooldown = 12.0f;
        public float botFlashlightRange = 8.5f;
        public float botFlashlightHalfAngle = 14f;

        public Bounds HaleSafeBounds => new Bounds(haleSafeCenter, haleSafeSize);

        public bool IsInsideHaleSafeZone(Vector3 worldPos)
        {
            return HaleSafeBounds.Contains(worldPos);
        }

        public PeakeRewardConfig ToRewardConfig()
        {
            return new PeakeRewardConfig
            {
                catchReward = catchReward,
                stepPenalty = stepPenalty,
                blindedPenalty = blindedPenalty,
                newNoiseVisitedReward = newNoiseVisitedReward,
                maxEpisodeSeconds = maxEpisodeSeconds,
                haleSafeTimeoutSeconds = haleSafeTimeoutSeconds,
            };
        }
    }
}

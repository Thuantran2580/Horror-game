using UnityEngine;

namespace Blackwood.AI
{
    /// <summary>Thông số "Chấp Pháp Quản Gia" (PROMPT 5.8). Chỉnh ở Inspector, không sửa code.</summary>
    [CreateAssetMenu(menuName = "Blackwood/Config/Housekeeper", fileName = "BW_HousekeeperConfig")]
    public class HousekeeperConfig : ScriptableObject
    {
        [Header("Tốc độ")]
        public float patrolSpeed = 1.3f;
        public float suspiciousSpeed = 3.0f;
        [Tooltip("Hunt = hệ số × runSpeed của PlayerController")]
        public float huntSpeedMultiplier = 1.15f;
        [Tooltip("Hệ số Hunt sau khi Vy lấy chiếc lược")]
        public float weakenedHuntMultiplier = 1.0f;

        [Header("Giác quan")]
        [Range(30f, 180f)] public float fieldOfView = 110f;
        [Tooltip("Tầm nhìn khi đèn pin Vy tắt (m)")] public float sightRangeDark = 10f;
        [Tooltip("Tầm nhìn khi đèn pin Vy bật (m)")] public float sightRangeLit = 16f;
        [Tooltip("Đèn pin chiếu vào mặt trong tầm này → nghi ngờ (m)")] public float flashlightFaceRange = 12f;
        [Tooltip("Nửa góc nón đèn pin để tính 'chiếu vào mặt' (độ)")] public float flashlightConeHalfAngle = 22f;
        public float detectInterval = 0.15f;

        [Header("Hành vi")]
        public Vector2 patrolWait = new Vector2(2f, 4f);
        [Tooltip("Mất tầm nhìn bao lâu thì chuyển sang nghi ngờ (s)")] public float loseSightTime = 4f;
        public Vector2 searchTime = new Vector2(8f, 10f);
        public float killRange = 1.5f;
        public float flashStunTime = 3f;
        public float combStunTime = 20f;
        [Tooltip("Chế độ yếu: khựng lại mỗi lần phát hiện Vy (s)")] public float weakenedHesitate = 2f;

        [Header("Chống lại bằng đèn pin (rọi thẳng vào mặt)")]
        [Tooltip("Tầm đèn pin có tác dụng làm chói (m)")] public float lightStunRange = 8.5f;
        [Tooltip("Nửa góc phải nhắm trúng mặt (độ) — hẹp hơn nón 'bị phát hiện'")] public float lightStunHalfAngle = 11f;
        [Tooltip("Rọi liên tục bao lâu thì bà choáng (s)")] public float lightFillTime = 1.7f;
        [Tooltip("Ngừng rọi bao lâu thì thanh chói về 0 (s)")] public float lightDecayTime = 2.5f;
        [Tooltip("Hệ số tốc độ khi thanh chói gần đầy (bà chậm lại)")] [Range(0.2f, 1f)] public float lightSlowMultiplier = 0.42f;
        [Tooltip("Thời gian choáng vì chói mắt (s)")] public float lightStunTime = 3.5f;
        [Tooltip("Sau khi choáng, bà còn lóa mắt bao lâu (chỉ thấy trong 2,5 m) (s)")] public float lightBlindAfter = 2.2f;
        [Tooltip("Nhờn đèn bao lâu kể từ lúc choáng — trong lúc này rọi đèn vô dụng (s)")] public float lightImmuneTime = 15f;
        [Tooltip("% pin mất thêm mỗi giây khi đang rọi làm chói")] public float lightBatteryDrainPerSecond = 2.2f;

        [Header("Chuyển động (khớp bước chân với tốc độ — tránh trượt chân)")]
        [Tooltip("Tốc độ tự nhiên của clip đi bộ (m/s) — builder tự đo")] public float walkClipSpeed = 1.3f;
        [Tooltip("Tốc độ tự nhiên của clip chạy (m/s) — builder tự đo")] public float runClipSpeed = 5.5f;
        [Tooltip("Tốc độ xoay người (độ/s) khi tuần tra / truy đuổi")] public Vector2 turnSpeed = new Vector2(140f, 320f);

        [Header("Trốn")]
        [Tooltip("Đứng sát chỗ trốn bao lâu nếu thấy Vy chui vào (s)")] public float hidingInspectTime = 5.5f;
        [Tooltip("Thanh hơi nín thở cạn sau (s)")] public float breathHoldDuration = 7f;

        [Header("Âm thanh")]
        public float audioMinDistance = 2f;
        public float audioMaxDistance = 25f;
        [Tooltip("Khoảng cách giữa các lần hát ru (s)")] public Vector2 lullabyInterval = new Vector2(25f, 50f);

        [Header("Tuần ngoài sân")]
        [Tooltip("Cho phép Bà Peake tuần đoạn sân nối Nhà Hale và dinh thự vào ban đêm")]
        public bool enableCourtyardPatrol = true;
        [Tooltip("Tỉ lệ thời gian ghé đoạn sân ban đêm (~0.20–0.30)")]
        [Range(0f, 1f)] public float courtyardPatrolRatio = 0.25f;
        [Tooltip("Tâm vùng cấm Nhà Hale (Bà Peake không được vào)")]
        public Vector3 haleSafeCenter = new Vector3(88.0f, 12.2f, -75.0f);
        [Tooltip("Kích thước vùng cấm Nhà Hale")]
        public Vector3 haleSafeSize = new Vector3(48.0f, 8.0f, 34.0f);
        [Tooltip("Vị trí cửa chính Nhà Hale để giữ bán kính đệm an toàn")]
        public Vector3 haleDoorPosition = new Vector3(89.6f, 10.5f, -59.1f);
        [Tooltip("Bán kính đệm quanh cửa Nhà Hale mà Bà Peake quay lại (m)")]
        public float haleDoorBufferRadius = 3.0f;
    }
}

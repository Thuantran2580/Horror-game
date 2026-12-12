using System;

namespace Blackwood.Story
{
    /// <summary>
    /// Thông số một khung giờ trong DAY_TIMELINE: giờ bắt đầu, số giờ trong game, và thời lượng thực (giây).
    /// </summary>
    public readonly struct PeriodSpec
    {
        public DayPeriod Period { get; }
        public string Name { get; }
        public float StartGameHour { get; }
        public float GameHoursSpan { get; }
        public float RealDurationSeconds { get; }

        public PeriodSpec(DayPeriod period, string name, float startGameHour, float gameHoursSpan, float realDurationSeconds)
        {
            Period = period;
            Name = name;
            StartGameHour = startGameHour;
            GameHoursSpan = gameHoursSpan;
            RealDurationSeconds = realDurationSeconds;
        }
    }

    /// <summary>
    /// Đồng hồ thuần cho vòng Ngày/Đêm theo DAY_TIMELINE (story_data_v11.json):
    /// 5 khung giờ (Sáng, Hoàng hôn, Chập tối, Nửa đêm, Gần sáng),
    /// chuyển ngày/đêm, ngủ ở giường → sáng hôm sau, bị quái bắt → +2 giờ trong game (không bỏ đêm ở chế độ Thường).
    /// </summary>
    public class GameClock
    {
        public static readonly PeriodSpec[] DefaultTimeline =
        {
            new PeriodSpec(DayPeriod.Sang,     "Sáng",      7f, 10f, 6f * 60f), // 07:00–17:00, 6 phút thực
            new PeriodSpec(DayPeriod.HoangHon, "Hoàng hôn", 17f, 4f, 1f * 60f), // 17:00–21:00, 1 phút thực
            new PeriodSpec(DayPeriod.ChapToi,  "Chập tối",  21f, 3f, 7f * 60f), // 21:00–00:00, 7 phút thực
            new PeriodSpec(DayPeriod.NuaDem,   "Nửa đêm",    0f, 3f, 9f * 60f), // 00:00–03:00, 9 phút thực
            new PeriodSpec(DayPeriod.GanSang,  "Gần sáng",   3f, 3f, 7f * 60f), // 03:00–06:00, 7 phút thực
        };

        private readonly BuildConfig config;
        private readonly PeriodSpec[] timeline;

        public int CurrentDay { get; private set; }
        public DayPeriod Period { get; private set; }
        public float PeriodElapsedSeconds { get; private set; }
        public int TotalDays => config.TotalDays;

        public bool IsNight => Period >= DayPeriod.ChapToi;
        public bool IsDay => !IsNight;
        public bool CanMonstersHunt => config.CanMonstersHunt(Period);
        public bool HasPassedFinalDawn => CurrentDay > config.TotalDays;

        /// <summary>Sự kiện phát ra mỗi khi đồng hồ bước sang bình minh ngày mới.</summary>
        public event Action<int> DawnReached;

        public GameClock(BuildConfig config, PeriodSpec[] customTimeline = null)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            timeline = customTimeline != null && customTimeline.Length == 5
                ? customTimeline
                : DefaultTimeline;
            Reset();
        }

        public void Reset()
        {
            CurrentDay = 1;
            Period = DayPeriod.Sang;
            PeriodElapsedSeconds = 0f;
        }

        public PeriodSpec CurrentSpec => timeline[(int)Period];

        public float PeriodProgress01
        {
            get
            {
                float dur = CurrentSpec.RealDurationSeconds;
                if (dur <= 0f) return 1f;
                float p = PeriodElapsedSeconds / dur;
                if (p < 0f) return 0f;
                if (p > 1f) return 1f;
                return p;
            }
        }

        /// <summary>Giờ trong game hiện tại trong đoạn [0, 24), tính nội suy theo khung giờ hiện hành.</summary>
        public float CurrentGameHour
        {
            get
            {
                var spec = CurrentSpec;
                float h = spec.StartGameHour + PeriodProgress01 * spec.GameHoursSpan;
                return h >= 24f ? h - 24f : h;
            }
        }

        /// <summary>
        /// Tiến đồng hồ theo thời gian thực (giây). Trả về true nếu vừa bước qua bình minh.
        /// </summary>
        public bool Tick(float deltaSeconds)
        {
            if (deltaSeconds <= 0f || HasPassedFinalDawn) return false;

            PeriodElapsedSeconds += deltaSeconds;
            bool dawn = false;

            while (!HasPassedFinalDawn && PeriodElapsedSeconds >= CurrentSpec.RealDurationSeconds)
            {
                PeriodElapsedSeconds -= CurrentSpec.RealDurationSeconds;
                if (Period < DayPeriod.GanSang)
                {
                    Period = (DayPeriod)((int)Period + 1);
                }
                else
                {
                    AdvanceToNextMorning();
                    dawn = true;
                }
            }

            return dawn;
        }

        /// <summary>
        /// Ngủ ở giường tại Nhà Hale → chuyển thẳng sang sáng hôm sau (07:00 ngày kế tiếp).
        /// Trả về true nếu chuyển sang bình minh thành công.
        /// </summary>
        public bool SleepAtBed()
        {
            if (HasPassedFinalDawn) return false;
            AdvanceToNextMorning();
            return true;
        }

        /// <summary>
        /// Chuyển từ ban ngày sang đầu ban đêm cùng ngày (21:00 Chập tối) khi người chơi sẵn sàng vào đêm.
        /// </summary>
        public bool StartNight()
        {
            if (HasPassedFinalDawn || IsNight) return false;
            Period = DayPeriod.ChapToi;
            PeriodElapsedSeconds = 0f;
            return true;
        }

        /// <summary>
        /// Phạt thời gian khi bị quái bắt vào ban đêm:
        /// - Chế độ Thường: cộng +DeathCostsGameHours (2 giờ trong game), KHÔNG tự bỏ hết đêm trừ khi đã sát 06:00.
        /// - Chế độ Ác Mộng (nếu bật nightmareDeathSkipsNight): bỏ phần đêm còn lại → sáng hôm sau.
        /// Trả về true nếu sau hình phạt đã chạm bình minh.
        /// </summary>
        public bool ApplyDeathPenalty(bool isNightmare = false)
        {
            if (HasPassedFinalDawn || !IsNight) return false;

            if ((isNightmare && config.NightmareDeathSkipsNight) || config.DeathSkipsRestOfNight)
            {
                AdvanceToNextMorning();
                return true;
            }

            return AdvanceGameHours(config.DeathCostsGameHours);
        }

        /// <summary>
        /// Cộng trực tiếp số giờ trong game vào khung giờ hiện tại (giữ đúng tỉ lệ của từng khung giờ).
        /// Trả về true nếu bước qua bình minh.
        /// </summary>
        public bool AdvanceGameHours(float gameHours)
        {
            if (gameHours <= 0f || HasPassedFinalDawn) return false;

            float remaining = gameHours;
            bool dawn = false;

            while (remaining > 1e-5f && !HasPassedFinalDawn)
            {
                var spec = CurrentSpec;
                float elapsedHours = PeriodProgress01 * spec.GameHoursSpan;
                float hoursLeftInPeriod = spec.GameHoursSpan - elapsedHours;

                if (remaining < hoursLeftInPeriod - 1e-5f)
                {
                    float addSec = (remaining / spec.GameHoursSpan) * spec.RealDurationSeconds;
                    PeriodElapsedSeconds += addSec;
                    remaining = 0f;
                }
                else
                {
                    remaining -= hoursLeftInPeriod;
                    PeriodElapsedSeconds = 0f;
                    if (Period < DayPeriod.GanSang)
                    {
                        Period = (DayPeriod)((int)Period + 1);
                    }
                    else
                    {
                        AdvanceToNextMorning();
                        dawn = true;
                        break; // Chạm bình minh thì dừng tại 07:00 sáng hôm sau
                    }
                }
            }

            return dawn;
        }

        private void AdvanceToNextMorning()
        {
            CurrentDay++;
            Period = DayPeriod.Sang;
            PeriodElapsedSeconds = 0f;
            DawnReached?.Invoke(CurrentDay);
        }
    }
}

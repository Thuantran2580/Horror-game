using System;
using System.Collections.Generic;

namespace Blackwood.Story
{
    /// <summary>
    /// 4 giai đoạn giải thoát một em trong Lộ trình B (từ Lạc lối đến Giải thoát).
    /// </summary>
    public enum ReleaseStage
    {
        LacLoi = 1,     // GĐ 1: Chưa đủ manh mối ★ hoặc chưa gọi tên ban đêm
        NhanRa = 2,     // GĐ 2: Đã nhận ra — cần dùng vật gọi hồn và đặt di vật vào đốm sáng ban đêm
        CamOn = 3,      // GĐ 3: Cảm ơn — cần lấy và hoàn thành vật nguyện vọng ban đêm
        GiaiThoat = 4,  // GĐ 4: Đã giải thoát (siêu thoát)
    }

    /// <summary>
    /// Dữ liệu thuần của một em trích từ CHILDREN trong story_data_v11.json.
    /// Tái sử dụng StoryClueDef, StoryRelicDef, StoryCounterDef, StoryWishDef từ StorySpecTypes.cs.
    /// </summary>
    public class ChildDefinition
    {
        public string Key { get; }
        public string ShortName { get; }
        public string Element { get; }
        public string Zone { get; }
        public IReadOnlyList<StoryClueDef> Clues { get; }
        public StoryRelicDef Relic { get; }
        public StoryCounterDef Counter { get; }
        public StoryWishDef Wish { get; }
        public string Action { get; }
        public float CalmDurationSeconds { get; }

        public ChildDefinition(
            string key,
            string shortName,
            string element,
            string zone,
            IReadOnlyList<StoryClueDef> clues,
            StoryRelicDef relic,
            StoryCounterDef counter,
            StoryWishDef wish,
            string action,
            float calmDurationSeconds = 30f)
        {
            Key = key ?? throw new ArgumentNullException(nameof(key));
            ShortName = shortName ?? key;
            Element = element ?? string.Empty;
            Zone = zone ?? string.Empty;
            Clues = clues ?? Array.Empty<StoryClueDef>();
            Relic = relic ?? new StoryRelicDef();
            Counter = counter ?? new StoryCounterDef();
            Wish = wish ?? new StoryWishDef();
            Action = action ?? string.Empty;
            CalmDurationSeconds = calmDurationSeconds > 0f ? calmDurationSeconds : 30f;
        }

        /// <summary>Dữ liệu Ollie đúng theo mục CHILDREN[0] của story_data_v11.json.</summary>
        public static ChildDefinition CreateOllie()
        {
            return new ChildDefinition(
                key: "ollie",
                shortName: "Ollie",
                element: "Thủy",
                zone: "tret",
                clues: new[]
                {
                    new StoryClueDef
                    {
                        where = "Nhật ký bà Peake, trang 18/12 — ngăn kéo Nhà Bếp",
                        zone = "tret", star = true, nightOnly = false,
                        reveals = "Ollie lặn xuống bể nhặt búp bê cho Annie; Lord đậy nắp."
                    },
                    new StoryClueDef
                    {
                        where = "Vết cào nhỏ ở mặt trong nắp bể — Nhà Bếp",
                        zone = "tret", star = false, nightOnly = true,
                        reveals = "Cậu bé đã cố đẩy nắp lên.", coopReader = "Evelyn"
                    },
                    new StoryClueDef
                    {
                        where = "Va li của Ollie — tủ áo khoác Tiền Sảnh",
                        zone = "tret", star = true, nightOnly = false,
                        reveals = "Ảnh mẹ và túi đất lấy từ mộ mẹ: \"Mẹ ơi, con sắp có nhà mới.\""
                    },
                    new StoryClueDef
                    {
                        where = "Sổ nhận nuôi trại Thánh Agnes — két sắt Phòng Làm Việc (mã 1924)",
                        zone = "tret", star = false, nightOnly = false,
                        reveals = "Tên thật và mùa sinh của cả 5 em."
                    }
                },
                relic: new StoryRelicDef
                {
                    name = "Con thuyền gỗ nhỏ",
                    where = "đáy bể nước Nhà Bếp",
                    zone = "tret",
                    when = "day",
                    why = "ban ngày nước rút mới với tới"
                },
                counter: new StoryCounterDef
                {
                    name = "Túi đất mộ mẹ",
                    element = "Thổ",
                    where = "va li ở tủ áo khoác Tiền Sảnh",
                    zone = "tret",
                    effect = "vệt đất làm đốm sáng rõ hẳn, nghe tiếng em khóc gọi mẹ; em đứng yên 30 giây để được trao kỷ vật"
                },
                wish: new StoryWishDef
                {
                    desire = "muốn Annie biết anh đã lặn xuống lấy được búp bê cho em",
                    item = "Bức vẽ của Ollie (hai anh em và con búp bê)",
                    where = "gầm bàn Phòng Ăn",
                    zone = "tret",
                    toWhom = "mang tới hốc cây sồi ở mép sương cho Annie xem"
                },
                action: "ban đêm rắc đất cho em hiện rõ, gọi \"Ollie\", rồi đặt con thuyền gỗ vào đốm sáng",
                calmDurationSeconds: 30f);
        }

        /// <summary>Dữ liệu Toby đúng theo mục CHILDREN[3] của story_data_v11.json.</summary>
        public static ChildDefinition CreateToby()
        {
            return new ChildDefinition(
                key: "toby",
                shortName: "Toby",
                element: "Thổ",
                zone: "ham",
                clues: new[]
                {
                    new StoryClueDef
                    {
                        where = "Nhật ký bà Peake, trang 21/12 — hầm Nhà Hale",
                        zone = "ham", star = true, nightOnly = false,
                        reveals = "Toby đào lối thoát cho mình và anh Henry; đường hầm sập."
                    },
                    new StoryClueDef
                    {
                        where = "Cái xẻng gỗ đồ chơi gãy — đoạn hầm sập",
                        zone = "ham", star = false, nightOnly = false,
                        reveals = "Em đã đào bằng thứ này."
                    },
                    new StoryClueDef
                    {
                        where = "Bản nhạc ru của trại Thánh Agnes — Phòng Tám Người",
                        zone = "ham", star = true, nightOnly = false,
                        reveals = "\"Mỗi tối sơ mở hộp nhạc, Toby mới chịu ngủ.\""
                    },
                    new StoryClueDef
                    {
                        where = "Hình vẽ bằng phấn trên vách — đoạn hầm sập",
                        zone = "ham", star = false, nightOnly = true,
                        reveals = "Hai cậu bé nắm tay nhau bước ra ánh sáng: \"Toby + Henry.\"", coopReader = "Alex"
                    }
                },
                relic: new StoryRelicDef
                {
                    name = "Viên bi đất nung",
                    where = "bàn tay xương nhỏ thò ra ở đoạn hầm sập",
                    zone = "ham",
                    when = "any",
                    why = ""
                },
                counter: new StoryCounterDef
                {
                    name = "Hộp nhạc gỗ của trại",
                    element = "Mộc",
                    where = "Phòng Trẻ Em, tầng 2",
                    zone = "lau2",
                    effect = "tiếng khóc của Toby lặng đi theo tiếng nhạc; đốm sáng nằm yên tới hết bài (≈40 giây)"
                },
                wish: new StoryWishDef
                {
                    desire = "muốn báo cho anh Henry rằng lối thoát đã đào xong",
                    item = "Bản đồ đường hầm Toby vẽ bằng phấn trên tấm ván",
                    where = "đoạn hầm sập",
                    zone = "ham",
                    toWhom = "mang tới chiếc đồng hồ lớn ở tầng 2 cho Henry"
                },
                action: "ban đêm mở hộp nhạc, ngồi cạnh em tới hết bài, rồi đặt viên bi vào đốm sáng",
                calmDurationSeconds: 40f);
        }
    }

    /// <summary>
    /// Máy trạng thái 4 giai đoạn của một em (Lạc lối → Nhận ra → Cảm ơn → Giải thoát),
    /// kiểm tra đầy đủ điều kiện: manh mối ★, vật gọi hồn, di vật, thời điểm ban ngày/ban đêm.
    /// </summary>
    public class ChildRelease
    {
        private readonly HashSet<int> readClueIndices = new HashSet<int>();

        public ChildDefinition Definition { get; }
        public string ChildKey => Definition.Key;
        public ReleaseStage Stage { get; private set; } = ReleaseStage.LacLoi;
        public bool HasRelic { get; private set; }
        public bool HasCounterItem { get; private set; }
        public bool CounterUsed { get; private set; }
        public float CalmUntilSeconds { get; private set; } = float.NegativeInfinity;
        public bool RelicPlaced { get; private set; }
        public bool HasWishItem { get; private set; }
        public bool IsReleased => Stage == ReleaseStage.GiaiThoat;

        public int RequiredStarClueCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Definition.Clues.Count; i++)
                    if (Definition.Clues[i].star) count++;
                return count;
            }
        }

        public int StarCluesReadCount
        {
            get
            {
                int count = 0;
                foreach (int idx in readClueIndices)
                    if (idx >= 0 && idx < Definition.Clues.Count && Definition.Clues[idx].star)
                        count++;
                return count;
            }
        }

        public bool HasAllStarClues => StarCluesReadCount >= RequiredStarClueCount;

        public ChildRelease(ChildDefinition definition)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        }

        public bool IsCalmedAt(float nowSeconds) => CounterUsed && nowSeconds <= CalmUntilSeconds;

        /// <summary>Đọc một manh mối theo chỉ số. Manh mối nightOnly chỉ đọc được vào ban đêm.</summary>
        public bool TryReadClue(int clueIndex, bool isNight)
        {
            if (clueIndex < 0 || clueIndex >= Definition.Clues.Count) return false;
            var clue = Definition.Clues[clueIndex];
            if (clue.nightOnly && !isNight) return false;
            readClueIndices.Add(clueIndex);
            return true;
        }

        /// <summary>
        /// Giai đoạn 1 → 2: Gọi tên thật của em vào ban đêm sau khi đã đọc đủ manh mối ★.
        /// </summary>
        public bool TryRecognize(bool isNight)
        {
            if (Stage != ReleaseStage.LacLoi) return false;
            if (!isNight || !HasAllStarClues) return false;
            Stage = ReleaseStage.NhanRa;
            return true;
        }

        /// <summary>Nhặt vật gọi hồn của em (lấy được cả ban ngày).</summary>
        public bool TryCollectCounterItem()
        {
            HasCounterItem = true;
            return true;
        }

        /// <summary>
        /// Nhặt di vật của em. Nếu relic.when == "day" (như Con thuyền gỗ của Ollie dưới bể nước)
        /// thì chỉ lấy được vào ban ngày.
        /// </summary>
        public bool TryCollectRelic(bool isNight)
        {
            if (string.Equals(Definition.Relic.when, "day", StringComparison.OrdinalIgnoreCase) && isNight)
                return false;
            HasRelic = true;
            return true;
        }

        /// <summary>
        /// Dùng vật gọi hồn lên đốm sáng vào ban đêm (ở GĐ 2). Tiêu tốn 1 lượt CounterUses và làm em đứng yên.
        /// </summary>
        public bool TryUseCounter(bool isNight, CounterUses counterUses, float nowSeconds)
        {
            if (Stage != ReleaseStage.NhanRa) return false;
            if (!isNight || !HasCounterItem || counterUses == null) return false;
            if (!counterUses.TryConsume()) return false;

            CounterUsed = true;
            CalmUntilSeconds = nowSeconds + Definition.CalmDurationSeconds;
            return true;
        }

        /// <summary>
        /// Giai đoạn 2 → 3: Đặt di vật vào đốm sáng vào ban đêm trong lúc vật gọi hồn còn hiệu lực.
        /// </summary>
        public bool TryPlaceRelic(bool isNight, float nowSeconds)
        {
            if (Stage != ReleaseStage.NhanRa) return false;
            if (!isNight || !HasRelic || !IsCalmedAt(nowSeconds)) return false;

            RelicPlaced = true;
            Stage = ReleaseStage.CamOn;
            return true;
        }

        /// <summary>Nhặt vật nguyện vọng của em.</summary>
        public bool TryCollectWishItem()
        {
            HasWishItem = true;
            return true;
        }

        /// <summary>
        /// Giai đoạn 3 → 4 (Giải thoát): Hoàn thành nguyện vọng của em vào ban đêm.
        /// </summary>
        public bool TryRelease(bool isNight)
        {
            if (Stage != ReleaseStage.CamOn) return false;
            if (!isNight || !HasWishItem) return false;

            Stage = ReleaseStage.GiaiThoat;
            return true;
        }
    }
}

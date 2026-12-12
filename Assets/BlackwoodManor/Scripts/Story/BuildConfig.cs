using System;
using System.Collections.Generic;

namespace Blackwood.Story
{
    /// <summary>
    /// 5 khung giờ trong một ngày theo DAY_TIMELINE của story_data_v11.json.
    /// Thứ tự giá trị khớp với DayPeriod trong StoryLoopModel.cs để R4 hợp nhất trực tiếp.
    /// </summary>
    public enum DayPeriod
    {
        Sang = 0,      // 07:00-17:00 (6 phút thực)
        HoangHon = 1,  // 17:00-21:00 (1 phút thực)
        ChapToi = 2,   // 21:00-00:00 (7 phút thực)
        NuaDem = 3,    // 00:00-03:00 (9 phút thực)
        GanSang = 4,   // 03:00-06:00 (7 phút thực)
    }

    /// <summary>
    /// Cấu hình bản chơi (Lộ trình B = 2 ngày, Ollie + Toby; Bản đầy đủ v11 = 5 ngày, 5 em)
    /// và các hằng luật chơi từ mục RULES của story_data_v11.json.
    /// </summary>
    [Serializable]
    public class BuildConfig
    {
        public int TotalDays { get; }
        public IReadOnlyList<string> ActiveChildren { get; }
        public IReadOnlyList<string> ActiveMonsters { get; }
        public IReadOnlyList<string> SafeZones { get; }

        // Các hằng từ RULES (story_data_v11.json)
        public int CounterUsesPerNight { get; }
        public bool CounterRechargesAtDawn { get; }
        public int DeathCostsGameHours { get; }
        public bool DeathSkipsRestOfNight { get; }
        public bool NightmareDeathSkipsNight { get; }
        public bool GhostsHuntByDay { get; }
        public bool MonstersEnterHale { get; }
        public int DayZoneLimit { get; }

        public BuildConfig(
            int totalDays,
            IEnumerable<string> activeChildren,
            IEnumerable<string> activeMonsters = null,
            IEnumerable<string> safeZones = null,
            int counterUsesPerNight = 3,
            bool counterRechargesAtDawn = true,
            int deathCostsGameHours = 2,
            bool deathSkipsRestOfNight = false,
            bool nightmareDeathSkipsNight = true,
            bool ghostsHuntByDay = false,
            bool monstersEnterHale = false,
            int dayZoneLimit = 2)
        {
            if (totalDays < 1)
                throw new ArgumentOutOfRangeException(nameof(totalDays), "Số ngày phải >= 1.");
            if (activeChildren == null)
                throw new ArgumentNullException(nameof(activeChildren));
            if (counterUsesPerNight < 0)
                throw new ArgumentOutOfRangeException(nameof(counterUsesPerNight), "Số lượt vật gọi hồn phải >= 0.");
            if (deathCostsGameHours < 0)
                throw new ArgumentOutOfRangeException(nameof(deathCostsGameHours), "Số giờ phạt khi chết phải >= 0.");

            var childrenList = new List<string>();
            foreach (var key in activeChildren)
            {
                if (!string.IsNullOrWhiteSpace(key) && !childrenList.Contains(key))
                    childrenList.Add(key);
            }
            if (childrenList.Count == 0)
                throw new ArgumentException("Phải có ít nhất một em đang bật.", nameof(activeChildren));

            TotalDays = totalDays;
            ActiveChildren = childrenList.AsReadOnly();
            ActiveMonsters = new List<string>(activeMonsters ?? new[] { "peake" }).AsReadOnly();
            SafeZones = new List<string>(safeZones ?? new[] { "hale" }).AsReadOnly();

            CounterUsesPerNight = counterUsesPerNight;
            CounterRechargesAtDawn = counterRechargesAtDawn;
            DeathCostsGameHours = deathCostsGameHours;
            DeathSkipsRestOfNight = deathSkipsRestOfNight;
            NightmareDeathSkipsNight = nightmareDeathSkipsNight;
            GhostsHuntByDay = ghostsHuntByDay;
            MonstersEnterHale = monstersEnterHale;
            DayZoneLimit = dayZoneLimit;
        }

        /// <summary>Cấu hình Lộ trình B: 2 ngày, Ollie + Toby, chỉ Bà Peake, giữ nguyên luật RULES v11.</summary>
        public static BuildConfig CreateRoadmapB()
        {
            return new BuildConfig(
                totalDays: 2,
                activeChildren: new[] { "ollie", "toby" },
                activeMonsters: new[] { "peake" },
                safeZones: new[] { "hale" },
                counterUsesPerNight: 3,
                counterRechargesAtDawn: true,
                deathCostsGameHours: 2,
                deathSkipsRestOfNight: false,
                nightmareDeathSkipsNight: true,
                ghostsHuntByDay: false,
                monstersEnterHale: false,
                dayZoneLimit: 2);
        }

        /// <summary>Cấu hình đầy đủ kịch bản v11: 5 ngày, 5 em, 2 quái.</summary>
        public static BuildConfig CreateFullV11()
        {
            return new BuildConfig(
                totalDays: 5,
                activeChildren: new[] { "ollie", "annie", "rosie", "toby", "henry" },
                activeMonsters: new[] { "peake", "demon" },
                safeZones: new[] { "hale" },
                counterUsesPerNight: 3,
                counterRechargesAtDawn: true,
                deathCostsGameHours: 2,
                deathSkipsRestOfNight: false,
                nightmareDeathSkipsNight: true,
                ghostsHuntByDay: false,
                monstersEnterHale: false,
                dayZoneLimit: 2);
        }

        /// <summary>Tạo BuildConfig từ StoryRulesDef đã đọc từ story_data_v11.json / StorySpecAsset.</summary>
        public static BuildConfig FromRules(
            int totalDays,
            IEnumerable<string> activeChildren,
            StoryRulesDef rules,
            IEnumerable<string> activeMonsters = null,
            IEnumerable<string> safeZones = null)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            return new BuildConfig(
                totalDays: totalDays,
                activeChildren: activeChildren,
                activeMonsters: activeMonsters,
                safeZones: safeZones,
                counterUsesPerNight: rules.counterUsesPerNight,
                counterRechargesAtDawn: rules.counterRechargesAtDawn,
                deathCostsGameHours: rules.deathCostsGameHours,
                deathSkipsRestOfNight: rules.deathSkipsRestOfNight,
                nightmareDeathSkipsNight: rules.nightmareDeathSkipsNight,
                ghostsHuntByDay: rules.ghostsHuntByDay,
                monstersEnterHale: rules.monstersEnterHale,
                dayZoneLimit: rules.dayZoneLimit);
        }

        public bool IsChildActive(string childKey)
        {
            if (string.IsNullOrEmpty(childKey)) return false;
            for (int i = 0; i < ActiveChildren.Count; i++)
                if (string.Equals(ActiveChildren[i], childKey, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        public bool CanMonstersHunt(DayPeriod period)
        {
            bool isNight = period >= DayPeriod.ChapToi;
            return isNight || GhostsHuntByDay;
        }

        public bool CanMonsterEnterZone(string zoneKey)
        {
            if (string.IsNullOrEmpty(zoneKey)) return false;
            if (!MonstersEnterHale)
            {
                for (int i = 0; i < SafeZones.Count; i++)
                    if (string.Equals(SafeZones[i], zoneKey, StringComparison.OrdinalIgnoreCase))
                        return false;
            }
            return true;
        }
    }
}

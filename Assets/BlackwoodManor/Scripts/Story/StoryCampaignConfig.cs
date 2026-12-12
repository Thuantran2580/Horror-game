using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Blackwood.Story
{
    /// <summary>Thời gian đứng yên (bình tĩnh) của từng em khi dùng vật gọi hồn.</summary>
    [Serializable]
    public class ChildCalmDurationEntry
    {
        public string childKey;
        [Tooltip("Thời gian em đứng yên sau khi dùng vật gọi hồn (giây), trích từ Child_*.asset.")]
        public float calmDurationSeconds = StoryCampaignConfig.DefaultCalmDurationSeconds;
    }

    /// <summary>Ngày bắt đầu xuất hiện đốm sáng của từng em vào ban đêm (vd. ollie=1, toby=2).</summary>
    [Serializable]
    public class ChildUnlockDayEntry
    {
        public string childKey;
        [Tooltip("Ngày đầu tiên đốm sáng của em xuất hiện vào ban đêm (>= 1).")]
        [Min(1)] public int unlockDay = 1;
    }

    /// <summary>
    /// Cấu hình chiến dịch bọc ngoài StorySpecAsset (vd. Lộ trình B: 2 ngày, Ollie + Toby),
    /// giữ nguyên file kịch bản gốc BW_StorySpec_v11.asset (5 ngày, 5 em).
    /// </summary>
    [CreateAssetMenu(menuName = "Blackwood/Story/Campaign Config", fileName = "BW_StoryCampaign_B")]
    public class StoryCampaignConfig : ScriptableObject
    {
        public const float DefaultCalmDurationSeconds = 30f;

        private static readonly Regex CalmSecondsRegex =
            new Regex(@"(\d+(?:[.,]\d+)?)\s*giây", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        [Header("Kịch bản gốc (chỉ đọc)")]
        [Tooltip("Tham chiếu tới BW_StorySpec_v11.asset (không sửa file gốc).")]
        public StorySpecAsset storySpec;

        [Header("Phạm vi bản chơi")]
        [Tooltip("Tổng số ngày/đêm của bản chơi (bản B = 2; bản đầy đủ = 5).")]
        [Min(1)] public int totalDays = 2;

        [Tooltip("Danh sách khóa các em đang bật trong bản chơi (bản B: ollie, toby).")]
        public List<string> activeChildKeys = new List<string> { "ollie", "toby" };

        [Tooltip("Nếu true (bản 5 em): hoàn thành nguyện vọng đòi em kế tiếp đạt GĐ 3. Nếu false (bản B): hoàn thành trực tiếp khi mang vật tới đúng điểm.")]
        public bool requireNextChildForWish = false;

        [Header("Thời gian bình tĩnh theo em (trích từ Child_*.asset)")]
        [Tooltip("Tự trích số giây từ counter.effect của từng Child_*.asset (ollie = 30s, toby = 40s).")]
        public List<ChildCalmDurationEntry> childCalmDurations = new List<ChildCalmDurationEntry>();

        [Header("Ngày mở đốm sáng theo em")]
        [Tooltip("Đốm sáng của mỗi em chỉ hiện từ đêm của ngày này trở đi (vd. ollie = 1, toby = 2).")]
        public List<ChildUnlockDayEntry> childUnlockDays = new List<ChildUnlockDayEntry>();

        public int EffectiveTotalDays
        {
            get
            {
                if (totalDays > 0) return totalDays;
                return storySpec != null && storySpec.days > 0 ? storySpec.days : 5;
            }
        }

        public bool IsChildActive(string childKey)
        {
            if (string.IsNullOrEmpty(childKey)) return false;
            if (activeChildKeys == null || activeChildKeys.Count == 0) return true;
            for (int i = 0; i < activeChildKeys.Count; i++)
                if (string.Equals(activeChildKeys[i], childKey, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        /// <summary>
        /// Lấy thời gian bình tĩnh (giây) của một em: ưu tiên mục trong childCalmDurations,
        /// sau đó trích trực tiếp từ Child_*.asset (counter.effect), cuối cùng mặc định 30s.
        /// </summary>
        public float GetCalmDurationSeconds(string childKey)
        {
            if (!string.IsNullOrEmpty(childKey) && childCalmDurations != null)
            {
                for (int i = 0; i < childCalmDurations.Count; i++)
                {
                    var e = childCalmDurations[i];
                    if (e != null &&
                        string.Equals(e.childKey, childKey, StringComparison.OrdinalIgnoreCase) &&
                        e.calmDurationSeconds > 0f)
                        return e.calmDurationSeconds;
                }
            }
            if (storySpec != null && !string.IsNullOrEmpty(childKey))
                return ExtractCalmDurationSeconds(storySpec.GetChild(childKey), DefaultCalmDurationSeconds);
            return DefaultCalmDurationSeconds;
        }

        /// <summary>Trích số giây bình tĩnh từ counter.effect của StoryChildAsset (không gõ tay).</summary>
        public static float ExtractCalmDurationSeconds(StoryChildAsset child, float fallback = DefaultCalmDurationSeconds)
        {
            if (child == null || child.counter == null || string.IsNullOrEmpty(child.counter.effect))
                return fallback;
            return ParseCalmDurationSeconds(child.counter.effect, fallback);
        }

        public static float ParseCalmDurationSeconds(string effectText, float fallback = DefaultCalmDurationSeconds)
        {
            if (string.IsNullOrEmpty(effectText)) return fallback;
            var match = CalmSecondsRegex.Match(effectText);
            if (!match.Success) return fallback;
            string raw = match.Groups[1].Value.Replace(',', '.');
            if (float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out float sec) && sec > 0f)
                return sec;
            return fallback;
        }

        /// <summary>Lấy ngày mở đốm sáng của một em (mặc định theo thứ tự trong activeChildKeys, bắt đầu từ 1).</summary>
        public int GetChildUnlockDay(string childKey)
        {
            if (string.IsNullOrEmpty(childKey)) return 1;
            if (childUnlockDays != null)
            {
                for (int i = 0; i < childUnlockDays.Count; i++)
                {
                    var e = childUnlockDays[i];
                    if (e != null &&
                        string.Equals(e.childKey, childKey, StringComparison.OrdinalIgnoreCase) &&
                        e.unlockDay >= 1)
                        return e.unlockDay;
                }
            }
            var keys = GetEffectiveActiveChildKeys();
            for (int i = 0; i < keys.Count; i++)
                if (string.Equals(keys[i], childKey, StringComparison.OrdinalIgnoreCase))
                    return i + 1;
            return 1;
        }

        /// <summary>Đồng bộ bảng childUnlockDays theo thứ tự các em đang bật (1, 2, ...).</summary>
        public void SyncUnlockDaysFromActive()
        {
            childUnlockDays.Clear();
            var keys = GetEffectiveActiveChildKeys();
            for (int i = 0; i < keys.Count; i++)
            {
                childUnlockDays.Add(new ChildUnlockDayEntry
                {
                    childKey = keys[i],
                    unlockDay = i + 1
                });
            }
        }

        /// <summary>Đồng bộ bảng childCalmDurations từ các Child_*.asset thuộc storySpec.</summary>
        public void SyncCalmDurationsFromSpec()
        {
            if (storySpec == null) return;
            childCalmDurations.Clear();
            var keys = GetEffectiveActiveChildKeys();
            for (int i = 0; i < keys.Count; i++)
            {
                var child = storySpec.GetChild(keys[i]);
                if (child == null) continue;
                childCalmDurations.Add(new ChildCalmDurationEntry
                {
                    childKey = child.key,
                    calmDurationSeconds = ExtractCalmDurationSeconds(child, DefaultCalmDurationSeconds)
                });
            }
        }

        /// <summary>Chuyển sang BuildConfig thuần dùng chung với GameClock / CounterUses / Outcome.</summary>
        public BuildConfig ToBuildConfig()
        {
            var keys = GetEffectiveActiveChildKeys();
            if (storySpec != null && storySpec.rules != null)
            {
                return BuildConfig.FromRules(
                    EffectiveTotalDays,
                    keys,
                    storySpec.rules,
                    activeMonsters: new[] { "peake" },
                    safeZones: storySpec.safeZones != null && storySpec.safeZones.Count > 0 ? storySpec.safeZones : null);
            }
            return new BuildConfig(EffectiveTotalDays, keys);
        }

        public List<string> GetEffectiveActiveChildKeys()
        {
            var result = new List<string>();
            if (activeChildKeys != null && activeChildKeys.Count > 0)
            {
                for (int i = 0; i < activeChildKeys.Count; i++)
                {
                    string k = activeChildKeys[i];
                    if (!string.IsNullOrEmpty(k) && !result.Contains(k))
                        result.Add(k);
                }
            }
            else if (storySpec != null)
            {
                for (int i = 0; i < storySpec.children.Count; i++)
                    if (storySpec.children[i] != null && !string.IsNullOrEmpty(storySpec.children[i].key))
                        result.Add(storySpec.children[i].key);
            }
            return result;
        }
    }
}

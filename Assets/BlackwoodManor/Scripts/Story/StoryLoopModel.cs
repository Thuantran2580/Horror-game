using System;
using System.Collections.Generic;
using UnityEngine;

namespace Blackwood.Story
{
    /// <summary>5 mức tiến trình đốm sáng của mỗi em (1..5 khớp KID_STAGE_NAMES).</summary>
    public enum ChildStage
    {
        LacLoi = 1,
        NhanRa = 2,
        CamOn = 3,
        XinNguyenVong = 4,
        SanSangSieuThoat = 5,
    }

    [Serializable]
    public class ChildProgressEntry
    {
        public string key;
        public ChildStage stage = ChildStage.LacLoi;
        public bool knowsRealName;
        public bool hasRelic;
        public bool counterReady;
        public float counterCalmUntil;
        public bool hasWishItem;
        public bool wishDelivered;
        public List<int> readClues = new List<int>();

        /// <summary>Em đã đạt giai đoạn 5 (Sẵn sàng siêu thoát / đã giải thoát).</summary>
        public bool IsFreed => stage >= ChildStage.SanSangSieuThoat;
    }

    [Serializable]
    public class SessionTelemetryEntry
    {
        public int day;
        public float nightElapsedSeconds;
        public int deathsPeake;
        public int deathsDemon;
        public int stuckCount;
    }

    /// <summary>
    /// Máy trạng thái thuần (không phụ thuộc MonoBehaviour) cho vòng Ngày/Đêm, Cuốn Lịch,
    /// tiến trình các em đang bật và log đo kiểm thử.
    /// Đọc thông số từ <see cref="StorySpecAsset"/> và tùy chọn <see cref="StoryCampaignConfig"/>
    /// (không có config => hành vi gốc 5 ngày, 5 em).
    /// </summary>
    [Serializable]
    public class StoryLoopState
    {
        public const float NightTotalGameHours = 9f; // 21:00 -> 06:00

        public int currentDay = 1;
        public DayPeriod period = DayPeriod.Sang;
        public float periodElapsedSeconds;
        public bool isNightmare;
        public int counterUsesRemaining;
        public bool sleepingSavedThisNight;
        public bool curseBroken;
        public bool campaignLost;
        public List<string> preparedZonesToday = new List<string>();
        public List<string> ownedCounters = new List<string>();
        public List<string> collectedIds = new List<string>();
        public List<ChildProgressEntry> children = new List<ChildProgressEntry>();
        public List<SessionTelemetryEntry> telemetry = new List<SessionTelemetryEntry>();

        private float[] periodDurationsSec = { 360f, 60f, 420f, 540f, 420f };
        private StorySpecAsset spec;
        private StoryCampaignConfig campaign;

        public string ToJson() => JsonUtility.ToJson(this);
        public static StoryLoopState FromJson(string json, StoryCampaignConfig campaignConfig = null)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var state = JsonUtility.FromJson<StoryLoopState>(json);
                if (state == null || state.currentDay < 1 || !Enum.IsDefined(typeof(DayPeriod), state.period))
                    return null;
                state.preparedZonesToday ??= new List<string>();
                state.ownedCounters ??= new List<string>();
                state.collectedIds ??= new List<string>();
                state.children ??= new List<ChildProgressEntry>();
                state.telemetry ??= new List<SessionTelemetryEntry>();
                state.children.RemoveAll(entry => entry == null || string.IsNullOrEmpty(entry.key));
                state.telemetry.RemoveAll(entry => entry == null);
                if (state.children.Count == 0) return null;
                foreach (var child in state.children)
                    if (!Enum.IsDefined(typeof(ChildStage), child.stage)) return null;
                if (campaignConfig != null)
                {
                    foreach (string key in campaignConfig.GetEffectiveActiveChildKeys())
                        if (state.GetChildProgress(key) == null) return null;
                }
                return state;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public void RebaseCalmTimers(float now, float? previousTime)
        {
            foreach (var progress in children)
            {
                if (!(progress.counterCalmUntil > 0f))
                {
                    progress.counterCalmUntil = 0f;
                    continue;
                }

                // Save cũ không ghi đồng hồ. Cho dùng tiếp lượt đã trả trong một cửa sổ trấn an chuẩn.
                float remaining = previousTime.HasValue
                    ? progress.counterCalmUntil - previousTime.Value
                    : IsNight && progress.stage == ChildStage.NhanRa ? GetCalmDurationSeconds(progress.key) : 0f;
                progress.counterCalmUntil = remaining > 0f ? now + remaining : 0f;
            }
        }

        public int TotalDays => campaign != null
            ? campaign.EffectiveTotalDays
            : (spec != null && spec.days > 0 ? spec.days : 5);

        public bool RequireNextChildForWish => campaign != null ? campaign.requireNextChildForWish : true;
        public int MaxCounterUsesPerNight => spec != null && spec.rules != null ? spec.rules.counterUsesPerNight : 3;

        public bool IsNight => period >= DayPeriod.ChapToi;
        public bool MonstersCanHunt => spec != null && IsNight && !spec.rules.ghostsHuntByDay && !campaignLost && !curseBroken;
        public bool HeavyRainActive => period == DayPeriod.NuaDem;
        public bool WaterTankDrained => !IsNight;
        public bool CalendarUnlocked => currentDay >= 2;
        public int CalendarBoxesMarked => (spec == null && campaign == null) ? 0 : Mathf.Clamp(currentDay - 1, 0, TotalDays);

        public bool AllActiveChildrenFreed
        {
            get
            {
                if (children == null || children.Count == 0) return false;
                for (int i = 0; i < children.Count; i++)
                    if (children[i] == null || !children[i].IsFreed)
                        return false;
                return true;
            }
        }

        public static StoryLoopState Create(StorySpecAsset specAsset, string difficultyName = "Thường")
        {
            var s = new StoryLoopState();
            s.Bind(specAsset, difficultyName);
            s.ResetNewRun(specAsset, difficultyName);
            return s;
        }

        public static StoryLoopState Create(StoryCampaignConfig campaignConfig, string difficultyName = "Thường")
        {
            var specAsset = campaignConfig != null ? campaignConfig.storySpec : null;
            return Create(specAsset, campaignConfig, difficultyName);
        }

        public static StoryLoopState Create(StorySpecAsset specAsset, StoryCampaignConfig campaignConfig, string difficultyName = "Thường")
        {
            var s = new StoryLoopState();
            s.Bind(specAsset, campaignConfig, difficultyName);
            s.ResetNewRun(specAsset, campaignConfig, difficultyName);
            return s;
        }

        public void Bind(StorySpecAsset specAsset, string difficultyName = "Thường")
        {
            Bind(specAsset, null, difficultyName);
        }

        public void Bind(StoryCampaignConfig campaignConfig, string difficultyName = "Thường")
        {
            var specAsset = campaignConfig != null ? campaignConfig.storySpec : spec;
            Bind(specAsset, campaignConfig, difficultyName);
        }

        public void Bind(StorySpecAsset specAsset, StoryCampaignConfig campaignConfig, string difficultyName = "Thường")
        {
            campaign = campaignConfig;
            spec = specAsset != null ? specAsset : (campaignConfig != null ? campaignConfig.storySpec : null);
            if (spec == null) return;
            ComputePeriodDurations(difficultyName);
        }

        public void ResetNewRun(StorySpecAsset specAsset, string difficultyName = "Thường")
        {
            ResetNewRun(specAsset, null, difficultyName);
        }

        public void ResetNewRun(StoryCampaignConfig campaignConfig, string difficultyName = "Thường")
        {
            var specAsset = campaignConfig != null ? campaignConfig.storySpec : spec;
            ResetNewRun(specAsset, campaignConfig, difficultyName);
        }

        public void ResetNewRun(StorySpecAsset specAsset, StoryCampaignConfig campaignConfig, string difficultyName = "Thường")
        {
            campaign = campaignConfig;
            spec = specAsset != null ? specAsset : (campaignConfig != null ? campaignConfig.storySpec : null);
            currentDay = 1;
            period = DayPeriod.Sang;
            periodElapsedSeconds = 0f;
            isNightmare = difficultyName != null && difficultyName.StartsWith("Ác Mộng", StringComparison.OrdinalIgnoreCase);
            counterUsesRemaining = spec != null ? spec.rules.counterUsesPerNight : 3;
            sleepingSavedThisNight = false;
            curseBroken = false;
            campaignLost = false;
            preparedZonesToday.Clear();
            ownedCounters.Clear();
            collectedIds.Clear();
            children.Clear();
            telemetry.Clear();

            if (spec != null)
            {
                ComputePeriodDurations(difficultyName);
                foreach (var c in spec.children)
                {
                    if (c == null) continue;
                    if (campaign != null && !campaign.IsChildActive(c.key)) continue;
                    children.Add(new ChildProgressEntry { key = c.key, stage = ChildStage.LacLoi });
                }
            }
            else if (campaign != null && campaign.activeChildKeys != null)
            {
                foreach (var key in campaign.activeChildKeys)
                {
                    if (!string.IsNullOrEmpty(key))
                        children.Add(new ChildProgressEntry { key = key, stage = ChildStage.LacLoi });
                }
            }
            EnsureDayTelemetry(1);
        }

        public float CurrentPeriodDurationSeconds => periodDurationsSec[(int)period];
        public float PeriodProgress01 => CurrentPeriodDurationSeconds > 0f
            ? Mathf.Clamp01(periodElapsedSeconds / CurrentPeriodDurationSeconds)
            : 1f;

        /// <summary>Tiến đồng hồ theo thời gian thực (giây). Trả về true nếu vừa sang bình minh ngày mới.</summary>
        public bool Tick(float deltaSeconds)
        {
            if (campaignLost || curseBroken || deltaSeconds <= 0f) return false;

            if (IsNight)
                EnsureDayTelemetry(currentDay).nightElapsedSeconds += deltaSeconds;

            periodElapsedSeconds += deltaSeconds;
            bool dawnReached = false;

            while (periodElapsedSeconds >= CurrentPeriodDurationSeconds && !campaignLost)
            {
                periodElapsedSeconds -= CurrentPeriodDurationSeconds;
                if (period < DayPeriod.GanSang)
                {
                    period = (DayPeriod)((int)period + 1);
                }
                else
                {
                    AdvanceDawn();
                    dawnReached = true;
                }
            }
            return dawnReached;
        }

        /// <summary>Người chơi đánh dấu chuẩn bị một khu trong ban ngày (tối đa dayZoneLimit = 2).</summary>
        public bool TryPrepareZoneToday(string zoneKey)
        {
            if (IsNight || spec == null || string.IsNullOrEmpty(zoneKey)) return false;
            if (preparedZonesToday.Contains(zoneKey)) return true;
            if (preparedZonesToday.Count >= spec.rules.dayZoneLimit) return false;
            preparedZonesToday.Add(zoneKey);
            return true;
        }

        /// <summary>Ngủ trên giường tại Nhà Hale để lưu và chuyển thẳng sang ban đêm (hoặc qua ngày sau khi đêm xong).</summary>
        public bool SleepAtBed()
        {
            if (campaignLost || spec == null) return false;
            sleepingSavedThisNight = true;
            if (!IsNight)
            {
                period = DayPeriod.ChapToi;
                periodElapsedSeconds = 0f;
                return true;
            }
            AdvanceDawn();
            return true;
        }

        /// <summary>Bị quái bắt: chế độ Thường mất +deathCostsGameHours; Ác Mộng bỏ phần đêm còn lại.</summary>
        public void OnPlayerCaught(string monsterKey)
        {
            if (campaignLost || spec == null) return;
            var log = EnsureDayTelemetry(currentDay);
            if (monsterKey == "demon") log.deathsDemon++;
            else log.deathsPeake++;

            if (isNightmare && spec.rules.nightmareDeathSkipsNight)
            {
                AdvanceDawn();
                return;
            }

            if (!IsNight) return;

            float totalNightSec = periodDurationsSec[(int)DayPeriod.ChapToi] +
                                  periodDurationsSec[(int)DayPeriod.NuaDem] +
                                  periodDurationsSec[(int)DayPeriod.GanSang];
            float penaltySec = (spec.rules.deathCostsGameHours / NightTotalGameHours) * totalNightSec;
            Tick(penaltySec);
        }

        public void RecordStuckEvent()
        {
            EnsureDayTelemetry(currentDay).stuckCount++;
        }

        public ChildProgressEntry GetChildProgress(string childKey)
        {
            for (int i = 0; i < children.Count; i++)
                if (children[i].key == childKey)
                    return children[i];
            return null;
        }

        public bool IsChildFreed(string childKey) => GetChildProgress(childKey)?.IsFreed ?? false;

        /// <summary>Ngày đầu tiên đốm sáng của em xuất hiện vào ban đêm (đọc từ StoryCampaignConfig, không hardcode).</summary>
        public int GetChildUnlockDay(string childKey)
        {
            if (string.IsNullOrEmpty(childKey)) return 1;
            if (campaign != null) return campaign.GetChildUnlockDay(childKey);
            if (spec != null && spec.children != null)
            {
                for (int i = 0; i < spec.children.Count; i++)
                    if (spec.children[i] != null && string.Equals(spec.children[i].key, childKey, StringComparison.OrdinalIgnoreCase))
                        return i + 1;
            }
            return 1;
        }

        /// <summary>
        /// Đốm sáng của em có hiện trong đêm nay không:
        /// phải đang ban đêm, chiến dịch chưa kết thúc, em đang bật, chưa giải thoát, và currentDay >= ngày mở của em.
        /// </summary>
        public bool IsChildAvailableTonight(string childKey)
        {
            if (!IsNight || campaignLost || curseBroken) return false;
            var prog = GetChildProgress(childKey);
            if (prog == null || prog.IsFreed) return false;
            return currentDay >= GetChildUnlockDay(childKey);
        }

        public float GetCalmDurationSeconds(string childKey)
        {
            if (campaign != null) return campaign.GetCalmDurationSeconds(childKey);
            if (spec != null && !string.IsNullOrEmpty(childKey))
                return StoryCampaignConfig.ExtractCalmDurationSeconds(spec.GetChild(childKey), StoryCampaignConfig.DefaultCalmDurationSeconds);
            return StoryCampaignConfig.DefaultCalmDurationSeconds;
        }

        public bool HasCounter(string childKey)
        {
            if (string.IsNullOrEmpty(childKey) || ownedCounters == null) return false;
            for (int i = 0; i < ownedCounters.Count; i++)
                if (string.Equals(ownedCounters[i], childKey, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        public bool AddCounter(string childKey)
        {
            if (string.IsNullOrEmpty(childKey)) return false;
            if (!HasCounter(childKey)) ownedCounters.Add(childKey);
            return true;
        }

        public bool RemoveCounter(string childKey)
        {
            if (string.IsNullOrEmpty(childKey) || ownedCounters == null) return false;
            for (int i = ownedCounters.Count - 1; i >= 0; i--)
            {
                if (string.Equals(ownedCounters[i], childKey, StringComparison.OrdinalIgnoreCase))
                {
                    ownedCounters.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public bool HasCollected(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || collectedIds == null) return false;
            for (int i = 0; i < collectedIds.Count; i++)
                if (string.Equals(collectedIds[i], itemId, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        public bool MarkCollected(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            if (HasCollected(itemId)) return false;
            collectedIds.Add(itemId);
            return true;
        }

        public bool CanCollectRelicNow(string childKey)
        {
            if (spec == null) return false;
            var def = spec.GetChild(childKey);
            if (def == null) return false;
            if (def.relic.when == "day") return !IsNight;
            return true;
        }

        public bool TryReadClue(string childKey, int clueIndex)
        {
            if (spec == null) return false;
            var def = spec.GetChild(childKey);
            var prog = GetChildProgress(childKey);
            if (def == null || prog == null || clueIndex < 0 || clueIndex >= def.clues.Count) return false;
            if (def.clues[clueIndex].nightOnly && !IsNight) return false;
            if (!prog.readClues.Contains(clueIndex)) prog.readClues.Add(clueIndex);
            return true;
        }

        /// <summary>Ghi nhận người chơi đã biết tên thật của em mà KHÔNG tự nâng stage lên Nhận ra.</summary>
        public bool TryLearnRealName(string childKey)
        {
            var prog = GetChildProgress(childKey);
            if (prog == null) return false;
            prog.knowsRealName = true;
            return true;
        }

        /// <summary>Gọi tên thật của em ở đốm sáng vào ban đêm để nâng từ Lạc lối lên Nhận ra.</summary>
        public bool TryCallChildName(string childKey)
        {
            if (!IsNight) return false;
            var prog = GetChildProgress(childKey);
            if (prog == null || !prog.knowsRealName || prog.stage != ChildStage.LacLoi) return false;
            prog.stage = ChildStage.NhanRa;
            return true;
        }

        public bool TryDiscoverName(string childKey)
        {
            var prog = GetChildProgress(childKey);
            if (prog == null) return false;
            prog.knowsRealName = true;
            if (prog.stage < ChildStage.NhanRa) prog.stage = ChildStage.NhanRa;
            return true;
        }

        public bool TryUseCounterOnChild(string childKey, float nowTimeSec, bool requireOwnedCounter = false)
        {
            if (!IsNight || counterUsesRemaining <= 0) return false;
            if (requireOwnedCounter && !HasCounter(childKey)) return false;
            var prog = GetChildProgress(childKey);
            if (prog == null || prog.stage < ChildStage.NhanRa) return false;
            counterUsesRemaining--;
            prog.counterCalmUntil = nowTimeSec + GetCalmDurationSeconds(childKey);
            return true;
        }

        public bool TryDeliverRelic(string childKey, float nowTimeSec)
        {
            if (!IsNight) return false;
            var prog = GetChildProgress(childKey);
            if (prog == null || !prog.hasRelic || prog.stage < ChildStage.NhanRa) return false;
            if (prog.counterCalmUntil <= 0f || nowTimeSec > prog.counterCalmUntil) return false;
            prog.stage = ChildStage.CamOn;
            return true;
        }

        public bool TryCompleteWish(string childKey)
        {
            if (campaignLost || spec == null) return false;
            var prog = GetChildProgress(childKey);
            if (prog == null || !prog.hasWishItem || prog.stage < ChildStage.CamOn) return false;

            if (RequireNextChildForWish)
            {
                int idx = spec.children.FindIndex(c => c.key == childKey);
                if (idx < 0) return false;
                var receiverDef = spec.children[(idx + 1) % spec.children.Count];
                var receiverProg = GetChildProgress(receiverDef.key);
                if (receiverProg == null || receiverProg.stage < ChildStage.CamOn) return false;

                prog.wishDelivered = true;
                if (prog.stage < ChildStage.XinNguyenVong) prog.stage = ChildStage.XinNguyenVong;
                return true;
            }

            prog.wishDelivered = true;
            prog.stage = ChildStage.SanSangSieuThoat;
            EvaluateCurseBroken();
            return true;
        }

        /// <summary>Đưa em từ giai đoạn 4 (Xin nguyện vọng) lên giai đoạn 5 (Sẵn sàng siêu thoát / giải thoát).</summary>
        public bool TryFreeChild(string childKey)
        {
            if (campaignLost) return false;
            var prog = GetChildProgress(childKey);
            if (prog == null || !prog.wishDelivered || prog.stage < ChildStage.XinNguyenVong) return false;
            prog.stage = ChildStage.SanSangSieuThoat;
            EvaluateCurseBroken();
            return true;
        }

        /// <summary>Tự đặt curseBroken = true khi mọi em đang bật đều đã giải thoát (trước khi thua).</summary>
        public bool EvaluateCurseBroken()
        {
            if (campaignLost) return false;
            if (AllActiveChildrenFreed)
            {
                curseBroken = true;
                return true;
            }
            return curseBroken;
        }

        private void AdvanceDawn()
        {
            int maxDays = TotalDays;
            if (currentDay >= maxDays)
            {
                EvaluateCurseBroken();
                if (!curseBroken) campaignLost = true;
                currentDay = maxDays + 1;
                period = DayPeriod.Sang;
                periodElapsedSeconds = 0f;
                return;
            }

            currentDay++;
            period = DayPeriod.Sang;
            periodElapsedSeconds = 0f;
            sleepingSavedThisNight = false;
            preparedZonesToday.Clear();
            if (spec != null && spec.rules.counterRechargesAtDawn)
                counterUsesRemaining = spec.rules.counterUsesPerNight;
            EnsureDayTelemetry(currentDay);
        }

        private void ComputePeriodDurations(string difficultyName)
        {
            // Các trường cấu hình private không đi theo JSON của bản lưu hoặc gói tin.
            if (periodDurationsSec == null)
                periodDurationsSec = new[] { 360f, 60f, 420f, 540f, 420f };
            float baseDayMin = 7f;
            float baseNightMin = 23f;
            var normal = spec.difficulty.Find(d => d.name == "Thường");
            if (normal != null)
            {
                baseDayMin = Mathf.Max(1f, normal.dayMinutes);
                baseNightMin = Mathf.Max(1f, normal.nightMinutes);
            }

            var diff = spec.difficulty.Find(d => d.name.StartsWith(difficultyName ?? "Thường", StringComparison.OrdinalIgnoreCase)) ?? normal;
            float dayScale = diff != null ? diff.dayMinutes / baseDayMin : 1f;
            float nightScale = diff != null ? diff.nightMinutes / baseNightMin : 1f;

            for (int i = 0; i < 5 && i < spec.dayTimeline.Count; i++)
            {
                float mins = spec.dayTimeline[i].hours;
                float scale = i < 2 ? dayScale : nightScale;
                periodDurationsSec[i] = Mathf.Max(1f, mins * scale * 60f);
            }
        }

        private SessionTelemetryEntry EnsureDayTelemetry(int day)
        {
            for (int i = 0; i < telemetry.Count; i++)
                if (telemetry[i].day == day)
                    return telemetry[i];
            var entry = new SessionTelemetryEntry { day = day };
            telemetry.Add(entry);
            return entry;
        }
    }
}

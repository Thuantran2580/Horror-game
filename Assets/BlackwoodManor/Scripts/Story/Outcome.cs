using System;
using System.Collections.Generic;

namespace Blackwood.Story
{
    /// <summary>Trạng thái kết thúc của một lượt chơi.</summary>
    public enum GameOutcome
    {
        Ongoing = 0,
        VictorySieuThoat = 1,
        DefeatExpired = 2,
    }

    /// <summary>
    /// Đánh giá kết thúc thắng / thua dựa trên BuildConfig, GameClock và tiến trình các em đang bật:
    /// - Thắng (Siêu Thoát): mọi em trong ActiveChildren đã giải thoát trước bình minh sau đêm cuối.
    /// - Thua (Hết hạn): chạm bình minh sau đêm cuối (HasPassedFinalDawn) mà vẫn còn em chưa giải thoát.
    /// </summary>
    public static class Outcome
    {
        public static GameOutcome Evaluate(
            BuildConfig config,
            GameClock clock,
            IEnumerable<ChildRelease> children)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (clock == null) throw new ArgumentNullException(nameof(clock));
            if (children == null) throw new ArgumentNullException(nameof(children));

            var map = new Dictionary<string, ChildRelease>(StringComparer.OrdinalIgnoreCase);
            foreach (var child in children)
            {
                if (child != null && !string.IsNullOrEmpty(child.ChildKey))
                    map[child.ChildKey] = child;
            }

            bool allActiveReleased = true;
            for (int i = 0; i < config.ActiveChildren.Count; i++)
            {
                string key = config.ActiveChildren[i];
                if (!map.TryGetValue(key, out var release) || !release.IsReleased)
                {
                    allActiveReleased = false;
                    break;
                }
            }

            if (clock.HasPassedFinalDawn)
                return GameOutcome.DefeatExpired;

            return allActiveReleased
                ? GameOutcome.VictorySieuThoat
                : GameOutcome.Ongoing;
        }
    }
}

using System;

namespace Blackwood.Story
{
    /// <summary>
    /// Quản lý số lượt dùng vật gọi hồn trong mỗi đêm (mặc định 3 lượt) và tự nạp lại lúc bình minh.
    /// </summary>
    [Serializable]
    public class CounterUses
    {
        public int MaxPerNight { get; }
        public bool RechargesAtDawn { get; }
        public int Remaining { get; private set; }

        public bool HasRemaining => Remaining > 0;

        public CounterUses(BuildConfig config)
            : this(
                config != null ? config.CounterUsesPerNight : 3,
                config != null ? config.CounterRechargesAtDawn : true)
        {
        }

        public CounterUses(int maxPerNight = 3, bool rechargesAtDawn = true)
        {
            if (maxPerNight < 0)
                throw new ArgumentOutOfRangeException(nameof(maxPerNight), "Số lượt tối đa phải >= 0.");
            MaxPerNight = maxPerNight;
            RechargesAtDawn = rechargesAtDawn;
            Remaining = maxPerNight;
        }

        /// <summary>Tiêu thụ 1 lượt dùng vật gọi hồn. Trả về false nếu đã hết lượt trong đêm.</summary>
        public bool TryConsume()
        {
            if (Remaining <= 0) return false;
            Remaining--;
            return true;
        }

        /// <summary>Gọi khi sang bình minh: nạp lại đủ số lượt nếu cấu hình cho phép.</summary>
        public void OnDawn()
        {
            if (RechargesAtDawn)
                Remaining = MaxPerNight;
        }
    }
}

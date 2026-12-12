using System;

namespace Blackwood.Story
{
    /// <summary>
    /// Sự kiện tĩnh của chiến dịch cốt truyện (bản B / v11).
    /// R7 phát <see cref="CampaignEnded"/> đúng một lần khi thắng hoặc thua; R8 nối màn kết thúc vào đây.
    /// </summary>
    public static class StoryEvents
    {
        /// <summary>Phát khi chiến dịch kết thúc: true = phá lời nguyền (curseBroken), false = hết hạn (campaignLost).</summary>
        public static event Action<bool> CampaignEnded;

        public static void RaiseCampaignEnded(bool won) => CampaignEnded?.Invoke(won);
    }
}

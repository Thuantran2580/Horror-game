namespace Blackwood.AI.RL
{
    public enum EpisodeEndReason
    {
        None = 0,
        Caught = 1,
        BotSafeInHale = 2,
        Timeout = 3
    }

    public struct PeakeRewardConfig
    {
        public float catchReward;
        public float stepPenalty;
        public float blindedPenalty;
        public float newNoiseVisitedReward;
        public float maxEpisodeSeconds;
        public float haleSafeTimeoutSeconds;

        public static PeakeRewardConfig Default => new PeakeRewardConfig
        {
            catchReward = 1.0f,
            stepPenalty = -0.0005f,
            blindedPenalty = -0.2f,
            newNoiseVisitedReward = 0.02f,
            maxEpisodeSeconds = 180f,
            haleSafeTimeoutSeconds = 20f
        };
    }

    /// <summary>
    /// Hàm tính phần thưởng và điều kiện kết thúc tập thuần C# cho Bà Peake RL (test được bằng EditMode).
    /// </summary>
    public static class PeakeReward
    {
        public static float ComputeStepReward(
            in PeakeRewardConfig cfg,
            bool caughtBot,
            bool blindedThisStep,
            bool reachedNewNoiseThisStep)
        {
            float r = cfg.stepPenalty;
            if (caughtBot) r += cfg.catchReward;
            if (blindedThisStep) r += cfg.blindedPenalty;
            if (reachedNewNoiseThisStep) r += cfg.newNoiseVisitedReward;
            return r;
        }

        public static EpisodeEndReason CheckEpisodeEnd(
            in PeakeRewardConfig cfg,
            bool caughtBot,
            float elapsedSeconds,
            float botInHaleSeconds)
        {
            if (caughtBot) return EpisodeEndReason.Caught;
            if (botInHaleSeconds >= cfg.haleSafeTimeoutSeconds) return EpisodeEndReason.BotSafeInHale;
            if (elapsedSeconds >= cfg.maxEpisodeSeconds) return EpisodeEndReason.Timeout;
            return EpisodeEndReason.None;
        }
    }
}

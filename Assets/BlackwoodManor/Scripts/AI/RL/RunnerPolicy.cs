using System;

namespace Blackwood.AI.RL
{
    public enum RunnerPersonality
    {
        Explorer = 0,
        Hider = 1,
        Sprinter = 2,
        Flashlighter = 3
    }

    public enum RunnerIntent
    {
        Explore = 0,
        Hide = 1,
        SprintToHale = 2,
        ShineFlashlight = 3,
        Flee = 4
    }

    public struct RunnerPolicyParams
    {
        public RunnerPersonality personality;
        /// <summary>Độ liều 0..1 (cao = ít sợ, chịu đứng gần hơn trước khi chạy/trốn).</summary>
        public float boldness;
        /// <summary>Tầm nghe tiếng chìa khóa/bước chân Bà Peake (m).</summary>
        public float hearingRange;
        /// <summary>Tầm rọi đèn pin làm chói (m).</summary>
        public float flashlightRange;
    }

    public struct RunnerObservation
    {
        public float distanceToPeake;
        public bool seesPeake;
        public bool peakeStunned;
        public bool peakeLightImmune;
        public bool isHiding;
        public bool canHideNow;
        public bool hasHidingSpot;
        public int nearestHidingSpotIndex;
        public float nearestHidingSpotDistance;
        public bool inHaleSafeZone;
        public bool hasReachedExploreGoal;
        public int currentWaypointIndex;
        public int farthestWaypointIndex;
        public int nextExploreWaypointIndex;
    }

    public struct RunnerDecision
    {
        public RunnerIntent intent;
        public bool wantsRun;
        public bool shiningFlashlight;
        public int targetWaypointIndex;
        public int targetHidingSpotIndex;
    }

    /// <summary>
    /// Logic chọn hành động thuần C# cho bot người chơi theo 4 tính cách (không phụ thuộc MonoBehaviour, test được bằng EditMode).
    /// </summary>
    public static class RunnerPolicy
    {
        public static RunnerDecision Decide(in RunnerPolicyParams p, in RunnerObservation obs)
        {
            float boldness = Clamp01(p.boldness);
            float effectiveHear = Math.Max(2f, p.hearingRange * (1.15f - 0.35f * boldness));
            bool sensesPeake = obs.seesPeake || obs.distanceToPeake <= effectiveHear;
            bool immediateDanger = obs.seesPeake || obs.distanceToPeake <= Math.Max(4.5f, effectiveHear * 0.65f);

            int exploreTarget = obs.hasReachedExploreGoal || obs.currentWaypointIndex < 0
                ? obs.nextExploreWaypointIndex
                : obs.currentWaypointIndex;

            // Nếu đang trốn trong chỗ trốn: tiếp tục ở yên cho tới khi hết giờ hoặc Bà Peake đi xa
            if (obs.isHiding)
            {
                return new RunnerDecision
                {
                    intent = RunnerIntent.Hide,
                    wantsRun = false,
                    shiningFlashlight = false,
                    targetWaypointIndex = exploreTarget,
                    targetHidingSpotIndex = obs.nearestHidingSpotIndex
                };
            }

            switch (p.personality)
            {
                case RunnerPersonality.Hider:
                    if (sensesPeake && !obs.peakeStunned && obs.canHideNow && obs.hasHidingSpot)
                    {
                        return new RunnerDecision
                        {
                            intent = RunnerIntent.Hide,
                            wantsRun = obs.distanceToPeake > 4.5f,
                            shiningFlashlight = false,
                            targetWaypointIndex = exploreTarget,
                            targetHidingSpotIndex = obs.nearestHidingSpotIndex
                        };
                    }
                    if (immediateDanger && !obs.peakeStunned)
                    {
                        return new RunnerDecision
                        {
                            intent = RunnerIntent.Flee,
                            wantsRun = true,
                            shiningFlashlight = false,
                            targetWaypointIndex = obs.farthestWaypointIndex,
                            targetHidingSpotIndex = -1
                        };
                    }
                    return new RunnerDecision
                    {
                        intent = RunnerIntent.Explore,
                        wantsRun = false,
                        shiningFlashlight = false,
                        targetWaypointIndex = exploreTarget,
                        targetHidingSpotIndex = -1
                    };

                case RunnerPersonality.Sprinter:
                    if (obs.inHaleSafeZone)
                    {
                        return new RunnerDecision
                        {
                            intent = RunnerIntent.SprintToHale,
                            wantsRun = false,
                            shiningFlashlight = false,
                            targetWaypointIndex = exploreTarget,
                            targetHidingSpotIndex = -1
                        };
                    }
                    if (sensesPeake && !obs.peakeStunned)
                    {
                        return new RunnerDecision
                        {
                            intent = RunnerIntent.SprintToHale,
                            wantsRun = true,
                            shiningFlashlight = false,
                            targetWaypointIndex = obs.farthestWaypointIndex,
                            targetHidingSpotIndex = -1
                        };
                    }
                    return new RunnerDecision
                    {
                        intent = RunnerIntent.Explore,
                        wantsRun = boldness > 0.65f,
                        shiningFlashlight = false,
                        targetWaypointIndex = exploreTarget,
                        targetHidingSpotIndex = -1
                    };

                case RunnerPersonality.Flashlighter:
                    if (obs.seesPeake && !obs.peakeStunned && !obs.peakeLightImmune && obs.distanceToPeake <= p.flashlightRange)
                    {
                        // Đứng rọi đèn thẳng vào mặt Bà Peake; nếu quá sát (< 2.5m) thì vừa lùi vừa rọi
                        return new RunnerDecision
                        {
                            intent = RunnerIntent.ShineFlashlight,
                            wantsRun = obs.distanceToPeake < 2.6f,
                            shiningFlashlight = true,
                            targetWaypointIndex = obs.farthestWaypointIndex,
                            targetHidingSpotIndex = -1
                        };
                    }
                    if (immediateDanger && !obs.peakeStunned)
                    {
                        return new RunnerDecision
                        {
                            intent = RunnerIntent.Flee,
                            wantsRun = true,
                            shiningFlashlight = false,
                            targetWaypointIndex = obs.farthestWaypointIndex,
                            targetHidingSpotIndex = -1
                        };
                    }
                    return new RunnerDecision
                    {
                        intent = RunnerIntent.Explore,
                        wantsRun = false,
                        shiningFlashlight = false,
                        targetWaypointIndex = exploreTarget,
                        targetHidingSpotIndex = -1
                    };

                case RunnerPersonality.Explorer:
                default:
                    if (immediateDanger && !obs.peakeStunned && obs.distanceToPeake < Math.Max(4.0f, effectiveHear * (0.9f - 0.35f * boldness)))
                    {
                        return new RunnerDecision
                        {
                            intent = RunnerIntent.Flee,
                            wantsRun = true,
                            shiningFlashlight = false,
                            targetWaypointIndex = obs.farthestWaypointIndex,
                            targetHidingSpotIndex = -1
                        };
                    }
                    return new RunnerDecision
                    {
                        intent = RunnerIntent.Explore,
                        wantsRun = boldness > 0.7f,
                        shiningFlashlight = false,
                        targetWaypointIndex = exploreTarget,
                        targetHidingSpotIndex = -1
                    };
            }
        }

        /// <summary>Chọn tính cách ngẫu nhiên theo giai đoạn curriculum (0 = chỉ Explorer, 1 = đủ 4, 2 = Flashlighter nhiều hơn).</summary>
        public static RunnerPersonality SamplePersonality(int curriculumStage, double random01, float flashlighterProbOverride = -1f)
        {
            double u = Math.Max(0.0, Math.Min(0.999999, random01));
            if (curriculumStage <= 0)
                return RunnerPersonality.Explorer;

            float fProb = flashlighterProbOverride >= 0f
                ? Clamp01(flashlighterProbOverride)
                : (curriculumStage >= 2 ? 0.45f : 0.25f);

            if (u < fProb) return RunnerPersonality.Flashlighter;
            double rem = (u - fProb) / Math.Max(1e-6, 1.0 - fProb);
            if (rem < 1.0 / 3.0) return RunnerPersonality.Explorer;
            if (rem < 2.0 / 3.0) return RunnerPersonality.Hider;
            return RunnerPersonality.Sprinter;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}

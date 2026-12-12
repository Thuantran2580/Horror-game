using System.Reflection;
using Blackwood.AI;
using Blackwood.AI.RL;
using NUnit.Framework;
using UnityEngine;

namespace Blackwood.Tests
{
    public class PeakeRLTests
    {
        [TestCase(1f, false, true)]
        [TestCase(1000f, false, false)]
        [TestCase(1f, true, false)]
        public void RunnerBot_RecordsVisibilityBeforeEnteringHide(float distance, bool stunned, bool seen)
        {
            var peakeObject = new GameObject("Peake");
            var botObject = new GameObject("Runner");
            var housekeeperConfig = ScriptableObject.CreateInstance<HousekeeperConfig>();
            try
            {
                peakeObject.SetActive(false);
                botObject.SetActive(false);
                peakeObject.transform.position = Vector3.one * 10000f;
                botObject.transform.position = peakeObject.transform.position + Vector3.forward * distance;

                var peake = peakeObject.AddComponent<PeakeAgent>();
                var bot = botObject.AddComponent<RunnerBot>();
                const BindingFlags privateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
                typeof(PeakeAgent).GetField("hkConfig", privateInstance).SetValue(peake, housekeeperConfig);
                peake.Bind(null, bot);
                bot.Bind(null, peake);
                typeof(PeakeAgent).GetField("stunLeft", privateInstance).SetValue(peake, stunned ? 1f : 0f);
                Assert.That(peake.CanSeeBotNow(), Is.EqualTo(seen || stunned));

                typeof(RunnerBot).GetMethod("RecordHideEntry", privateInstance).Invoke(bot, new object[] { 2 });

                Assert.That(bot.IsHiding, Is.True);
                Assert.That(bot.ActiveHidingSpotIndex, Is.EqualTo(2));
                Assert.That(bot.SeenEnteringHide, Is.EqualTo(seen));
                Assert.That(peake.CanSeeBotNow(), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(botObject);
                Object.DestroyImmediate(peakeObject);
                Object.DestroyImmediate(housekeeperConfig);
            }
        }

        [TestCase(false, 2f, 10f, false)]
        [TestCase(false, 2.01f, 10f, true)]
        [TestCase(false, 0.02f, 180f, true)]
        [TestCase(true, 0f, 10f, false)]
        public void PeakeAgent_EndsOffNavMeshEpisodeAtLossOrEpisodeLimit(
            bool onNavMesh, float offNavMeshSeconds, float elapsedSeconds, bool expected)
        {
            Assert.That(PeakeAgent.ShouldEndOffNavMeshEpisode(onNavMesh, offNavMeshSeconds, elapsedSeconds, 180f),
                Is.EqualTo(expected));
        }

        // =====================================================================
        // 1. RunnerPolicy — chọn hành động theo 4 tính cách
        // =====================================================================
        [Test]
        public void RunnerPolicy_Hider_HidesWhenPeakeNearbyAndSpotAvailable()
        {
            var p = new RunnerPolicyParams
            {
                personality = RunnerPersonality.Hider,
                boldness = 0.5f,
                hearingRange = 14f,
                flashlightRange = 8.5f
            };
            var obs = new RunnerObservation
            {
                distanceToPeake = 9f,
                seesPeake = false,
                peakeStunned = false,
                canHideNow = true,
                hasHidingSpot = true,
                nearestHidingSpotIndex = 2,
                nearestHidingSpotDistance = 4f,
                farthestWaypointIndex = 10,
                nextExploreWaypointIndex = 3
            };

            var dec = RunnerPolicy.Decide(in p, in obs);
            Assert.AreEqual(RunnerIntent.Hide, dec.intent);
            Assert.AreEqual(2, dec.targetHidingSpotIndex);
            Assert.IsFalse(dec.shiningFlashlight);
        }

        [Test]
        public void RunnerPolicy_Sprinter_SprintsToHaleWhenSensingPeake()
        {
            var p = new RunnerPolicyParams
            {
                personality = RunnerPersonality.Sprinter,
                boldness = 0.4f,
                hearingRange = 12f,
                flashlightRange = 8.5f
            };
            var obs = new RunnerObservation
            {
                distanceToPeake = 8f,
                seesPeake = true,
                peakeStunned = false,
                inHaleSafeZone = false,
                farthestWaypointIndex = 7,
                nextExploreWaypointIndex = 1
            };

            var dec = RunnerPolicy.Decide(in p, in obs);
            Assert.AreEqual(RunnerIntent.SprintToHale, dec.intent);
            Assert.IsTrue(dec.wantsRun);
        }

        [Test]
        public void RunnerPolicy_Flashlighter_ShinesWhenInRangeAndNotImmune_FleesWhenImmune()
        {
            var p = new RunnerPolicyParams
            {
                personality = RunnerPersonality.Flashlighter,
                boldness = 0.6f,
                hearingRange = 12f,
                flashlightRange = 8.5f
            };
            var obsLit = new RunnerObservation
            {
                distanceToPeake = 6.0f,
                seesPeake = true,
                peakeStunned = false,
                peakeLightImmune = false,
                farthestWaypointIndex = 9
            };
            var decLit = RunnerPolicy.Decide(in p, in obsLit);
            Assert.AreEqual(RunnerIntent.ShineFlashlight, decLit.intent);
            Assert.IsTrue(decLit.shiningFlashlight);

            var obsImmune = obsLit;
            obsImmune.peakeLightImmune = true;
            var decImmune = RunnerPolicy.Decide(in p, in obsImmune);
            Assert.AreEqual(RunnerIntent.Flee, decImmune.intent);
            Assert.IsFalse(decImmune.shiningFlashlight);
            Assert.IsTrue(decImmune.wantsRun);
        }

        [Test]
        public void RunnerPolicy_Explorer_ExploresFarAndCurriculumStage0AlwaysExplorer()
        {
            var p = new RunnerPolicyParams
            {
                personality = RunnerPersonality.Explorer,
                boldness = 0.5f,
                hearingRange = 10f,
                flashlightRange = 8.5f
            };
            var obsSafe = new RunnerObservation
            {
                distanceToPeake = 20f,
                seesPeake = false,
                hasReachedExploreGoal = true,
                currentWaypointIndex = 1,
                nextExploreWaypointIndex = 5,
                farthestWaypointIndex = 12
            };
            var dec = RunnerPolicy.Decide(in p, in obsSafe);
            Assert.AreEqual(RunnerIntent.Explore, dec.intent);
            Assert.AreEqual(5, dec.targetWaypointIndex);

            Assert.AreEqual(RunnerPersonality.Explorer, RunnerPolicy.SamplePersonality(0, 0.99));
            Assert.AreEqual(RunnerPersonality.Flashlighter, RunnerPolicy.SamplePersonality(2, 0.40));
        }

        // =====================================================================
        // 2. PeakeReward — hàm thưởng & điều kiện kết thúc tập
        // =====================================================================
        [Test]
        public void PeakeReward_ComputesAllTermsAndEndReasonsCorrectly()
        {
            var cfg = PeakeRewardConfig.Default;

            Assert.AreEqual(-0.0005f, PeakeReward.ComputeStepReward(in cfg, false, false, false), 1e-6f);
            Assert.AreEqual(0.9995f, PeakeReward.ComputeStepReward(in cfg, true, false, false), 1e-6f);
            Assert.AreEqual(-0.2005f, PeakeReward.ComputeStepReward(in cfg, false, true, false), 1e-6f);
            Assert.AreEqual(0.0195f, PeakeReward.ComputeStepReward(in cfg, false, false, true), 1e-6f);

            Assert.AreEqual(EpisodeEndReason.None, PeakeReward.CheckEpisodeEnd(in cfg, false, 100f, 5f));
            Assert.AreEqual(EpisodeEndReason.Caught, PeakeReward.CheckEpisodeEnd(in cfg, true, 100f, 5f));
            Assert.AreEqual(EpisodeEndReason.BotSafeInHale, PeakeReward.CheckEpisodeEnd(in cfg, false, 100f, 20f));
            Assert.AreEqual(EpisodeEndReason.Timeout, PeakeReward.CheckEpisodeEnd(in cfg, false, 180f, 0f));
        }

        // =====================================================================
        // 3. PeakeObservationEncoder — chuẩn hoá [-1, 1] và action mask
        // =====================================================================
        [Test]
        public void PeakeObservationEncoder_ClampsAllValuesToMinusOneOneAndMasksActions()
        {
            var recency = new float[PeakeObservationEncoder.MaxWaypoints];
            recency[0] = 1.5f;  // cố tình vượt 1 để kiểm tra kẹp
            recency[1] = -0.3f;
            recency[2] = 0.5f;

            var input = new PeakeObservationInput
            {
                arenaMin = new Vector3(58f, 8f, -76f),
                arenaMax = new Vector3(116f, 23f, 32f),
                peakePos = new Vector3(87f, 15.5f, -22f),
                peakeForward = new Vector3(1f, 0f, 0f),
                seesBot = true,
                botPos = new Vector3(95f, 15.5f, -10f),
                hasLastSeen = true,
                lastSeenPos = new Vector3(95f, 15.5f, -10f),
                timeSinceLastSeen = 3f,
                lastSeenDecaySeconds = 30f,
                hasRecentNoise = true,
                lastNoisePos = new Vector3(75f, 11f, 20f),
                lastNoiseRadius = 8.5f,
                maxNoiseRadius = 15f,
                timeSinceNoise = 2f,
                noiseDecaySeconds = 15f,
                lightExposure01 = 0.75f,
                lightImmune = false,
                isStunned = false,
                waypointRecency = recency
            };

            var buf = new float[PeakeObservationEncoder.TotalObservationSize];
            PeakeObservationEncoder.Encode(in input, buf);

            for (int i = 0; i < buf.Length; i++)
            {
                Assert.GreaterOrEqual(buf[i], -1f, $"obs[{i}] < -1");
                Assert.LessOrEqual(buf[i], 1f, $"obs[{i}] > 1");
            }
            Assert.AreEqual(1f, buf[5], 1e-5f, "seesBot flag must be +1");
            Assert.AreEqual(1f, buf[PeakeObservationEncoder.BaseObservationSize + 0], 1e-5f);
            Assert.AreEqual(0f, buf[PeakeObservationEncoder.BaseObservationSize + 1], 1e-5f);
            Assert.AreEqual(0.5f, buf[PeakeObservationEncoder.BaseObservationSize + 2], 1e-5f);

            // Khi không thấy bot: vị trí tương đối = 0 và ActionChaseBot bị khóa trong mask
            input.seesBot = false;
            PeakeObservationEncoder.Encode(in input, buf);
            Assert.AreEqual(-1f, buf[5], 1e-5f);
            Assert.AreEqual(0f, buf[6], 1e-5f);
            Assert.AreEqual(0f, buf[7], 1e-5f);
            Assert.AreEqual(0f, buf[8], 1e-5f);

            var floors = new int[32];
            for (int i = 14; i < 32; i++) floors[i] = 1;
            var mask = new bool[PeakeObservationEncoder.TotalDiscreteActions];

            PeakeObservationEncoder.ComputeActionMask(
                waypointCount: 30,
                waypointFloors: floors,
                groundFloorOnly: true,
                hasLastSeen: true,
                hasRecentNoise: false,
                seesBot: false,
                allowedOut: mask);

            Assert.IsTrue(mask[0], "GF waypoint 0 should be allowed");
            Assert.IsTrue(mask[13], "GF waypoint 13 should be allowed");
            Assert.IsFalse(mask[14], "F2 waypoint 14 must be masked in stage 0");
            Assert.IsFalse(mask[30], "Waypoint >= count must be masked");
            Assert.IsTrue(mask[PeakeObservationEncoder.ActionGoLastSeen], "ActionGoLastSeen should be allowed when hasLastSeen");
            Assert.IsFalse(mask[PeakeObservationEncoder.ActionGoNoise], "ActionGoNoise must be masked when !hasRecentNoise");
            Assert.IsFalse(mask[PeakeObservationEncoder.ActionChaseBot], "ActionChaseBot must be masked when !seesBot");
        }
    }
}

using System;
using System.Collections.Generic;
using Blackwood.Story;
using NUnit.Framework;

namespace Blackwood.Tests
{
    /// <summary>
    /// Bộ 12 EditMode test chép từ L1 (Tools/StoryLogic.Tests/StoryLogicTests.cs)
    /// để kiểm chứng trực tiếp BuildConfig, GameClock, CounterUses, ChildRelease, Outcome trong Unity.
    /// </summary>
    [TestFixture]
    public class StoryLogicTests
    {
        // ============================================================
        // 1. BuildConfig & RULES (story_data_v11.json)
        // ============================================================

        [Test]
        public void BuildConfig_RoadmapB_HasExpectedDaysChildrenAndRules()
        {
            var cfg = BuildConfig.CreateRoadmapB();

            Assert.AreEqual(2, cfg.TotalDays);
            CollectionAssert.AreEqual(new[] { "ollie", "toby" }, cfg.ActiveChildren);
            CollectionAssert.AreEqual(new[] { "peake" }, cfg.ActiveMonsters);
            Assert.AreEqual(3, cfg.CounterUsesPerNight);
            Assert.IsTrue(cfg.CounterRechargesAtDawn);
            Assert.AreEqual(2, cfg.DeathCostsGameHours);
            Assert.IsFalse(cfg.DeathSkipsRestOfNight);
            Assert.IsFalse(cfg.GhostsHuntByDay);
            Assert.IsFalse(cfg.MonstersEnterHale);

            Assert.IsFalse(cfg.CanMonstersHunt(DayPeriod.Sang));
            Assert.IsFalse(cfg.CanMonstersHunt(DayPeriod.HoangHon));
            Assert.IsTrue(cfg.CanMonstersHunt(DayPeriod.ChapToi));
            Assert.IsTrue(cfg.CanMonstersHunt(DayPeriod.NuaDem));
            Assert.IsTrue(cfg.CanMonstersHunt(DayPeriod.GanSang));

            Assert.IsFalse(cfg.CanMonsterEnterZone("hale"));
            Assert.IsTrue(cfg.CanMonsterEnterZone("tret"));
            Assert.IsTrue(cfg.CanMonsterEnterZone("ham"));
        }

        [Test]
        public void BuildConfig_FromRules_CopiesStoryRulesDefValues()
        {
            var rules = new StoryRulesDef
            {
                counterUsesPerNight = 4,
                counterRechargesAtDawn = true,
                deathCostsGameHours = 2,
                deathSkipsRestOfNight = false,
                nightmareDeathSkipsNight = true,
                ghostsHuntByDay = false,
                monstersEnterHale = false,
                dayZoneLimit = 2
            };

            var cfg = BuildConfig.FromRules(3, new[] { "ollie", "toby" }, rules);

            Assert.AreEqual(3, cfg.TotalDays);
            Assert.AreEqual(4, cfg.CounterUsesPerNight);
            Assert.AreEqual(2, cfg.DeathCostsGameHours);
            Assert.IsFalse(cfg.CanMonsterEnterZone("hale"));
        }

        // ============================================================
        // 2. GameClock: 5 khung giờ, ngủ -> sáng, chết +2h không bỏ đêm
        // ============================================================

        [Test]
        public void GameClock_TransitionsThroughAllFiveTimelinePeriodsAndReachesDawn()
        {
            var cfg = BuildConfig.CreateRoadmapB();
            var clock = new GameClock(cfg);

            Assert.AreEqual(1, clock.CurrentDay);
            Assert.AreEqual(DayPeriod.Sang, clock.Period);
            Assert.AreEqual(7f, clock.CurrentGameHour, 0.01f);
            Assert.IsTrue(clock.IsDay);
            Assert.IsFalse(clock.CanMonstersHunt);

            Assert.IsFalse(clock.Tick(360f));
            Assert.AreEqual(DayPeriod.HoangHon, clock.Period);
            Assert.AreEqual(17f, clock.CurrentGameHour, 0.01f);
            Assert.IsTrue(clock.IsDay);

            Assert.IsFalse(clock.Tick(60f));
            Assert.AreEqual(DayPeriod.ChapToi, clock.Period);
            Assert.AreEqual(21f, clock.CurrentGameHour, 0.01f);
            Assert.IsTrue(clock.IsNight);
            Assert.IsTrue(clock.CanMonstersHunt);

            Assert.IsFalse(clock.Tick(420f));
            Assert.AreEqual(DayPeriod.NuaDem, clock.Period);
            Assert.AreEqual(0f, clock.CurrentGameHour, 0.01f);
            Assert.IsTrue(clock.IsNight);

            Assert.IsFalse(clock.Tick(540f));
            Assert.AreEqual(DayPeriod.GanSang, clock.Period);
            Assert.AreEqual(3f, clock.CurrentGameHour, 0.01f);
            Assert.IsTrue(clock.IsNight);

            Assert.IsTrue(clock.Tick(420f));
            Assert.AreEqual(2, clock.CurrentDay);
            Assert.AreEqual(DayPeriod.Sang, clock.Period);
            Assert.AreEqual(7f, clock.CurrentGameHour, 0.01f);
            Assert.IsTrue(clock.IsDay);
        }

        [Test]
        public void GameClock_SleepAtBed_AdvancesDirectlyToNextMorningAndRechargesCounter()
        {
            var cfg = BuildConfig.CreateRoadmapB();
            var clock = new GameClock(cfg);
            var counter = new CounterUses(cfg);
            clock.DawnReached += _ => counter.OnDawn();

            Assert.IsTrue(clock.StartNight());
            Assert.IsTrue(clock.IsNight);
            Assert.IsTrue(counter.TryConsume());
            Assert.AreEqual(2, counter.Remaining);

            Assert.IsTrue(clock.SleepAtBed());
            Assert.AreEqual(2, clock.CurrentDay);
            Assert.AreEqual(DayPeriod.Sang, clock.Period);
            Assert.AreEqual(7f, clock.CurrentGameHour, 0.01f);
            Assert.AreEqual(3, counter.Remaining);
        }

        [Test]
        public void GameClock_DeathPenaltyNormal_AddsTwoGameHoursWithoutSkippingNight()
        {
            var cfg = BuildConfig.CreateRoadmapB();
            var clock = new GameClock(cfg);
            clock.StartNight();

            bool dawn1 = clock.ApplyDeathPenalty(isNightmare: false);
            Assert.IsFalse(dawn1);
            Assert.AreEqual(1, clock.CurrentDay);
            Assert.AreEqual(DayPeriod.ChapToi, clock.Period);
            Assert.AreEqual(23f, clock.CurrentGameHour, 0.01f);
            Assert.IsTrue(clock.IsNight);

            bool dawn2 = clock.ApplyDeathPenalty(isNightmare: false);
            Assert.IsFalse(dawn2);
            Assert.AreEqual(1, clock.CurrentDay);
            Assert.AreEqual(DayPeriod.NuaDem, clock.Period);
            Assert.AreEqual(1f, clock.CurrentGameHour, 0.01f);
            Assert.IsTrue(clock.IsNight);
        }

        [Test]
        public void GameClock_DeathPenaltyNearDawn_ReachesNextMorning()
        {
            var cfg = BuildConfig.CreateRoadmapB();
            var clock = new GameClock(cfg);
            clock.StartNight();
            clock.AdvanceGameHours(7.5f);

            Assert.AreEqual(DayPeriod.GanSang, clock.Period);
            Assert.AreEqual(4.5f, clock.CurrentGameHour, 0.01f);

            bool dawn = clock.ApplyDeathPenalty(isNightmare: false);
            Assert.IsTrue(dawn);
            Assert.AreEqual(2, clock.CurrentDay);
            Assert.AreEqual(DayPeriod.Sang, clock.Period);
        }

        // ============================================================
        // 3. CounterUses: 3 lần / đêm + nạp lại lúc bình minh
        // ============================================================

        [Test]
        public void CounterUses_AllowsThreePerNightAndRechargesAtDawn()
        {
            var cfg = BuildConfig.CreateRoadmapB();
            var counter = new CounterUses(cfg);

            Assert.AreEqual(3, counter.Remaining);
            Assert.IsTrue(counter.TryConsume());
            Assert.IsTrue(counter.TryConsume());
            Assert.IsTrue(counter.TryConsume());
            Assert.AreEqual(0, counter.Remaining);
            Assert.IsFalse(counter.HasRemaining);

            Assert.IsFalse(counter.TryConsume());
            Assert.AreEqual(0, counter.Remaining);

            counter.OnDawn();
            Assert.AreEqual(3, counter.Remaining);
            Assert.IsTrue(counter.HasRemaining);
            Assert.IsTrue(counter.TryConsume());
            Assert.AreEqual(2, counter.Remaining);
        }

        // ============================================================
        // 4. ChildRelease: Ollie đủ 4 giai đoạn & kiểm tra thiếu điều kiện
        // ============================================================

        [Test]
        public void ChildRelease_Ollie_CompletesAllFourStagesToRelease()
        {
            var cfg = BuildConfig.CreateRoadmapB();
            var counter = new CounterUses(cfg);
            var ollie = new ChildRelease(ChildDefinition.CreateOllie());

            Assert.AreEqual(ReleaseStage.LacLoi, ollie.Stage);
            Assert.AreEqual(2, ollie.RequiredStarClueCount);

            Assert.IsTrue(ollie.TryReadClue(0, isNight: false));
            Assert.IsTrue(ollie.TryReadClue(2, isNight: false));
            Assert.IsTrue(ollie.HasAllStarClues);
            Assert.IsTrue(ollie.TryCollectRelic(isNight: false));
            Assert.IsTrue(ollie.TryCollectCounterItem());

            Assert.IsTrue(ollie.TryRecognize(isNight: true));
            Assert.AreEqual(ReleaseStage.NhanRa, ollie.Stage);

            Assert.IsTrue(ollie.TryUseCounter(isNight: true, counter, nowSeconds: 100f));
            Assert.AreEqual(2, counter.Remaining);
            Assert.IsTrue(ollie.TryPlaceRelic(isNight: true, nowSeconds: 120f));
            Assert.AreEqual(ReleaseStage.CamOn, ollie.Stage);

            Assert.IsTrue(ollie.TryCollectWishItem());
            Assert.IsTrue(ollie.TryRelease(isNight: true));
            Assert.AreEqual(ReleaseStage.GiaiThoat, ollie.Stage);
            Assert.IsTrue(ollie.IsReleased);
        }

        [Test]
        public void ChildRelease_MissingConditions_BlocksProgressionAndRelease()
        {
            var cfg = BuildConfig.CreateRoadmapB();
            var counter = new CounterUses(cfg);
            var ollie = new ChildRelease(ChildDefinition.CreateOllie());

            Assert.IsFalse(ollie.TryReadClue(1, isNight: false));

            Assert.IsTrue(ollie.TryReadClue(0, isNight: false));
            Assert.IsFalse(ollie.HasAllStarClues);
            Assert.IsFalse(ollie.TryRecognize(isNight: true));
            Assert.AreEqual(ReleaseStage.LacLoi, ollie.Stage);

            Assert.IsTrue(ollie.TryReadClue(2, isNight: false));
            Assert.IsFalse(ollie.TryRecognize(isNight: false));

            Assert.IsFalse(ollie.TryCollectRelic(isNight: true));
            Assert.IsTrue(ollie.TryCollectRelic(isNight: false));

            Assert.IsTrue(ollie.TryRecognize(isNight: true));

            Assert.IsFalse(ollie.TryPlaceRelic(isNight: true, nowSeconds: 10f));
            Assert.IsFalse(ollie.TryUseCounter(isNight: true, counter, nowSeconds: 10f));

            Assert.IsTrue(ollie.TryCollectCounterItem());
            Assert.IsTrue(ollie.TryUseCounter(isNight: true, counter, nowSeconds: 10f));
            Assert.IsFalse(ollie.TryPlaceRelic(isNight: true, nowSeconds: 45f));

            Assert.IsTrue(ollie.TryCollectWishItem());
            Assert.IsFalse(ollie.TryRelease(isNight: true));

            Assert.IsTrue(ollie.TryUseCounter(isNight: true, counter, nowSeconds: 50f));
            Assert.IsTrue(ollie.TryPlaceRelic(isNight: true, nowSeconds: 60f));
            Assert.AreEqual(ReleaseStage.CamOn, ollie.Stage);

            Assert.IsFalse(ollie.TryRelease(isNight: false));
            Assert.IsFalse(ollie.IsReleased);
        }

        // ============================================================
        // 5. Outcome: Thắng / Thua Lộ trình B (2 ngày) & Cấu hình 5 ngày
        // ============================================================

        [Test]
        public void Outcome_RoadmapB_VictoryWhenBothChildrenReleasedDuringNight2()
        {
            var cfg = BuildConfig.CreateRoadmapB();
            var clock = new GameClock(cfg);
            var counter = new CounterUses(cfg);
            clock.DawnReached += _ => counter.OnDawn();

            var ollie = new ChildRelease(ChildDefinition.CreateOllie());
            var toby = new ChildRelease(ChildDefinition.CreateToby());
            var all = new[] { ollie, toby };

            clock.StartNight();
            ReleaseChildFully(ollie, counter, nowBase: 10f);
            Assert.AreEqual(GameOutcome.Ongoing, Outcome.Evaluate(cfg, clock, all));

            clock.SleepAtBed();
            Assert.AreEqual(2, clock.CurrentDay);
            Assert.AreEqual(3, counter.Remaining);
            clock.StartNight();

            ReleaseChildFully(toby, counter, nowBase: 100f);
            Assert.AreEqual(GameOutcome.VictorySieuThoat, Outcome.Evaluate(cfg, clock, all));
        }

        [Test]
        public void Outcome_RoadmapB_DefeatAtDawnAfterNight2IfAnyActiveChildNotReleased()
        {
            var cfg = BuildConfig.CreateRoadmapB();
            var clock = new GameClock(cfg);
            var counter = new CounterUses(cfg);
            var ollie = new ChildRelease(ChildDefinition.CreateOllie());
            var toby = new ChildRelease(ChildDefinition.CreateToby());
            var all = new[] { ollie, toby };

            clock.StartNight();
            ReleaseChildFully(ollie, counter, nowBase: 10f);
            clock.SleepAtBed();
            Assert.AreEqual(GameOutcome.Ongoing, Outcome.Evaluate(cfg, clock, all));

            clock.StartNight();
            clock.SleepAtBed();
            Assert.IsTrue(clock.HasPassedFinalDawn);
            Assert.AreEqual(GameOutcome.DefeatExpired, Outcome.Evaluate(cfg, clock, all));
        }

        [Test]
        public void Outcome_FiveDayConfig_DoesNotLoseAfterNight2AndWorksAcrossFiveDays()
        {
            var cfg = BuildConfig.CreateFullV11();
            var clock = new GameClock(cfg);
            var counter = new CounterUses(cfg);
            clock.DawnReached += _ => counter.OnDawn();

            var children = new List<ChildRelease>
            {
                new ChildRelease(ChildDefinition.CreateOllie()),
                new ChildRelease(CreateStubChild("annie", "Annie", "suong")),
                new ChildRelease(CreateStubChild("rosie", "Rosie", "ngoai")),
                new ChildRelease(ChildDefinition.CreateToby()),
                new ChildRelease(CreateStubChild("henry", "Henry", "lau2")),
            };

            clock.SleepAtBed();
            clock.SleepAtBed();
            Assert.AreEqual(3, clock.CurrentDay);
            Assert.IsFalse(clock.HasPassedFinalDawn);
            Assert.AreEqual(GameOutcome.Ongoing, Outcome.Evaluate(cfg, clock, children));

            clock.SleepAtBed();
            clock.SleepAtBed();
            Assert.AreEqual(5, clock.CurrentDay);
            Assert.AreEqual(GameOutcome.Ongoing, Outcome.Evaluate(cfg, clock, children));

            clock.StartNight();
            var night5Counter = new CounterUses(maxPerNight: 5, rechargesAtDawn: true);
            foreach (var c in children)
                ReleaseChildFully(c, night5Counter, nowBase: 10f);
            Assert.AreEqual(GameOutcome.VictorySieuThoat, Outcome.Evaluate(cfg, clock, children));

            var clockLose = new GameClock(cfg);
            for (int d = 1; d <= 5; d++)
                clockLose.SleepAtBed();
            Assert.IsTrue(clockLose.HasPassedFinalDawn);
            Assert.AreEqual(6, clockLose.CurrentDay);
            var incomplete = new[] { new ChildRelease(ChildDefinition.CreateOllie()) };
            Assert.AreEqual(GameOutcome.DefeatExpired, Outcome.Evaluate(cfg, clockLose, incomplete));
        }

        private static void ReleaseChildFully(ChildRelease child, CounterUses counter, float nowBase)
        {
            for (int i = 0; i < child.Definition.Clues.Count; i++)
            {
                if (child.Definition.Clues[i].star)
                    Assert.IsTrue(child.TryReadClue(i, isNight: false));
            }
            Assert.IsTrue(child.TryCollectRelic(isNight: false));
            Assert.IsTrue(child.TryCollectCounterItem());
            Assert.IsTrue(child.TryRecognize(isNight: true));
            Assert.IsTrue(child.TryUseCounter(isNight: true, counter, nowBase));
            Assert.IsTrue(child.TryPlaceRelic(isNight: true, nowBase + 5f));
            Assert.IsTrue(child.TryCollectWishItem());
            Assert.IsTrue(child.TryRelease(isNight: true));
        }

        private static ChildDefinition CreateStubChild(string key, string shortName, string zone)
        {
            return new ChildDefinition(
                key: key,
                shortName: shortName,
                element: "Mộc",
                zone: zone,
                clues: new[]
                {
                    new StoryClueDef { where = "Manh mối 1", zone = zone, star = true, nightOnly = false },
                    new StoryClueDef { where = "Manh mối 2", zone = zone, star = true, nightOnly = false },
                },
                relic: new StoryRelicDef { name = "Di vật " + shortName, zone = zone, when = "any" },
                counter: new StoryCounterDef { name = "Vật gọi hồn " + shortName, zone = zone },
                wish: new StoryWishDef { item = "Vật nguyện vọng " + shortName, zone = zone },
                action: "hành động ban đêm",
                calmDurationSeconds: 30f);
        }
    }
}

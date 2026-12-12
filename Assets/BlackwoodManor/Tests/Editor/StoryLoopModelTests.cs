using System.Collections.Generic;
using Blackwood.Story;
using NUnit.Framework;
using UnityEditor;

namespace Blackwood.Tests
{
    /// <summary>EditMode tests cho máy trạng thái vòng Ngày/Đêm 5 ngày & tiến trình Ollie (mốc M0).</summary>
    public class StoryLoopModelTests
    {
        private static StorySpecAsset LoadSpec()
        {
            var spec = AssetDatabase.LoadAssetAtPath<StorySpecAsset>("Assets/BlackwoodManor/Data/Story/BW_StorySpec_v11.asset");
            Assert.NotNull(spec);
            return spec;
        }

        [Test]
        public void DayNightTimelineMatchesDifficultyDurations()
        {
            var spec = LoadSpec();
            var loop = StoryLoopState.Create(spec, "Thường");
            Assert.AreEqual(1, loop.currentDay);
            Assert.AreEqual(DayPeriod.Sang, loop.period);
            Assert.IsFalse(loop.IsNight);
            Assert.IsFalse(loop.MonstersCanHunt);
            Assert.IsTrue(loop.WaterTankDrained);
            Assert.IsFalse(loop.CalendarUnlocked);

            // Chuyển sang Hoàng hôn (360s) -> Chập tối (420s)
            Assert.IsFalse(loop.Tick(360f));
            Assert.AreEqual(DayPeriod.HoangHon, loop.period);
            Assert.IsFalse(loop.IsNight);

            Assert.IsFalse(loop.Tick(60f));
            Assert.AreEqual(DayPeriod.ChapToi, loop.period);
            Assert.IsTrue(loop.IsNight);
            Assert.IsTrue(loop.MonstersCanHunt);
            Assert.IsFalse(loop.WaterTankDrained);

            // Qua Nửa đêm (420s -> có mưa to) -> Gần sáng (540s) -> Bình minh Ngày 2 (420s)
            loop.Tick(420f);
            Assert.AreEqual(DayPeriod.NuaDem, loop.period);
            Assert.IsTrue(loop.HeavyRainActive);

            loop.Tick(540f);
            Assert.AreEqual(DayPeriod.GanSang, loop.period);
            Assert.IsFalse(loop.HeavyRainActive);

            Assert.IsTrue(loop.Tick(420f));
            Assert.AreEqual(2, loop.currentDay);
            Assert.AreEqual(DayPeriod.Sang, loop.period);
            Assert.IsTrue(loop.CalendarUnlocked);
            Assert.AreEqual(1, loop.CalendarBoxesMarked);
        }

        [Test]
        public void DayZoneLimitAndDawnCounterRecharge()
        {
            var spec = LoadSpec();
            var loop = StoryLoopState.Create(spec, "Thường");
            Assert.IsTrue(loop.TryPrepareZoneToday("tret"));
            Assert.IsTrue(loop.TryPrepareZoneToday("ngoai"));
            Assert.IsFalse(loop.TryPrepareZoneToday("lau2"), "Chỉ được chuẩn bị tối đa 2 khu mỗi ban ngày");

            // Ngủ qua đêm
            Assert.IsTrue(loop.SleepAtBed());
            Assert.IsTrue(loop.IsNight);
            Assert.IsTrue(loop.TryDiscoverName("ollie"));
            Assert.IsTrue(loop.TryUseCounterOnChild("ollie", 10f));
            Assert.AreEqual(2, loop.counterUsesRemaining);

            // Sang bình minh Ngày 2: hồi đủ 3 lượt vật gọi hồn và mở lại quota chuẩn bị 2 khu
            Assert.IsTrue(loop.SleepAtBed());
            Assert.AreEqual(2, loop.currentDay);
            Assert.IsFalse(loop.IsNight);
            Assert.AreEqual(spec.rules.counterUsesPerNight, loop.counterUsesRemaining);
            Assert.IsTrue(loop.TryPrepareZoneToday("suong"));
        }

        [Test]
        public void OllieFourStageProgressionAndDayRelicRule()
        {
            var spec = LoadSpec();
            var loop = StoryLoopState.Create(spec, "Thường");

            // Ban ngày ở Ngày 1: lấy được Con thuyền gỗ dưới đáy bể nước rút & đọc manh mối ★
            Assert.IsTrue(loop.CanCollectRelicNow("ollie"));
            Assert.IsTrue(loop.TryReadClue("ollie", 0)); // star clue đọc được ban ngày
            Assert.IsFalse(loop.TryReadClue("ollie", 1)); // vết cào nắp bể chỉ đọc ban đêm
            var ollie = loop.GetChildProgress("ollie");
            ollie.hasRelic = true;
            ollie.hasWishItem = true;

            // Vào đêm Ngày 1: nước bể dâng, đọc được vết cào, gọi tên Ollie (giai đoạn 2), rắc đất (bình tĩnh 30s), trao thuyền (giai đoạn 3)
            Assert.IsTrue(loop.SleepAtBed());
            Assert.IsFalse(loop.CanCollectRelicNow("ollie"));
            Assert.IsTrue(loop.TryReadClue("ollie", 1));
            Assert.IsTrue(loop.TryDiscoverName("ollie"));
            Assert.AreEqual(ChildStage.NhanRa, ollie.stage);

            // Chưa rắc đất thì không trao được thuyền
            Assert.IsFalse(loop.TryDeliverRelic("ollie", 5f));
            Assert.IsTrue(loop.TryUseCounterOnChild("ollie", 5f));
            Assert.IsFalse(loop.TryDeliverRelic("ollie", 40f), "Hết cửa sổ 30s bình tĩnh");
            Assert.IsTrue(loop.TryDeliverRelic("ollie", 20f));
            Assert.AreEqual(ChildStage.CamOn, ollie.stage);

            // Nguyện vọng của Ollie hướng về Annie: cần Annie đạt tối thiểu giai đoạn 3 trước
            Assert.IsFalse(loop.TryCompleteWish("ollie"));
            var annie = loop.GetChildProgress("annie");
            annie.stage = ChildStage.CamOn;
            Assert.IsTrue(loop.TryCompleteWish("ollie"));
            Assert.AreEqual(ChildStage.XinNguyenVong, ollie.stage);
        }

        [Test]
        public void DeathPenaltyAndFiveDayLoseCondition()
        {
            var spec = LoadSpec();

            // Chế độ Thường: bị Bà Peake bắt tốn 2 giờ trong đêm (~306.7s) chứ không mất hết đêm
            var normal = StoryLoopState.Create(spec, "Thường");
            normal.SleepAtBed();
            int startDay = normal.currentDay;
            normal.OnPlayerCaught("peake");
            Assert.AreEqual(startDay, normal.currentDay);
            Assert.AreEqual(1, normal.telemetry[0].deathsPeake);
            Assert.Greater(normal.periodElapsedSeconds, 250f);

            // Chế độ Ác Mộng: bị bắt là mất luôn phần còn lại của đêm
            var nightmare = StoryLoopState.Create(spec, "Ác Mộng");
            nightmare.SleepAtBed();
            nightmare.OnPlayerCaught("demon");
            Assert.AreEqual(2, nightmare.currentDay);
            Assert.IsFalse(nightmare.IsNight);

            // Không phá lời nguyền tới bình minh sau đêm 5 -> thua chiến dịch
            for (int d = 2; d <= spec.days; d++)
            {
                Assert.IsFalse(nightmare.campaignLost);
                nightmare.SleepAtBed(); // tối ngày d
                nightmare.SleepAtBed(); // bình minh ngày d+1
            }
            Assert.IsTrue(nightmare.campaignLost);
        }
    }
}

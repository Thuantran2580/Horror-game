using System.Linq;
using Blackwood.Core;
using Blackwood.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

using System.IO;

namespace Blackwood.Tests
{
    /// <summary>
    /// EditMode tests cho cấu hình bản B (2 ngày, 2 em: ollie + toby),
    /// StoryCampaignConfig, StoryLoopState nâng cấp, và bảng chữ không hard-code số 5.
    /// </summary>
    [TestFixture]
    public class StoryCampaignBTests
    {
        private const string CampaignBPath = "Assets/BlackwoodManor/Data/Configs/BW_StoryCampaign_B.asset";
        private const string SpecPath = "Assets/BlackwoodManor/Data/Story/BW_StorySpec_v11.asset";
        private const string TextTablePath = "Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset";

        private static StoryCampaignConfig LoadCampaignB()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<StoryCampaignConfig>(CampaignBPath);
            Assert.NotNull(cfg, "Thiếu asset cấu hình bản B: " + CampaignBPath);
            return cfg;
        }

        private static StorySpecAsset LoadSpec()
        {
            var spec = AssetDatabase.LoadAssetAtPath<StorySpecAsset>(SpecPath);
            Assert.NotNull(spec, "Thiếu asset kịch bản gốc: " + SpecPath);
            return spec;
        }

        [Test]
        public void CampaignBAsset_HasExpectedConfigAndCalmDurationsFromChildAssets()
        {
            var cfg = LoadCampaignB();
            var spec = LoadSpec();

            Assert.AreSame(spec, cfg.storySpec, "BW_StoryCampaign_B phải tham chiếu tới BW_StorySpec_v11.asset");
            Assert.AreEqual(5, spec.days, "Không được sửa BW_StorySpec_v11.asset (vẫn giữ 5 ngày)");
            Assert.AreEqual(2, cfg.totalDays);
            Assert.AreEqual(2, cfg.EffectiveTotalDays);
            CollectionAssert.AreEqual(new[] { "ollie", "toby" }, cfg.activeChildKeys);
            Assert.IsFalse(cfg.requireNextChildForWish);

            // Thời gian bình tĩnh trích từ Child_*.asset (ollie = 30s, toby = 40s)
            Assert.AreEqual(30f, StoryCampaignConfig.ExtractCalmDurationSeconds(spec.GetChild("ollie")), 0.01f);
            Assert.AreEqual(40f, StoryCampaignConfig.ExtractCalmDurationSeconds(spec.GetChild("toby")), 0.01f);
            Assert.AreEqual(30f, cfg.GetCalmDurationSeconds("ollie"), 0.01f);
            Assert.AreEqual(40f, cfg.GetCalmDurationSeconds("toby"), 0.01f);

            var buildCfg = cfg.ToBuildConfig();
            Assert.AreEqual(2, buildCfg.TotalDays);
            CollectionAssert.AreEqual(new[] { "ollie", "toby" }, buildCfg.ActiveChildren);
        }

        [Test]
        public void StoryLoopState_CampaignB_OnlyCreatesActiveChildrenAndRespectsPerChildCalmDuration()
        {
            var cfg = LoadCampaignB();
            var loop = StoryLoopState.Create(cfg, "Thường");

            Assert.AreEqual(2, loop.TotalDays);
            Assert.IsFalse(loop.RequireNextChildForWish);
            Assert.AreEqual(2, loop.children.Count, "Bản B chỉ tạo tiến trình cho 2 em đang bật");
            CollectionAssert.AreEquivalent(new[] { "ollie", "toby" }, loop.children.Select(c => c.key).ToArray());
            Assert.IsNull(loop.GetChildProgress("annie"));
            Assert.IsNull(loop.GetChildProgress("rosie"));
            Assert.IsNull(loop.GetChildProgress("henry"));

            // Vào đêm Ngày 1 để kiểm thời gian bình tĩnh khác nhau giữa Ollie (30s) và Toby (40s)
            Assert.IsTrue(loop.SleepAtBed());
            var ollie = loop.GetChildProgress("ollie");
            var toby = loop.GetChildProgress("toby");
            ollie.hasRelic = true;
            toby.hasRelic = true;

            Assert.IsTrue(loop.TryDiscoverName("ollie"));
            Assert.IsTrue(loop.TryDiscoverName("toby"));
            Assert.IsTrue(loop.TryUseCounterOnChild("ollie", 10f));
            Assert.IsTrue(loop.TryUseCounterOnChild("toby", 10f));

            // Tại t = 45s (sau 35s): Ollie đã hết cửa sổ 30s, Toby vẫn còn trong cửa sổ 40s
            Assert.IsFalse(loop.TryDeliverRelic("ollie", 45f), "Ollie chỉ bình tĩnh 30s");
            Assert.IsTrue(loop.TryDeliverRelic("toby", 45f), "Toby bình tĩnh tới 40s");
            Assert.AreEqual(ChildStage.CamOn, toby.stage);
        }

        [Test]
        public void StoryLoopState_CampaignB_DefeatAtDawnAfterNight2WhenIncomplete()
        {
            var cfg = LoadCampaignB();
            var loop = StoryLoopState.Create(cfg, "Thường");

            // Ngày 1: ngủ vào đêm 1 -> ngủ sang sáng Ngày 2 (chưa thua)
            Assert.IsTrue(loop.SleepAtBed());
            Assert.IsTrue(loop.IsNight);
            Assert.IsTrue(loop.SleepAtBed());
            Assert.AreEqual(2, loop.currentDay);
            Assert.IsFalse(loop.IsNight);
            Assert.IsFalse(loop.campaignLost);
            Assert.IsTrue(loop.CalendarUnlocked);
            Assert.AreEqual(1, loop.CalendarBoxesMarked);

            // Ngày 2: ngủ vào đêm 2 -> ngủ tới bình minh sau đêm 2 -> thua vì chưa giải thoát đủ 2 em
            Assert.IsTrue(loop.SleepAtBed());
            Assert.IsTrue(loop.IsNight);
            Assert.IsTrue(loop.SleepAtBed());
            Assert.IsTrue(loop.campaignLost);
            Assert.IsFalse(loop.curseBroken);
            Assert.AreEqual(3, loop.currentDay);
            Assert.AreEqual(2, loop.CalendarBoxesMarked);
        }

        [Test]
        public void StoryLoopState_CampaignB_VictoryWhenBothFreedDuringNight2()
        {
            var cfg = LoadCampaignB();
            var loop = StoryLoopState.Create(cfg, "Thường");

            // Ban ngày 1: chuẩn bị Ollie
            Assert.IsTrue(loop.CanCollectRelicNow("ollie"));
            var ollie = loop.GetChildProgress("ollie");
            var toby = loop.GetChildProgress("toby");
            ollie.hasRelic = true;
            ollie.hasWishItem = true;
            loop.AddCounter("ollie");
            Assert.IsTrue(loop.HasCounter("ollie"));

            // Đêm 1: giải thoát Ollie (không cần Annie đạt GĐ 3)
            Assert.IsTrue(loop.SleepAtBed());
            Assert.IsTrue(loop.TryLearnRealName("ollie"));
            Assert.AreEqual(ChildStage.LacLoi, ollie.stage, "Học tên thật không được nhảy cóc sang NhanRa");
            Assert.IsTrue(loop.TryCallChildName("ollie"));
            Assert.AreEqual(ChildStage.NhanRa, ollie.stage);
            Assert.IsTrue(loop.TryUseCounterOnChild("ollie", 10f, requireOwnedCounter: true));
            Assert.IsTrue(loop.TryDeliverRelic("ollie", 25f));
            Assert.AreEqual(ChildStage.CamOn, ollie.stage);
            Assert.IsTrue(loop.TryCompleteWish("ollie"));
            Assert.AreEqual(ChildStage.SanSangSieuThoat, ollie.stage);
            Assert.IsTrue(ollie.IsFreed);
            Assert.IsTrue(loop.IsChildFreed("ollie"));
            Assert.IsFalse(loop.AllActiveChildrenFreed);
            Assert.IsFalse(loop.curseBroken, "Toby chưa giải thoát nên chưa phá lời nguyền");

            // Sang Ngày 2 -> Đêm 2: giải thoát Toby (không cần Henry đạt GĐ 3)
            Assert.IsTrue(loop.SleepAtBed());
            Assert.AreEqual(2, loop.currentDay);
            Assert.IsFalse(loop.campaignLost);
            Assert.IsTrue(loop.SleepAtBed());

            toby.hasRelic = true;
            toby.hasWishItem = true;
            loop.AddCounter("toby");
            Assert.IsTrue(loop.TryLearnRealName("toby"));
            Assert.IsTrue(loop.TryCallChildName("toby"));
            Assert.IsTrue(loop.TryUseCounterOnChild("toby", 100f, requireOwnedCounter: true));
            Assert.IsTrue(loop.TryDeliverRelic("toby", 135f));
            Assert.IsTrue(loop.TryCompleteWish("toby"));

            Assert.AreEqual(ChildStage.SanSangSieuThoat, toby.stage);
            Assert.IsTrue(toby.IsFreed);
            Assert.IsTrue(loop.AllActiveChildrenFreed);
            Assert.IsTrue(loop.curseBroken, "Cả Ollie và Toby đã giải thoát trong Đêm 2 -> tự đặt curseBroken = true");
            Assert.IsFalse(loop.campaignLost);

            // Chạm bình minh sau Đêm 2 khi curseBroken == true -> không chuyển sang thua
            Assert.IsTrue(loop.SleepAtBed());
            Assert.IsTrue(loop.curseBroken);
            Assert.IsFalse(loop.campaignLost);
        }

        [Test]
        public void StoryLoopState_NullConfig_FallsBackToLegacyFiveDaysAndFiveChildren()
        {
            var spec = LoadSpec();
            var loop = StoryLoopState.Create(spec, null, "Thường");

            Assert.AreEqual(5, loop.TotalDays);
            Assert.AreEqual(5, loop.children.Count);
            Assert.IsTrue(loop.RequireNextChildForWish);

            // Qua hết Đêm 2 vẫn chưa thua
            for (int d = 1; d <= 2; d++)
            {
                loop.SleepAtBed();
                loop.SleepAtBed();
            }
            Assert.AreEqual(3, loop.currentDay);
            Assert.IsFalse(loop.campaignLost);

            // Qua hết Đêm 5 -> thua
            for (int d = 3; d <= 5; d++)
            {
                loop.SleepAtBed();
                loop.SleepAtBed();
            }
            Assert.IsTrue(loop.campaignLost);
            Assert.AreEqual(6, loop.currentDay);
        }

        [Test]
        public void StoryLoopState_OwnedCountersAndCollectedIds_PersistAcrossJsonRoundTrip()
        {
            var cfg = LoadCampaignB();
            var loop = StoryLoopState.Create(cfg, "Thường");

            Assert.IsFalse(loop.HasCounter("ollie"));
            Assert.IsTrue(loop.AddCounter("ollie"));
            Assert.IsTrue(loop.HasCounter("ollie"));
            Assert.IsTrue(loop.MarkCollected("m0_clue_OllieSuitcaseSoil"));
            Assert.IsFalse(loop.MarkCollected("m0_clue_OllieSuitcaseSoil"), "Đánh dấu trùng trả false");
            Assert.IsTrue(loop.HasCollected("m0_clue_OllieSuitcaseSoil"));

            string json = JsonUtility.ToJson(loop);
            var restored = JsonUtility.FromJson<StoryLoopState>(json);
            restored.Bind(cfg, "Thường");

            Assert.IsTrue(restored.HasCounter("ollie"));
            Assert.IsFalse(restored.HasCounter("toby"));
            Assert.IsTrue(restored.HasCollected("m0_clue_OllieSuitcaseSoil"));
            Assert.AreEqual(2, restored.TotalDays);
        }

        [Test]
        public void StoryLoopState_TryLearnRealName_KeepsStageLacLoiUntilCalledAtNight()
        {
            var cfg = LoadCampaignB();
            var loop = StoryLoopState.Create(cfg, "Thường");
            var ollie = loop.GetChildProgress("ollie");

            // Ban ngày đọc manh mối -> biết tên thật nhưng vẫn ở LacLoi
            Assert.IsTrue(loop.TryLearnRealName("ollie"));
            Assert.IsTrue(ollie.knowsRealName);
            Assert.AreEqual(ChildStage.LacLoi, ollie.stage);

            // Ban ngày không gọi tên ở đốm sáng được
            Assert.IsFalse(loop.TryCallChildName("ollie"));
            Assert.AreEqual(ChildStage.LacLoi, ollie.stage);

            // Ban đêm gọi tên -> nâng lên NhanRa
            Assert.IsTrue(loop.SleepAtBed());
            Assert.IsTrue(loop.TryCallChildName("ollie"));
            Assert.AreEqual(ChildStage.NhanRa, ollie.stage);
        }

        [Test]
        public void TextTable_ContainsDynamicStoryKeysWithoutHardcodedFive()
        {
            var table = AssetDatabase.LoadAssetAtPath<TextTable>(TextTablePath);
            Assert.NotNull(table, "Thiếu BW_TextTable.asset");

            string[] requiredKeys =
            {
                "story.hud.day_header",
                "story.toast.campaign_lost",
                "story.toast.dawn_recharged",
                "story.toast.calendar_unlocked",
                "story.prompt.calendar",
                "story.calendar.title",
                "story.calendar.day_label",
                "story.calendar.note_fmt",
                "story.calendar.last_box",
            };

            foreach (var key in requiredKeys)
            {
                Assert.IsTrue(table.Has(key), "Thiếu key trong BW_TextTable: " + key);
                string vi = table.Get(key, Language.Vi);
                string en = table.Get(key, Language.En);
                Assert.IsFalse(vi.Contains("5"), $"Key {key} (VI) không được chứa số 5 cứng: {vi}");
                Assert.IsFalse(en.Contains("5") || en.Contains("FIVE"), $"Key {key} (EN) không được chứa số 5 cứng: {en}");
            }

            Assert.AreEqual("NGÀY 1/2 · Sáng (07:00-17:00)", string.Format(table.Get("story.hud.day_header", Language.Vi), 1, 2, "Sáng", "07:00-17:00"));
            Assert.AreEqual("Hết 2 đêm — Lời nguyền chưa được hóa giải!", string.Format(table.Get("story.toast.campaign_lost", Language.Vi), 2));
        }

        [Test]
        public void TextTable_ContainsOllieReleaseAndHudFreedKeys()
        {
            var table = AssetDatabase.LoadAssetAtPath<TextTable>(TextTablePath);
            Assert.NotNull(table, "Thiếu BW_TextTable.asset");

            string[] keys =
            {
                "story.hud.child_freed",
                "story.toast.ollie_named",
                "story.toast.ollie_calmed",
                "story.toast.ollie_relic",
                "story.toast.ollie_freed",
                "story.sub.ollie_freed",
            };

            foreach (var key in keys)
            {
                Assert.IsTrue(table.Has(key), "Thiếu key trong BW_TextTable: " + key);
                Assert.IsFalse(string.IsNullOrWhiteSpace(table.Get(key, Language.Vi)), $"Key {key} (VI) trống");
                Assert.IsFalse(string.IsNullOrWhiteSpace(table.Get(key, Language.En)), $"Key {key} (EN) trống");
            }
        }

        [Test]
        public void StoryLoopState_OllieFullOneDayOneNightChain_FreedPersistsAcrossSaveReload()
        {
            var cfg = LoadCampaignB();
            var loop = StoryLoopState.Create(cfg, "Thường");
            var ollie = loop.GetChildProgress("ollie");

            // Ban ngày: đọc 3 manh mối ban ngày + túi đất + thuyền gỗ + bức vẽ
            Assert.IsTrue(loop.TryReadClue("ollie", 0));
            Assert.IsTrue(loop.TryReadClue("ollie", 2));
            Assert.IsTrue(loop.TryReadClue("ollie", 3));
            Assert.IsFalse(loop.TryReadClue("ollie", 1), "Vết cào nắp bể chỉ đọc được ban đêm");
            Assert.IsTrue(loop.TryLearnRealName("ollie"));
            Assert.AreEqual(ChildStage.LacLoi, ollie.stage);
            Assert.IsTrue(loop.AddCounter("ollie"));
            Assert.IsTrue(loop.CanCollectRelicNow("ollie"));
            ollie.hasRelic = true;
            ollie.hasWishItem = true;

            // Sang đêm: đọc vết cào -> gọi tên -> rắc đất (30s, 3->2) -> trao thuyền -> trao bức vẽ -> giải thoát
            Assert.IsTrue(loop.SleepAtBed());
            Assert.IsTrue(loop.TryReadClue("ollie", 1));
            Assert.AreEqual(4, ollie.readClues.Count);
            Assert.IsTrue(loop.TryCallChildName("ollie"));
            Assert.AreEqual(ChildStage.NhanRa, ollie.stage);
            Assert.IsTrue(loop.TryUseCounterOnChild("ollie", 100f, requireOwnedCounter: true));
            Assert.AreEqual(2, loop.counterUsesRemaining);
            Assert.AreEqual(130f, ollie.counterCalmUntil, 0.01f);
            Assert.IsTrue(loop.TryDeliverRelic("ollie", 110f));
            Assert.AreEqual(ChildStage.CamOn, ollie.stage);
            Assert.IsTrue(loop.TryCompleteWish("ollie"));
            Assert.IsTrue(loop.IsChildFreed("ollie"));
            Assert.AreEqual(ChildStage.SanSangSieuThoat, ollie.stage);

            // Lưu / nạp JSON giữ nguyên trạng thái đã giải thoát
            string json = JsonUtility.ToJson(loop);
            var restored = JsonUtility.FromJson<StoryLoopState>(json);
            restored.Bind(cfg, "Thường");
            Assert.IsTrue(restored.IsNight);
            Assert.IsTrue(restored.IsChildFreed("ollie"));
            Assert.AreEqual(ChildStage.SanSangSieuThoat, restored.GetChildProgress("ollie").stage);
        }

        [Test]
        public void StoryLoopState_TobyFullChain_Calm40sWishAtClock_PersistsJsonRoundTrip()
        {
            var cfg = LoadCampaignB();
            var loop = StoryLoopState.Create(cfg, "Thường");

            // Chuyển sang Ngày 2 Sáng (lịch 2 ô mở)
            Assert.IsTrue(loop.SleepAtBed()); // Đêm 1
            Assert.IsTrue(loop.SleepAtBed()); // Sáng 2
            Assert.AreEqual(2, loop.currentDay);
            Assert.IsFalse(loop.IsNight);
            Assert.AreEqual(3, loop.counterUsesRemaining, "Bình minh Ngày 2 phải hồi đủ 3/3 lượt chung");

            var toby = loop.GetChildProgress("toby");
            Assert.NotNull(toby);
            Assert.AreEqual(ChildStage.LacLoi, toby.stage);

            // Ban ngày 2: đọc 3 manh mối ban ngày (0: nhật ký 21/12, 1: xẻng, 2: bản nhạc ru), manh mối 3 (hình phấn) bị khóa ban ngày
            Assert.IsTrue(loop.TryReadClue("toby", 0));
            Assert.IsTrue(loop.TryReadClue("toby", 1));
            Assert.IsTrue(loop.TryReadClue("toby", 2));
            Assert.IsFalse(loop.TryReadClue("toby", 3), "Hình phấn trên vách hầm chỉ đọc được ban đêm");
            Assert.IsTrue(loop.TryLearnRealName("toby"));
            Assert.AreEqual(ChildStage.LacLoi, toby.stage, "Học tên thật Toby không được nhảy cóc sang NhanRa");

            // Nhặt di vật (Viên bi đất nung - any), vật gọi hồn (Hộp nhạc gỗ), vật nguyện vọng (Bản đồ phấn)
            Assert.IsTrue(loop.CanCollectRelicNow("toby"));
            toby.hasRelic = true;
            toby.hasWishItem = true;
            Assert.IsTrue(loop.AddCounter("toby"));
            Assert.IsTrue(loop.HasCounter("toby"));
            Assert.IsTrue(loop.MarkCollected("toby_relic_marble"));
            Assert.IsTrue(loop.MarkCollected("toby_counter_musicbox"));
            Assert.IsTrue(loop.MarkCollected("toby_wish_chalkmap"));

            // Sang Đêm 2: đọc hình phấn ban đêm -> gọi tên -> mở hộp nhạc (40s, trừ 1 lượt chung) -> đặt viên bi -> đặt bản đồ vào đồng hồ lớn tầng 2
            Assert.IsTrue(loop.SleepAtBed());
            Assert.IsTrue(loop.IsNight);
            Assert.IsTrue(loop.TryReadClue("toby", 3));
            Assert.AreEqual(4, toby.readClues.Count);

            Assert.IsTrue(loop.TryCallChildName("toby"));
            Assert.AreEqual(ChildStage.NhanRa, toby.stage);

            Assert.IsTrue(loop.TryUseCounterOnChild("toby", 200f, requireOwnedCounter: true));
            Assert.AreEqual(2, loop.counterUsesRemaining, "Mở hộp nhạc phải trừ 1 lượt chung (3 -> 2)");
            Assert.AreEqual(240f, toby.counterCalmUntil, 0.01f, "Toby phải bình tĩnh đúng 40 giây theo BW_StoryCampaign_B");

            // Quá 40s (t=241) không trao được di vật; trong cửa sổ 40s (t=235) trao thành công
            Assert.IsFalse(loop.TryDeliverRelic("toby", 241f));
            Assert.IsTrue(loop.TryDeliverRelic("toby", 235f));
            Assert.AreEqual(ChildStage.CamOn, toby.stage);

            // Trả Bản đồ phấn ở đồng hồ lớn tầng 2 (không cần Henry đạt GĐ 3) -> Toby giải thoát
            Assert.IsTrue(loop.TryCompleteWish("toby"));
            Assert.IsTrue(toby.wishDelivered);
            Assert.AreEqual(ChildStage.SanSangSieuThoat, toby.stage);
            Assert.IsTrue(toby.IsFreed);
            Assert.IsTrue(loop.IsChildFreed("toby"));

            // Round-trip JSON giữ trọn trạng thái giải thoát, vật gọi hồn và collectedIds
            string json = JsonUtility.ToJson(loop);
            var restored = JsonUtility.FromJson<StoryLoopState>(json);
            restored.Bind(cfg, "Thường");
            var restoredToby = restored.GetChildProgress("toby");
            Assert.NotNull(restoredToby);
            Assert.AreEqual(2, restored.currentDay);
            Assert.IsTrue(restored.IsNight);
            Assert.AreEqual(2, restored.counterUsesRemaining);
            Assert.AreEqual(4, restoredToby.readClues.Count);
            Assert.IsTrue(restored.IsChildFreed("toby"));
            Assert.AreEqual(ChildStage.SanSangSieuThoat, restoredToby.stage);
            Assert.IsTrue(restored.HasCounter("toby"));
            Assert.IsTrue(restored.HasCollected("toby_relic_marble"));
            Assert.IsTrue(restored.HasCollected("toby_counter_musicbox"));
            Assert.IsTrue(restored.HasCollected("toby_wish_chalkmap"));
        }

        [Test]
        public void TextTable_ContainsR6TobyAndObjectiveKeysWithoutMissingGlyphs()
        {
            var table = AssetDatabase.LoadAssetAtPath<TextTable>(TextTablePath);
            Assert.NotNull(table, "Thiếu BW_TextTable.asset");

            string[] requiredKeys =
            {
                "story.toast.wish_not_ready",
                "story.toast.no_counter_uses",
                "story.prompt.toby_approach",
                "story.prompt.toby_call",
                "story.prompt.toby_use_counter",
                "story.prompt.toby_give_relic",
                "story.prompt.toby_marble",
                "story.prompt.toby_musicbox",
                "story.prompt.toby_chalkmap",
                "story.prompt.toby_diary",
                "story.prompt.toby_shovel",
                "story.prompt.toby_lullaby",
                "story.prompt.toby_chalk_wall",
                "story.prompt.toby_clock_deliver",
                "story.toast.toby_named",
                "story.toast.toby_calmed",
                "story.toast.toby_relic",
                "story.toast.toby_freed",
                "story.sub.toby_freed",
                "story.obj.toby_day_prepare",
                "story.obj.toby_day_ready_sleep",
                "story.obj.toby_night_find_wisp",
                "story.obj.toby_night_calm_relic",
                "story.obj.toby_night_wish",
            };

            char[] forbiddenGlyphs = { '▮', '■', '█', '●', '→', '□' };

            foreach (var key in requiredKeys)
            {
                Assert.IsTrue(table.Has(key), "Thiếu key R6 trong BW_TextTable: " + key);
                string vi = table.Get(key, Language.Vi);
                string en = table.Get(key, Language.En);
                Assert.IsFalse(string.IsNullOrWhiteSpace(vi), $"Key {key} (VI) trống");
                Assert.IsFalse(string.IsNullOrWhiteSpace(en), $"Key {key} (EN) trống");
                foreach (char bad in forbiddenGlyphs)
                {
                    Assert.IsFalse(vi.IndexOf(bad) >= 0, $"Key {key} (VI) chứa ký tự thiếu glyph '{bad}': {vi}");
                    Assert.IsFalse(en.IndexOf(bad) >= 0, $"Key {key} (EN) chứa ký tự thiếu glyph '{bad}': {en}");
                }
            }
        }

        [Test]
        public void StoryLoopState_ChildUnlockDay_GatesWispByDayAndKeepsUnfreedAcrossNights()
        {
            var cfg = LoadCampaignB();
            Assert.AreEqual(1, cfg.GetChildUnlockDay("ollie"), "Ollie phải mở từ ngày 1 trong BW_StoryCampaign_B");
            Assert.AreEqual(2, cfg.GetChildUnlockDay("toby"), "Toby phải mở từ ngày 2 trong BW_StoryCampaign_B");

            var loop = StoryLoopState.Create(cfg, "Thường");
            // Ban ngày 1: không có đốm sáng nào
            Assert.IsFalse(loop.IsChildAvailableTonight("ollie"));
            Assert.IsFalse(loop.IsChildAvailableTonight("toby"));

            // Đêm 1: chỉ Ollie hiện, Toby chưa mở
            Assert.IsTrue(loop.SleepAtBed());
            Assert.IsTrue(loop.IsNight);
            Assert.AreEqual(1, loop.currentDay);
            Assert.IsTrue(loop.IsChildAvailableTonight("ollie"), "Đêm 1 phải hiện đốm sáng Ollie");
            Assert.IsFalse(loop.IsChildAvailableTonight("toby"), "Đêm 1 không được hiện đốm sáng Toby");

            // Sáng ngày 2: cả hai ẩn
            Assert.IsTrue(loop.SleepAtBed());
            Assert.IsFalse(loop.IsNight);
            Assert.AreEqual(2, loop.currentDay);
            Assert.IsFalse(loop.IsChildAvailableTonight("ollie"));
            Assert.IsFalse(loop.IsChildAvailableTonight("toby"));

            // Đêm 2 (Ollie chưa giải thoát ở đêm 1): cả Ollie và Toby đều hiện
            Assert.IsTrue(loop.SleepAtBed());
            Assert.IsTrue(loop.IsNight);
            Assert.IsTrue(loop.IsChildAvailableTonight("ollie"), "Em ngày trước chưa giải thoát vẫn hiện ở đêm sau");
            Assert.IsTrue(loop.IsChildAvailableTonight("toby"), "Đêm 2 phải hiện đốm sáng Toby");

            // Giải thoát Ollie ở Đêm 2 -> Ollie tắt, Toby vẫn hiện
            var ollie = loop.GetChildProgress("ollie");
            ollie.hasRelic = true;
            ollie.hasWishItem = true;
            loop.AddCounter("ollie");
            Assert.IsTrue(loop.TryLearnRealName("ollie"));
            Assert.IsTrue(loop.TryCallChildName("ollie"));
            Assert.IsTrue(loop.TryUseCounterOnChild("ollie", 10f, true));
            Assert.IsTrue(loop.TryDeliverRelic("ollie", 20f));
            Assert.IsTrue(loop.TryCompleteWish("ollie"));
            Assert.IsFalse(loop.IsChildAvailableTonight("ollie"));
            Assert.IsTrue(loop.IsChildAvailableTonight("toby"));

            // Giải thoát Toby -> curseBroken = true -> không còn đốm sáng hay quái săn
            var toby = loop.GetChildProgress("toby");
            toby.hasRelic = true;
            toby.hasWishItem = true;
            loop.AddCounter("toby");
            Assert.IsTrue(loop.TryLearnRealName("toby"));
            Assert.IsTrue(loop.TryCallChildName("toby"));
            Assert.IsTrue(loop.TryUseCounterOnChild("toby", 50f, true));
            Assert.IsTrue(loop.TryDeliverRelic("toby", 60f));
            Assert.IsTrue(loop.TryCompleteWish("toby"));
            Assert.IsTrue(loop.curseBroken);
            Assert.IsFalse(loop.campaignLost);
            Assert.IsFalse(loop.IsChildAvailableTonight("toby"));
            Assert.IsFalse(loop.MonstersCanHunt, "Chiến dịch kết thúc thì Bà Peake phải ngừng săn");
        }

        [Test]
        public void StoryLoopState_Day2JsonRoundTrip_AndDawnLossAfterNight2()
        {
            var cfg = LoadCampaignB();
            var loop = StoryLoopState.Create(cfg, "Thường");

            // Ngày 1: giải thoát Ollie + nhặt đồ
            var ollie = loop.GetChildProgress("ollie");
            ollie.hasRelic = true;
            ollie.hasWishItem = true;
            loop.AddCounter("ollie");
            loop.MarkCollected("m0_clue_OllieSuitcaseSoil");
            Assert.IsTrue(loop.SleepAtBed()); // Đêm 1
            Assert.IsTrue(loop.TryLearnRealName("ollie"));
            Assert.IsTrue(loop.TryCallChildName("ollie"));
            Assert.IsTrue(loop.TryUseCounterOnChild("ollie", 10f, true));
            Assert.IsTrue(loop.TryDeliverRelic("ollie", 20f));
            Assert.IsTrue(loop.TryCompleteWish("ollie"));
            Assert.IsTrue(loop.SleepAtBed()); // Sáng Ngày 2 (hồi 3/3 lượt)

            // Round-trip JSON ngày 2
            string json = JsonUtility.ToJson(loop);
            var restored = JsonUtility.FromJson<StoryLoopState>(json);
            restored.Bind(cfg, "Thường");

            Assert.AreEqual(2, restored.currentDay);
            Assert.IsFalse(restored.IsNight);
            Assert.IsTrue(restored.CalendarUnlocked);
            Assert.AreEqual(1, restored.CalendarBoxesMarked);
            Assert.IsTrue(restored.IsChildFreed("ollie"));
            Assert.IsFalse(restored.IsChildFreed("toby"));
            Assert.IsTrue(restored.HasCounter("ollie"));
            Assert.IsTrue(restored.HasCollected("m0_clue_OllieSuitcaseSoil"));
            Assert.AreEqual(3, restored.counterUsesRemaining);

            // Sang Đêm 2 không làm gì cho Toby -> đẩy thời gian tới bình minh -> campaignLost
            Assert.IsTrue(restored.SleepAtBed());
            Assert.IsTrue(restored.IsNight);
            Assert.IsTrue(restored.IsChildAvailableTonight("toby"));
            bool dawn = restored.Tick(10000f);
            Assert.IsTrue(dawn);
            Assert.IsTrue(restored.campaignLost);
            Assert.IsFalse(restored.curseBroken);
            Assert.IsFalse(restored.MonstersCanHunt);
        }

        [Test]
        public void StoryEvents_CampaignEnded_RaisesWithExpectedWonFlag()
        {
            int count = 0;
            bool? lastWon = null;
            System.Action<bool> handler = w => { count++; lastWon = w; };
            StoryEvents.CampaignEnded += handler;
            try
            {
                StoryEvents.RaiseCampaignEnded(false);
                Assert.AreEqual(1, count);
                Assert.AreEqual(false, lastWon);

                StoryEvents.RaiseCampaignEnded(true);
                Assert.AreEqual(2, count);
                Assert.AreEqual(true, lastWon);
            }
            finally
            {
                StoryEvents.CampaignEnded -= handler;
            }
        }

        [Test]
        public void TextTable_ContainsR7DayCardAndEndCardKeysWithoutMissingGlyphs()
        {
            var table = AssetDatabase.LoadAssetAtPath<TextTable>(TextTablePath);
            Assert.NotNull(table, "Thiếu BW_TextTable.asset");

            string[] requiredKeys =
            {
                "story.daycard.title",
                "story.daycard.hint",
                "story.toast.campaign_won",
                "story.endcard.lost_title",
                "story.endcard.lost_body",
                "story.endcard.won_title",
                "story.endcard.won_body",
            };

            char[] forbiddenGlyphs = { '▮', '■', '█', '●', '→', '□' };
            foreach (var key in requiredKeys)
            {
                Assert.IsTrue(table.Has(key), "Thiếu key R7 trong BW_TextTable: " + key);
                string vi = table.Get(key, Language.Vi);
                string en = table.Get(key, Language.En);
                Assert.IsFalse(string.IsNullOrWhiteSpace(vi), $"Key {key} (VI) trống");
                Assert.IsFalse(string.IsNullOrWhiteSpace(en), $"Key {key} (EN) trống");
                foreach (char bad in forbiddenGlyphs)
                {
                    Assert.IsFalse(vi.IndexOf(bad) >= 0, $"Key {key} (VI) chứa ký tự thiếu glyph '{bad}': {vi}");
                    Assert.IsFalse(en.IndexOf(bad) >= 0, $"Key {key} (EN) chứa ký tự thiếu glyph '{bad}': {en}");
                }
            }

            Assert.AreEqual("NGÀY 2 / 2", string.Format(table.Get("story.daycard.title", Language.Vi), 2, 2));
        }

        [Test]
        public void EndingDirector_PreservesLegacyEnumValuesAndMapsPlanBEndings()
        {
            Assert.AreEqual(0, (int)Blackwood.Narrative.EndingId.Release);
            Assert.AreEqual(1, (int)Blackwood.Narrative.EndingId.NewMaster);
            Assert.AreEqual(2, (int)Blackwood.Narrative.EndingId.Coward);
            Assert.AreEqual(3, (int)Blackwood.Narrative.EndingId.PlanBFreed);
            Assert.AreEqual(4, (int)Blackwood.Narrative.EndingId.PlanBDawnLost);

            Assert.AreEqual("end.1", Blackwood.Narrative.EndingDirector.EndingKeys[0]);
            Assert.AreEqual("end.2", Blackwood.Narrative.EndingDirector.EndingKeys[1]);
            Assert.AreEqual("end.3", Blackwood.Narrative.EndingDirector.EndingKeys[2]);
            Assert.AreEqual("end.b_free", Blackwood.Narrative.EndingDirector.EndingKeys[3]);
            Assert.AreEqual("end.b_lost", Blackwood.Narrative.EndingDirector.EndingKeys[4]);

            Assert.AreEqual(Blackwood.Narrative.EndingId.PlanBFreed, Blackwood.Narrative.EndingDirector.ResolvePlanBEnding(true));
            Assert.AreEqual(Blackwood.Narrative.EndingId.PlanBDawnLost, Blackwood.Narrative.EndingDirector.ResolvePlanBEnding(false));
            Assert.IsFalse(Blackwood.Narrative.EndingDirector.IsPlanBEnding(Blackwood.Narrative.EndingId.Release));
            Assert.IsFalse(Blackwood.Narrative.EndingDirector.IsPlanBEnding(Blackwood.Narrative.EndingId.NewMaster));
            Assert.IsFalse(Blackwood.Narrative.EndingDirector.IsPlanBEnding(Blackwood.Narrative.EndingId.Coward));
            Assert.IsTrue(Blackwood.Narrative.EndingDirector.IsPlanBEnding(Blackwood.Narrative.EndingId.PlanBFreed));
            Assert.IsTrue(Blackwood.Narrative.EndingDirector.IsPlanBEnding(Blackwood.Narrative.EndingId.PlanBDawnLost));
        }

        [Test]
        public void TextTable_ContainsR8EndingAndCreditsKeysWithoutMissingGlyphs()
        {
            var table = AssetDatabase.LoadAssetAtPath<TextTable>(TextTablePath);
            Assert.NotNull(table, "Thiếu BW_TextTable.asset");

            string[] requiredKeys =
            {
                "end.b_free.title",
                "end.b_free.body",
                "end.b_free.cut",
                "end.b_lost.title",
                "end.b_lost.body",
                "end.b_lost.cut",
                "end.stats_freed",
                "ui.credits_b",
            };

            char[] forbiddenGlyphs = { '▮', '■', '█', '●', '→', '□' };
            foreach (var key in requiredKeys)
            {
                Assert.IsTrue(table.Has(key), "Thiếu key R8 trong BW_TextTable: " + key);
                string vi = table.Get(key, Language.Vi);
                string en = table.Get(key, Language.En);
                Assert.IsFalse(string.IsNullOrWhiteSpace(vi), $"Key {key} (VI) trống");
                Assert.IsFalse(string.IsNullOrWhiteSpace(en), $"Key {key} (EN) trống");
                foreach (char bad in forbiddenGlyphs)
                {
                    Assert.IsFalse(vi.IndexOf(bad) >= 0, $"Key {key} (VI) chứa ký tự thiếu glyph '{bad}': {vi}");
                    Assert.IsFalse(en.IndexOf(bad) >= 0, $"Key {key} (EN) chứa ký tự thiếu glyph '{bad}': {en}");
                }
            }

            Assert.IsTrue(table.Get("ui.credits_b", Language.Vi).Contains("Phiên bản ngắn — 2 ngày, Ollie & Toby"));
            Assert.AreEqual("Đã giải thoát 2/2 em", string.Format(table.Get("end.stats_freed", Language.Vi), 2, 2));
        }

        [Test]
        public void SaveCompatibility_ReadsV1AndRestoresLastPaidCalmWindow()
        {
            const string json = "{\"version\":1,\"flags\":[\"EnteredHouse\"],\"m0StateJson\":\"{"
                + "\\\"currentDay\\\":2,\\\"period\\\":3,\\\"counterUsesRemaining\\\":0,"
                + "\\\"collectedIds\\\":[\\\"ollie_relic\\\"],\\\"children\\\":["
                + "{\\\"key\\\":\\\"ollie\\\",\\\"stage\\\":2,\\\"hasRelic\\\":true,\\\"counterCalmUntil\\\":125.0},"
                + "{\\\"key\\\":\\\"toby\\\",\\\"stage\\\":2,\\\"hasRelic\\\":true}]}\"}";
            var campaign = LoadCampaignB();
            var data = Blackwood.Core.SaveData.FromJson(json, campaign);
            Assert.That(data, Is.Not.Null);
            Assert.That(data.CharacterValue, Is.EqualTo(Blackwood.Core.PlayerCharacter.Evelyn));
            Assert.That(data.flags, Does.Contain("EnteredHouse"));
            Assert.That(data.hasStoryClock, Is.False);
            var loop = StoryLoopState.FromJson(data.m0StateJson, campaign);
            loop.Bind(campaign);
            Assert.That(loop.currentDay, Is.EqualTo(2));
            Assert.That(loop.collectedIds, Does.Contain("ollie_relic"));
            loop.RebaseCalmTimers(2f, null);
            Assert.That(loop.GetChildProgress("ollie").counterCalmUntil, Is.EqualTo(32f));
            Assert.That(loop.GetChildProgress("toby").counterCalmUntil, Is.Zero);
            Assert.That(loop.TryDeliverRelic("ollie", 33f), Is.False);
            Assert.That(loop.TryDeliverRelic("ollie", 31f), Is.True);
            Assert.That(loop.counterUsesRemaining, Is.Zero);
        }

        [TestCase("not JSON")]
        [TestCase("{}")]
        [TestCase("{\"currentDay\":1,\"children\":[{}]}")]
        public void SaveCompatibility_RejectsDamagedNestedStory(string nestedJson)
        {
            var data = new Blackwood.Core.SaveData { m0StateJson = nestedJson };
            Assert.That(Blackwood.Core.SaveData.FromJson(data.ToJson()), Is.Null);
        }

        [TestCase("ollie", "anna")]
        [TestCase("ollie", "ollie")]
        [TestCase("toby", "anna")]
        public void SaveCompatibility_RejectsMissingCampaignChild(string first, string second)
        {
            var campaign = LoadCampaignB();
            var loop = new StoryLoopState();
            loop.children.Add(new ChildProgressEntry { key = first });
            loop.children.Add(new ChildProgressEntry { key = second });
            var data = new Blackwood.Core.SaveData { m0StateJson = loop.ToJson() };

            Assert.That(StoryLoopState.FromJson(data.m0StateJson, campaign), Is.Null);
            Assert.That(Blackwood.Core.SaveData.FromJson(data.ToJson(), campaign), Is.Null);
        }

        [TestCase(-1)]
        [TestCase(0)]
        [TestCase(6)]
        public void SaveCompatibility_RejectsInvalidChildStage(int stage)
        {
            var campaign = LoadCampaignB();
            var loop = new StoryLoopState();
            loop.children.Add(new ChildProgressEntry { key = "ollie" });
            loop.children.Add(new ChildProgressEntry { key = "toby", stage = (ChildStage)stage });
            var data = new Blackwood.Core.SaveData { m0StateJson = loop.ToJson() };

            Assert.That(StoryLoopState.FromJson(data.m0StateJson, campaign), Is.Null);
            Assert.That(Blackwood.Core.SaveData.FromJson(data.ToJson(), campaign), Is.Null);
        }

        [Test]
        public void SaveCompatibility_PreservesRemainingCalmAcrossClocks()
        {
            var saved = StoryLoopState.FromJson("{\"currentDay\":1,\"children\":[{\"key\":\"ollie\",\"counterCalmUntil\":125},{\"key\":\"toby\",\"counterCalmUntil\":80},{\"key\":\"anna\"}]}");
            var data = Blackwood.Core.SaveData.FromJson(new Blackwood.Core.SaveData
            {
                hasStoryClock = true,
                storyClockSeconds = 100f,
                m0StateJson = saved.ToJson()
            }.ToJson());
            var restored = StoryLoopState.FromJson(data.m0StateJson);
            restored.RebaseCalmTimers(3f, data.storyClockSeconds);
            Assert.That(restored.children[0].counterCalmUntil, Is.EqualTo(28f));
            Assert.That(restored.children[1].counterCalmUntil, Is.Zero);
            Assert.That(restored.children[2].counterCalmUntil, Is.Zero);
        }

        [Test]
        public void SaveWrite_ReplaceIsAtomicAndKeepsPreviousSaveOnFailure()
        {
            var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), System.Guid.NewGuid().ToString("N")));
            string path = Path.Combine(directory.FullName, "regression.json");
            try
            {
                Blackwood.Core.SaveSystem.WriteAtomically(path, "{\"version\":1}");
                Assert.Throws<System.ArgumentNullException>(() => Blackwood.Core.SaveSystem.WriteAtomically(path, null));
                Assert.That(File.ReadAllText(path), Is.EqualTo("{\"version\":1}"));
                Assert.That(directory.GetFiles(), Has.Length.EqualTo(1));
                Blackwood.Core.SaveSystem.WriteAtomically(path, "{\"version\":2}");
                Assert.That(File.ReadAllText(path), Is.EqualTo("{\"version\":2}"));
            }
            finally
            {
                directory.Delete(true);
            }
        }
    }
}

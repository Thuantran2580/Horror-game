using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Blackwood.EditorTools;
using Blackwood.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blackwood.Tests
{
    /// <summary>
    /// Bộ kiểm tra EditMode cho kịch bản v11 (mốc M0b): kiểm định importer JSON -> ScriptableObject
    /// và toàn bộ quy tắc logic từ Tools/Story/kb7..kb11_checks.py + kiểm thử đột biến âm tính.
    /// </summary>
    public class StorySpecV11Tests
    {
        private readonly List<Object> tempObjects = new List<Object>();
        private StorySpecAsset freshParsed;

        [TearDown]
        public void TearDown()
        {
            for (int i = tempObjects.Count - 1; i >= 0; i--)
                if (tempObjects[i] != null)
                    Object.DestroyImmediate(tempObjects[i]);
            tempObjects.Clear();
            freshParsed = null;
        }

        private StorySpecAsset GetFreshSpec()
        {
            if (freshParsed != null) return freshParsed;
            string fullPath = Path.GetFullPath(BlackwoodStoryImporter.DefaultJsonPath);
            Assert.IsTrue(File.Exists(fullPath), "Không tìm thấy file JSON: " + fullPath);

            var spec = ScriptableObject.CreateInstance<StorySpecAsset>();
            tempObjects.Add(spec);
            BlackwoodStoryImporter.ParseJsonIntoAsset(File.ReadAllText(fullPath, System.Text.Encoding.UTF8), spec, _ =>
            {
                var c = ScriptableObject.CreateInstance<StoryChildAsset>();
                tempObjects.Add(c);
                return c;
            });
            freshParsed = spec;
            return spec;
        }

        private StorySpecAsset CloneSpec(StorySpecAsset source)
        {
            var clone = source.CloneInMemory();
            tempObjects.Add(clone);
            foreach (var c in clone.children)
                if (c != null) tempObjects.Add(c);
            return clone;
        }

        private static void AssertAllPassed(List<StoryCheckResult> results)
        {
            var fails = results.Where(r => !r.Passed)
                .Select(r => $"[{r.Category}] {r.Name}" + (string.IsNullOrEmpty(r.Detail) ? "" : $" ({r.Detail})"))
                .ToList();
            Assert.IsEmpty(fails, "Kiểm tra logic thất bại:\n" + string.Join("\n", fails));
        }

        [Test]
        public void ImporterJsonAndGeneratedAssetMatch()
        {
            var spec = GetFreshSpec();
            Assert.AreEqual("blackwood-story/11", spec.schema);
            Assert.AreEqual(5, spec.days);
            Assert.AreEqual(7, spec.zones.Count);
            Assert.AreEqual(5, spec.children.Count);
            Assert.AreEqual(2, spec.monsters.Count);
            Assert.AreEqual(12, spec.items.Count);
            Assert.AreEqual(7, spec.milestones.Count);
            Assert.AreEqual(12, spec.packaging.oldBasementLightsMax);

            var saved = AssetDatabase.LoadAssetAtPath<StorySpecAsset>(BlackwoodStoryImporter.DefaultSpecAssetPath);
            Assert.NotNull(saved, "Cần chạy Blackwood/Build/0. Import Story Spec (v11 JSON) để tạo BW_StorySpec_v11.asset");
            Assert.AreEqual(spec.schema, saved.schema);
            Assert.AreEqual(spec.children.Count, saved.children.Count);
            Assert.AreEqual(spec.monsters.Count, saved.monsters.Count);
            Assert.AreEqual(spec.items.Count, saved.items.Count);
            Assert.AreEqual(spec.milestones.Count, saved.milestones.Count);
            for (int i = 0; i < spec.children.Count; i++)
            {
                Assert.NotNull(saved.children[i], "Thiếu StoryChildAsset thứ " + i);
                Assert.AreEqual(spec.children[i].key, saved.children[i].key);
                Assert.AreEqual(spec.children[i].relic.name, saved.children[i].relic.name);
            }
            AssertAllPassed(StorySpecValidator.RunAll(saved));
        }

        [Test]
        public void CoreAndFiveElementsValid()
        {
            var results = StorySpecValidator.RunCategory(GetFreshSpec(), "Core");
            Assert.Greater(results.Count, 0);
            AssertAllPassed(results);
        }

        [Test]
        public void CluesRelicsCountersWishesValid()
        {
            var results = StorySpecValidator.RunCategory(GetFreshSpec(), "ChildrenItems");
            Assert.Greater(results.Count, 0);
            AssertAllPassed(results);
        }

        [Test]
        public void PlanScheduleValid()
        {
            var results = StorySpecValidator.RunCategory(GetFreshSpec(), "Plan");
            Assert.Greater(results.Count, 0);
            AssertAllPassed(results);
        }

        [Test]
        public void ModesAiPlatformsPackagingValid()
        {
            var results = StorySpecValidator.RunCategory(GetFreshSpec(), "ModesAiPkg");
            Assert.Greater(results.Count, 0);
            AssertAllPassed(results);
        }

        [Test]
        public void ClosedLoopJulianCoopValid()
        {
            var results = StorySpecValidator.RunCategory(GetFreshSpec(), "ClosedLoop");
            Assert.Greater(results.Count, 0);
            AssertAllPassed(results);
        }

        [Test]
        public void TimelineTextProductionAccessibilityValid()
        {
            var results = StorySpecValidator.RunCategory(GetFreshSpec(), "TimelineProd");
            Assert.Greater(results.Count, 0);
            AssertAllPassed(results);
        }

        [Test]
        public void TwoMonstersAndNoModelKidsValid()
        {
            var results = StorySpecValidator.RunCategory(GetFreshSpec(), "V11Monsters");
            Assert.Greater(results.Count, 0);
            AssertAllPassed(results);
        }

        [Test]
        public void NegativeMutationsMustFailValidator()
        {
            var baseSpec = GetFreshSpec();

            void ExpectFail(string label, Action<StorySpecAsset> mutate)
            {
                var m = CloneSpec(baseSpec);
                mutate(m);
                var fails = StorySpecValidator.RunAll(m).Where(r => !r.Passed).ToList();
                Assert.Greater(fails.Count, 0, "Đột biến không bị bắt lỗi: " + label);
            }

            ExpectFail("3 quái", m => m.monsters.Add(new StoryMonsterDef { key = "extra" }));
            ExpectFail("Chồng lãnh thổ tầng trệt", m => m.GetMonster("demon").zones.Add("tret"));
            ExpectFail("Tầng hầm không quái canh", m => m.GetMonster("peake").zones.Remove("ham"));
            ExpectFail("Quái vào Nhà Hale", m => m.rules.monstersEnterHale = true);
            ExpectFail("Vật gọi hồn sai hành", m => m.GetChild("ollie").counter.element = "Hỏa");
            ExpectFail("Manh mối sao chỉ đọc ban đêm", m => m.GetChild("ollie").clues.First(c => c.star).nightOnly = true);
            ExpectFail("Còn chữ 'truy sát'", m => m.GetChild("ollie").help = "Ollie dừng truy sát người chơi");
            ExpectFail("Bỏ trần tốc độ quái", m => m.rules.monsterSpeedCap = 0f);
            ExpectFail("Con quỷ mất trùm hầm tế", m => m.GetMonster("demon").finalNightZone = "");
            ExpectFail("Lộ trình trễ sang đêm cuối", m => m.plan[m.plan.Count - 1].night = m.days);
        }
    }
}

using Blackwood.AI;
using Blackwood.Story;
using NUnit.Framework;
using UnityEngine;

namespace Blackwood.Tests
{
    public class HorrorDirectorTests
    {
        [TestCase(1, 1f, 1f, 1f, 1f, 1f)]
        [TestCase(2, 1.15f, 1.3f, 1.1f, 0.7f, 0.8f)]
        public void PartySizeSelectsAllMultipliers(int count, float speed, float hearing, float sight, float rest, float blind)
        {
            var result = HorrorDirector.ForParty(count, new HorrorDirector.Coop(1.15f, 1.3f, 1.1f, 0.7f, 0.8f));
            Assert.That(result.Speed, Is.EqualTo(speed));
            Assert.That(result.Hearing, Is.EqualTo(hearing));
            Assert.That(result.Sight, Is.EqualTo(sight));
            Assert.That(result.Rest, Is.EqualTo(rest));
            Assert.That(result.Blind, Is.EqualTo(blind));
        }

        [Test]
        public void PrefersIsolatedThenNoisierVisiblePlayer()
        {
            var alone = HorrorDirector.Reason(12.1f, 12f, 0f);
            var loud = HorrorDirector.Reason(8f, 12f, 12f);
            var quiet = HorrorDirector.Reason(12f, 12f, 0f);
            Assert.That(alone, Is.EqualTo(HorrorDirector.TargetReason.Isolated));
            Assert.That(HorrorDirector.Prefer(alone, 0f, 150f, loud, 12f, 4f));
            Assert.That(HorrorDirector.Prefer(loud, 12f, 64f, quiet, 0f, 4f));
            Assert.That(HorrorDirector.Prefer(loud, 12f, 64f, loud, 4f, 4f));
        }

        [Test]
        public void HighTensionEasesPatrolWithinConfiguredLimits()
        {
            var director = new HorrorDirector();
            for (int i = 0; i < 120; i++)
                director.Tick(1f, false, false, 2, 2, 1f, 0.15f, 0.25f, 0.45f);
            Assert.That(director.NearbyVisitChance, Is.GreaterThan(0.4f));
            float speed = director.PatrolSpeed;
            for (int i = 0; i < 60; i++)
                director.Tick(1f, true, i % 2 == 0, 1, 2, 0f, 0.15f, 0.25f, 0.45f);
            Assert.That(director.Tension, Is.GreaterThan(0.8f));
            Assert.That(director.PatrolSpeed, Is.InRange(0.85f, speed));
            Assert.That(director.PatrolRest, Is.InRange(1f, 1.25f));
            Assert.That(director.NearbyVisitChance, Is.Zero);
        }

        [Test]
        public void PromptUsesChildVoiceAndOnlyReadClues()
        {
            var child = ScriptableObject.CreateInstance<StoryChildAsset>();
            try
            {
                child.shortName = "Ollie";
                child.age = 7;
                child.trait = "nhút nhát";
                child.death = "chết đuối";
                child.wish.desire = "nhớ em gái";
                child.wish.where = "gầm bàn";
                child.lines.AddRange(new[] { "Một", "Hai", "Ba", "Bốn", "Năm", "Sáu" });
                child.clues.Add(new StoryClueDef { reveals = "Đã đọc", where = "Ngăn kéo" });
                child.clues.Add(new StoryClueDef { reveals = "Chưa đọc" });
                var progress = new ChildProgressEntry();
                progress.readClues.AddRange(new[] { 0, 99 });
                string prompt = ChildConversationPrompt.Build(child, progress, false);
                StringAssert.Contains("Vietnamese", prompt);
                StringAssert.Contains("age 7", prompt);
                StringAssert.Contains(child.death, prompt);
                StringAssert.Contains(child.wish.desire, prompt);
                StringAssert.Contains("Năm", prompt);
                StringAssert.Contains("Đã đọc", prompt);
                StringAssert.DoesNotContain("Sáu", prompt);
                StringAssert.DoesNotContain("Chưa đọc", prompt);
                StringAssert.DoesNotContain("gầm bàn", prompt);
                Assert.That(ChildConversationPrompt.ContainsSolution("Ở gầm bàn!", child, progress));
                Assert.That(ChildConversationPrompt.ContainsSolution("Thử mã 1924.", child, progress));
                StringAssert.Contains("English", ChildConversationPrompt.Build(child, progress, true));
            }
            finally { Object.DestroyImmediate(child); }
        }

        [Test]
        public void AnswerKeepsVietnameseAndAtMostTwoSentences()
        {
            Assert.That(ChildConversationPrompt.CleanAnswer("  Tớ sợ. 🕯\nAnh à! Câu thứ ba."),
                Is.EqualTo("Tớ sợ. Anh à!"));
        }
    }
}

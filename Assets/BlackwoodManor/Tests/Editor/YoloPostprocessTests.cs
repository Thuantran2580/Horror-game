using System.Collections.Generic;
using Blackwood.AI;
using NUnit.Framework;

namespace Blackwood.Tests
{
    public sealed class YoloPostprocessTests
    {
        private readonly List<YoloPostprocess.Detection> candidates = new();
        private readonly List<YoloPostprocess.Detection> results = new();

        [Test]
        public void DecodeUsesHighestClassScoreAndConfidenceThreshold()
        {
            float[] output =
            {
                32, 48, 30, 40, 20, 20, 12, 10,
                .1f, .1f, .4f, .2f, .8f, .15f, .2f, .19f, .1f, .1f
            };
            YoloPostprocess.Decode(output, 2, new(64, 64, 64), .25f, .45f, candidates, results);
            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].ClassId, Is.EqualTo(2));
            Assert.That(results[0].Score, Is.EqualTo(.8f));
            Assert.That(results[0].Left, Is.EqualTo(22f / 64f).Within(.0001f));
        }

        [Test]
        public void NmsSuppressesLowerScoreOnlyForOverlappingSameClass()
        {
            float[] output =
            {
                34, 32, 33, 9, 32, 32, 32, 9, 20, 20, 20, 10, 20, 20, 20, 10,
                .7f, .9f, .15f, .6f, .01f, .1f, .8f, .01f, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0
            };
            YoloPostprocess.Decode(output, 4, new(64, 64, 64), .25f, .45f, candidates, results);
            Assert.That(results.Count, Is.EqualTo(3));
            Assert.That(results[0].Score, Is.EqualTo(.9f));
            Assert.That(results[1].ClassId, Is.EqualTo(1));
            Assert.That(results[2].Score, Is.EqualTo(.6f));
        }

        [TestCase(640, 1920, 1080, 0, 140)]
        [TestCase(320, 1080, 1920, 70, 0)]
        [TestCase(320, 319, 320, 0, 0)]
        public void InverseLetterboxClampsToVisibleImage(int side, int width, int height, int padX, int padY)
        {
            var box = new YoloPostprocess.Letterbox(side, width, height);
            Assert.That(box.Left, Is.EqualTo(padX));
            Assert.That(box.Top, Is.EqualTo(padY));
            float[] output = { padX + box.Width * .25f, padY + box.Height * .5f,
                box.Width * .75f, box.Height * .5f, 0f, .9f, 0f, 0f, 0f };

            YoloPostprocess.Decode(output, 1, box, .25f, .45f, candidates, results);
            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].Left, Is.EqualTo(0f));
            Assert.That(results[0].Top, Is.EqualTo(.25f).Within(.001f));
            Assert.That(results[0].Right, Is.EqualTo(.625f).Within(.001f));
            Assert.That(results[0].Bottom, Is.EqualTo(.75f).Within(.001f));
        }
    }
}

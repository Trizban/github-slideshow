using EightBallCricket.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace EightBallCricket.Tests
{
    public class SwipeTrackerTests
    {
        private const float ScreenWidth = 1080f;
        private readonly BattingSettings cfg = new BattingSettings();

        private Swipe Drag(Vector2 travel, float seconds)
        {
            var tracker = new SwipeTracker();
            var start = new Vector2(540f, 600f);
            tracker.Begin(start, 0f);
            for (int i = 1; i <= 30; i++) tracker.Add(start + travel * (i / 30f), seconds * i / 30f);
            return tracker.Read(ScreenWidth, cfg);
        }

        [TestCase(0f, 300f, 0f)]
        [TestCase(300f, 300f, 45f)]
        [TestCase(300f, 0f, 90f)]
        [TestCase(-300f, 0f, -90f)]
        public void AngleFollowsTheFinger(float x, float y, float expected)
        {
            Assert.That(Drag(new Vector2(x, y), 0.3f).Angle, Is.EqualTo(expected).Within(0.1f));
        }

        [Test]
        public void TapIsNotASwipe()
        {
            Assert.IsFalse(Drag(new Vector2(10f, 10f), 0.05f).IsValid);
        }

        [Test]
        public void HoldingTheAimKeepsFullPower()
        {
            var tracker = new SwipeTracker();
            tracker.Begin(Vector2.zero, 0f);
            for (int i = 1; i <= 40; i++) tracker.Add(new Vector2(0f, 480f), 0.2f + i * 0.016f);
            Assert.That(tracker.Read(ScreenWidth, cfg).Power, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void LongerAndFasterSwipesHaveMorePower()
        {
            float shortSlow = Drag(new Vector2(0f, 150f), 1f).Power;
            float longSlow = Drag(new Vector2(0f, 400f), 1f).Power;
            float longFast = Drag(new Vector2(0f, 400f), 0.12f).Power;
            Assert.Less(shortSlow, longSlow);
            Assert.Less(longSlow, longFast);
            Assert.LessOrEqual(longFast, 1f);
        }
    }
}

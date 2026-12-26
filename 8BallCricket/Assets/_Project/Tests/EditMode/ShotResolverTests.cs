using EightBallCricket.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace EightBallCricket.Tests
{
    public class ShotResolverTests
    {
        private readonly BattingSettings cfg = new BattingSettings();
        private readonly BallPhysicsSettings ballCfg = new BallPhysicsSettings();

        private ShotResult Play(float angle, float power, float error, float x = 0.15f, float y = 0.6f)
        {
            return ShotResolver.Resolve(new ShotRequest
            {
                Angle = angle,
                Power = power,
                TimingError = error,
                BallPosition = new Vector3(x, y, FieldGeometry.ContactPlaneZ),
                BallVelocity = new Vector3(0f, 1f, -24f)
            }, cfg);
        }

        private static float Bearing(Vector3 v)
        {
            return Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        }

        [Test]
        public void PerfectTimingGoesExactlyWhereSwiped([Values(-120f, -60f, 0f, 45f, 90f, 135f)] float angle)
        {
            ShotResult shot = Play(angle, 0.5f, 0f);
            Assert.AreEqual(TimingRating.Perfect, shot.Rating);
            Assert.That(Bearing(shot.Velocity), Is.EqualTo(angle).Within(0.1f));
        }

        [TestCase(0.02f, TimingRating.Perfect)]
        [TestCase(-0.06f, TimingRating.Good)]
        [TestCase(-0.12f, TimingRating.Early)]
        [TestCase(0.12f, TimingRating.Late)]
        [TestCase(0.3f, TimingRating.Miss)]
        [TestCase(-0.3f, TimingRating.Miss)]
        public void TimingIsRated(float error, TimingRating expected)
        {
            Assert.AreEqual(expected, Play(0f, 0f, error).Rating);
        }

        [Test]
        public void EarlyGoesToLegAndLateGoesToOff()
        {
            Assert.Less(Bearing(Play(0f, 0.2f, -0.11f).Velocity), -10f);
            Assert.Greater(Bearing(Play(0f, 0.2f, 0.11f).Velocity), 10f);
        }

        [Test]
        public void BigShotsHaveSmallerTimingWindow()
        {
            const float error = 0.12f;
            Assert.AreNotEqual(TimingRating.Miss, Play(0f, 0f, error).Rating);
            Assert.AreEqual(TimingRating.Miss, Play(0f, 1f, error).Rating);
        }

        [Test]
        public void BallOutOfReachIsMissed()
        {
            Assert.IsFalse(Play(0f, 0.5f, 0f, 1.25f).Contact);
            Assert.IsFalse(Play(0f, 0.5f, 0f, 0f, 2.2f).Contact);
        }

        [Test]
        public void WellTimedFullPowerClearsTheRopeAndLowPowerDoesNot()
        {
            Assert.IsTrue(CrossesRope(Play(0f, 1f, 0f), true));
            Assert.IsTrue(CrossesRope(Play(60f, 0.6f, 0f), false));
            Assert.IsFalse(CrossesRope(Play(0f, 0.15f, 0f), false));
            Assert.IsFalse(CrossesRope(Play(0f, 0.9f, -0.1f), true), "a badly timed slog should not carry for six");
        }

        private bool CrossesRope(ShotResult shot, bool onTheFull)
        {
            var s = new BallState { Position = new Vector3(0.15f, 0.6f, FieldGeometry.ContactPlaneZ), Velocity = shot.Velocity };
            while (!s.IsStopped && s.Time < 30f)
            {
                BallSimulator.Step(ref s, ballCfg);
                if (onTheFull && s.Bounces > 0) return false;
                if (FieldGeometry.IsOverBoundary(s.Position)) return true;
            }
            return false;
        }
    }
}

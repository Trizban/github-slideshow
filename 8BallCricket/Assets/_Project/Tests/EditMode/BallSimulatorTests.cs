using EightBallCricket.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace EightBallCricket.Tests
{
    public class BallSimulatorTests
    {
        private static readonly Vector3 Hand = new Vector3(0.33f, 2.1f, 19f);
        private readonly BallPhysicsSettings cfg = new BallPhysicsSettings();

        private BallState Deliver(float line, float length, float kph, float swing = 0f, float spin = 0f)
        {
            var s = new BallState { Position = Hand, SwingAcceleration = swing, SpinDeviation = spin };
            DeliverySolver.AimAt(ref s, new Vector3(line, cfg.ballRadius, length), kph / 3.6f, cfg);
            return s;
        }

        [Test]
        public void DeliveryPitchesWhereItWasAimed(
            [Values(1.5f, 4f, 9f)] float length, [Values(-0.1f, 0.4f, 1.25f)] float line,
            [Values(85f, 118f, 145f)] float kph, [Values(-6f, 0f, 6f)] float swing)
        {
            Vector3 landed = BallPredictor.FirstBounce(Deliver(line, length, kph, swing), cfg);
            Assert.That(landed.z, Is.EqualTo(length).Within(0.2f));
            Assert.That(landed.x, Is.EqualTo(line).Within(0.03f));
        }

        [Test]
        public void ShorterBallsArriveHigher()
        {
            BallState full, good, shortBall;
            Assert.IsTrue(BallPredictor.TryReachPlane(Deliver(0f, 3f, 110f), cfg, 0f, out full));
            Assert.IsTrue(BallPredictor.TryReachPlane(Deliver(0f, 6f, 110f), cfg, 0f, out good));
            Assert.IsTrue(BallPredictor.TryReachPlane(Deliver(0f, 9f, 110f), cfg, 0f, out shortBall));
            Assert.Less(full.Position.y, good.Position.y);
            Assert.Less(good.Position.y, shortBall.Position.y);
        }

        [Test]
        public void SpinTurnsTheBallOffThePitch()
        {
            BallState straight, turned;
            BallPredictor.TryReachPlane(Deliver(0f, 5f, 80f), cfg, 0f, out straight);
            BallPredictor.TryReachPlane(Deliver(0f, 5f, 80f, 0f, 2f), cfg, 0f, out turned);
            Assert.Greater(turned.Position.x, straight.Position.x + 0.2f);
        }

        [Test]
        public void EveryStruckBallComesToRestAboveGround([Values(5f, 20f, 40f)] float speed, [Values(-5f, 3f, 45f)] float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            var s = new BallState { Position = new Vector3(0f, 0.6f, 1.6f), Velocity = new Vector3(0f, Mathf.Sin(r), Mathf.Cos(r)) * speed };
            float previousSpeed = float.MaxValue;
            while (!s.IsStopped && s.Time < 30f)
            {
                BallSimulator.Step(ref s, cfg);
                Assert.GreaterOrEqual(s.Position.y, cfg.ballRadius - 0.0001f);
                if (!s.Rolling) continue;
                Assert.LessOrEqual(s.Velocity.magnitude, previousSpeed);
                previousSpeed = s.Velocity.magnitude;
            }
            Assert.IsTrue(s.IsStopped, "ball never stopped");
        }

        [Test]
        public void SlowBallThatDiesReportsUnreachable()
        {
            var s = new BallState { Position = new Vector3(0f, 0.036f, 15f), Velocity = new Vector3(0f, 0f, -2f), Rolling = true };
            BallState at;
            Assert.IsFalse(BallPredictor.TryReachPlane(s, cfg, 0f, out at));
        }
    }
}

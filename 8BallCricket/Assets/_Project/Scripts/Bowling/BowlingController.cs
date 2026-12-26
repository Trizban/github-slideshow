using EightBallCricket.Core;
using EightBallCricket.Simulation;
using UnityEngine;

namespace EightBallCricket.Bowling
{
    /// <summary>Everything known about a delivery the moment it leaves the hand.</summary>
    public struct DeliveryPlan
    {
        public BallState Release;
        public Vector3 PitchSpot;
        /// <summary>Predicted ball state where the batsman can hit it.</summary>
        public BallState AtBat;
        /// <summary>Predicted ball state in line with the stumps.</summary>
        public BallState AtStumps;
        public bool IsNoBall;
        public float SpeedKph;
        public string Name;
    }

    /// <summary>The computer bowler: chooses a ball, then solves its release.</summary>
    public class BowlingController : MonoBehaviour
    {
        private struct Choice
        {
            public DeliveryProfile Profile;
            public Vector3 Spot;
            public float SpeedKph;
            public bool IsNoBall;
        }

        private GameSettings settings;
        private Choice next;

        public bool NextIsNoBall { get { return next.IsNoBall; } }

        public void Initialize(GameSettings gameSettings)
        {
            settings = gameSettings;
        }

        /// <summary>Decides the next ball before the run-up starts, so the bowler can overstep.</summary>
        public void ChooseDelivery()
        {
            BowlingSettings cfg = settings.bowling;
            DeliveryProfile profile = cfg.deliveries[Random.Range(0, cfg.deliveries.Length)];
            bool wide = Random.value < cfg.wideChance;
            float line = wide ? cfg.wideLine : Random.Range(profile.line.x, profile.line.y);

            next = new Choice
            {
                Profile = profile,
                Spot = new Vector3(line, settings.ball.ballRadius, Random.Range(profile.length.x, profile.length.y)),
                SpeedKph = Random.Range(profile.speedKph.x, profile.speedKph.y),
                IsNoBall = !wide && Random.value < cfg.noBallChance
            };
        }

        public DeliveryPlan Release(Vector3 handPosition)
        {
            var state = new BallState
            {
                Position = handPosition,
                SwingAcceleration = next.Profile.swing,
                SpinDeviation = next.Profile.spin
            };
            DeliverySolver.AimAt(ref state, next.Spot, next.SpeedKph / 3.6f, settings.ball);

            var plan = new DeliveryPlan
            {
                Release = state,
                PitchSpot = next.Spot,
                IsNoBall = next.IsNoBall,
                SpeedKph = next.SpeedKph,
                Name = next.Profile.displayName
            };
            BallPredictor.TryReachPlane(state, settings.ball, FieldGeometry.ContactPlaneZ, out plan.AtBat);
            BallPredictor.TryReachPlane(state, settings.ball, 0f, out plan.AtStumps);
            return plan;
        }

        /// <summary>Judged only when the bat has not touched the ball.</summary>
        public bool IsWide(DeliveryPlan plan)
        {
            float x = plan.AtStumps.Position.x;
            return x > settings.bowling.wideLimitOff || x < -settings.bowling.wideLimitLeg;
        }
    }
}

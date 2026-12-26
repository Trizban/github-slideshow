using System;
using EightBallCricket.Ball;
using EightBallCricket.Bowling;
using EightBallCricket.Core;
using EightBallCricket.Input;
using EightBallCricket.Simulation;
using UnityEngine;

namespace EightBallCricket.Batting
{
    /// <summary>Connects the player's swipe to the batsman and, if timed well, to the ball.</summary>
    public class BattingController : MonoBehaviour
    {
        private BattingSettings cfg;
        private BallPhysicsController ball;
        private BatsmanView batsman;
        private DeliveryPlan delivery;
        private bool ballIsLive;
        private bool hasSwung;

        /// <summary>Raised when the swing is judged, which is when the finger lifts.</summary>
        public event Action<ShotResult> SwingJudged;

        public bool CanAim { get; private set; }

        public void Initialize(GameSettings settings, BallPhysicsController ballController, BatsmanView view, InputManager input)
        {
            cfg = settings.batting;
            ball = ballController;
            batsman = view;
            input.SwipeChanged += OnSwipeChanged;
            input.SwipeReleased += OnSwipeReleased;
        }

        /// <summary>A new ball is coming: back to stance, aiming allowed.</summary>
        public void Prepare()
        {
            hasSwung = false;
            ballIsLive = false;
            CanAim = true;
            batsman.ReturnToStance();
        }

        public void BeginDelivery(DeliveryPlan plan)
        {
            delivery = plan;
            ballIsLive = true;
        }

        /// <summary>The ball is dead: no more swings.</summary>
        public void EndDelivery()
        {
            ballIsLive = false;
            CanAim = false;
            batsman.CancelAim();
        }

        private void OnSwipeChanged(Swipe swipe)
        {
            if (!CanAim || hasSwung) return;
            if (swipe.IsValid) batsman.SetAim(swipe.Angle, swipe.Power);
            else batsman.CancelAim();
        }

        private void OnSwipeReleased(Swipe swipe)
        {
            if (!CanAim || hasSwung) return;
            // Lifting before the bowler lets go is a change of mind, not a shot.
            if (!swipe.IsValid || !ballIsLive)
            {
                batsman.CancelAim();
                return;
            }
            Swing(swipe);
        }

        private void Swing(Swipe swipe)
        {
            hasSwung = true;
            CanAim = false;

            float now = ball.Clock;
            float untilArrival = delivery.AtBat.Time - now;
            var request = new ShotRequest
            {
                Angle = swipe.Angle,
                Power = swipe.Power,
                TimingError = cfg.swingSeconds - untilArrival,
                BallPosition = delivery.AtBat.Position,
                BallVelocity = delivery.AtBat.Velocity
            };

            ShotResult result = ShotResolver.Resolve(request, cfg);
            if (result.Contact && untilArrival > 0f)
            {
                // The rating already carries the timing error, so the bat is paced to meet the ball.
                batsman.Swing(swipe.Angle, swipe.Power, request.BallPosition, untilArrival);
                ball.ScheduleHit(delivery.AtBat.Time, result.Velocity);
            }
            else
            {
                result = new ShotResult { Rating = TimingRating.Miss };
                batsman.Swing(swipe.Angle, swipe.Power, MissPoint(request.BallPosition), cfg.swingSeconds);
            }

            if (SwingJudged != null) SwingJudged(result);
        }

        private static Vector3 MissPoint(Vector3 ballPosition)
        {
            return new Vector3(Mathf.Clamp(ballPosition.x, -0.3f, 0.6f), Mathf.Clamp(ballPosition.y, 0.25f, 1.2f), FieldGeometry.ContactPlaneZ);
        }
    }
}

using System;
using EightBallCricket.Core;
using EightBallCricket.Simulation;
using UnityEngine;

namespace EightBallCricket.Ball
{
    /// <summary>Owns the live ball: held by the bowler, then flying under BallSimulator.</summary>
    [DefaultExecutionOrder(-10)]
    public class BallPhysicsController : MonoBehaviour
    {
        private BallPhysicsSettings cfg;
        private Transform holder;
        private BallState state;
        private bool flying;
        private float accumulator;
        private bool hitScheduled;
        private float hitTime;
        private Vector3 hitVelocity;
        private bool passedStumps;
        private bool overBoundary;
        private bool stopRaised;
        private TrailRenderer trail;

        public event Action Struck;
        public event Action Bounced;
        public event Action HitStumps;
        /// <summary>True when the ball cleared the rope without bouncing.</summary>
        public event Action<bool> CrossedBoundary;
        public event Action Stopped;

        public BallState State { get { return state; } }
        public bool HasBeenStruck { get; private set; }
        public int BouncesSinceHit { get; private set; }

        /// <summary>Seconds since release, including time not yet consumed by a fixed step.</summary>
        public float Clock { get { return state.Time + accumulator; } }

        public void Initialize(GameSettings settings, TrailRenderer ballTrail)
        {
            cfg = settings.ball;
            trail = ballTrail;
        }

        public void AttachTo(Transform socket)
        {
            holder = socket;
            flying = false;
            hitScheduled = false;
            HasBeenStruck = false;
            BouncesSinceHit = 0;
            passedStumps = false;
            overBoundary = false;
            stopRaised = false;
            trail.emitting = false;
            trail.Clear();
            transform.position = socket.position;
        }

        public void Launch(BallState release)
        {
            state = release;
            accumulator = 0f;
            holder = null;
            flying = true;
            transform.position = state.Position;
            trail.Clear();
            trail.emitting = true;
        }

        /// <summary>Replaces the ball's velocity when its clock reaches <paramref name="time"/>.</summary>
        public void ScheduleHit(float time, Vector3 velocity)
        {
            hitScheduled = true;
            hitTime = time;
            hitVelocity = velocity;
        }

        private void Update()
        {
            if (!flying) return;
            accumulator += Time.deltaTime;
            while (accumulator >= BallSimulator.StepSeconds)
            {
                accumulator -= BallSimulator.StepSeconds;
                StepOnce();
            }
            // Extrapolate the remainder so motion stays smooth at any frame rate.
            Vector3 shown = state.Position + state.Velocity * accumulator;
            shown.y = Mathf.Max(shown.y, cfg.ballRadius);
            transform.position = shown;
            transform.Rotate(new Vector3(state.Velocity.z, 0f, -state.Velocity.x) * (Time.deltaTime * 90f), Space.World);
        }

        private void LateUpdate()
        {
            if (!flying && holder != null) transform.position = holder.position;
        }

        private void StepOnce()
        {
            if (hitScheduled && state.Time >= hitTime)
            {
                hitScheduled = false;
                HasBeenStruck = true;
                state.Velocity = hitVelocity;
                state.Rolling = false;
                // Swing and pitch turn belong to the delivery, not to the shot.
                state.SwingAcceleration = 0f;
                state.SpinDeviation = 0f;
                if (Struck != null) Struck();
            }

            if (BallSimulator.Step(ref state, cfg))
            {
                if (HasBeenStruck) BouncesSinceHit++;
                if (Bounced != null) Bounced();
            }

            if (!HasBeenStruck) CheckStumps();
            else if (!overBoundary) CheckBoundary();

            if (!stopRaised && state.IsStopped)
            {
                stopRaised = true;
                if (Stopped != null) Stopped();
            }
        }

        private void CheckStumps()
        {
            if (passedStumps || state.Position.z > 0f) return;
            passedStumps = true;
            if (!FieldGeometry.HitsStumps(state.Position.x, state.Position.y, cfg.ballRadius)) return;
            state.Velocity = new Vector3(state.Position.x * 12f, 1.6f, state.Velocity.z * 0.3f);
            if (HitStumps != null) HitStumps();
        }

        private void CheckBoundary()
        {
            if (!FieldGeometry.IsOverBoundary(state.Position)) return;
            overBoundary = true;
            if (CrossedBoundary != null) CrossedBoundary(BouncesSinceHit == 0);
        }
    }
}

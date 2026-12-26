using UnityEngine;

namespace EightBallCricket.Simulation
{
    public struct BallState
    {
        public Vector3 Position;
        public Vector3 Velocity;
        /// <summary>Seconds since the ball was released.</summary>
        public float Time;
        public int Bounces;
        public bool Rolling;
        /// <summary>Sideways acceleration (m/s^2, world X) applied until the first bounce.</summary>
        public float SwingAcceleration;
        /// <summary>Sideways speed (m/s, world X) added by the first bounce on the pitch.</summary>
        public float SpinDeviation;

        public bool IsStopped { get { return Rolling && Velocity.sqrMagnitude < 0.0001f; } }
    }

    /// <summary>
    /// Fixed-step ball integrator, shared by the live ball and by every prediction, so what the
    /// game predicts is exactly what happens. A custom integrator is used instead of a Rigidbody
    /// because a 100+ km/h ball tunnels through thin colliders and PhysX is not repeatable
    /// enough to judge timing against.
    /// </summary>
    public static class BallSimulator
    {
        public const float StepSeconds = 1f / 240f;

        /// <summary>Advances one fixed step. Returns true if the ball bounced during it.</summary>
        public static bool Step(ref BallState s, BallPhysicsSettings cfg)
        {
            const float dt = StepSeconds;
            s.Time += dt;

            if (s.Rolling)
            {
                Roll(ref s, cfg, dt);
                return false;
            }

            Vector3 acceleration = s.Velocity * (-cfg.airDrag * s.Velocity.magnitude);
            acceleration.y -= cfg.gravity;
            if (s.Bounces == 0) acceleration.x += s.SwingAcceleration;

            s.Velocity += acceleration * dt;
            s.Position += s.Velocity * dt;

            if (s.Position.y > cfg.ballRadius || s.Velocity.y >= 0f) return false;
            Bounce(ref s, cfg);
            return true;
        }

        private static void Roll(ref BallState s, BallPhysicsSettings cfg, float dt)
        {
            float speed = s.Velocity.magnitude;
            float newSpeed = Mathf.Max(0f, speed - cfg.rollingDeceleration * dt);
            s.Velocity = speed > 0.0001f ? s.Velocity * (newSpeed / speed) : Vector3.zero;
            s.Position += s.Velocity * dt;
            s.Position.y = cfg.ballRadius;
        }

        private static void Bounce(ref BallState s, BallPhysicsSettings cfg)
        {
            bool onPitch = FieldGeometry.IsOnPitch(s.Position);
            float restitution = onPitch ? cfg.pitchRestitution : cfg.outfieldRestitution;
            float friction = onPitch ? cfg.pitchFriction : cfg.outfieldFriction;

            float impact = -s.Velocity.y;
            Vector3 along = new Vector3(s.Velocity.x, 0f, s.Velocity.z);
            float speed = along.magnitude;
            if (speed > 0.0001f)
            {
                // Coulomb friction impulse, capped where a solid sphere would start pure rolling.
                float loss = Mathf.Min(friction * (1f + restitution) * impact, speed * 2f / 7f);
                along *= (speed - loss) / speed;
            }
            if (s.Bounces == 0 && onPitch) along.x += s.SpinDeviation;

            float up = impact * restitution;
            s.Bounces++;
            s.Position.y = cfg.ballRadius;
            s.Rolling = up < cfg.rollThreshold;
            s.Velocity = new Vector3(along.x, s.Rolling ? 0f : up, along.z);
        }
    }

    /// <summary>Forward simulation helpers built on <see cref="BallSimulator"/>.</summary>
    public static class BallPredictor
    {
        /// <summary>State when the ball, travelling towards -Z, reaches the plane z = planeZ.</summary>
        public static bool TryReachPlane(BallState s, BallPhysicsSettings cfg, float planeZ, out BallState at)
        {
            const float maxSeconds = 4f;
            float limit = s.Time + maxSeconds;
            while (s.Time < limit && !s.IsStopped)
            {
                if (s.Position.z <= planeZ) { at = s; return true; }
                BallSimulator.Step(ref s, cfg);
            }
            at = s;
            return false;
        }

        /// <summary>Where the ball first touches the ground.</summary>
        public static Vector3 FirstBounce(BallState s, BallPhysicsSettings cfg)
        {
            const float maxSeconds = 10f;
            float limit = s.Time + maxSeconds;
            while (s.Time < limit)
            {
                if (BallSimulator.Step(ref s, cfg)) break;
            }
            return s.Position;
        }
    }
}

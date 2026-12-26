using UnityEngine;

namespace EightBallCricket.Simulation
{
    /// <summary>Finds the release velocity that pitches the ball on a chosen spot.</summary>
    public static class DeliverySolver
    {
        /// <param name="state">Release position, swing and spin must be set. Velocity is written.</param>
        public static void AimAt(ref BallState state, Vector3 pitchSpot, float speed, BallPhysicsSettings cfg)
        {
            float aimX = pitchSpot.x;
            for (int pass = 0; pass < 4; pass++)
            {
                Vector3 flat = new Vector3(aimX - state.Position.x, 0f, pitchSpot.z - state.Position.z).normalized;

                // Landing distance grows with release angle over this range, so bisect on it.
                float low = -35f, high = 15f;
                for (int i = 0; i < 16; i++)
                {
                    float mid = (low + high) * 0.5f;
                    state.Velocity = Direction(flat, mid) * speed;
                    bool landsShort = BallPredictor.FirstBounce(state, cfg).z > pitchSpot.z;
                    if (landsShort) low = mid; else high = mid;
                }

                // Correct the line for swing.
                aimX += pitchSpot.x - BallPredictor.FirstBounce(state, cfg).x;
            }
        }

        private static Vector3 Direction(Vector3 flat, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return flat * Mathf.Cos(radians) + Vector3.up * Mathf.Sin(radians);
        }
    }
}

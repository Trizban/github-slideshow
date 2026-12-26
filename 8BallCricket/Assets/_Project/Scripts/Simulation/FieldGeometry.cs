using UnityEngine;

namespace EightBallCricket.Simulation
{
    /// <summary>
    /// World layout. The striker's stumps are at the origin, the bowler's stumps are at
    /// z = PitchLength and the batsman looks along +Z. For a right-hander the off side is +X.
    /// </summary>
    public static class FieldGeometry
    {
        public const float PitchLength = 20.12f;
        public const float PitchHalfWidth = 1.525f;
        public const float CreaseDistance = 1.22f;
        public const float StumpHeight = 0.711f;
        public const float StumpsHalfWidth = 0.1143f;
        public const float BoundaryRadius = 60f;

        /// <summary>Z of the plane, in front of the popping crease, where the bat meets the ball.</summary>
        public const float ContactPlaneZ = 1.6f;

        public static readonly Vector3 FieldCentre = new Vector3(0f, 0f, PitchLength * 0.5f);

        public static bool IsOnPitch(Vector3 p)
        {
            return Mathf.Abs(p.x) <= PitchHalfWidth && p.z >= -1.5f && p.z <= PitchLength + 1.5f;
        }

        public static bool IsOverBoundary(Vector3 p)
        {
            float dx = p.x - FieldCentre.x;
            float dz = p.z - FieldCentre.z;
            return dx * dx + dz * dz >= BoundaryRadius * BoundaryRadius;
        }

        /// <summary>Would a ball crossing the stump plane at this point touch stumps or bails?</summary>
        public static bool HitsStumps(float x, float y, float ballRadius)
        {
            return Mathf.Abs(x) <= StumpsHalfWidth + ballRadius && y <= StumpHeight + ballRadius;
        }
    }
}

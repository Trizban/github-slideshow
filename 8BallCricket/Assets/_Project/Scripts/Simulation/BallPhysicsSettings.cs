using System;
using UnityEngine;

namespace EightBallCricket.Simulation
{
    /// <summary>Tunable constants for ball flight, bounce and roll. SI units throughout.</summary>
    [Serializable]
    public class BallPhysicsSettings
    {
        [Tooltip("Collision radius of the ball in metres (a real ball is 0.036).")]
        public float ballRadius = 0.036f;
        public float gravity = 9.81f;
        [Tooltip("Quadratic air drag per metre: 0.5 * airDensity * Cd * area / mass.")]
        public float airDrag = 0.0065f;

        [Header("Pitch (hard surface)")]
        [Range(0f, 1f)] public float pitchRestitution = 0.55f;
        [Range(0f, 1f)] public float pitchFriction = 0.22f;

        [Header("Outfield (grass)")]
        [Range(0f, 1f)] public float outfieldRestitution = 0.42f;
        [Range(0f, 1f)] public float outfieldFriction = 0.35f;
        [Tooltip("Deceleration of a rolling ball on grass, m/s^2.")]
        public float rollingDeceleration = 4.2f;
        [Tooltip("When a bounce leaves less vertical speed than this, the ball starts rolling.")]
        public float rollThreshold = 0.7f;
    }
}

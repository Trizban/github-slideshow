using System;
using UnityEngine;

namespace EightBallCricket.Bowling
{
    [Serializable]
    public class BowlingSettings
    {
        public DeliveryProfile[] deliveries = new DeliveryProfile[0];
        [Range(0f, 1f)] public float wideChance = 0.07f;
        [Range(0f, 1f)] public float noBallChance = 0.04f;
        [Tooltip("Line used for a deliberate wide, metres outside off.")]
        public float wideLine = 1.25f;
        [Tooltip("An untouched ball crossing the stumps further out than this is a wide.")]
        public float wideLimitOff = 0.89f;
        public float wideLimitLeg = 0.6f;
    }
}

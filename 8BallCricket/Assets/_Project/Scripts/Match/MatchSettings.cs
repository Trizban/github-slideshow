using System;
using UnityEngine;

namespace EightBallCricket.Match
{
    [Serializable]
    public class MatchSettings
    {
        public int legalBallsPerInnings = 8;
        public int wicketsPerInnings = 3;
        [Tooltip("Phase 1 has no first innings, so the target is drawn from this range.")]
        public int minTarget = 22;
        public int maxTarget = 34;

        [Header("Running between wickets (Phase 1 distance model, metres)")]
        public float singleDistance = 14f;
        public float twoDistance = 30f;
        public float threeDistance = 46f;

        [Header("Pacing (seconds)")]
        public float prepareSeconds = 1.3f;
        public float resultSeconds = 1.9f;
    }
}

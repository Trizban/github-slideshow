using System;
using UnityEngine;

namespace EightBallCricket.Simulation
{
    [Serializable]
    public class BattingSettings
    {
        [Header("Swipe (distances are fractions of screen width)")]
        [Range(0.01f, 0.2f)] public float minSwipe = 0.05f;
        [Range(0.1f, 1f)] public float fullPowerSwipe = 0.42f;
        [Tooltip("Release speed, in screen widths per second, that counts as a full-speed flick.")]
        public float fullPowerSwipeSpeed = 2.5f;
        [Tooltip("How much of the missing power a full-speed flick adds to a short swipe.")]
        [Range(0f, 1f)] public float swipeSpeedWeight = 0.5f;

        [Header("Timing (seconds)")]
        [Tooltip("Ideal gap between lifting the finger and the ball reaching the bat.")]
        public float swingSeconds = 0.12f;
        public float perfectWindow = 0.035f;
        public float goodWindow = 0.085f;
        [Tooltip("Outside this the shot misses completely.")]
        public float contactWindow = 0.14f;
        [Tooltip("Windows shrink to this fraction at full power: big shots are riskier.")]
        [Range(0.3f, 1f)] public float fullPowerWindowScale = 0.72f;

        [Header("Reach at the contact plane (metres, off side positive)")]
        public float reachLegSide = 0.6f;
        public float reachOffSide = 0.95f;
        public float reachHeight = 1.95f;

        [Header("Exit speed and loft")]
        public float minExitSpeed = 9f;
        public float maxExitSpeed = 36f;
        [Tooltip("Power above which the shot starts to go in the air.")]
        [Range(0f, 1f)] public float loftStartsAtPower = 0.55f;
        public float groundShotAngle = 3f;
        public float fullLoftAngle = 36f;
        [Tooltip("Degrees an error at the edge of the contact window drags the shot off line.")]
        public float mistimeDirectionShift = 45f;
    }
}

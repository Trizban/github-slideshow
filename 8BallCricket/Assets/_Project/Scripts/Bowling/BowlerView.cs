using System;
using UnityEngine;

namespace EightBallCricket.Bowling
{
    /// <summary>
    /// What the match needs from a bowler character. Derive from this to replace the placeholder
    /// with a rigged model, then put the prefab in GameManager's Bowler Prefab slot.
    /// </summary>
    public abstract class BowlerView : MonoBehaviour
    {
        /// <summary>The ball follows this transform until release.</summary>
        public abstract Transform BallSocket { get; }

        /// <summary>Raise on the frame the ball should leave the hand.</summary>
        public event Action Released;

        /// <summary>Stand at the top of the run-up.</summary>
        public abstract void GoToMark();

        public abstract void StartRunUp(bool overstep);

        protected void RaiseReleased()
        {
            if (Released != null) Released();
        }
    }
}

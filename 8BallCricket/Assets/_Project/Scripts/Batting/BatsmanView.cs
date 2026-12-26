using UnityEngine;

namespace EightBallCricket.Batting
{
    /// <summary>
    /// What the match needs from a batsman character. Derive from this to replace the placeholder
    /// with a rigged model, then put the prefab in GameManager's Batsman Prefab slot.
    /// </summary>
    public abstract class BatsmanView : MonoBehaviour
    {
        public abstract void ReturnToStance();

        /// <summary>Finger is down: lift the bat opposite the shot direction.</summary>
        public abstract void SetAim(float angle, float power);

        public abstract void CancelAim();

        /// <summary>
        /// Finger lifted: bring the bat through <paramref name="contactPoint"/> exactly
        /// <paramref name="secondsToContact"/> from now, then follow through.
        /// </summary>
        public abstract void Swing(float angle, float power, Vector3 contactPoint, float secondsToContact);
    }
}

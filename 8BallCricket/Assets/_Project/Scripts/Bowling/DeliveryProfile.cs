using UnityEngine;

namespace EightBallCricket.Bowling
{
    /// <summary>One bowling style. Phase 1 ships "Fast"; the other seven are new assets of this type.</summary>
    [CreateAssetMenu(menuName = "8 Ball Cricket/Delivery Profile", fileName = "Delivery_New")]
    public class DeliveryProfile : ScriptableObject
    {
        public string displayName = "Fast";
        [Tooltip("Release speed range in km/h.")]
        public Vector2 speedKph = new Vector2(98f, 118f);
        [Tooltip("Pitching distance from the striker's stumps in metres (small = full, large = short).")]
        public Vector2 length = new Vector2(3.2f, 9f);
        [Tooltip("Line in metres at the pitching point (positive = outside off to a right-hander).")]
        public Vector2 line = new Vector2(-0.08f, 0.42f);
        [Tooltip("Sideways acceleration in the air, m/s^2 (positive = away from a right-hander).")]
        public float swing;
        [Tooltip("Sideways speed added off the pitch, m/s (positive = away from a right-hander).")]
        public float spin;
    }
}

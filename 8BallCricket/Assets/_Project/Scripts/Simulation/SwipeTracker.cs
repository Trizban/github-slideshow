using UnityEngine;

namespace EightBallCricket.Simulation
{
    public struct Swipe
    {
        public Vector2 StartPixels;
        public Vector2 CurrentPixels;
        /// <summary>Degrees: 0 is up the screen, positive to the right.</summary>
        public float Angle;
        /// <summary>0..1 from length and flick speed.</summary>
        public float Power;
        /// <summary>True once the finger has moved far enough to be a deliberate swipe.</summary>
        public bool IsValid;
    }

    /// <summary>Turns raw finger samples into a resolution-independent swipe. Allocation free.</summary>
    public sealed class SwipeTracker
    {
        private const int Capacity = 16;
        private const float SpeedSampleSeconds = 0.08f;

        private readonly Vector2[] positions = new Vector2[Capacity];
        private readonly float[] times = new float[Capacity];
        private int count;
        private int next;
        private Vector2 start;

        public void Begin(Vector2 pixels, float time)
        {
            count = 0;
            next = 0;
            start = pixels;
            Add(pixels, time);
        }

        public void Add(Vector2 pixels, float time)
        {
            positions[next] = pixels;
            times[next] = time;
            next = (next + 1) % Capacity;
            if (count < Capacity) count++;
        }

        public Swipe Read(float screenWidth, BattingSettings cfg)
        {
            int latest = (next + Capacity - 1) % Capacity;
            Vector2 current = positions[latest];
            Vector2 travel = (current - start) / screenWidth;
            float length = travel.magnitude;

            float lengthPower = Mathf.InverseLerp(cfg.minSwipe, cfg.fullPowerSwipe, length);
            float speedPower = Mathf.Clamp01(RecentSpeed(latest) / screenWidth / cfg.fullPowerSwipeSpeed);

            return new Swipe
            {
                StartPixels = start,
                CurrentPixels = current,
                Angle = Mathf.Atan2(travel.x, travel.y) * Mathf.Rad2Deg,
                // Length alone can reach full power, so holding the aim before release is never punished.
                Power = lengthPower + (1f - lengthPower) * speedPower * cfg.swipeSpeedWeight,
                IsValid = length >= cfg.minSwipe
            };
        }

        private float RecentSpeed(int latest)
        {
            int oldest = latest;
            for (int i = 1; i < count; i++)
            {
                int index = (latest + Capacity - i) % Capacity;
                if (times[latest] - times[index] > SpeedSampleSeconds) break;
                oldest = index;
            }
            float elapsed = times[latest] - times[oldest];
            return elapsed > 0.0001f ? (positions[latest] - positions[oldest]).magnitude / elapsed : 0f;
        }
    }
}

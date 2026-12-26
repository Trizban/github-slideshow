using UnityEngine;

namespace EightBallCricket.Simulation
{
    public enum TimingRating { Miss, Early, Late, Good, Perfect }

    public struct ShotRequest
    {
        /// <summary>Degrees from straight down the ground (+Z), positive towards +X.</summary>
        public float Angle;
        /// <summary>0..1</summary>
        public float Power;
        /// <summary>Seconds; negative means the bat was early, positive means late.</summary>
        public float TimingError;
        /// <summary>Ball centre at the contact plane.</summary>
        public Vector3 BallPosition;
        public Vector3 BallVelocity;
    }

    public struct ShotResult
    {
        public bool Contact;
        public TimingRating Rating;
        /// <summary>0..1, how cleanly the ball was struck.</summary>
        public float Quality;
        public Vector3 Velocity;
    }

    /// <summary>Turns a swipe plus the state of the ball into a struck ball.</summary>
    public static class ShotResolver
    {
        public static Vector3 AngleToDirection(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
        }

        public static TimingRating Rate(float timingError, float power, BattingSettings cfg)
        {
            float scale = WindowScale(power, cfg);
            float error = Mathf.Abs(timingError);
            if (error <= cfg.perfectWindow * scale) return TimingRating.Perfect;
            if (error <= cfg.goodWindow * scale) return TimingRating.Good;
            if (error <= cfg.contactWindow * scale) return timingError < 0f ? TimingRating.Early : TimingRating.Late;
            return TimingRating.Miss;
        }

        public static bool IsReachable(Vector3 ball, BattingSettings cfg)
        {
            return ball.x >= -cfg.reachLegSide && ball.x <= cfg.reachOffSide && ball.y <= cfg.reachHeight;
        }

        public static ShotResult Resolve(ShotRequest shot, BattingSettings cfg)
        {
            var result = new ShotResult { Rating = Rate(shot.TimingError, shot.Power, cfg) };
            if (!IsReachable(shot.BallPosition, cfg)) result.Rating = TimingRating.Miss;
            if (result.Rating == TimingRating.Miss) return result;

            float window = cfg.contactWindow * WindowScale(shot.Power, cfg);
            float error = Mathf.Clamp(shot.TimingError / window, -1f, 1f);

            float quality = Mathf.Lerp(1f, 0.35f, error * error) * Suitability(shot);
            if (result.Rating == TimingRating.Perfect) quality = Mathf.Min(1f, quality * 1.05f);

            // Early drags the ball to leg, late slices it to off. Perfect timing goes where you aimed.
            float angle = shot.Angle;
            if (result.Rating != TimingRating.Perfect) angle += error * cfg.mistimeDirectionShift;

            float loft = Mathf.InverseLerp(cfg.loftStartsAtPower, 1f, shot.Power);
            float elevation = Mathf.Lerp(cfg.groundShotAngle, cfg.fullLoftAngle, loft * loft * (3f - 2f * loft));
            // Early gets under the ball, late hits it into the ground.
            elevation += -error * 14f;
            elevation = Mathf.Clamp(elevation, -8f, 65f);

            float speed = Mathf.Lerp(cfg.minExitSpeed, cfg.maxExitSpeed, shot.Power) * quality
                        + shot.BallVelocity.magnitude * 0.08f;

            float radians = elevation * Mathf.Deg2Rad;
            result.Contact = true;
            result.Quality = quality;
            result.Velocity = (AngleToDirection(angle) * Mathf.Cos(radians) + Vector3.up * Mathf.Sin(radians)) * speed;
            return result;
        }

        /// <summary>
        /// How well the chosen direction suits the ball: hitting across the line, driving a short
        /// ball or cross-batting a very full one all cost some quality.
        /// </summary>
        public static float Suitability(ShotRequest shot)
        {
            float side = Mathf.Sin(shot.Angle * Mathf.Deg2Rad);
            float acrossLine = Mathf.Max(0f, -side * Mathf.Clamp(shot.BallPosition.x / 0.6f, -1f, 1f));
            float crossBat = Mathf.InverseLerp(35f, 80f, Mathf.Abs(shot.Angle));
            float shortBall = Mathf.InverseLerp(0.9f, 1.5f, shot.BallPosition.y);
            float fullBall = Mathf.InverseLerp(0.35f, 0.05f, shot.BallPosition.y);
            float penalty = 0.35f * acrossLine + 0.25f * shortBall * (1f - crossBat) + 0.25f * fullBall * crossBat;
            return Mathf.Clamp(1f - penalty, 0.4f, 1f);
        }

        private static float WindowScale(float power, BattingSettings cfg)
        {
            return Mathf.Lerp(1f, cfg.fullPowerWindowScale, power);
        }
    }
}

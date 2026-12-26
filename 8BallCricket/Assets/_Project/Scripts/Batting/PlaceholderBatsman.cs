using EightBallCricket.Simulation;
using EightBallCricket.World;
using UnityEngine;

namespace EightBallCricket.Batting
{
    /// <summary>Right-handed batsman built from primitives. The bat is keyed, the arms follow by IK.</summary>
    public class PlaceholderBatsman : BatsmanView
    {
        private struct BatPose
        {
            public Vector3 Grip;
            /// <summary>From the grip to the toe of the bat.</summary>
            public Vector3 Down;
            public Vector3 Face;

            public static BatPose Lerp(BatPose a, BatPose b, float t)
            {
                return new BatPose
                {
                    Grip = Vector3.Lerp(a.Grip, b.Grip, t),
                    Down = Vector3.Slerp(a.Down, b.Down, t).normalized,
                    Face = Vector3.Slerp(a.Face, b.Face, t).normalized
                };
            }
        }

        private enum Phase { Stance, Aiming, Downswing, FollowThrough }

        private const float SweetSpot = 0.6f;
        private const float FollowSeconds = 0.42f;
        private const float AimBlendSpeed = 16f;

        private static readonly BatPose Stance = new BatPose
        {
            Grip = new Vector3(-0.16f, 0.82f, 1.02f),
            Down = new Vector3(0.12f, -0.98f, -0.16f).normalized,
            Face = Vector3.forward
        };

        private StickFigure figure;
        private Transform bat;
        private Phase phase;
        private float phaseTime;
        private float contactSeconds;
        private BatPose current;
        private BatPose aim;
        private BatPose swingFrom;
        private BatPose contact;
        private BatPose finish;
        private Vector3 bodyShift;
        private Vector3 shiftFrom;
        private Vector3 shiftAtContact;

        public void Build(PrimitiveFactory factory)
        {
            figure = new StickFigure(transform, factory, Palette.BatsmanKit, Palette.BatsmanTrim);
            bat = new GameObject("Bat").transform;
            bat.SetParent(transform, false);
            factory.Create(PrimitiveType.Cube, "Blade", bat, new Vector3(0f, -0.56f, 0f), new Vector3(0.115f, 0.56f, 0.045f), Palette.Willow);
            factory.Create(PrimitiveType.Cylinder, "Handle", bat, new Vector3(0f, -0.13f, 0f), new Vector3(0.036f, 0.17f, 0.036f), Palette.Grip);
            factory.Create(PrimitiveType.Cube, "PadFront", figure.ShinLeft, Vector3.zero, new Vector3(1.55f, 0.95f, 1.55f), Palette.Pads);
            factory.Create(PrimitiveType.Cube, "PadBack", figure.ShinRight, Vector3.zero, new Vector3(1.55f, 0.95f, 1.55f), Palette.Pads);
            ReturnToStance();
        }

        public override void ReturnToStance()
        {
            phase = Phase.Stance;
            phaseTime = 0f;
        }

        public override void SetAim(float angle, float power)
        {
            if (phase == Phase.Downswing || phase == Phase.FollowThrough) return;
            phase = Phase.Aiming;
            Vector3 shot = ShotResolver.AngleToDirection(angle);
            float lift = Mathf.Lerp(0.45f, 1f, power);
            aim = new BatPose
            {
                Grip = Vector3.Lerp(Stance.Grip, new Vector3(-0.26f, 1.16f, 0.72f), lift),
                Down = Vector3.Slerp(Stance.Down, (Vector3.up * 0.75f - shot).normalized, lift).normalized,
                Face = shot
            };
        }

        public override void CancelAim()
        {
            if (phase == Phase.Aiming) ReturnToStance();
        }

        public override void Swing(float angle, float power, Vector3 contactPoint, float secondsToContact)
        {
            Vector3 shot = ShotResolver.AngleToDirection(angle);
            float crossBat = Mathf.Max(
                Mathf.InverseLerp(40f, 80f, Mathf.Abs(angle)),
                Mathf.InverseLerp(1.1f, 1.5f, contactPoint.y));

            Vector3 straightBat = new Vector3(0.1f, -0.97f, -0.12f).normalized;
            Vector3 horizontalBat = new Vector3(0.88f, -0.25f, 0.3f).normalized;
            Vector3 down = Vector3.Slerp(straightBat, horizontalBat, crossBat).normalized;

            contact = new BatPose { Grip = contactPoint - down * SweetSpot, Down = down, Face = shot };
            finish = new BatPose
            {
                Grip = new Vector3(-0.2f + 0.3f * shot.x, 1.5f, 1.2f + 0.15f * shot.z) + BodyShiftFor(contact.Grip),
                Down = (Vector3.up * Mathf.Lerp(0.3f, 1f, power) + shot * 0.75f).normalized,
                Face = (shot * 0.4f - Vector3.up * 0.6f + shot).normalized
            };

            swingFrom = current;
            shiftFrom = bodyShift;
            shiftAtContact = BodyShiftFor(contact.Grip);
            contactSeconds = Mathf.Max(0.01f, secondsToContact);
            phase = Phase.Downswing;
            phaseTime = 0f;
        }

        /// <summary>Steps the body towards the ball so the hands can reach the grip.</summary>
        private static Vector3 BodyShiftFor(Vector3 grip)
        {
            Vector3 comfortable = new Vector3(-0.08f, 0.95f, 1.25f);
            Vector3 d = grip - comfortable;
            return new Vector3(Mathf.Clamp(d.x, -0.45f, 0.65f), Mathf.Clamp(d.y, -0.22f, 0.06f), Mathf.Clamp(d.z, -0.2f, 0.45f));
        }

        private void Update()
        {
            if (figure == null) return;
            float dt = Time.deltaTime;
            phaseTime += dt;
            float follow = 1f - Mathf.Exp(-AimBlendSpeed * dt);

            switch (phase)
            {
                case Phase.Stance:
                    BatPose idle = Stance;
                    // Gentle bat tap while waiting.
                    idle.Grip.y += Mathf.Max(0f, Mathf.Sin(phaseTime * 5f)) * 0.025f;
                    current = BatPose.Lerp(current, idle, follow * 0.6f);
                    bodyShift = Vector3.Lerp(bodyShift, Vector3.zero, follow * 0.6f);
                    break;
                case Phase.Aiming:
                    current = BatPose.Lerp(current, aim, follow);
                    bodyShift = Vector3.Lerp(bodyShift, Vector3.zero, follow);
                    break;
                case Phase.Downswing:
                    float t = Mathf.Clamp01(phaseTime / contactSeconds);
                    // Accelerates into the ball.
                    current = BatPose.Lerp(swingFrom, contact, t * t);
                    bodyShift = Vector3.Lerp(shiftFrom, shiftAtContact, Mathf.Sqrt(t));
                    if (t >= 1f)
                    {
                        phase = Phase.FollowThrough;
                        phaseTime = 0f;
                    }
                    break;
                case Phase.FollowThrough:
                    float f = Mathf.Clamp01(phaseTime / FollowSeconds);
                    current = BatPose.Lerp(contact, finish, 1f - (1f - f) * (1f - f));
                    break;
            }
            ApplyPose();
        }

        private void ApplyPose()
        {
            bat.localPosition = current.Grip;
            Vector3 up = -current.Down;
            Vector3 face = Vector3.ProjectOnPlane(current.Face, up);
            if (face.sqrMagnitude < 0.001f) face = Vector3.ProjectOnPlane(Vector3.forward, up);
            bat.localRotation = Quaternion.LookRotation(face, up);

            // Side-on stance: chest faces the off side (+X), left shoulder towards the bowler.
            float lean = Mathf.Max(0f, bodyShift.z);
            Vector3 flat = new Vector3(bodyShift.x, 0f, bodyShift.z);
            figure.Apply(new FigurePose
            {
                Hips = new Vector3(-0.56f, 0.88f + bodyShift.y * 0.8f, 1.0f) + flat * 0.8f,
                Neck = new Vector3(-0.42f, 1.38f + bodyShift.y, 1.06f + lean * 0.2f) + flat,
                ShoulderAxis = Vector3.back,
                HandLeft = current.Grip + current.Down * 0.03f,
                HandRight = current.Grip + current.Down * 0.13f,
                FootLeft = new Vector3(-0.5f, 0.06f, 1.28f) + new Vector3(flat.x * 0.7f, 0f, flat.z * 1.3f),
                FootRight = new Vector3(-0.52f, 0.06f, 0.78f) + new Vector3(flat.x * 0.5f, 0f, 0f),
                Facing = Vector3.right,
                LookAt = Vector3.forward
            });
        }
    }
}

using UnityEngine;

namespace EightBallCricket.World
{
    /// <summary>Joint targets in the figure's local space.</summary>
    public struct FigurePose
    {
        public Vector3 Hips;
        public Vector3 Neck;
        /// <summary>Unit vector from the left shoulder to the right shoulder.</summary>
        public Vector3 ShoulderAxis;
        public Vector3 HandLeft;
        public Vector3 HandRight;
        public Vector3 FootLeft;
        public Vector3 FootRight;
        /// <summary>Direction of the chest; knees bend this way and elbows bend the other way.</summary>
        public Vector3 Facing;
        /// <summary>Direction of the face. Zero means the same as Facing.</summary>
        public Vector3 LookAt;
    }

    /// <summary>Placeholder human made of capsules, posed by joint positions with two-bone IK.</summary>
    public sealed class StickFigure
    {
        public const float ArmLength = UpperArm + ForeArm;
        private const float UpperArm = 0.31f;
        private const float ForeArm = 0.31f;
        private const float Thigh = 0.47f;
        private const float Shin = 0.47f;
        private const float ShoulderHalfWidth = 0.21f;
        private const float HipHalfWidth = 0.11f;

        private readonly Transform torso, pelvis, neck, head, cap, peak;
        private readonly Transform[] upperArms = new Transform[2];
        private readonly Transform[] foreArms = new Transform[2];
        private readonly Transform[] hands = new Transform[2];
        private readonly Transform[] thighs = new Transform[2];
        private readonly Transform[] shins = new Transform[2];
        private readonly Transform[] shoes = new Transform[2];

        public Transform ShinLeft { get { return shins[0]; } }
        public Transform ShinRight { get { return shins[1]; } }

        public StickFigure(Transform root, PrimitiveFactory factory, Color kit, Color trim)
        {
            torso = Part(factory, root, PrimitiveType.Capsule, "Torso", kit);
            pelvis = Part(factory, root, PrimitiveType.Sphere, "Pelvis", kit);
            neck = Part(factory, root, PrimitiveType.Capsule, "Neck", Palette.Skin);
            head = Part(factory, root, PrimitiveType.Sphere, "Head", Palette.Skin);
            cap = Part(factory, root, PrimitiveType.Sphere, "Cap", trim);
            peak = Part(factory, root, PrimitiveType.Cube, "CapPeak", trim);
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "Left" : "Right";
                upperArms[i] = Part(factory, root, PrimitiveType.Capsule, "UpperArm" + side, kit);
                foreArms[i] = Part(factory, root, PrimitiveType.Capsule, "ForeArm" + side, Palette.Skin);
                hands[i] = Part(factory, root, PrimitiveType.Sphere, "Hand" + side, trim);
                thighs[i] = Part(factory, root, PrimitiveType.Capsule, "Thigh" + side, kit);
                shins[i] = Part(factory, root, PrimitiveType.Capsule, "Shin" + side, kit);
                shoes[i] = Part(factory, root, PrimitiveType.Cube, "Shoe" + side, Palette.Chalk);
            }
        }

        public static Vector3 ShoulderPosition(Vector3 neckPosition, Vector3 shoulderAxis, float side)
        {
            return neckPosition + shoulderAxis * (ShoulderHalfWidth * side) + Vector3.down * 0.05f;
        }

        public void Apply(FigurePose pose)
        {
            Vector3 look = pose.LookAt.sqrMagnitude > 0.001f ? pose.LookAt.normalized : pose.Facing;
            Vector3 headCentre = pose.Neck + new Vector3(0f, 0.2f, 0f) + look * 0.03f;
            Quaternion headRotation = Quaternion.LookRotation(look, Vector3.up);

            Segment(torso, pose.Hips, pose.Neck + Vector3.down * 0.08f, 0.17f);
            Place(pelvis, pose.Hips, Quaternion.identity, new Vector3(0.33f, 0.26f, 0.33f));
            Segment(neck, pose.Neck + Vector3.down * 0.06f, headCentre, 0.055f);
            Place(head, headCentre, headRotation, new Vector3(0.21f, 0.26f, 0.23f));
            Place(cap, headCentre + Vector3.up * 0.05f, headRotation, new Vector3(0.235f, 0.2f, 0.255f));
            Place(peak, headCentre + Vector3.up * 0.06f + look * 0.14f, headRotation, new Vector3(0.18f, 0.02f, 0.12f));

            Vector3 elbowPole = Vector3.down * 0.7f - pose.Facing * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Vector3 shoulder = ShoulderPosition(pose.Neck, pose.ShoulderAxis, side);
                Vector3 hand = i == 0 ? pose.HandLeft : pose.HandRight;
                Vector3 elbow = SolveJoint(shoulder, ref hand, UpperArm, ForeArm, elbowPole + pose.ShoulderAxis * (0.5f * side));
                Segment(upperArms[i], shoulder, elbow, 0.062f);
                Segment(foreArms[i], elbow, hand, 0.045f);
                Place(hands[i], hand, Quaternion.identity, Vector3.one * 0.11f);

                Vector3 hip = pose.Hips + pose.ShoulderAxis * (HipHalfWidth * side) + Vector3.down * 0.04f;
                Vector3 foot = i == 0 ? pose.FootLeft : pose.FootRight;
                Vector3 knee = SolveJoint(hip, ref foot, Thigh, Shin, pose.Facing);
                Segment(thighs[i], hip, knee, 0.085f);
                Segment(shins[i], knee, foot, 0.06f);
                Place(shoes[i], foot + pose.Facing * 0.06f + Vector3.down * 0.02f,
                    Quaternion.LookRotation(pose.Facing, Vector3.up), new Vector3(0.1f, 0.08f, 0.27f));
            }
        }

        /// <summary>Two-bone IK. Pulls <paramref name="target"/> in if it is out of reach.</summary>
        public static Vector3 SolveJoint(Vector3 root, ref Vector3 target, float upper, float lower, Vector3 pole)
        {
            Vector3 toTarget = target - root;
            float distance = toTarget.magnitude;
            Vector3 direction = distance > 0.0001f ? toTarget / distance : Vector3.down;
            distance = Mathf.Clamp(distance, 0.05f, upper + lower - 0.001f);
            target = root + direction * distance;

            float along = (upper * upper + distance * distance - lower * lower) / (2f * distance);
            float out2 = Mathf.Max(0f, upper * upper - along * along);
            Vector3 bend = Vector3.ProjectOnPlane(pole, direction).normalized;
            return root + direction * along + bend * Mathf.Sqrt(out2);
        }

        private static Transform Part(PrimitiveFactory factory, Transform root, PrimitiveType type, string name, Color color)
        {
            return factory.Create(type, name, root, Vector3.zero, Vector3.one, color);
        }

        private static void Place(Transform part, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            part.localPosition = position;
            part.localRotation = rotation;
            part.localScale = scale;
        }

        private static void Segment(Transform capsule, Vector3 from, Vector3 to, float radius)
        {
            Vector3 along = to - from;
            // Unity's capsule is 2 units tall including its caps.
            float halfHeight = along.magnitude * 0.5f + radius * 0.6f;
            Place(capsule, (from + to) * 0.5f, Quaternion.FromToRotation(Vector3.up, along), new Vector3(radius * 2f, halfHeight, radius * 2f));
        }
    }
}

using EightBallCricket.World;
using UnityEngine;

namespace EightBallCricket.Bowling
{
    /// <summary>
    /// Right-arm-over bowler built from primitives and posed by code.
    /// Local axes: +X is the bowler's right, +Z points at the batsman.
    /// </summary>
    public class PlaceholderBowler : BowlerView
    {
        private const float MarkZ = 31f;
        private const float ReleaseZ = 19.25f;
        private const float OverstepDistance = 0.55f;
        private const float LineX = 0.55f;
        private const float RunSeconds = 1.9f;
        private const float DeliverySeconds = 0.34f;
        private const float FollowSeconds = 1.0f;
        private const float ArmAtRelease = 188f;
        private const float StrideRate = 2.9f;

        private enum Phase { Waiting, Running, Delivering, Following }

        private StickFigure figure;
        private Transform socket;
        private Phase phase;
        private float phaseTime;
        private float releaseZ;

        public override Transform BallSocket { get { return socket; } }

        public void Build(PrimitiveFactory factory)
        {
            transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            figure = new StickFigure(transform, factory, Palette.BowlerKit, Palette.BowlerTrim);
            socket = new GameObject("BallSocket").transform;
            socket.SetParent(transform, false);
        }

        public override void GoToMark()
        {
            phase = Phase.Waiting;
            phaseTime = 0f;
            SetZ(MarkZ);
            PoseWaiting();
        }

        public override void StartRunUp(bool overstep)
        {
            releaseZ = overstep ? ReleaseZ - OverstepDistance : ReleaseZ;
            phase = Phase.Running;
            phaseTime = 0f;
        }

        private void Update()
        {
            if (figure == null) return;
            phaseTime += Time.deltaTime;
            switch (phase)
            {
                case Phase.Waiting: PoseWaiting(); break;
                case Phase.Running: UpdateRun(); break;
                case Phase.Delivering: UpdateDelivery(); break;
                case Phase.Following: UpdateFollowThrough(); break;
            }
        }

        private void UpdateRun()
        {
            float t = Mathf.Clamp01(phaseTime / RunSeconds);
            // Builds up speed: the second half of the run covers more ground than the first.
            float eased = Mathf.Lerp(t * t, t, 0.45f);
            SetZ(Mathf.Lerp(MarkZ, releaseZ + 1.6f, eased));
            PoseRunning(phaseTime * StrideRate, Mathf.Clamp01(t * 3f));
            if (t >= 1f) Enter(Phase.Delivering);
        }

        private void UpdateDelivery()
        {
            float t = Mathf.Clamp01(phaseTime / DeliverySeconds);
            SetZ(Mathf.Lerp(releaseZ + 1.6f, releaseZ, t));
            PoseDelivery(t);
            if (t < 1f) return;
            Enter(Phase.Following);
            RaiseReleased();
        }

        private void UpdateFollowThrough()
        {
            float t = Mathf.Clamp01(phaseTime / FollowSeconds);
            float eased = 1f - (1f - t) * (1f - t);
            SetZ(releaseZ - 2.2f * eased);
            PoseFollowThrough(eased);
        }

        private void Enter(Phase nextPhase)
        {
            phase = nextPhase;
            phaseTime = 0f;
        }

        private void SetZ(float z)
        {
            transform.position = new Vector3(LineX, 0f, z);
        }

        private void PoseWaiting()
        {
            float breath = Mathf.Sin(phaseTime * 2.2f) * 0.01f;
            Apply(new FigurePose
            {
                Hips = new Vector3(0f, 0.95f, 0f),
                Neck = new Vector3(0f, 1.5f + breath, 0.02f),
                ShoulderAxis = Vector3.right,
                HandRight = new Vector3(0.12f, 1.12f + breath, 0.3f),
                HandLeft = new Vector3(-0.1f, 1.1f + breath, 0.3f),
                FootRight = new Vector3(0.14f, 0.06f, 0f),
                FootLeft = new Vector3(-0.14f, 0.06f, 0.08f),
                Facing = Vector3.forward
            });
        }

        private void PoseRunning(float cycle, float intensity)
        {
            float a = cycle * Mathf.PI * 2f;
            float s = Mathf.Sin(a) * intensity;
            float bob = Mathf.Abs(Mathf.Cos(a)) * 0.05f * intensity;
            Apply(new FigurePose
            {
                Hips = new Vector3(0f, 0.92f + bob, 0f),
                Neck = new Vector3(0f, 1.46f + bob, 0.14f * intensity),
                ShoulderAxis = new Vector3(1f, 0f, -0.25f * s).normalized,
                HandRight = new Vector3(0.24f, 1.08f + bob - 0.1f * s, 0.12f - 0.3f * s),
                HandLeft = new Vector3(-0.24f, 1.08f + bob + 0.1f * s, 0.12f + 0.3f * s),
                FootRight = RunningFoot(0.11f, a, intensity),
                FootLeft = RunningFoot(-0.11f, a + Mathf.PI, intensity),
                Facing = Vector3.forward
            });
        }

        private static Vector3 RunningFoot(float x, float angle, float intensity)
        {
            float forward = Mathf.Sin(angle) * 0.48f * intensity;
            float lift = Mathf.Max(0f, Mathf.Cos(angle)) * 0.34f * intensity;
            return new Vector3(x, 0.06f + lift, forward);
        }

        private void PoseDelivery(float t)
        {
            float jump = Mathf.Sin(Mathf.Clamp01(t * 1.6f) * Mathf.PI) * 0.16f;
            Vector3 neck = new Vector3(-0.06f * t, 1.5f + jump, Mathf.Lerp(-0.12f, 0.1f, t));
            Vector3 shoulders = Vector3.Slerp(new Vector3(0.35f, 0f, -0.94f), new Vector3(0.9f, 0.3f, 0.05f), t).normalized;
            Apply(new FigurePose
            {
                Hips = new Vector3(0f, 0.93f + jump, 0f),
                Neck = neck,
                ShoulderAxis = shoulders,
                HandRight = ArmPoint(neck, shoulders, 1f, Mathf.Lerp(10f, ArmAtRelease, t * t)),
                HandLeft = ArmPoint(neck, shoulders, -1f, Mathf.Lerp(200f, 320f, t)),
                FootRight = Vector3.Lerp(new Vector3(0.1f, 0.3f, -0.1f), new Vector3(0.12f, 0.2f, -0.6f), t),
                FootLeft = Vector3.Lerp(new Vector3(-0.1f, 0.5f, 0.35f), new Vector3(-0.08f, 0.06f, 0.55f), t),
                Facing = Vector3.forward
            });
        }

        private void PoseFollowThrough(float t)
        {
            Vector3 neck = new Vector3(-0.06f, Mathf.Lerp(1.5f, 1.32f, Mathf.Sin(t * Mathf.PI)), Mathf.Lerp(0.1f, 0.2f, Mathf.Sin(t * Mathf.PI)));
            Vector3 shoulders = Vector3.Slerp(new Vector3(0.9f, 0.3f, 0.05f), Vector3.right, t).normalized;
            float step = Mathf.Sin(t * Mathf.PI * 2f);
            Apply(new FigurePose
            {
                Hips = new Vector3(0f, 0.9f, 0f),
                Neck = neck,
                ShoulderAxis = shoulders,
                HandRight = ArmPoint(neck, shoulders, 1f, Mathf.Lerp(ArmAtRelease, 345f, t)),
                HandLeft = ArmPoint(neck, shoulders, -1f, Mathf.Lerp(320f, 350f, t)),
                FootRight = new Vector3(0.12f, 0.06f + 0.12f * Mathf.Max(0f, step), Mathf.Lerp(-0.6f, 0.05f, t)),
                FootLeft = new Vector3(-0.1f, 0.06f + 0.12f * Mathf.Max(0f, -step), Mathf.Lerp(0.55f, 0f, t)),
                Facing = Vector3.forward
            });
        }

        /// <summary>Straight arm swung about the shoulder: 0 hangs down, 90 is behind, 180 is overhead.</summary>
        private static Vector3 ArmPoint(Vector3 neck, Vector3 shoulderAxis, float side, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            Vector3 shoulder = StickFigure.ShoulderPosition(neck, shoulderAxis, side);
            return shoulder + new Vector3(0f, -Mathf.Cos(r), -Mathf.Sin(r)) * (StickFigure.ArmLength - 0.01f);
        }

        private void Apply(FigurePose pose)
        {
            figure.Apply(pose);
            Vector3 shoulder = StickFigure.ShoulderPosition(pose.Neck, pose.ShoulderAxis, 1f);
            socket.localPosition = pose.HandRight + (pose.HandRight - shoulder).normalized * 0.07f;
        }
    }
}

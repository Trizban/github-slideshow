using UnityEngine;

namespace EightBallCricket.World
{
    /// <summary>Three stumps and two bails that fly apart when hit.</summary>
    public class StumpsView : MonoBehaviour
    {
        private const int PieceCount = 5;

        private readonly Transform[] pieces = new Transform[PieceCount];
        private readonly Vector3[] homes = new Vector3[PieceCount];
        private readonly Quaternion[] homeRotations = new Quaternion[PieceCount];
        private readonly Vector3[] velocities = new Vector3[PieceCount];
        private readonly Vector3[] spins = new Vector3[PieceCount];
        private bool broken;

        public void Build(PrimitiveFactory factory)
        {
            for (int i = 0; i < 3; i++)
            {
                var position = new Vector3((i - 1) * 0.095f, 0.3555f, 0f);
                pieces[i] = factory.Create(PrimitiveType.Cylinder, "Stump" + i, transform, position, new Vector3(0.038f, 0.3555f, 0.038f), Palette.Stump);
            }
            for (int i = 0; i < 2; i++)
            {
                var position = new Vector3((i - 0.5f) * 0.1f, 0.722f, 0f);
                Transform bail = factory.Create(PrimitiveType.Cylinder, "Bail" + i, transform, position, new Vector3(0.02f, 0.052f, 0.02f), Palette.Stump);
                bail.localRotation = Quaternion.Euler(0f, 0f, 90f);
                pieces[3 + i] = bail;
            }
            for (int i = 0; i < PieceCount; i++)
            {
                homes[i] = pieces[i].localPosition;
                homeRotations[i] = pieces[i].localRotation;
            }
        }

        public void Restore()
        {
            broken = false;
            for (int i = 0; i < PieceCount; i++)
            {
                pieces[i].localPosition = homes[i];
                pieces[i].localRotation = homeRotations[i];
            }
        }

        /// <param name="impactX">Where the ball struck, so the nearest stump flies furthest.</param>
        public void Break(float impactX)
        {
            broken = true;
            for (int i = 0; i < PieceCount; i++)
            {
                bool bail = i >= 3;
                float offset = homes[i].x - impactX;
                float force = bail ? 1f : Mathf.Clamp01(1f - Mathf.Abs(offset) * 6f);
                float sideways = offset * 9f * (bail ? 1f : force);
                velocities[i] = new Vector3(sideways, bail ? 3.4f : 1.5f * force, bail ? -2.5f : -3.2f * force);
                spins[i] = bail ? new Vector3(420f, 260f, 90f) : new Vector3(-330f * force, 0f, offset * -260f);
            }
        }

        private void Update()
        {
            if (!broken) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < PieceCount; i++)
            {
                Vector3 p = pieces[i].localPosition;
                bool resting = p.y <= 0.03f || velocities[i] == Vector3.zero;
                if (resting) continue;
                velocities[i].y -= 9.81f * dt;
                p += velocities[i] * dt;
                float floor = i < 3 ? 0.03f + 0.33f * Mathf.Abs(pieces[i].up.y) : 0.025f;
                if (p.y <= floor)
                {
                    p.y = floor;
                    velocities[i] = new Vector3(velocities[i].x * 0.7f, 0f, velocities[i].z * 0.7f);
                    if (Mathf.Abs(pieces[i].up.y) < 0.12f || i >= 3) velocities[i] = Vector3.zero;
                }
                pieces[i].localPosition = p;
                if (velocities[i] != Vector3.zero) pieces[i].Rotate(spins[i] * dt, Space.World);
            }
        }
    }
}

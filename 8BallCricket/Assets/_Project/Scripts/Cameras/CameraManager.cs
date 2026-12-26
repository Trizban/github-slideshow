using EightBallCricket.Ball;
using EightBallCricket.Simulation;
using EightBallCricket.World;
using UnityEngine;

namespace EightBallCricket.Cameras
{
    public enum CameraShot { Intro, BowlerPrepare, Batting, BallFollow, Boundary, Wicket, Result }

    /// <summary>
    /// One camera, one shot at a time. The batting view never moves between the start of the
    /// run-up and contact, because that is when the player is judging the ball.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class CameraManager : MonoBehaviour
    {
        private const float DesignAspect = 9f / 16f;
        private const float FollowDamping = 5f;
        /// <summary>Beyond this distance the ball is drawn larger so it never becomes a speck.</summary>
        private const float BallFullSizeDistance = 11f;

        private Camera cam;
        private BallPhysicsController ball;
        private CameraShot shot;
        private float shotTime;
        private Vector3 lookPoint;
        private Vector3 hitDirection = Vector3.forward;
        private float designFov = 50f;

        public CameraShot Shot { get { return shot; } }

        public void Initialize(Camera targetCamera, BallPhysicsController ballController)
        {
            cam = targetCamera;
            ball = ballController;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Sky;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 260f;
        }

        /// <summary>Hard cut to a shot.</summary>
        public void CutTo(CameraShot newShot)
        {
            shot = newShot;
            shotTime = 0f;
            Vector3 position, look;
            float fov;
            Frame(out position, out look, out fov);
            Apply(position, look, fov);
        }

        /// <summary>Follow a struck ball: glide after shots in front of the wicket, cut for shots behind.</summary>
        public void FollowHit(Vector3 hitVelocity)
        {
            hitDirection = new Vector3(hitVelocity.x, 0f, hitVelocity.z).normalized;
            if (hitDirection.z < 0.25f)
            {
                CutTo(CameraShot.BallFollow);
                return;
            }
            shot = CameraShot.BallFollow;
            shotTime = 0f;
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            shotTime += Time.deltaTime;
            Vector3 position, look;
            float fov;
            Frame(out position, out look, out fov);

            if (shot == CameraShot.BallFollow || shot == CameraShot.Boundary)
            {
                float t = 1f - Mathf.Exp(-FollowDamping * Time.deltaTime);
                position = Vector3.Lerp(cam.transform.position, position, t);
                look = Vector3.Lerp(lookPoint, look, 1f - Mathf.Exp(-FollowDamping * 2.4f * Time.deltaTime));
                fov = Mathf.Lerp(designFov, fov, t);
            }
            Apply(position, look, fov);
        }

        private void Frame(out Vector3 position, out Vector3 look, out float fov)
        {
            Vector3 b = ball.transform.position;
            switch (shot)
            {
                case CameraShot.Intro:
                    float angle = shotTime * 9f + 200f;
                    position = FieldGeometry.FieldCentre + ShotResolver.AngleToDirection(angle) * 30f + Vector3.up * 11f;
                    look = FieldGeometry.FieldCentre + Vector3.up * 1.5f;
                    fov = 50f;
                    break;
                case CameraShot.BowlerPrepare:
                    position = new Vector3(-1.5f + shotTime * 0.25f, 1.25f, 26.5f);
                    look = new Vector3(0.55f, 1.15f, 31f);
                    fov = 42f;
                    break;
                case CameraShot.BallFollow:
                case CameraShot.Boundary:
                    float distance = new Vector2(b.x, b.z).magnitude;
                    // Stays above the ball so it is seen against grass, not empty sky.
                    float height = Mathf.Max(2.6f + distance * 0.13f, b.y + 3f);
                    position = new Vector3(0f, height, 0f) + hitDirection * (distance * 0.6f - 6f);
                    look = b;
                    fov = Mathf.Lerp(52f, 36f, distance / 60f);
                    break;
                case CameraShot.Wicket:
                    position = new Vector3(1.5f - shotTime * 0.12f, 0.75f, -2.9f);
                    look = new Vector3(0f, 0.5f, 0f);
                    fov = 42f;
                    break;
                case CameraShot.Result:
                    position = new Vector3(Mathf.Sin(shotTime * 0.25f) * 1.2f, 1.5f, 6.2f);
                    look = new Vector3(-0.35f, 1.35f, 1f);
                    fov = 40f;
                    break;
                default:
                    position = new Vector3(0.12f, 2.15f, -3.3f);
                    look = new Vector3(0.05f, 0.15f, 7f);
                    fov = 50f;
                    break;
            }
        }

        private void Apply(Vector3 position, Vector3 look, float fov)
        {
            lookPoint = look;
            designFov = fov;
            Transform t = cam.transform;
            t.position = position;
            t.rotation = Quaternion.LookRotation(look - position, Vector3.up);
            cam.fieldOfView = FitWidth(fov, cam.aspect);

            bool following = shot == CameraShot.BallFollow || shot == CameraShot.Boundary;
            float ballDistance = (ball.transform.position - position).magnitude;
            ball.transform.localScale = Vector3.one * (following ? Mathf.Max(1f, ballDistance / BallFullSizeDistance) : 1f);
        }

        /// <summary>
        /// Unity's field of view is vertical. On screens taller than 9:16 it is widened so the
        /// same width of pitch stays visible.
        /// </summary>
        public static float FitWidth(float verticalFov, float aspect)
        {
            if (aspect >= DesignAspect) return verticalFov;
            float halfWidth = Mathf.Tan(verticalFov * 0.5f * Mathf.Deg2Rad) * DesignAspect;
            return 2f * Mathf.Atan(halfWidth / aspect) * Mathf.Rad2Deg;
        }
    }
}

using EightBallCricket.Ball;
using EightBallCricket.Batting;
using EightBallCricket.Bowling;
using EightBallCricket.Cameras;
using EightBallCricket.Input;
using EightBallCricket.Match;
using EightBallCricket.UI;
using EightBallCricket.World;
using UnityEngine;

namespace EightBallCricket.Core
{
    /// <summary>
    /// The only component placed in the scene. Builds the prototype world, creates every system
    /// and hands each one exactly the references it needs.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Required assets")]
        [SerializeField] private GameSettings settings;
        [SerializeField] private Material litMaterial;
        [SerializeField] private Material trailMaterial;

        [Header("Optional character prefabs (empty = primitive placeholders)")]
        [SerializeField] private BatsmanView batsmanPrefab;
        [SerializeField] private BowlerView bowlerPrefab;

        private void Awake()
        {
            if (settings == null || litMaterial == null || trailMaterial == null || settings.bowling.deliveries.Length == 0)
            {
                Debug.LogError("GameManager: assign Settings (with at least one delivery), Lit Material and Trail Material in the Inspector.", this);
                enabled = false;
                return;
            }
            ConfigureDevice();
            BuildGame();
        }

        private static void ConfigureDevice()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadowDistance = 45f;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void BuildGame()
        {
            var factory = new PrimitiveFactory(litMaterial);

            var stadium = AddSystem<StadiumManager>("Stadium");
            stadium.Build(factory);

            BatsmanView batsman = CreateBatsman(factory);
            BowlerView bowler = CreateBowler(factory);
            BallPhysicsController ball = CreateBall(factory);

            var input = AddSystem<InputManager>("InputManager");
            input.Initialize(settings.batting);

            var bowling = AddSystem<BowlingController>("BowlingController");
            bowling.Initialize(settings);

            var batting = AddSystem<BattingController>("BattingController");
            batting.Initialize(settings, ball, batsman, input);

            var cameraManager = AddSystem<CameraManager>("CameraManager");
            cameraManager.Initialize(CreateCamera(), ball);

            var score = new ScoreManager(settings.match.legalBallsPerInnings, settings.match.wicketsPerInnings);
            var ui = AddSystem<UIManager>("UIManager");
            ui.Initialize(score, input, batting);

            var match = AddSystem<MatchManager>("MatchManager");
            match.Initialize(new MatchContext
            {
                Settings = settings.match,
                Score = score,
                Input = input,
                Bowling = bowling,
                Batting = batting,
                Bowler = bowler,
                Ball = ball,
                Cameras = cameraManager,
                Stadium = stadium,
                Ui = ui
            });
        }

        private T AddSystem<T>(string systemName) where T : Component
        {
            var go = new GameObject(systemName);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        private BatsmanView CreateBatsman(PrimitiveFactory factory)
        {
            if (batsmanPrefab != null) return Instantiate(batsmanPrefab, transform);
            var placeholder = AddSystem<PlaceholderBatsman>("Batsman (placeholder)");
            placeholder.Build(factory);
            return placeholder;
        }

        private BowlerView CreateBowler(PrimitiveFactory factory)
        {
            if (bowlerPrefab != null) return Instantiate(bowlerPrefab, transform);
            var placeholder = AddSystem<PlaceholderBowler>("Bowler (placeholder)");
            placeholder.Build(factory);
            return placeholder;
        }

        private BallPhysicsController CreateBall(PrimitiveFactory factory)
        {
            var ball = AddSystem<BallPhysicsController>("Ball");
            // Drawn larger than life so it stays readable on a phone; physics uses the real radius.
            factory.Create(PrimitiveType.Sphere, "BallMesh", ball.transform, Vector3.zero, Vector3.one * 0.12f, Palette.Ball);

            TrailRenderer trail = ball.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = trailMaterial;
            trail.time = 0.28f;
            trail.startWidth = 0.1f;
            trail.endWidth = 0f;
            trail.startColor = new Color(1f, 1f, 1f, 0.55f);
            trail.endColor = new Color(1f, 1f, 1f, 0f);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ball.Initialize(settings, trail);
            return ball;
        }

        private Camera CreateCamera()
        {
            var go = new GameObject("MatchCamera");
            go.tag = "MainCamera";
            go.transform.SetParent(transform, false);
            go.AddComponent<AudioListener>();
            return go.AddComponent<Camera>();
        }
    }
}

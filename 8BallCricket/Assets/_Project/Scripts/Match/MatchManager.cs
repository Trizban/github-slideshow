using EightBallCricket.Ball;
using EightBallCricket.Batting;
using EightBallCricket.Bowling;
using EightBallCricket.Cameras;
using EightBallCricket.Input;
using EightBallCricket.UI;
using EightBallCricket.World;
using UnityEngine;

namespace EightBallCricket.Match
{
    /// <summary>References handed to the match by GameManager.</summary>
    public struct MatchContext
    {
        public MatchSettings Settings;
        public ScoreManager Score;
        public InputManager Input;
        public BowlingController Bowling;
        public BattingController Batting;
        public BowlerView Bowler;
        public BallPhysicsController Ball;
        public CameraManager Cameras;
        public StadiumManager Stadium;
        public UIManager Ui;
    }

    public enum MatchPhase { Intro, Preparing, RunUp, BallLive, BallDead, Finished }

    /// <summary>Runs the innings ball by ball. Every rule outcome is decided here.</summary>
    public class MatchManager : MonoBehaviour
    {
        private const float DeadBehindStumpsZ = -5f;
        private const float BallTimeoutSeconds = 14f;
        private const float FinishedInputDelay = 0.8f;

        private MatchContext ctx;
        private DeliveryPlan delivery;
        private float phaseTime;
        private bool stumpsHit;

        public MatchPhase Phase { get; private set; }

        public void Initialize(MatchContext context)
        {
            ctx = context;
            ctx.Bowler.Released += OnReleased;
            ctx.Input.Tapped += OnTapped;
            ctx.Ball.Struck += OnStruck;
            ctx.Ball.HitStumps += OnStumpsHit;
            ctx.Ball.CrossedBoundary += OnBoundary;
            ctx.Ball.Stopped += OnBallStopped;
            ShowIntro();
        }

        private void ShowIntro()
        {
            NewTarget();
            ResetForNextBall();
            Enter(MatchPhase.Intro);
            ctx.Cameras.CutTo(CameraShot.Intro);
            ctx.Ui.ShowIntro(ctx.Score.Target, ctx.Score.BallsPerInnings);
        }

        private void NewTarget()
        {
            ctx.Score.StartChase(Random.Range(ctx.Settings.minTarget, ctx.Settings.maxTarget + 1));
        }

        private void Update()
        {
            if (ctx.Score == null) return;
            phaseTime += Time.deltaTime;
            switch (Phase)
            {
                case MatchPhase.Preparing:
                    if (phaseTime >= ctx.Settings.prepareSeconds) StartRunUp();
                    break;
                case MatchPhase.BallLive:
                    CheckBallDead();
                    break;
                case MatchPhase.BallDead:
                    if (phaseTime >= ctx.Settings.resultSeconds) FinishBall();
                    break;
            }
        }

        private void OnTapped()
        {
            if (Phase == MatchPhase.Intro)
            {
                PrepareBall();
            }
            else if (Phase == MatchPhase.Finished && phaseTime > FinishedInputDelay)
            {
                NewTarget();
                PrepareBall();
            }
        }

        private void ResetForNextBall()
        {
            stumpsHit = false;
            ctx.Stadium.StrikerStumps.Restore();
            ctx.Stadium.HidePitchMarker();
            ctx.Bowler.GoToMark();
            ctx.Ball.AttachTo(ctx.Bowler.BallSocket);
            ctx.Batting.Prepare();
        }

        private void PrepareBall()
        {
            ResetForNextBall();
            ctx.Bowling.ChooseDelivery();
            ctx.Ui.HidePanel();
            ctx.Cameras.CutTo(CameraShot.BowlerPrepare);
            Enter(MatchPhase.Preparing);
        }

        private void StartRunUp()
        {
            ctx.Cameras.CutTo(CameraShot.Batting);
            ctx.Bowler.StartRunUp(ctx.Bowling.NextIsNoBall);
            Enter(MatchPhase.RunUp);
        }

        private void OnReleased()
        {
            if (Phase != MatchPhase.RunUp) return;
            delivery = ctx.Bowling.Release(ctx.Bowler.BallSocket.position);
            ctx.Ball.Launch(delivery.Release);
            ctx.Batting.BeginDelivery(delivery);
            ctx.Stadium.ShowPitchMarker(delivery.PitchSpot);
            ctx.Ui.ShowDelivery(delivery.Name, delivery.SpeedKph);
            Enter(MatchPhase.BallLive);
        }

        private void OnStruck()
        {
            ctx.Stadium.HidePitchMarker();
            ctx.Cameras.FollowHit(ctx.Ball.State.Velocity);
        }

        private void OnStumpsHit()
        {
            if (Phase != MatchPhase.BallLive) return;
            stumpsHit = true;
            ctx.Stadium.StrikerStumps.Break(ctx.Ball.State.Position.x);
            ctx.Cameras.CutTo(CameraShot.Wicket);
            EndBall(0);
        }

        private void OnBoundary(bool onTheFull)
        {
            if (Phase != MatchPhase.BallLive) return;
            ctx.Cameras.CutTo(CameraShot.Boundary);
            EndBall(onTheFull ? 6 : 4);
        }

        private void OnBallStopped()
        {
            if (Phase == MatchPhase.BallLive) EndBall(RunsForDistance());
        }

        private void CheckBallDead()
        {
            bool throughToKeeper = !ctx.Ball.HasBeenStruck && ctx.Ball.State.Position.z < DeadBehindStumpsZ;
            if (throughToKeeper || phaseTime > BallTimeoutSeconds) EndBall(RunsForDistance());
        }

        /// <summary>
        /// Phase 1 has no fielders, so runs come from how far the ball travels.
        /// FieldingManager replaces this method in Phase 3.
        /// </summary>
        private int RunsForDistance()
        {
            if (!ctx.Ball.HasBeenStruck) return 0;
            Vector3 p = ctx.Ball.State.Position;
            float distance = new Vector2(p.x, p.z).magnitude;
            if (distance >= ctx.Settings.threeDistance) return 3;
            if (distance >= ctx.Settings.twoDistance) return 2;
            return distance >= ctx.Settings.singleDistance ? 1 : 0;
        }

        private void EndBall(int batRuns)
        {
            var outcome = new BallOutcome { BatRuns = batRuns, Bowled = stumpsHit, Extra = Extra.None };
            if (delivery.IsNoBall) outcome.Extra = Extra.NoBall;
            else if (!ctx.Ball.HasBeenStruck && !stumpsHit && ctx.Bowling.IsWide(delivery)) outcome.Extra = Extra.Wide;

            ctx.Batting.EndDelivery();
            ctx.Score.Apply(outcome);
            ctx.Ui.ShowOutcome(outcome);
            Enter(MatchPhase.BallDead);
        }

        private void FinishBall()
        {
            MatchResult result = ctx.Score.Result;
            if (result == MatchResult.InProgress)
            {
                PrepareBall();
                return;
            }
            ResetForNextBall();
            ctx.Batting.EndDelivery();
            ctx.Cameras.CutTo(CameraShot.Result);
            ctx.Ui.ShowResult(result, ctx.Score);
            Enter(MatchPhase.Finished);
        }

        private void Enter(MatchPhase phase)
        {
            Phase = phase;
            phaseTime = 0f;
        }
    }
}

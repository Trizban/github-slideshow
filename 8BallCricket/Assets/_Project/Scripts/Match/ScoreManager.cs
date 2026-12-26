using System;

namespace EightBallCricket.Match
{
    public enum Extra { None, Wide, NoBall }

    public enum MatchResult { InProgress, Won, Lost, Tied }

    public struct BallOutcome
    {
        public int BatRuns;
        public Extra Extra;
        public bool Bowled;
    }

    /// <summary>Applies the laws of the eight-legal-ball chase. Holds no scene references.</summary>
    public sealed class ScoreManager
    {
        private readonly int legalBallsPerInnings;
        private readonly int wicketsPerInnings;

        public int Runs { get; private set; }
        public int Wickets { get; private set; }
        public int LegalBalls { get; private set; }
        public int Extras { get; private set; }
        public int Target { get; private set; }

        public int BallsPerInnings { get { return legalBallsPerInnings; } }
        public int BallsRemaining { get { return legalBallsPerInnings - LegalBalls; } }
        public int RunsNeeded { get { return Math.Max(0, Target - Runs); } }

        public event Action Changed;

        public ScoreManager(int legalBallsPerInnings, int wicketsPerInnings)
        {
            this.legalBallsPerInnings = legalBallsPerInnings;
            this.wicketsPerInnings = wicketsPerInnings;
        }

        public void StartChase(int target)
        {
            Runs = Wickets = LegalBalls = Extras = 0;
            Target = target;
            RaiseChanged();
        }

        public void Apply(BallOutcome ball)
        {
            if (Result != MatchResult.InProgress)
                throw new InvalidOperationException("The innings is already over.");

            Runs += ball.BatRuns;
            if (ball.Extra == Extra.None)
            {
                LegalBalls++;
            }
            else
            {
                Runs++;
                Extras++;
            }

            // A batsman cannot be bowled off a no-ball, and a ball that hits the stumps is no wide.
            if (ball.Bowled && ball.Extra == Extra.None) Wickets++;
            RaiseChanged();
        }

        public MatchResult Result
        {
            get
            {
                if (Runs >= Target) return MatchResult.Won;
                if (LegalBalls < legalBallsPerInnings && Wickets < wicketsPerInnings) return MatchResult.InProgress;
                return Runs == Target - 1 ? MatchResult.Tied : MatchResult.Lost;
            }
        }

        private void RaiseChanged()
        {
            if (Changed != null) Changed();
        }
    }
}

using System;
using EightBallCricket.Match;
using NUnit.Framework;

namespace EightBallCricket.Tests
{
    public class ScoreManagerTests
    {
        private static ScoreManager Chase(int target)
        {
            var score = new ScoreManager(8, 3);
            score.StartChase(target);
            return score;
        }

        private static BallOutcome Ball(int runs, Extra extra = Extra.None, bool bowled = false)
        {
            return new BallOutcome { BatRuns = runs, Extra = extra, Bowled = bowled };
        }

        [Test]
        public void InningsLastsEightLegalBalls()
        {
            ScoreManager score = Chase(50);
            for (int i = 0; i < 7; i++) score.Apply(Ball(1));
            Assert.AreEqual(MatchResult.InProgress, score.Result);
            score.Apply(Ball(1));
            Assert.AreEqual(MatchResult.Lost, score.Result);
            Assert.AreEqual(8, score.Runs);
        }

        [Test]
        public void WidesAndNoBallsAddARunButNoBall()
        {
            ScoreManager score = Chase(50);
            score.Apply(Ball(0, Extra.Wide));
            score.Apply(Ball(4, Extra.NoBall));
            Assert.AreEqual(6, score.Runs);
            Assert.AreEqual(2, score.Extras);
            Assert.AreEqual(0, score.LegalBalls);
        }

        [Test]
        public void CannotBeBowledOffANoBall()
        {
            ScoreManager score = Chase(50);
            score.Apply(Ball(0, Extra.NoBall, true));
            Assert.AreEqual(0, score.Wickets);
            score.Apply(Ball(0, Extra.None, true));
            Assert.AreEqual(1, score.Wickets);
            Assert.AreEqual(1, score.LegalBalls);
        }

        [Test]
        public void ReachingTheTargetWinsImmediately()
        {
            ScoreManager score = Chase(6);
            score.Apply(Ball(6));
            Assert.AreEqual(MatchResult.Won, score.Result);
            Assert.AreEqual(7, score.BallsRemaining);
            Assert.Throws<InvalidOperationException>(() => score.Apply(Ball(1)));
        }

        [Test]
        public void LosingEveryWicketEndsTheChase()
        {
            ScoreManager score = Chase(20);
            for (int i = 0; i < 3; i++) score.Apply(Ball(0, Extra.None, true));
            Assert.AreEqual(MatchResult.Lost, score.Result);
        }

        [Test]
        public void OneShortIsATie()
        {
            ScoreManager score = Chase(9);
            for (int i = 0; i < 8; i++) score.Apply(Ball(1));
            Assert.AreEqual(MatchResult.Tied, score.Result);
        }
    }
}

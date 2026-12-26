using EightBallCricket.Bowling;
using EightBallCricket.Match;
using EightBallCricket.Simulation;
using UnityEngine;

namespace EightBallCricket.Core
{
    /// <summary>All tuning in one asset: Assets/_Project/Settings/GameSettings.asset.</summary>
    [CreateAssetMenu(menuName = "8 Ball Cricket/Game Settings", fileName = "GameSettings")]
    public class GameSettings : ScriptableObject
    {
        public MatchSettings match = new MatchSettings();
        public BattingSettings batting = new BattingSettings();
        public BowlingSettings bowling = new BowlingSettings();
        public BallPhysicsSettings ball = new BallPhysicsSettings();
    }
}

using System;
using System.Collections.Generic;

namespace BroadenHorizons
{
    /// <summary>Every number of the score and victory system, gathered here so it can be tuned.</summary>
    public static class ScoreRules
    {
        // Points for the current state of the empire
        public const int OWNED_PLANET = 100;
        public const int EXPLORED_PLANET = 10;          // explored but not colonized
        public const int EXPLORED_REGION = 2;           // on owned planets, not counting the City
        public const int IMPROVEMENT = 15;
        public const int STAFFED_IMPROVEMENT = 5;       // extra when a worker is in it
        public const int TECH_PER_COLUMN = 20;          // multiplied by the column of the technology in the tree
        public const int COLONISTS_PER_POINT = 10;

        // Victory
        public const int BONUS_PER_TURN_LEFT = 10;
        public static readonly int[] TurnLimits = [100, 150, 200];
        public const int DEFAULT_TURN_LIMIT = 150;
        private const int TargetRounding = 50;

        // Target score for a 150 turn game
        public static readonly IReadOnlyDictionary<Difficulty, int> TargetByDifficulty = new Dictionary<Difficulty, int>
        {
            [Difficulty.Easy] = 2000,
            [Difficulty.Normal] = 2500,
            [Difficulty.Hard] = 3000
        };

        // The target is multiplied by this factor for each turn limit
        public static readonly IReadOnlyDictionary<int, double> TargetFactorByTurnLimit = new Dictionary<int, double>
        {
            [100] = 0.65,
            [150] = 1.0,
            [200] = 1.35
        };

        public static int TargetScore(Difficulty difficulty, int turnLimit)
        {
            double factor = TargetFactorByTurnLimit.TryGetValue(turnLimit, out double value) ? value : 1.0;
            return (int)Math.Round(TargetByDifficulty[difficulty] * factor / TargetRounding) * TargetRounding;
        }
    }
}

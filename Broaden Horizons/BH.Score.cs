namespace BroadenHorizons
{
    public partial class BH
    {
        /// <summary>Turn and score shown at the left of the top bar.</summary>
        private string BuildStatusLabel(int turn, bool compact)
        {
            bool running = State.Result == GameResult.None && Settings.TurnLimit > 0;
            string turnText = running ? $"TURN: {turn}/{Settings.TurnLimit}" : $"TURN: {turn}";
            if (compact) return turnText; // the planet screen has no room for the score

            int score = ScoreBreakdown.Calculate(Planets, Techs).Total;
            string scoreText = State.Result switch
            {
                GameResult.Victory => $"SCORE: {State.FinalScore} (WON)",
                GameResult.Defeat => $"SCORE: {State.FinalScore} (LOST)",
                _ => running ? $"SCORE: {score}/{ScoreRules.TargetScore(Settings.Difficulty, Settings.TurnLimit)}" : $"SCORE: {score}"
            };
            return $"{turnText}   {scoreText}";
        }

        private string BuildScoreTooltip()
        {
            ScoreBreakdown score = ScoreBreakdown.Calculate(Planets, Techs);
            string goal = State.Result == GameResult.None && Settings.TurnLimit > 0
                ? $"\nGoal: {ScoreRules.TargetScore(Settings.Difficulty, Settings.TurnLimit)} points by turn {Settings.TurnLimit}" +
                  $"\nVictory bonus: {ScoreRules.BONUS_PER_TURN_LEFT} points per turn left"
                : "";
            return $"Current score: {score.Total}\n{score.Describe()}{goal}";
        }
    }
}

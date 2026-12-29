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

            int score = ScoreBreakdown.Calculate(Planets, Techs, State).Total;
            string scoreText = State.Result switch
            {
                GameResult.Victory => $"SCORE: {State.FinalScore} (WON)",
                GameResult.Defeat => $"SCORE: {State.FinalScore} (LOST)",
                _ when Rivals.Count > 0 => $"SCORE: {score} ({Ordinal(HumanPosition())} of {Rivals.Count + 1})",
                _ => running ? $"SCORE: {score}/{ScoreRules.TargetScore(Settings.Difficulty, Settings.TurnLimit)}" : $"SCORE: {score}"
            };
            return $"{turnText}   {scoreText}";
        }

        private string BuildScoreTooltip()
        {
            ScoreBreakdown score = ScoreBreakdown.Calculate(Planets, Techs, State);
            string project = State.ActiveProject >= 0
                ? $"\nBuilding {MegaprojectRules.All[State.ActiveProject].Name}: {MegaprojectManager.PercentDone(State, State.ActiveProject)}%"
                : "";
            string goal = State.Result == GameResult.None && Settings.TurnLimit > 0
                ? Rivals.Count > 0
                    ? $"\nGoal: the highest score after turn {Settings.TurnLimit}"
                    : $"\nGoal: {ScoreRules.TargetScore(Settings.Difficulty, Settings.TurnLimit)} points by turn {Settings.TurnLimit}"
                : "";
            return $"Current score: {score.Total}\n{score.Describe()}{project}{goal}\nClick or press R for the ranking";
        }
    }
}

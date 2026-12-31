using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace BroadenHorizons.Screens
{
    /// <summary>Ranking of every player, the points by category and how the score grew turn by turn.</summary>
    public class ScoreScreen
    {
        private const int TitleY = 40;
        private const int HeaderY = 100;
        private const int FirstRowY = 140;
        private const int RowHeight = 34;
        private const int StylesY = 296;
        private const int ChartLeft = 130;
        private const int ChartTop = 330;
        private const int ChartWidth = 1400;
        private const int ChartHeight = 470;
        private const int ValueLines = 5;          // horizontal grid lines of the chart
        private const int TurnLines = 10;          // vertical grid lines, at most
        private const int LineThickness = 3;

        private static readonly (int X, string Title)[] Columns =
        [
            (60, "Pos."), (130, "Player"), (270, "Score"), (390, "Planets"), (520, "Explored"), (650, "Regions"),
            (780, "Improvements"), (960, "Technologies"), (1140, "Population"), (1300, "Megaprojects")
        ];

        private static Rectangle BackButton =>
            new((Constants.SCREEN_WIDTH - Constants.MENU_BUTTON_WIDTH) / 2, 835,
                Constants.MENU_BUTTON_WIDTH, Constants.MENU_BUTTON_HEIGHT);

        private readonly BH _game;

        public ScoreScreen(BH game)
        {
            _game = game;
        }

        public void Update(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
        {
            _game.tooltipText = "";
            _game.mousePos = new Vector2(mouse.X, mouse.Y);

            bool clickedBack = mouse.LeftButton == ButtonState.Pressed && _game._prevMouse.LeftButton == ButtonState.Released &&
                               BackButton.Contains(mouse.Position);
            if (clickedBack || keyboard.IsKeyDown(Keys.Escape) && !_game.WasKeyDown(Keys.Escape) ||
                keyboard.IsKeyDown(Keys.R) && !_game.WasKeyDown(Keys.R))
            {
                _game.CurrentState = BH.GameState.GalaxyMap;
                _game.requireMouseRelease = true;
            }
        }

        public void Draw(GameTime gameTime)
        {
            _game.GraphicsDevice.Clear(ListUI.Background);

            DrawTitle();
            DrawRanking();
            DrawStyles();
            DrawChart();

            UIHelpers.DrawRoundedButton(_game._spriteBatch, _game._pixel, BackButton, "Back", Constants.UI_START_BUTTON,
                _game._bitmapFont, BackButton.Contains(_game.mousePos));
            UIHelpers.DrawTooltip(_game._spriteBatch, _game.tooltipText, _game.mousePos, _game._bitmapFontTooltip, _game._pixel);
        }

        private void DrawTitle()
        {
            string title = _game.State.Result switch
            {
                GameResult.Victory => "VICTORY",
                GameResult.Defeat => "DEFEAT",
                _ => "RANKING"
            };
            Vector2 size = _game._bitmapFontBig.MeasureString(title);
            ListUI.DrawText(_game, _game._bitmapFontBig, title, (int)(Constants.SCREEN_WIDTH - size.X) / 2, TitleY, ListUI.Text);

            // The result was fixed when the game ended, even if everyone keeps playing
            int limit = _game.Settings.TurnLimit;
            if (_game.State.Result != GameResult.None && _game.ScoreHistory.Count > 0)
            {
                int end = limit > 0 ? Math.Min(limit, _game.ScoreHistory.Count - 1) : _game.ScoreHistory.Count - 1;
                int[] final = _game.ScoreHistory[end];
                string text = "Final result: " + string.Join("   ", Ranking(final).Select(id => $"{Players.Name(id)} {final[id]}"));
                ListUI.DrawText(_game, _game._bitmapFont, text, Columns[0].X, TitleY + 30, ListUI.Amber);
            }
        }

        // Best score first; on a tie whoever plays first goes first
        private static IEnumerable<int> Ranking(int[] scores) =>
            Enumerable.Range(0, scores.Length).OrderByDescending(id => scores[id]).ThenBy(id => id);

        private void DrawRanking()
        {
            foreach (var (x, title) in Columns)
                ListUI.DrawColumnHeader(_game, x, HeaderY, title);

            ScoreBreakdown[] scores = _game.CurrentScores();
            int y = FirstRowY;
            int position = 1;
            foreach (int id in Ranking([.. scores.Select(s => s.Total)]))
            {
                ScoreBreakdown s = scores[id];
                string[] values =
                [
                    position.ToString(), Players.Name(id), s.Total.ToString(), s.OwnedPlanets.ToString(),
                    s.ExploredPlanets.ToString(), s.Regions.ToString(), s.Improvements.ToString(),
                    s.Technologies.ToString(), s.Population.ToString(), s.Megaprojects.ToString()
                ];
                for (int c = 0; c < values.Length; c++)
                    ListUI.DrawText(_game, _game._bitmapFont, values[c], Columns[c].X, y, c == 1 ? Players.Color(id) : ListUI.Text);

                y += RowHeight;
                position++;
            }
        }

        private void DrawStyles()
        {
            string text = string.Join("     ", _game.Rivals.Select(rival =>
                $"{Players.Name(rival.Id)}: {RivalStyles.Profile(rival.State.Style).Description}"));
            ListUI.DrawText(_game, _game._bitmapFontTooltip, text, Columns[0].X, StylesY, ListUI.Muted);
        }

        private void DrawChart()
        {
            var history = _game.ScoreHistory;
            if (history.Count == 0) return;

            bool solo = _game.Rivals.Count == 0;
            int limit = _game.Settings.TurnLimit;
            int target = solo && limit > 0 ? ScoreRules.TargetScore(_game.Settings.Difficulty, limit) : 0;

            // Entry i of the history holds the scores after i turns
            int lastTurn = Math.Max(1, history.Count - 1);
            int top = NiceCeiling(Math.Max(target, history.Max(scores => scores.Max())));
            float X(int turn) => ChartLeft + ChartWidth * turn / (float)lastTurn;
            float Y(int score) => ChartTop + ChartHeight - ChartHeight * score / (float)top;

            for (int i = 0; i <= ValueLines; i++)
            {
                int value = top / ValueLines * i;
                Line(new Vector2(ChartLeft, Y(value)), new Vector2(ChartLeft + ChartWidth, Y(value)), ListUI.Track, 1);
                ListUI.DrawText(_game, _game._bitmapFontTooltip, value.ToString(), Columns[0].X, (int)Y(value), ListUI.Muted);
            }

            int step = NiceCeiling(lastTurn) / TurnLines;
            step = Math.Max(1, step);
            for (int turn = 0; turn <= lastTurn; turn += step)
            {
                Line(new Vector2(X(turn), ChartTop), new Vector2(X(turn), ChartTop + ChartHeight), ListUI.Track, 1);
                ListUI.DrawText(_game, _game._bitmapFontTooltip, turn.ToString(), (int)X(turn) - 6, ChartTop + ChartHeight + 15, ListUI.Muted);
            }

            if (target > 0)
                Line(new Vector2(ChartLeft, Y(target)), new Vector2(ChartLeft + ChartWidth, Y(target)), ListUI.Amber, 1);
            if (limit > 0 && limit <= lastTurn)
                Line(new Vector2(X(limit), ChartTop), new Vector2(X(limit), ChartTop + ChartHeight), ListUI.Amber, 1);

            // Drawn last to first, so the player's line stays on top
            for (int id = history[^1].Length - 1; id >= 0; id--)
            {
                for (int turn = 1; turn < history.Count; turn++)
                    Line(new Vector2(X(turn - 1), Y(history[turn - 1][id])), new Vector2(X(turn), Y(history[turn][id])),
                        Players.Color(id), LineThickness);
            }

            ShowValuesUnderMouse(lastTurn, X);
        }

        private void ShowValuesUnderMouse(int lastTurn, Func<int, float> x)
        {
            var chart = new Rectangle(ChartLeft, ChartTop, ChartWidth, ChartHeight);
            if (!chart.Contains(_game.mousePos.ToPoint())) return;

            int turn = (int)Math.Round((_game.mousePos.X - ChartLeft) / ChartWidth * lastTurn);
            turn = Math.Clamp(turn, 0, _game.ScoreHistory.Count - 1);
            Line(new Vector2(x(turn), ChartTop), new Vector2(x(turn), ChartTop + ChartHeight), ListUI.Muted, 1);

            int[] scores = _game.ScoreHistory[turn];
            var text = new StringBuilder($"After {turn} turns");
            foreach (int id in Ranking(scores))
                text.Append($"\n{Players.Name(id)}: {scores[id]}");
            _game.tooltipText = text.ToString();
        }

        private void Line(Vector2 from, Vector2 to, Color color, int thickness) =>
            _game._spriteBatch.DrawLine(_game._pixel, from, to, color, thickness);

        // Next 1, 2 or 5 followed by zeros, so the grid has round numbers
        private static int NiceCeiling(int value)
        {
            for (int power = 10; ; power *= 10)
            {
                foreach (int factor in new[] { 1, 2, 5 })
                {
                    if (factor * power >= value) return factor * power;
                }
            }
        }
    }
}

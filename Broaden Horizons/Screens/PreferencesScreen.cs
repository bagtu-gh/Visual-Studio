using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.BitmapFonts;

namespace BroadenHorizons.Screens
{
    public class PreferencesScreen
    {
        private readonly BH _game;
        private readonly PlanetDensity[] _densityOptions = [PlanetDensity.Sparse, PlanetDensity.Normal, PlanetDensity.Dense];
        private readonly bool[] _eventOptions = [true, false];
        private readonly Difficulty[] _difficultyOptions = [Difficulty.Easy, Difficulty.Normal, Difficulty.Hard];
        private readonly MapSize[] _mapSizeOptions = [MapSize.Small, MapSize.Medium, MapSize.Large, MapSize.Huge];
        private const int LEFT_MARGIN = 120;
        private const int RIGHT_COLUMN_X = 820;
        private const int EVENTS_X = 1340;
        private const int BUTTON_WIDTH = 150;
        private const int BUTTON_HEIGHT = 50;
        private const int BUTTON_SPACING = 20;
        private const int EVENT_BUTTON_WIDTH = 105;
        private const int TITLE_Y = 50;
        private const int GALAXY_LABEL_Y = 120;
        private const int GALAXY_BUTTONS_Y = 150;
        private const int GAME_LABEL_Y = 230;
        private const int GAME_BUTTONS_Y = 260;
        private const int DIFFICULTY_LABEL_Y = 350;
        private const int CARDS_Y = 380;
        private const int CARD_HEIGHT = 260;
        private const int CARD_LINE_Y = 80;       // first text line, from the top of a card
        private const int CARD_LINE_HEIGHT = 34;
        private const int GOAL_Y = 685;
        private const int START_BUTTON_Y = 750;
        private const int START_BUTTON_WIDTH = 220;

        // Choices are edited on a copy of the settings and only applied when "Start Game" is pressed, so leaving
        // this screen with Esc never changes the rules of the game that is running.
        private GameSettings _pending = new();

        public PreferencesScreen(BH game)
        {
            _game = game;
        }

        /// <summary>Loads the current game settings into the pending choices (call when opening the screen).</summary>
        public void SyncFromSettings()
        {
            _pending = _game.Settings.Clone();
            if (_pending.TurnLimit <= 0) _pending.TurnLimit = ScoreRules.DEFAULT_TURN_LIMIT;
        }

        public void Update(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
        {
            _game.tooltipText = "";

            if (mouse.LeftButton == ButtonState.Pressed && _game._prevMouse.LeftButton == ButtonState.Released)
                Click(mouse.Position);

            if (keyboard.IsKeyDown(Keys.Escape) && !_game.WasKeyDown(Keys.Escape))
            {
                _game.CurrentState = BH.GameState.MainMenu;
            }
        }

        private void Click(Point point)
        {
            for (int i = 0; i < _mapSizeOptions.Length; i++)
                if (MapSizeBounds(i).Contains(point)) _pending.MapSize = _mapSizeOptions[i];

            for (int i = 0; i < _densityOptions.Length; i++)
                if (DensityBounds(i).Contains(point)) _pending.Density = _densityOptions[i];

            for (int i = 0; i <= Players.MaxRivals; i++)
                if (RivalBounds(i).Contains(point)) _pending.Rivals = i;

            for (int i = 0; i < ScoreRules.TurnLimits.Length; i++)
                if (TurnLimitBounds(i).Contains(point)) _pending.TurnLimit = ScoreRules.TurnLimits[i];

            for (int i = 0; i < _eventOptions.Length; i++)
                if (EventBounds(i).Contains(point)) _pending.EventsEnabled = _eventOptions[i];

            for (int i = 0; i < _difficultyOptions.Length; i++)
                if (CardBounds(i).Contains(point)) _pending.Difficulty = _difficultyOptions[i];

            if (StartButtonBounds.Contains(point))
                StartGame();
        }

        private static Rectangle ButtonAt(int x, int index, int y, int width = BUTTON_WIDTH, int spacing = BUTTON_SPACING) =>
            new(x + index * (width + spacing), y, width, BUTTON_HEIGHT);

        private static Rectangle MapSizeBounds(int index) => ButtonAt(LEFT_MARGIN, index, GALAXY_BUTTONS_Y);
        private static Rectangle DensityBounds(int index) => ButtonAt(RIGHT_COLUMN_X, index, GALAXY_BUTTONS_Y);
        private static Rectangle RivalBounds(int index) => ButtonAt(LEFT_MARGIN, index, GAME_BUTTONS_Y);
        private static Rectangle TurnLimitBounds(int index) => ButtonAt(RIGHT_COLUMN_X, index, GAME_BUTTONS_Y);
        private static Rectangle EventBounds(int index) =>
            ButtonAt(EVENTS_X, index, GAME_BUTTONS_Y, EVENT_BUTTON_WIDTH, BUTTON_SPACING / 2);

        private static Rectangle StartButtonBounds =>
            new((Constants.SCREEN_WIDTH - START_BUTTON_WIDTH) / 2, START_BUTTON_Y, START_BUTTON_WIDTH, BUTTON_HEIGHT);

        private Rectangle CardBounds(int index)
        {
            int count = _difficultyOptions.Length;
            int width = (Constants.SCREEN_WIDTH - LEFT_MARGIN * 2 - BUTTON_SPACING * (count - 1)) / count;
            return new Rectangle(LEFT_MARGIN + index * (width + BUTTON_SPACING), CARDS_Y, width, CARD_HEIGHT);
        }

        private void StartGame()
        {
            GameSettings previous = _game.Settings;
            _game.Settings = _pending.Clone();

            // If the galaxy could not be generated the running game (if any) stays as it was,
            // so its settings (notably the planet count) must be restored too.
            if (!_game.NewGame())
                _game.Settings = previous;
        }

        private void DrawOption(Rectangle rect, string label, bool selected) =>
            UIHelpers.DrawRoundedButton(_game._spriteBatch, _game._pixel, rect, label,
                selected ? Constants.UI_SELECTED : Constants.UI_CARD, _game._bitmapFont,
                textColor: selected ? Constants.UI_TEXT : Constants.UI_TEXT_DIM,
                outlineColor: selected ? Constants.UI_SELECTED_BORDER : Constants.UI_BORDER);

        public void Draw(GameTime gameTime)
        {
            _game.GraphicsDevice.Clear(Constants.UI_BACKGROUND);
            DrawCentred(_game._bitmapFontBig, "NEW GAME", TITLE_Y, Constants.UI_TEXT);

            DrawLabel("Map Size", LEFT_MARGIN, GALAXY_LABEL_Y);
            for (int i = 0; i < _mapSizeOptions.Length; i++)
                DrawOption(MapSizeBounds(i), _mapSizeOptions[i].ToString(), _pending.MapSize == _mapSizeOptions[i]);

            DrawLabel($"Planet Density ({_pending.PlanetsForDensity} planets)", RIGHT_COLUMN_X, GALAXY_LABEL_Y);
            for (int i = 0; i < _densityOptions.Length; i++)
                DrawOption(DensityBounds(i), _densityOptions[i].ToString(), _pending.Density == _densityOptions[i]);

            DrawLabel("Opponents", LEFT_MARGIN, GAME_LABEL_Y);
            for (int i = 0; i <= Players.MaxRivals; i++)
                DrawOption(RivalBounds(i), i == 0 ? "Solo" : i == 1 ? "1 rival" : $"{i} rivals", _pending.Rivals == i);

            DrawLabel("Turn Limit", RIGHT_COLUMN_X, GAME_LABEL_Y);
            for (int i = 0; i < ScoreRules.TurnLimits.Length; i++)
                DrawOption(TurnLimitBounds(i), ScoreRules.TurnLimits[i].ToString(), _pending.TurnLimit == ScoreRules.TurnLimits[i]);

            DrawLabel("Events", EVENTS_X, GAME_LABEL_Y);
            for (int i = 0; i < _eventOptions.Length; i++)
                DrawOption(EventBounds(i), _eventOptions[i] ? "On" : "Off", _pending.EventsEnabled == _eventOptions[i]);

            bool solo = _pending.Rivals == 0;
            DrawLabel(solo ? "Difficulty: target score and starting resources" : "Difficulty: how well the rivals play",
                LEFT_MARGIN, DIFFICULTY_LABEL_Y);
            for (int i = 0; i < _difficultyOptions.Length; i++)
                DrawDifficultyCard(_difficultyOptions[i], CardBounds(i), solo);

            string goal = solo
                ? $"Goal: reach {ScoreRules.TargetScore(_pending.Difficulty, _pending.TurnLimit)} points in {_pending.TurnLimit} turns"
                : $"Goal: have the highest score after {_pending.TurnLimit} turns. Everyone starts with the same planet.";
            DrawCentred(_game._bitmapFont, goal, GOAL_Y, Constants.UI_TEXT);

            UIHelpers.DrawRoundedButton(_game._spriteBatch, _game._pixel, StartButtonBounds, "Start Game",
                Constants.UI_START_BUTTON, _game._bitmapFont, outlineColor: Constants.UI_TEXT);
        }

        // What the card says depends on what difficulty changes: the world when alone, the rivals otherwise
        private string[] CardLines(Difficulty difficulty, bool solo)
        {
            if (!solo)
                return OpponentAI.Describe(difficulty);

            DifficultyProfile profile = Constants.DifficultyProfiles[difficulty];
            return
            [
                $"Target: {ScoreRules.TargetScore(difficulty, _pending.TurnLimit)} points",
                $"Start: {profile.InitialFood} food, {profile.InitialMaterials} mat, {profile.InitialScience} sci, {profile.InitialEnergy} energy",
                $"{profile.InitialPopulation} population, {profile.InitialProbes} probes"
            ];
        }

        private void DrawDifficultyCard(Difficulty difficulty, Rectangle rect, bool solo)
        {
            bool selected = _pending.Difficulty == difficulty;
            Color accent = Constants.DifficultyColors[difficulty];
            // Each difficulty has its color; the chosen card is tinted with it
            Color fill = Color.Lerp(Constants.UI_CARD, accent, selected ? 0.20f : 0.05f);
            Color border = selected ? accent : Color.Lerp(Constants.UI_CARD, accent, 0.45f);
            UIHelpers.DrawRoundedButton(_game._spriteBatch, _game._pixel, rect, string.Empty, fill, _game._bitmapFont, outlineColor: border);
            _game._spriteBatch.Draw(_game._pixel, new Rectangle(rect.X + 8, rect.Y + 2, rect.Width - 16, 6), accent);

            string title = difficulty.ToString().ToUpperInvariant();
            float titleWidth = _game._bitmapFontBig.MeasureString(title).Width;
            _game._spriteBatch.DrawString(_game._bitmapFontBig, title,
                new Vector2((int)(rect.X + (rect.Width - titleWidth) / 2), rect.Y + 16), accent);

            string[] lines = CardLines(difficulty, solo);
            for (int i = 0; i < lines.Length; i++)
            {
                float width = _game._bitmapFont.MeasureString(lines[i]).Width;
                _game._spriteBatch.DrawString(_game._bitmapFont, lines[i],
                    new Vector2((int)(rect.X + (rect.Width - width) / 2), rect.Y + CARD_LINE_Y + i * CARD_LINE_HEIGHT),
                    selected ? Constants.UI_TEXT : Constants.UI_TEXT_DIM);
            }
        }

        private void DrawLabel(string text, int x, int y) =>
            _game._spriteBatch.DrawString(_game._bitmapFont, text, new Vector2(x, y), Constants.UI_MUTED);

        private void DrawCentred(BitmapFont font, string text, int y, Color color)
        {
            float width = font.MeasureString(text).Width;
            _game._spriteBatch.DrawString(font, text, new Vector2((int)(Constants.SCREEN_WIDTH - width) / 2, y), color);
        }
    }
}

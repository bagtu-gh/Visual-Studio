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
        private const int MAP_SIZE_X = 820;                 // map size buttons share the row with the density buttons
        private const int BUTTON_WIDTH = 150;
        private const int BUTTON_HEIGHT = 50;
        private const int BUTTON_SPACING = 20;
        private const int PLANET_LABEL_Y = 130;
        private const int PLANET_BUTTONS_Y = 180;
        private const int DIFFICULTY_CARDS_Y = 320;
        private const int DIFFICULTY_CARD_HEIGHT = 220;
        private const int DIFFICULTY_CARD_SPACING = 20;
        private const int EVENT_LABEL_Y = 580;
        private const int EVENT_BUTTONS_Y = 620;
        private const int START_BUTTON_Y = 760;
        private const int RIVALS_X = 490;
        private const int RIVAL_BUTTON_WIDTH = 60;
        private const int RIVAL_BUTTON_SPACING = 10;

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
            {
                for (int i = 0; i < _densityOptions.Length; i++)
                {
                    var rect = GetDensityButtonBounds(i);
                    if (rect.Contains(mouse.Position))
                    {
                        _pending.Density = _densityOptions[i];
                        return;
                    }
                }

                for (int i = 0; i < _mapSizeOptions.Length; i++)
                {
                    if (GetMapSizeButtonBounds(i).Contains(mouse.Position))
                    {
                        _pending.MapSize = _mapSizeOptions[i];
                        return;
                    }
                }

                for (int i = 0; i < ScoreRules.TurnLimits.Length; i++)
                {
                    if (GetTurnLimitButtonBounds(i).Contains(mouse.Position))
                    {
                        _pending.TurnLimit = ScoreRules.TurnLimits[i];
                        return;
                    }
                }

                for (int i = 0; i <= Players.MaxRivals; i++)
                {
                    if (GetRivalButtonBounds(i).Contains(mouse.Position))
                    {
                        _pending.Rivals = i;
                        return;
                    }
                }

                for (int i = 0; i < _difficultyOptions.Length; i++)
                {
                    var rect = GetDifficultyCardBounds(i);
                    if (rect.Contains(mouse.Position))
                    {
                        _pending.Difficulty = _difficultyOptions[i];
                        return;
                    }
                }

                for (int i = 0; i < _eventOptions.Length; i++)
                {
                    var rect = GetEventButtonBounds(i);
                    if (rect.Contains(mouse.Position))
                    {
                        _pending.EventsEnabled = _eventOptions[i];
                        return;
                    }
                }

                var startGameButton = StartButtonBounds;
                if (startGameButton.Contains(mouse.Position))
                {
                    StartGame();
                }
            }

            if (keyboard.IsKeyDown(Keys.Escape) && !_game.WasKeyDown(Keys.Escape))
            {
                _game.CurrentState = BH.GameState.MainMenu;
            }
        }

        private static Rectangle GetDensityButtonBounds(int index) =>
            new(LEFT_MARGIN + index * (BUTTON_WIDTH + BUTTON_SPACING), PLANET_BUTTONS_Y, BUTTON_WIDTH, BUTTON_HEIGHT);

        private static Rectangle GetEventButtonBounds(int index) =>
            new(LEFT_MARGIN + index * (BUTTON_WIDTH + BUTTON_SPACING), EVENT_BUTTONS_Y, BUTTON_WIDTH, BUTTON_HEIGHT);

        private static Rectangle StartButtonBounds => new((Constants.SCREEN_WIDTH - BUTTON_WIDTH) / 2, START_BUTTON_Y, BUTTON_WIDTH, BUTTON_HEIGHT);

        private static Rectangle GetMapSizeButtonBounds(int index) =>
            new(MAP_SIZE_X + index * (BUTTON_WIDTH + BUTTON_SPACING), PLANET_BUTTONS_Y, BUTTON_WIDTH, BUTTON_HEIGHT);

        private static Rectangle GetTurnLimitButtonBounds(int index) =>
            new(MAP_SIZE_X + index * (BUTTON_WIDTH + BUTTON_SPACING), EVENT_BUTTONS_Y, BUTTON_WIDTH, BUTTON_HEIGHT);

        private static Rectangle GetRivalButtonBounds(int index) =>
            new(RIVALS_X + index * (RIVAL_BUTTON_WIDTH + RIVAL_BUTTON_SPACING), EVENT_BUTTONS_Y, RIVAL_BUTTON_WIDTH, BUTTON_HEIGHT);

        private Rectangle GetDifficultyCardBounds(int index)
        {
            int count = _difficultyOptions.Length;
            int cardWidth = (Constants.SCREEN_WIDTH - LEFT_MARGIN * 2 - DIFFICULTY_CARD_SPACING * (count - 1)) / count;
            return new Rectangle(
                LEFT_MARGIN + index * (cardWidth + DIFFICULTY_CARD_SPACING),
                DIFFICULTY_CARDS_Y,
                cardWidth,
                DIFFICULTY_CARD_HEIGHT);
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
            string title = "PREFERENCES";
            _game.GraphicsDevice.Clear(Constants.UI_BACKGROUND);
            Vector2 titleSize = _game._bitmapFontBig.MeasureString(title);
            _game._spriteBatch.DrawString(_game._bitmapFontBig, title, new Vector2((Constants.SCREEN_WIDTH - titleSize.X) / 2, 50), Constants.UI_TEXT);

            string densityLabel = $"Planet Density ({_pending.PlanetsForDensity} planets)";
            _game._spriteBatch.DrawString(_game._bitmapFont, densityLabel, new Vector2(LEFT_MARGIN, PLANET_LABEL_Y), Constants.UI_MUTED);

            for (int i = 0; i < _densityOptions.Length; i++)
            {
                var rect = GetDensityButtonBounds(i);
                DrawOption(rect, _densityOptions[i].ToString(), _pending.Density == _densityOptions[i]);
            }

            _game._spriteBatch.DrawString(_game._bitmapFont, "Map Size", new Vector2(MAP_SIZE_X, PLANET_LABEL_Y), Constants.UI_MUTED);
            for (int i = 0; i < _mapSizeOptions.Length; i++)
            {
                bool selected = _pending.MapSize == _mapSizeOptions[i];
                DrawOption(GetMapSizeButtonBounds(i), _mapSizeOptions[i].ToString(), selected);
            }

            _game._spriteBatch.DrawString(_game._bitmapFont, "Difficulty", new Vector2(LEFT_MARGIN, 280), Constants.UI_MUTED);
            for (int i = 0; i < _difficultyOptions.Length; i++)
            {
                Difficulty difficulty = _difficultyOptions[i];
                DifficultyProfile profile = Constants.DifficultyProfiles[difficulty];
                Rectangle rect = GetDifficultyCardBounds(i);
                bool selected = _pending.Difficulty == difficulty;
                Color accent = Constants.DifficultyColors[difficulty];
                Color cardTextColor = selected ? Constants.UI_TEXT : Constants.UI_TEXT_DIM;
                // Each difficulty has its color; the chosen card is tinted with it
                Color fill = Color.Lerp(Constants.UI_CARD, accent, selected ? 0.20f : 0.05f);
                Color border = selected ? accent : Color.Lerp(Constants.UI_CARD, accent, 0.45f);
                UIHelpers.DrawRoundedButton(_game._spriteBatch, _game._pixel, rect, string.Empty, fill, _game._bitmapFont, outlineColor: border);
                _game._spriteBatch.Draw(_game._pixel, new Rectangle(rect.X + 8, rect.Y + 2, rect.Width - 16, 6), accent);

                string difficultyTitle = difficulty.ToString().ToUpperInvariant();
                Vector2 difficultyTitleSize = _game._bitmapFontBig.MeasureString(difficultyTitle);
                _game._spriteBatch.DrawString(
                    _game._bitmapFontBig,
                    difficultyTitle,
                    new Vector2(rect.X + (rect.Width - difficultyTitleSize.X) / 2, rect.Y),
                    accent);

                int leftColumnX = rect.X + 22;
                int rightColumnX = rect.X + rect.Width / 2;
                int resourcesY = rect.Y + 82;
                string resourcesTitle = "Starting resources";
                Vector2 resourcesTitleSize = _game._bitmapFont.MeasureString(resourcesTitle);
                _game._spriteBatch.DrawString(
                    _game._bitmapFont,
                    resourcesTitle,
                    new Vector2(rect.X + (rect.Width - resourcesTitleSize.X) / 2, rect.Y + 48),
                    cardTextColor);
                _game._spriteBatch.DrawString(_game._bitmapFont, $"Food: {profile.InitialFood}", new Vector2(leftColumnX, resourcesY), cardTextColor);
                _game._spriteBatch.DrawString(_game._bitmapFont, $"Materials: {profile.InitialMaterials}", new Vector2(rightColumnX, resourcesY), cardTextColor);
                _game._spriteBatch.DrawString(_game._bitmapFont, $"Science: {profile.InitialScience}", new Vector2(leftColumnX, resourcesY + 30), cardTextColor);
                _game._spriteBatch.DrawString(_game._bitmapFont, $"Energy: {profile.InitialEnergy}", new Vector2(rightColumnX, resourcesY + 30), cardTextColor);
                _game._spriteBatch.DrawString(_game._bitmapFont, $"Population: {profile.InitialPopulation}", new Vector2(leftColumnX, resourcesY + 60), cardTextColor);
                _game._spriteBatch.DrawString(_game._bitmapFont, $"Probes: {profile.InitialProbes}", new Vector2(rightColumnX, resourcesY + 60), cardTextColor);
            }

            string eventLabel = "Event System";
            _game._spriteBatch.DrawString(_game._bitmapFont, eventLabel, new Vector2(LEFT_MARGIN, EVENT_LABEL_Y), Constants.UI_MUTED);
            for (int i = 0; i < _eventOptions.Length; i++)
            {
                string label = _eventOptions[i] ? "On" : "Off";
                var rect = GetEventButtonBounds(i);
                bool selected = _pending.EventsEnabled == _eventOptions[i];
                DrawOption(rect, label, selected);
            }

            string rivalsLabel = _pending.Rivals > 0 ? "Rivals (all start as Normal)" : "Rivals";
            _game._spriteBatch.DrawString(_game._bitmapFont, rivalsLabel, new Vector2(RIVALS_X, EVENT_LABEL_Y), Constants.UI_MUTED);
            for (int i = 0; i <= Players.MaxRivals; i++)
                DrawOption(GetRivalButtonBounds(i), i.ToString(), _pending.Rivals == i);

            _game._spriteBatch.DrawString(_game._bitmapFont, "Turn Limit", new Vector2(MAP_SIZE_X, EVENT_LABEL_Y), Constants.UI_MUTED);
            for (int i = 0; i < ScoreRules.TurnLimits.Length; i++)
                DrawOption(GetTurnLimitButtonBounds(i), ScoreRules.TurnLimits[i].ToString(), _pending.TurnLimit == ScoreRules.TurnLimits[i]);

            string goal = _pending.Rivals > 0
                ? $"Goal: have the highest score after {_pending.TurnLimit} turns"
                : $"Goal: reach {ScoreRules.TargetScore(_pending.Difficulty, _pending.TurnLimit)} points in {_pending.TurnLimit} turns";
            float goalWidth = _game._bitmapFont.MeasureString(goal).Width;
            _game._spriteBatch.DrawString(_game._bitmapFont, goal, new Vector2((int)(Constants.SCREEN_WIDTH - goalWidth) / 2, 705), Constants.UI_TEXT);

            var startGameButton = StartButtonBounds;
            UIHelpers.DrawRoundedButton(_game._spriteBatch, _game._pixel, startGameButton, "Start Game", Constants.UI_START_BUTTON,
                _game._bitmapFont, outlineColor: Constants.UI_TEXT);
        }
    }
}

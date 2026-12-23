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
        private readonly int[] _planetOptions = [15, 20, 30, 40];
        private readonly bool[] _eventOptions = [true, false];
        private readonly Difficulty[] _difficultyOptions = [Difficulty.Easy, Difficulty.Normal, Difficulty.Hard];
        private readonly MapSize[] _mapSizeOptions = [MapSize.Small, MapSize.Medium, MapSize.Large, MapSize.Huge];
        private const int LEFT_MARGIN = 120;
        private const int MAP_SIZE_X = 820;                 // map size buttons share the row with the planet buttons
        private const int BUTTON_WIDTH = 150;
        private const int BUTTON_HEIGHT = 50;
        private const int BUTTON_SPACING = 20;
        private const int PLANET_BUTTONS_Y = 180;
        private const int DIFFICULTY_CARDS_Y = 320;
        private const int DIFFICULTY_CARD_HEIGHT = 220;
        private const int DIFFICULTY_CARD_SPACING = 20;
        private const int EVENT_LABEL_Y = 580;
        private const int EVENT_BUTTONS_Y = 620;
        private const int START_BUTTON_Y = 760;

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
        }

        public void Update(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
        {
            _game.tooltipText = "";

            if (mouse.LeftButton == ButtonState.Pressed && _game._prevMouse.LeftButton == ButtonState.Released)
            {
                for (int i = 0; i < _planetOptions.Length; i++)
                {
                    var rect = new Rectangle(LEFT_MARGIN + i * (BUTTON_WIDTH + BUTTON_SPACING), PLANET_BUTTONS_Y, BUTTON_WIDTH, BUTTON_HEIGHT);
                    if (rect.Contains(mouse.Position))
                    {
                        _pending.NumberOfPlanets = _planetOptions[i];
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
                    var rect = new Rectangle(LEFT_MARGIN + i * (BUTTON_WIDTH + BUTTON_SPACING), EVENT_BUTTONS_Y, BUTTON_WIDTH, BUTTON_HEIGHT);
                    if (rect.Contains(mouse.Position))
                    {
                        _pending.EventsEnabled = _eventOptions[i];
                        return;
                    }
                }

                var startGameButton = new Rectangle((Constants.SCREEN_WIDTH - BUTTON_WIDTH) / 2, START_BUTTON_Y, BUTTON_WIDTH, BUTTON_HEIGHT);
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

        private static Rectangle GetMapSizeButtonBounds(int index) =>
            new(MAP_SIZE_X + index * (BUTTON_WIDTH + BUTTON_SPACING), PLANET_BUTTONS_Y, BUTTON_WIDTH, BUTTON_HEIGHT);

        private Rectangle GetDifficultyCardBounds(int index)
        {
            int cardWidth = (Constants.SCREEN_WIDTH - LEFT_MARGIN * 2 - DIFFICULTY_CARD_SPACING * 2) / 3;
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

        public void Draw(GameTime gameTime)
        {
            string title = "PREFERENCES";
            _game.GraphicsDevice.Clear(Constants.BACKGROUND_COLOR);
            Vector2 titleSize = _game._bitmapFontBig.MeasureString(title);
            _game._spriteBatch.DrawString(_game._bitmapFontBig, title, new Vector2((Constants.SCREEN_WIDTH - titleSize.X) / 2, 50), Color.Black);

            string planetLabel = "Number of Planets";
            _game._spriteBatch.DrawString(_game._bitmapFont, planetLabel, new Vector2(LEFT_MARGIN, 130), Color.Black);

            for (int i = 0; i < _planetOptions.Length; i++)
            {
                string label = _planetOptions[i].ToString();
                var rect = new Rectangle(LEFT_MARGIN + i * (BUTTON_WIDTH + BUTTON_SPACING), PLANET_BUTTONS_Y, BUTTON_WIDTH, BUTTON_HEIGHT);
                bool selected = _pending.NumberOfPlanets == _planetOptions[i];
                UIHelpers.DrawRoundedButton(
                    _game._spriteBatch,
                    _game._pixel,
                    rect,
                    label,
                    selected ? Constants.MenuSelectedColor : Constants.MenuNonSelectedColor,
                    _game._bitmapFont,
                    selected
                );
            }

            _game._spriteBatch.DrawString(_game._bitmapFont, "Map Size", new Vector2(MAP_SIZE_X, 130), Color.Black);
            for (int i = 0; i < _mapSizeOptions.Length; i++)
            {
                bool selected = _pending.MapSize == _mapSizeOptions[i];
                UIHelpers.DrawRoundedButton(
                    _game._spriteBatch,
                    _game._pixel,
                    GetMapSizeButtonBounds(i),
                    _mapSizeOptions[i].ToString(),
                    selected ? Constants.MenuSelectedColor : Constants.MenuNonSelectedColor,
                    _game._bitmapFont,
                    selected
                );
            }

            _game._spriteBatch.DrawString(_game._bitmapFont, "Difficulty", new Vector2(LEFT_MARGIN, 280), Color.Black);
            for (int i = 0; i < _difficultyOptions.Length; i++)
            {
                Difficulty difficulty = _difficultyOptions[i];
                DifficultyProfile profile = Constants.DifficultyProfiles[difficulty];
                Rectangle rect = GetDifficultyCardBounds(i);
                bool selected = _pending.Difficulty == difficulty;
                Color cardTextColor = selected ? Color.White : Color.DarkSlateGray;
                UIHelpers.DrawRoundedButton(
                    _game._spriteBatch,
                    _game._pixel,
                    rect,
                    string.Empty,
                    selected ? Constants.MenuSelectedColor : Constants.MenuNonSelectedColor,
                    _game._bitmapFont,
                    selected
                );

                string difficultyTitle = difficulty.ToString().ToUpperInvariant();
                Vector2 difficultyTitleSize = _game._bitmapFontBig.MeasureString(difficultyTitle);
                _game._spriteBatch.DrawString(
                    _game._bitmapFontBig,
                    difficultyTitle,
                    new Vector2(rect.X + (rect.Width - difficultyTitleSize.X) / 2, rect.Y),
                    cardTextColor);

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
            _game._spriteBatch.DrawString(_game._bitmapFont, eventLabel, new Vector2(LEFT_MARGIN, EVENT_LABEL_Y), Color.Black);
            for (int i = 0; i < _eventOptions.Length; i++)
            {
                string label = _eventOptions[i] ? "On" : "Off";
                var rect = new Rectangle(LEFT_MARGIN + i * (BUTTON_WIDTH + BUTTON_SPACING), EVENT_BUTTONS_Y, BUTTON_WIDTH, BUTTON_HEIGHT);
                bool selected = _pending.EventsEnabled == _eventOptions[i];
                UIHelpers.DrawRoundedButton(
                    _game._spriteBatch,
                    _game._pixel,
                    rect,
                    label,
                    selected ? Constants.MenuSelectedColor : Constants.MenuNonSelectedColor,
                    _game._bitmapFont,
                    selected
                );
            }

            var startGameButton = new Rectangle((Constants.SCREEN_WIDTH - BUTTON_WIDTH) / 2, START_BUTTON_Y, BUTTON_WIDTH, BUTTON_HEIGHT);
            UIHelpers.DrawRoundedButton(
                _game._spriteBatch,
                _game._pixel,
                startGameButton,
                "Start Game",
                Color.DarkSlateGray,
                _game._bitmapFont
            );
        }
    }
}

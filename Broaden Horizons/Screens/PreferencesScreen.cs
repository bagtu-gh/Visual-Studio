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
        private readonly int[] _planetOptions = [15, 20, 25, 30];
        private readonly bool[] _eventOptions = [true, false];
        private readonly StartingPreset[] _presetOptions = [StartingPreset.Scarce, StartingPreset.Standard, StartingPreset.Abundant];
        private const int TOP_MARGIN = 180;
        private const int LEFT_MARGIN = 120;
        private const int BUTTON_WIDTH = 150;
        private const int BUTTON_HEIGHT = 50;
        private const int BUTTON_SPACING = 20;
        private const int BUTTON_VERT_DIST = 150;

        // Choices are edited on a copy of the settings and only applied when "Start Game" is pressed, so leaving
        // this screen with Esc never changes the rules of the game that is running.
        private GameSettings _pending = new GameSettings();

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
                    var rect = new Rectangle(LEFT_MARGIN + i * (BUTTON_WIDTH + BUTTON_SPACING), TOP_MARGIN, BUTTON_WIDTH, BUTTON_HEIGHT);
                    if (rect.Contains(mouse.Position))
                    {
                        _pending.NumberOfPlanets = _planetOptions[i];
                        return;
                    }
                }

                for (int i = 0; i < _presetOptions.Length; i++)
                {
                    var rect = new Rectangle(LEFT_MARGIN + i * (BUTTON_WIDTH + BUTTON_SPACING), TOP_MARGIN + BUTTON_VERT_DIST, BUTTON_WIDTH, BUTTON_HEIGHT);
                    if (rect.Contains(mouse.Position))
                    {
                        _pending.Preset = _presetOptions[i];
                        return;
                    }
                }

                for (int i = 0; i < _eventOptions.Length; i++)
                {
                    var rect = new Rectangle(LEFT_MARGIN + i * (BUTTON_WIDTH + BUTTON_SPACING), TOP_MARGIN + 2 * BUTTON_VERT_DIST, BUTTON_WIDTH, BUTTON_HEIGHT);
                    if (rect.Contains(mouse.Position))
                    {
                        _pending.EventsEnabled = _eventOptions[i];
                        return;
                    }
                }

                var startGameButton = new Rectangle((Constants.SCREEN_WIDTH - BUTTON_WIDTH) / 2, TOP_MARGIN + 3 * BUTTON_VERT_DIST, BUTTON_WIDTH, BUTTON_HEIGHT);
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
                var rect = new Rectangle(LEFT_MARGIN + i * (BUTTON_WIDTH + BUTTON_SPACING), TOP_MARGIN, BUTTON_WIDTH, BUTTON_HEIGHT);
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

            string resourceLabel = "Initial Resources";
            _game._spriteBatch.DrawString(_game._bitmapFont, resourceLabel, new Vector2(LEFT_MARGIN, 280), Color.Black);
            for (int i = 0; i < _presetOptions.Length; i++)
            {
                string label = _presetOptions[i].ToString();
                var rect = new Rectangle(LEFT_MARGIN + i * (BUTTON_WIDTH + BUTTON_SPACING), TOP_MARGIN + BUTTON_VERT_DIST, BUTTON_WIDTH, BUTTON_HEIGHT);
                bool selected = _pending.Preset == _presetOptions[i];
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

            string eventLabel = "Event System";
            _game._spriteBatch.DrawString(_game._bitmapFont, eventLabel, new Vector2(LEFT_MARGIN, 430), Color.Black);
            for (int i = 0; i < _eventOptions.Length; i++)
            {
                string label = _eventOptions[i] ? "On" : "Off";
                var rect = new Rectangle(LEFT_MARGIN + i * (BUTTON_WIDTH + BUTTON_SPACING), TOP_MARGIN + 2 * BUTTON_VERT_DIST, BUTTON_WIDTH, BUTTON_HEIGHT);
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

            var startGameButton = new Rectangle((Constants.SCREEN_WIDTH - BUTTON_WIDTH) / 2, TOP_MARGIN + 3 * BUTTON_VERT_DIST, BUTTON_WIDTH, BUTTON_HEIGHT);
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

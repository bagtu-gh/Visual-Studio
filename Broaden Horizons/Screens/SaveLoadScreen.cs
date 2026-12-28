using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.BitmapFonts;

namespace BroadenHorizons.Screens
{
    public class SaveLoadScreen
    {
        private const int SLOTS_TOP = 180;
        private const int SLOT_HEIGHT = 110;
        private const int SLOT_SPACING = 18;

        private readonly BH _game;

        public SaveLoadScreen(BH game)
        {
            _game = game;
        }

        public void Update(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
        {
            if (mouse.LeftButton == ButtonState.Pressed && _game._prevMouse.LeftButton == ButtonState.Released)
            {
                Point clickPoint = mouse.Position;
                Rectangle cancelButton = GetCancelButtonRect();
                if (cancelButton.Contains(clickPoint))
                {
                    _game.CurrentState = BH.GameState.MainMenu;
                    return;
                }

                for (int i = 0; i < Constants.MAX_SAVE_SLOTS; i++)
                {
                    Rectangle slotRect = GetSlotRect(i);
                    if (slotRect.Contains(clickPoint))
                    {
                        HandleSlotClick(i, gameTime);
                        return;
                    }
                }
            }

            if (keyboard.IsKeyDown(Keys.Escape) && !_game.WasKeyDown(Keys.Escape))
            {
                _game.CurrentState = BH.GameState.MainMenu;
            }
        }

        private void HandleSlotClick(int slotIndex, GameTime gameTime)
        {
            var slotInfo = _game.GetSaveSlotInfo(slotIndex);
            if (_game.CurrentSaveLoadMode == BH.SaveLoadMode.Load)
            {
                if (!slotInfo.Exists)
                {
                    _game._messageManager.Show("This slot is empty.", MessageType.Info, null, "INFO");
                    return;
                }

                if (_game.PrevState != BH.GameState.MainMenu)
                {
                    _game._messageManager.Show($"Load slot {slotIndex + 1}? Unsaved progress will be lost.", MessageType.Confirm, result =>
                    {
                        if (result) _game.LoadGameFromSlot(slotIndex, gameTime);
                    }, "CONFIRMATION", true);
                }
                else
                {
                    _game.LoadGameFromSlot(slotIndex, gameTime);
                }
            }
            else
            {
                if (slotInfo.Exists)
                {
                    _game._messageManager.Show($"Overwrite save slot {slotIndex + 1}?", MessageType.Confirm, result =>
                    {
                        if (result)
                        {
                            _game.SaveGameToSlot(slotIndex, gameTime);
                        }
                    }, "CONFIRMATION");
                }
                else
                {
                    _game.SaveGameToSlot(slotIndex, gameTime);
                }
            }
        }

        public void Draw(GameTime gameTime)
        {
            _game.GraphicsDevice.Clear(Constants.UI_BACKGROUND);

            string header = _game.CurrentSaveLoadMode == BH.SaveLoadMode.Load ? "Load Game" : "Save Game";
            string instructions = _game.CurrentSaveLoadMode == BH.SaveLoadMode.Load
                ? "Choose a save slot to load your game."
                : "Choose a save slot to store your game. Existing slots will be overwritten.";

            _game._spriteBatch.DrawString(_game._bitmapFontBig, header, new Vector2(80, 50), Constants.UI_TEXT);
            _game._spriteBatch.DrawString(_game._bitmapFont, instructions, new Vector2(80, 120), Constants.UI_MUTED);

            var slotInfos = _game.GetSaveSlotInfosCached();
            for (int i = 0; i < slotInfos.Count; i++)
            {
                DrawSaveSlot(i, slotInfos[i]);
            }

            Rectangle cancelButton = GetCancelButtonRect();
            bool overCancel = cancelButton.Contains(_game.mousePos);
            UIHelpers.DrawRoundedButton(_game._spriteBatch, _game._pixel, cancelButton, "Back",
                overCancel ? Constants.UI_CARD_HOVER : Constants.UI_CARD, _game._bitmapFont,
                outlineColor: overCancel ? Constants.UI_SELECTED_BORDER : Constants.UI_BORDER);

            string footer = "Press Esc to return.";
            Vector2 footerSize = _game._bitmapFont.MeasureString(footer);
            _game._spriteBatch.DrawString(_game._bitmapFont, footer, new Vector2((Constants.SCREEN_WIDTH - footerSize.X) / 2, cancelButton.Y + cancelButton.Height + 15), Constants.UI_MUTED);
        }

        private void DrawSaveSlot(int slotIndex, BH.SaveSlotInfo slotInfo)
        {
            Rectangle slotRect = GetSlotRect(slotIndex);
            // An empty slot cannot be loaded, so it does not react to the mouse when loading
            bool clickable = slotInfo.Exists || _game.CurrentSaveLoadMode == BH.SaveLoadMode.Save;
            bool isHovered = clickable && slotRect.Contains(_game.mousePos);

            UIHelpers.DrawRoundedButton(_game._spriteBatch, _game._pixel, slotRect, string.Empty,
                isHovered ? Constants.UI_CARD_HOVER : Constants.UI_CARD, _game._bitmapFont,
                outlineColor: isHovered ? Constants.UI_SELECTED_BORDER : Constants.UI_BORDER);

            // Stripe: green for a saved game, grey for an empty slot
            Color stripe = slotInfo.Exists ? Constants.DifficultyColors[Difficulty.Easy] : Constants.UI_BORDER;
            _game._spriteBatch.Draw(_game._pixel, new Rectangle(slotRect.X + 2, slotRect.Y + 8, 6, slotRect.Height - 16), stripe);

            string title = slotInfo.Exists
                ? $"Slot {slotIndex + 1} - Turn {slotInfo.Turn}"
                : $"Slot {slotIndex + 1} - Empty";

            string dateLine = slotInfo.Exists
                ? $"Saved: {slotInfo.SavedAtUtc.ToLocalTime():g}"
                : string.Empty;

            string promptLine;
            if (_game.CurrentSaveLoadMode == BH.SaveLoadMode.Load)
            {
                promptLine = slotInfo.Exists
                    ? "Click to load this save."
                    : "Empty slot. Cannot load.";
            }
            else
            {
                promptLine = slotInfo.Exists
                    ? "Click to overwrite this save."
                    : "Click to save here.";
            }

            Vector2 titlePos = new Vector2(slotRect.X + 20, slotRect.Y + 10);
            Vector2 datePos = new Vector2(slotRect.X + 20, slotRect.Y + 40);
            Vector2 promptPos = new Vector2(slotRect.X + 20, slotRect.Y + 70);

            _game._spriteBatch.DrawString(_game._bitmapFont, title, titlePos, slotInfo.Exists ? Constants.UI_TEXT : Constants.UI_MUTED);
            if (!string.IsNullOrEmpty(dateLine))
            {
                _game._spriteBatch.DrawString(_game._bitmapFont, dateLine, datePos, Constants.UI_TEXT_DIM);
            }
            _game._spriteBatch.DrawString(_game._bitmapFont, promptLine, promptPos, Constants.UI_MUTED);
        }

        private static Rectangle GetSlotRect(int slotIndex)
        {
            int slotWidth = 700;
            int x = (Constants.SCREEN_WIDTH - slotWidth) / 2;
            int y = SLOTS_TOP + slotIndex * (SLOT_HEIGHT + SLOT_SPACING);
            return new Rectangle(x, y, slotWidth, SLOT_HEIGHT);
        }

        private static Rectangle GetCancelButtonRect()
        {
            int width = 160;
            int height = 44;
            int x = (Constants.SCREEN_WIDTH - width) / 2;
            int y = SLOTS_TOP + Constants.MAX_SAVE_SLOTS * (SLOT_HEIGHT + SLOT_SPACING);
            return new Rectangle(x, y, width, height);
        }
    }
}

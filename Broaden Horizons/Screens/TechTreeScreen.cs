using MonoGame.Extended.BitmapFonts;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace BroadenHorizons.Screens
{
    public class TechTreeScreen
    {
        private const int PROGRESS_INSET = 3;

        private readonly BH _game;
        private bool _initialized = false;
        public Vector2 TechScrollOffset = Vector2.Zero;
        private int hoveredTech = -1;

        public TechTreeScreen(BH game)
        {
            _game = game;
        }

        public void Update(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
        {
            if (!_initialized)
            {
                TechScrollOffset.X = 0;
                _initialized = true;
            }

            if (_game._messageManager.IsActive)
            {
                _game._messageManager.Update(gameTime, keyboard, mouse, _game._bitmapFontMessages, new Rectangle(0, 0, Constants.SCREEN_WIDTH, Constants.SCREEN_HEIGHT));
                return;
            }

            KeyboardState prevKb = _game._prevKeyboard;
            _game._prevKeyboard = keyboard;
            if (keyboard.IsKeyDown(Keys.Escape) && !prevKb.IsKeyDown(Keys.Escape))
            {
                _game.CurrentState = _game.PrevState;
                _game.PrevState = BH.GameState.TechTree;
                _initialized = false;
            }

            if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right)) TechScrollOffset.X -= Constants.SCROLL_SPEED;
            if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left)) TechScrollOffset.X += Constants.SCROLL_SPEED;

            float minX = _game.Techs.Min(t => t.UiPosition.X);
            float maxX = _game.Techs.Max(t => t.UiPosition.X);
            float contentRight = maxX + Constants.TECH_TREE_BOX_WIDTH;
            float maxOffset = Constants.TECH_TREE_HORIZ_MARGIN - minX;
            float minOffset = Constants.SCREEN_WIDTH - Constants.TECH_TREE_HORIZ_MARGIN - contentRight;
            if (minOffset > maxOffset) minOffset = maxOffset;
            TechScrollOffset.X = MathHelper.Clamp(TechScrollOffset.X, minOffset, maxOffset);

            hoveredTech = -1;
            bool mouseClicked = mouse.LeftButton == ButtonState.Pressed && _game._prevMouse.LeftButton == ButtonState.Released;
            _game._prevMouse = mouse;
            Vector2 mouseP = new Vector2(mouse.X, mouse.Y);
            _game.mousePos = mouseP;
            for (int i = 0; i < _game.Techs.Count; i++)
            {
                Vector2 pos = _game.Techs[i].UiPosition + TechScrollOffset;
                Rectangle box = new Rectangle((int)pos.X, (int)pos.Y, Constants.TECH_TREE_BOX_WIDTH, Constants.TECH_TREE_BOX_HEIGHT);
                if (box.Contains(mouseP))
                {
                    hoveredTech = i;
                    if (mouseClicked)
                    {
                        _game._techManager.HandleTechClick(i);
                    }
                    break;
                }
            }

            // Handle top bar tooltips
            if (_game._topBar.HandleTopBarTooltips(TopBarRenderer.TopBarMode.Global, _game.mousePos, _game.State.Turn, _game._techManager.GlobalScience, _game.Planets, _game._productionManager.CalculateProduction, null, _game._productionManager.BuildGlobalProductionTooltip, null, -1, out string tt, out Vector2 tp))
            {
                _game.tooltipText = tt;
            }
            else
            {
                _game.tooltipText = "";
            }
        }

        private void DrawConnections()
        {
            // Two passes, so the lit connections stay on top of the dim ones
            foreach (bool researched in new[] { false, true })
            {
                foreach (Tech t in _game.Techs)
                {
                    foreach (int pr in t.Prerequisites)
                    {
                        if (_game.Techs[pr].IsResearched != researched) continue;

                        Vector2 from = _game.Techs[pr].UiPosition + TechScrollOffset + new Vector2(Constants.TECH_TREE_BOX_WIDTH, Constants.TECH_TREE_BOX_HEIGHT / 2);
                        Vector2 to = t.UiPosition + TechScrollOffset + new Vector2(0, Constants.TECH_TREE_BOX_HEIGHT / 2);
                        _game._spriteBatch.DrawLine(_game._pixel, from, to,
                            researched ? Constants.TECH_LINE_RESEARCHED : Constants.TECH_LINE, researched ? 3 : 2);
                    }
                }
            }
        }

        private (Color Fill, Color Border, Color Text) GetStyle(Tech t)
        {
            if (t.IsResearched) return Constants.TECH_RESEARCHED;
            if (t.IsInProgress) return Constants.TECH_IN_PROGRESS;
            if (t.CanResearchTech(_game.Techs, _game._techManager.GlobalScience)) return Constants.TECH_CAN_RESEARCH;

            // Prerequisites met: the only thing missing is the initial science
            return t.Prerequisites.All(p => _game.Techs[p].IsResearched) ? Constants.TECH_NEEDS_SCIENCE : Constants.TECH_LOCKED;
        }

        private void DrawTech(Tech t)
        {
            Vector2 pos = t.UiPosition + TechScrollOffset;
            Rectangle box = new Rectangle((int)pos.X, (int)pos.Y, Constants.TECH_TREE_BOX_WIDTH, Constants.TECH_TREE_BOX_HEIGHT);
            var style = GetStyle(t);

            UIHelpers.DrawRoundedButton(_game._spriteBatch, _game._pixel, box, "", style.Fill, _game._bitmapFont, outlineColor: style.Border);

            if (t.IsInProgress && !t.IsResearched)
            {
                float progressRatio = MathHelper.Clamp((float)t.ResearchProgress / Math.Max(t.Cost, 1), 0f, 1f);
                int fillWidth = (int)((box.Width - 2 * PROGRESS_INSET) * progressRatio);
                if (fillWidth > 0)
                    _game._spriteBatch.Draw(_game._pixel, new Rectangle(box.X + PROGRESS_INSET, box.Y + PROGRESS_INSET, fillWidth, box.Height - 2 * PROGRESS_INSET), Constants.TECH_PROGRESS_FILL);
            }

            // The name goes over the progress fill, one word per line, each line centred
            string[] words = t.Name.Split(' ');
            float lineHeight = _game._bitmapFont.LineHeight;
            float y = box.Y + (box.Height - words.Length * lineHeight) / 2f;
            foreach (string word in words)
            {
                float x = box.X + (box.Width - _game._bitmapFont.MeasureString(word).Width) / 2f;
                _game._spriteBatch.DrawString(_game._bitmapFont, word, new Vector2((int)x, (int)y), style.Text);
                y += lineHeight;
            }
        }

        private void DrawLegend()
        {
            const int swatch = 24;
            const int textGap = 8;
            const int itemGap = 48;

            (string Label, (Color Fill, Color Border, Color Text) Style)[] items =
            [
                ("Researched", Constants.TECH_RESEARCHED),
                ("In progress", (Constants.TECH_PROGRESS_FILL, Constants.TECH_IN_PROGRESS.Border, Color.White)),
                ("Available", Constants.TECH_CAN_RESEARCH),
                ("Needs science", Constants.TECH_NEEDS_SCIENCE),
                ("Locked", Constants.TECH_LOCKED)
            ];

            int top = Constants.SCREEN_HEIGHT - Constants.TECH_TREE_LEGEND_HEIGHT;
            _game._spriteBatch.Draw(_game._pixel, new Rectangle(0, top, Constants.SCREEN_WIDTH, Constants.TECH_TREE_LEGEND_HEIGHT), Constants.TECH_LEGEND_BACKGROUND);

            float totalWidth = items.Sum(item => swatch + textGap + _game._bitmapFont.MeasureString(item.Label).Width) + itemGap * (items.Length - 1);
            float x = (Constants.SCREEN_WIDTH - totalWidth) / 2f;
            int swatchY = top + (Constants.TECH_TREE_LEGEND_HEIGHT - swatch) / 2;
            float textY = top + (Constants.TECH_TREE_LEGEND_HEIGHT - _game._bitmapFont.LineHeight) / 2f;

            foreach (var (label, style) in items)
            {
                UIHelpers.DrawRoundedButton(_game._spriteBatch, _game._pixel, new Rectangle((int)x, swatchY, swatch, swatch), "",
                    style.Fill, _game._bitmapFont, outlineColor: style.Border);
                x += swatch + textGap;
                _game._spriteBatch.DrawString(_game._bitmapFont, label, new Vector2((int)x, (int)textY), Color.White);
                x += _game._bitmapFont.MeasureString(label).Width + itemGap;
            }
        }

        public void Draw(GameTime gameTime)
        {
            _game.GraphicsDevice.Clear(Constants.TECH_BACKGROUND);

            _game._topBar.DrawTopBar(_game._spriteBatch, TopBarRenderer.TopBarMode.Global, _game.State.Turn, _game._techManager.GlobalScience, _game.Planets, _game._productionManager.CalculateProduction);

            DrawConnections();

            for (int i = 0; i < _game.Techs.Count; i++)
            {
                DrawTech(_game.Techs[i]);
            }

            // Drawn after the tree and independent of the horizontal scroll, so it never moves
            DrawLegend();

            if (hoveredTech >= 0)
            {
                Tech t = _game.Techs[hoveredTech];
                string tt = $"{t.Name}\n{t.Description}";
                tt += !t.IsResearched
                ? $"\nCost: {t.Cost}" + (t.ResearchProgress == 0 ? $"\nInitial Science Cost: {t.MinScience}" : "")
                : "\nResearched";
                if ((t.ResearchProgress > 0 || t.IsInProgress) && !t.IsResearched)
                    tt += $"\nProgress: {t.ResearchProgress}/{t.Cost} ({(int)(MathHelper.Clamp((float)t.ResearchProgress / Math.Max(t.Cost, 1), 0f, 1f) * 100)}%)";
                tt += t.Prerequisites.Count != 0 ? "\nPrerequisites: " + string.Join(", ", t.Prerequisites.Select(p => _game.Techs[p].Name)) : "";
                tt += Tech.GetItemsUnlockedByTech(t.ID) != "" ? "\nUnlocks: " + Tech.GetItemsUnlockedByTech(t.ID) : "";
                tt += Tech.GetBonusesUnlockedByTech(t.ID);
                UIHelpers.DrawTooltip(_game._spriteBatch, tt, _game.mousePos, _game._bitmapFontTooltip, _game._pixel);
            }

            // Draw top bar tooltip
            if (!string.IsNullOrEmpty(_game.tooltipText))
            {
                UIHelpers.DrawTooltip(_game._spriteBatch, _game.tooltipText, _game.mousePos, _game._bitmapFontTooltip, _game._pixel);
            }
        }
    }
}
